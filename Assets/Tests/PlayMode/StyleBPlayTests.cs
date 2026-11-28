using System.Collections;
using System.IO;
using EMET.StyleB;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EMET.Tests
{
    /// <summary>
    /// Field3D_StyleB: the scripted walk-to-liftoff ending runs (with accelerated time) through every phase to End,
    /// the world keeps drawing at speed, and the frame time is logged. With STYLEB_CAPTURE=1 it also saves frames at
    /// idle, text, mid-run, liftoff and whiteout to ArtSource/work/3D_Style/sequence_*.png (frame + UI, 960x540).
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
            Assert.IsNotNull(seq); Assert.IsNotNull(runner); Assert.IsNotNull(world); Assert.IsNotNull(pixel);
            Assert.AreEqual(StyleBSequence.Phase.Idle, seq.State);
            Assert.IsFalse(pixel.quantize, "palette quantization is off by default");
            Assert.IsFalse(seq.debugKeys, "debug keys are off by default");

            bool capture = System.Environment.GetEnvironmentVariable("STYLEB_CAPTURE") == "1";
            var shots = new (string name, float time)[]
            {
                ("idle", 2f),
                ("text", seq.WalkStart - 0.4f),
                ("midrun", seq.WalkStart + seq.accelDuration * 0.7f),
                ("liftoff", seq.LiftStart + seq.liftDuration * 0.6f),
                ("whiteout", seq.WhiteoutStart + seq.whiteoutFade * 0.55f),
            };
            int nextShot = 0;

            LogAssert.Expect(LogType.Log, "[StyleB] End");
            Time.timeScale = capture ? 4f : 10f;
            var seen = new System.Collections.Generic.List<StyleBSequence.Phase> { seq.State };
            float maxSpeed = 0, maxLift = 0, worstMs = 0;
            int minInstances = int.MaxValue, frames = 0;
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
                if (capture && nextShot < shots.Length && seq.SequenceTime >= shots[nextShot].time)
                {
                    Save(pixel, shots[nextShot].name);
                    Debug.Log($"[StyleB] captured {shots[nextShot].name} at t={seq.SequenceTime:F1}s, {runner.speed:F1} m/s, lift {runner.lift:F1} m, {world.LastInstanceCount} instances");
                    nextShot++;
                }
            }
            float ms = (Time.realtimeSinceStartup - t0) * 1000f / Mathf.Max(1, frames);
            Debug.Log($"[StyleB] sequence {seq.EndTime:F1}s, {frames} frames, {ms:F2} ms/frame avg, worst {worstMs:F1} ms, " +
                      $"top speed {maxSpeed:F1} m/s, lift {maxLift:F1} m, ran {runner.Distance:F0} m, min {minInstances} instances; phases: {string.Join(" > ", seen)}");

            Assert.AreEqual(StyleBSequence.Phase.End, seq.State, "sequence should reach End");
            CollectionAssert.AreEqual(new[]
            {
                StyleBSequence.Phase.Idle, StyleBSequence.Phase.Prompt, StyleBSequence.Phase.Accelerate,
                StyleBSequence.Phase.Liftoff, StyleBSequence.Phase.Whiteout, StyleBSequence.Phase.End,
            }, seen);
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

        /// <summary>Render the display camera (frame + canvas) into a 960x540 texture and save it.</summary>
        static void Save(StyleBPixelOutput pixel, string name)
        {
            var display = GameObject.Find("DisplayCamera").GetComponent<Camera>();
            var rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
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
            File.WriteAllBytes(CaptureDir + "sequence_" + name + ".png", tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            Object.Destroy(rt);
        }
    }
}
