using System.Collections;
using System.IO;
using EMET.StyleB;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EMET.Tests
{
    /// <summary>
    /// Field3D_StyleB: the scripted walk-to-liftoff ending runs (with accelerated time) through every phase to End —
    /// including the look-back, where the camera turns round and the world behind shatters and the mouse can only nudge
    /// the view within soft limits, and the 2D end card after the white — the world keeps drawing at speed, and the frame
    /// time is logged. With STYLEB_CAPTURE=1 it also saves frames of the text, liftoff, look-back (cracks → falling
    /// cells → void), turn back, climb, whiteout and end card to ArtSource/work/3D_Style/seq3_*.png (frame + UI,
    /// 960x540; seq3_lookback.png = a nudged look-back hold frame; seq3_endcard.png at 1920x1080).
    /// </summary>
    public class StyleBPlayTests
    {
        const string ScenePath = "Assets/Scenes/Field3D_StyleB.unity";
        const string CaptureDir = "ArtSource/work/3D_Style/";

        [TearDown] public void RestoreTime() => Time.timeScale = 1f;

        static IEnumerator Load()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new UnityEngine.SceneManagement.LoadSceneParameters());
#endif
            yield return null;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator SequenceReachesEnd()
        {
            yield return Load();
            var seq = Object.FindFirstObjectByType<StyleBSequence>();
            var runner = Object.FindFirstObjectByType<StyleBRunner>();
            var world = Object.FindFirstObjectByType<StyleBWorld>();
            var pixel = Object.FindFirstObjectByType<StyleBPixelOutput>();
            var card = Object.FindFirstObjectByType<StyleBEndCard>();
            Assert.IsNotNull(seq); Assert.IsNotNull(runner); Assert.IsNotNull(world); Assert.IsNotNull(pixel); Assert.IsNotNull(card);
            Assert.IsNotNull(card.Image.texture, "end card texture assigned");
            Assert.AreEqual(320, card.Image.texture.width); Assert.AreEqual(180, card.Image.texture.height);
            Assert.AreEqual(FilterMode.Point, card.Image.texture.filterMode, "end card is point-filtered");
            Assert.AreEqual(6f, seq.lookbackHold, 1e-4f, "look-back hold is 6 s");
            Assert.AreEqual(StyleBSequence.Phase.Idle, seq.State);
            Assert.IsFalse(pixel.quantize, "palette quantization is off by default");
            Assert.IsFalse(seq.debugKeys, "debug keys are off by default");

            bool capture = System.Environment.GetEnvironmentVariable("STYLEB_CAPTURE") == "1";
            var shots = new (string name, float time)[]
            {
                ("text", seq.WalkStart - 0.4f),
                ("liftoff", seq.LiftStart + 2.0f),
                ("lookback_turn", seq.LookbackStart + seq.lookbackTurn * 0.6f),
                ("lookback_1", seq.LookbackHoldStart + 0.2f),
                ("lookback", seq.LookbackHoldStart + 1.0f),
                ("lookback_2", seq.LookbackHoldStart + seq.lookbackHold * 0.4f),
                ("lookback_3", seq.LookbackHoldStart + seq.lookbackHold * 0.7f),
                ("lookback_4", seq.LookbackReturnStart - 0.05f),
                ("lookback_5", seq.LookbackReturnStart + seq.lookbackReturn * 0.2f),
                ("turnback", seq.LookbackReturnStart + seq.lookbackReturn * 0.55f),
                ("climb", seq.LookbackEnd + 6f),
                ("whiteout", seq.WhiteoutStart + seq.whiteoutFade * 0.55f),
                ("card_fade", seq.CardStart + seq.cardFadeIn * 0.5f),
                ("endcard", seq.CardStart + seq.cardFadeIn + 0.5f),
            };
            int nextShot = 0;

            LogAssert.Expect(LogType.Log, "[StyleB] End");
            Time.timeScale = capture ? 4f : 10f;
            var seen = new System.Collections.Generic.List<StyleBSequence.Phase> { seq.State };
            float maxSpeed = 0, maxLift = 0, worstMs = 0, maxYaw = 0, liftAtLookback = -1;
            float maxNudgeYaw = 0, maxNudgePitch = 0, maxReturnLook = 0;
            bool nudged = false, cardSeen = false;
            int minInstances = int.MaxValue, frames = 0, maxShards = 0;
            float t0 = Time.realtimeSinceStartup, last = t0;
            while (seq.State != StyleBSequence.Phase.End && Time.realtimeSinceStartup - t0 < 100f)
            {
                yield return null;
                float now = Time.realtimeSinceStartup;
                worstMs = Mathf.Max(worstMs, (now - last) * 1000f);
                last = now;
                frames++;
                if (seen[seen.Count - 1] != seq.State) seen.Add(seq.State);
                maxSpeed = Mathf.Max(maxSpeed, runner.speed);
                maxLift = Mathf.Max(maxLift, runner.lift);
                if (seq.State == StyleBSequence.Phase.Accelerate || seq.State == StyleBSequence.Phase.Liftoff)
                    minInstances = Mathf.Min(minInstances, world.LastInstanceCount);
                if (seq.State == StyleBSequence.Phase.Lookback)
                {
                    if (liftAtLookback < 0) liftAtLookback = runner.lift;
                    maxYaw = Mathf.Max(maxYaw, runner.scriptedYaw);
                    maxShards = Mathf.Max(maxShards, world.LastShardCount);
                    // the player shoves the mouse hard right/up during the hold: the view only nudges, within the limits
                    if (seq.SequenceTime > seq.LookbackHoldStart && seq.SequenceTime < seq.LookbackReturnStart)
                    {
                        if (!nudged) { runner.AddLook(new Vector2(500f, 500f)); nudged = true; }
                        maxNudgeYaw = Mathf.Max(maxNudgeYaw, Mathf.Abs(runner.Yaw));
                        maxNudgePitch = Mathf.Max(maxNudgePitch, Mathf.Abs(runner.Pitch));
                    }
                    if (seq.SequenceTime > seq.LookbackEnd - 0.05f)
                        maxReturnLook = Mathf.Max(maxReturnLook, Mathf.Abs(runner.Yaw));
                }
                if (seq.State == StyleBSequence.Phase.EndCard) cardSeen = true;
                if (capture && nextShot < shots.Length && seq.SequenceTime >= shots[nextShot].time)
                {
                    string shot = shots[nextShot].name;
                    if (shot == "endcard") { card.Fit(1920, 1080); Save(pixel, shot, 1920, 1080); }
                    else Save(pixel, shot);
                    Debug.Log($"[StyleB] captured {shots[nextShot].name} at t={seq.SequenceTime:F1}s, {runner.speed:F1} m/s, lift {runner.lift:F1} m, {world.LastInstanceCount} instances");
                    nextShot++;
                }
            }
            float ms = (Time.realtimeSinceStartup - t0) * 1000f / Mathf.Max(1, frames);
            Debug.Log($"[StyleB] sequence {seq.EndTime:F1}s, {frames} frames, {ms:F2} ms/frame avg, worst {worstMs:F1} ms, " +
                      $"top speed {maxSpeed:F1} m/s, lift {maxLift:F1} m (at look-back {liftAtLookback:F1} m), ran {runner.Distance:F0} m, " +
                      $"min {minInstances} instances, look-back yaw {maxYaw:F0}°, nudge {maxNudgeYaw:F1}°/{maxNudgePitch:F1}°, max {maxShards} shards; phases: {string.Join(" > ", seen)}");

            Assert.AreEqual(StyleBSequence.Phase.End, seq.State, "sequence should reach End");
            CollectionAssert.AreEqual(new[]
            {
                StyleBSequence.Phase.Idle, StyleBSequence.Phase.Prompt, StyleBSequence.Phase.Accelerate,
                StyleBSequence.Phase.Liftoff, StyleBSequence.Phase.Lookback, StyleBSequence.Phase.Climb,
                StyleBSequence.Phase.Whiteout, StyleBSequence.Phase.End,
            }, seen);
            Assert.Greater(seq.liftDuration, 24f, "slow liftoff");
            Assert.Less(liftAtLookback, 6f, "only a few metres up when the look-back starts");
            Assert.Greater(maxYaw, seq.lookbackYaw - 1f, "camera turned round");
            Assert.Greater(maxNudgeYaw, 5f, "mouse can nudge the look-back view");
            Assert.LessOrEqual(maxNudgeYaw, seq.lookbackYawRange + 0.01f, "look-back yaw nudge stays within the limit");
            Assert.LessOrEqual(maxNudgePitch, seq.lookbackPitchRange + 0.01f, "look-back pitch nudge stays within the limit");
            Assert.Less(maxReturnLook, 0.5f, "turn back is scripted (mouse let go by its end)");
            var wakeFx = Object.FindFirstObjectByType<StyleBWake>();
            Assert.IsNotNull(wakeFx, "waking-up overlay in the scene");
            var sunVp = wakeFx.SunViewport();
            Assert.That(sunVp.x, Is.InRange(0.3f, 0.7f), "eyelid glow centred on the sun, which is ahead on the road");
            Assert.That(sunVp.y, Is.InRange(0f, 1f), "sun on screen at the start");
            Assert.GreaterOrEqual(seq.PromptStart, seq.WakeEnd, "text only after the eyes are open");
            Assert.IsFalse(seq.showEndCard, "the game ends on the white (no 2D end card)");
            Assert.IsFalse(cardSeen, "no end card phase");
            Assert.AreEqual(0f, Object.FindFirstObjectByType<StyleBEndCard>().GetComponent<CanvasGroup>().alpha, 1e-4f, "end card stays hidden");
            Assert.Greater(seq.WalkStart, seq.PrincipleEnd, "\"principle:\" comes before \"move forward\"");
            Assert.Greater(maxShards, 100, "shatter draws falling cells");
            Assert.IsTrue(world.shatter, "shatter still running at the end");
            Assert.GreaterOrEqual(maxSpeed, seq.criticalSpeed, "faster than a human before liftoff");
            Assert.Greater(maxLift, seq.liftHeight * 0.95f, "lifted off");
            Assert.Greater(minInstances, 500, "world keeps drawing at speed");
            Assert.AreEqual(1f, pixel.whiteout, 1e-4f, "ends on white");
            Assert.Greater(runner.Distance, 1000.0);

            // still white a moment later; no further log
            for (int i = 0; i < 5; i++) yield return null;
            Assert.AreEqual(StyleBSequence.Phase.End, seq.State);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator WorldWrapsAndDraws()
        {
            yield return Load();
            var runner = Object.FindFirstObjectByType<StyleBRunner>();
            var world = Object.FindFirstObjectByType<StyleBWorld>();
            for (int i = 0; i < 3; i++) yield return null;
            Assert.Greater(world.LastInstanceCount, 1000, "world should draw");
            runner.transform.position += Vector3.forward * 2500f;
            for (int i = 0; i < 5; i++) yield return null;
            Assert.Less(runner.transform.position.z, StyleBRunner.WrapLength + 1f);
            Assert.Greater(world.LastInstanceCount, 1000);
        }

        /// <summary>Render the display camera (frame + canvas) into a w x h texture (960x540 by default) and save it.</summary>
        static void Save(StyleBPixelOutput pixel, string name, int w = 960, int h = 540)
        {
            var display = GameObject.Find("DisplayCamera").GetComponent<Camera>();
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prevTarget = display.targetTexture;
            display.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            display.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            display.targetTexture = prevTarget;
            Directory.CreateDirectory(CaptureDir);
            File.WriteAllBytes(CaptureDir + "seq3_" + name + ".png", tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            Object.Destroy(rt);
        }
    }
}
