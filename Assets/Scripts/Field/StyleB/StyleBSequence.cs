using UnityEngine;
using UnityEngine.InputSystem;

namespace EMET.StyleB
{
    /// <summary>
    /// Field3D style-B scripted ending. No keys; the player can only look around with the mouse.
    /// Idle on the road facing the low sun → "move forward" fades in and out → the walk starts by itself and keeps
    /// speeding up (walk, jog, run, faster than a human; head-bob and FOV grow with speed) → at the critical speed the
    /// runner lifts off and rises slowly → a few metres up, the camera turns round on its own and looks back down the
    /// road while the world behind breaks apart like glass (cracks spread, cells break off, fall and fade into void;
    /// the front sweeps toward the runner) → it turns back to the sun and the climb goes on, the view tilting up toward
    /// the climbing sun while the glare ramps up (the shatter keeps eating the world below) → the glare washes the
    /// screen to white → hold → the white cross-fades into the 2D pixel-art end card (Adam's robot wreck in the wheat,
    /// Ending_RobotField.png, integer-scaled and letterboxed) → hold → End (Application.Quit in a build; in the editor
    /// the card stays and it logs "[StyleB] End"). During the look-back turn and hold the mouse can still nudge the
    /// view a little (±15° yaw, ±10° pitch around the scripted direction, soft-clamped); the turn back is scripted.
    /// Every timing and speed is here.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class StyleBSequence : MonoBehaviour
    {
        public enum Phase { Idle, Prompt, Accelerate, Liftoff, Lookback, Climb, Whiteout, EndCard, End }

        [SerializeField] StyleBRunner runner;
        [SerializeField] StyleBAtmosphere atmosphere;
        [SerializeField] StyleBPixelOutput pixel;
        [SerializeField] StyleBWorld world;
        [Tooltip("The \"principle:\" line, shown first, centred (alpha is faded).")]
        [SerializeField] CanvasGroup principlePrompt;
        [Tooltip("The \"move forward\" line, shown after \"principle:\", centred (alpha is faded).")]
        [SerializeField] CanvasGroup prompt;
        [Tooltip("Full-screen white image over everything, letterbox included (alpha follows the whiteout).")]
        [SerializeField] CanvasGroup whiteOverlay;
        [Tooltip("The 2D end card (black letterbox + the 320x180 image), over the white overlay (alpha = cross-fade).")]
        [SerializeField] CanvasGroup endCard;

        [Tooltip("Waking-up overlay (black → eyelid glow → breathing tunnel vision → normal).")]
        [SerializeField] StyleBWake wake;

        [Header("0. Wake (PhilC 2026-12-03)")]
        [Tooltip("Pure black, s.")] public float wakeBlack = 1.5f;
        [Tooltip("Light through closed eyelids: black warms to a dim red glow that breathes, s.")] public float wakeLid = 3.5f;
        [Tooltip("Eyes open: the picture is dark, the edges close in and open up with each breath, s.")] public float wakeTunnel = 7f;
        [Tooltip("Only a faint darkness at the edges is left, then normal, s.")] public float wakeSettle = 3.5f;
        [Tooltip("One breath (in + out), s.")] public float breathPeriod = 3.6f;
        [Tooltip("Eyes opening at the start of the tunnel: the lid edge rises from the bottom (half open, a small blink, then up), s.")]
        public float wakeOpen = 1.8f;

        [Header("1. Idle")]
        [Tooltip("Standing still after waking, before the text, s.")] public float idleDuration = 1.5f;

        [Header("2. Prompt (\"principle:\", then \"move forward\")")]
        [Tooltip("How long \"principle:\" stays fully visible before it fades out, s.")] public float principleHold = 1.4f;
        public float promptFadeIn = 0.8f;
        public float promptHold = 1.4f;
        [Tooltip("The walk starts when the text starts fading out.")] public float promptFadeOut = 0.8f;

        [Header("3. Accelerate")]
        [Tooltip("Seconds from the first step to the critical speed.")] public float accelDuration = 45f;
        [Tooltip("Speed (m/s) over the acceleration, x = 0..1 of accelDuration. Default: walk 1.3, jog 3, run 6.5, sprint 10, then superhuman up to the critical speed.")]
        public AnimationCurve speedCurve = DefaultSpeedCurve();
        [Tooltip("Speed at which the liftoff starts (the curve's last key), m/s.")] public float criticalSpeed = 40f;
        [Tooltip("Horizontal FOV at rest, degrees.")] public float baseFov = 70f;
        [Tooltip("Extra horizontal FOV at the critical speed, degrees.")] public float fovGain = 12f;
        [Tooltip("Glare at the critical speed (grows with speed before the liftoff).")] public float runGlare = 0.2f;

        [Header("4. Liftoff (includes the look-back and the climb)")]
        [Tooltip("From leaving the ground to the start of the whiteout, s.")] public float liftDuration = 28f;
        [Tooltip("Height reached at the end of the liftoff, m.")] public float liftHeight = 80f;
        [Tooltip("Height (0..1 of liftHeight) over the liftoff (x = 0..1 of liftDuration). Default: a gentle ease-in, " +
                 "~2.4 m when the look-back starts and ~10 m when it ends, then the climb.")]
        public AnimationCurve liftCurve = DefaultLiftCurve();
        [Tooltip("Speed multiplier reached at the end of the liftoff.")] public float liftSpeedGain = 1.5f;
        [Tooltip("Scripted upward tilt at the end of the liftoff, degrees.")] public float liftPitch = 32f;
        [Tooltip("Sun elevation at the start (low on the horizon) and at the end of the liftoff, degrees.")]
        public float sunElevationStart = 4f, sunElevationEnd = 30f;
        [Tooltip("Mouse-look weight at the end of the liftoff (the scripted tilt wins).")] [Range(0f, 1f)] public float liftLookWeight = 0.12f;
        public float liftFovGain = 6f;

        [Header("4b. Look-back (scripted camera, during the liftoff)")]
        [Tooltip("Seconds after leaving the ground when the camera starts turning round.")] public float lookbackDelay = 3.5f;
        [Tooltip("Turn round, s.")] public float lookbackTurn = 2.2f;
        [Tooltip("Hold the view back down the road while the world shatters, s.")] public float lookbackHold = 6f;
        [Tooltip("Turn back to the sun, s.")] public float lookbackReturn = 2.2f;
        [Tooltip("Yaw of the look-back, degrees.")] public float lookbackYaw = 180f;
        [Tooltip("Pitch while looking back, degrees (negative = down the road).")] public float lookbackPitch = -16f;
        [Tooltip("Forward speed while looking back, m/s: the runner eases down to it from the critical speed by the end of the " +
                 "turn (a slow, floating rise; the collapse can catch up), then surges toward the sun. = criticalSpeed to keep the speed.")]
        public float lookbackSpeed = 14f;
        [Tooltip("Mouse-look weight during the look-back turn and hold (fades to 0 over the turn back, which stays scripted).")]
        [Range(0f, 1f)] public float lookbackLookWeight = 0.4f;
        [Tooltip("Soft limits of the mouse offset around the scripted look-back direction, degrees (it can never turn away).")]
        public float lookbackYawRange = 15f, lookbackPitchRange = 10f;

        [Header("4c. Shatter (the world behind breaks like glass)")]
        [Tooltip("Seconds after leaving the ground when the shatter front appears behind the runner.")] public float shatterDelay = 2.5f;
        [Tooltip("Front distance behind the runner when it appears, m. It closes in fast, then slows (ease-out) toward the hold gap.")] public float shatterStartGap = 170f;
        [Tooltip("Front distance behind the runner when the camera turns back (end of the hold), m.")] public float shatterHoldGap = 12f;
        [Tooltip("Front distance at the start of the whiteout, m (negative = it has passed under the runner and eats the world ahead).")]
        public float shatterFinalGap = 0f;
        [Tooltip("While the shatter runs, the world is drawn this far behind the runner, m.")] public float shatterBehindRange = 420f;
        [Tooltip("Voronoi cell size, m.")] public float shatterCellSize = 4.5f;
        [Tooltip("Cracks spread this far ahead of the front, m (≈ 2 s of front travel during the look-back).")] public float crackWidth = 40f;
        [Tooltip("A broken cell drops, tilts and fades over this many metres of front travel (≈ 2 s during the look-back).")] public float fallLength = 32f;
        [Tooltip("Random extra delay before each cell breaks, metres of front travel (cells go one by one).")] public float breakJitter = 16f;
        [Tooltip("Lag of the front at the sides, m per m of |x|.")] public float frontCurve = 0.12f;
        [Tooltip("Wobble of the front line, m.")] public float frontWobble = 10f;
        [Tooltip("Drop of a cell by the time it has faded, m.")] public float fallDepth = 22f;
        [Tooltip("Largest tilt of a falling cell, degrees.")] public float maxTilt = 55f;
        [Tooltip("Seconds for the sky below the horizon to turn to void once the shatter starts.")] public float voidFadeIn = 1f;

        [Header("5. Whiteout")]
        [Tooltip("Glare ramps up and washes to white over this long, s.")] public float whiteoutFade = 3f;
        [Tooltip("Hold the white before the end card, s.")] public float whiteHold = 2f;

        [Header("6. End card (2D pixel-art still)")]
        [Tooltip("Off (PhilC 2026-12-03): the game ends on the white. On: cross-fade into the 2D end card before End.")]
        public bool showEndCard = false;
        [Tooltip("Cross-fade from white into the end card, s.")] public float cardFadeIn = 2.5f;
        [Tooltip("Hold the end card before End, s.")] public float cardHold = 6f;

        [Header("Debug")]
        [Tooltip("Off by default. On: Space pauses, Shift fast-forwards x4, R restarts, P toggles the palette.")]
        public bool debugKeys = false;

        public Phase State { get; private set; } = Phase.Idle;
        /// <summary>Seconds since the scene opened (sequence time).</summary>
        public float SequenceTime { get; private set; }
        public float Speed => runner != null ? runner.speed : 0f;

        public float WakeEnd => wakeBlack + wakeLid + wakeTunnel + wakeSettle;
        public float PromptStart => WakeEnd + idleDuration;
        /// <summary>"principle:" has faded out; "move forward" starts fading in.</summary>
        public float PrincipleEnd => PromptStart + promptFadeIn + principleHold + promptFadeOut;
        public float WalkStart => PrincipleEnd + promptFadeIn + promptHold;
        public float PromptEnd => WalkStart + promptFadeOut;
        public float LiftStart => WalkStart + accelDuration;
        public float ShatterStart => LiftStart + shatterDelay;
        public float LookbackStart => LiftStart + lookbackDelay;
        public float LookbackHoldStart => LookbackStart + lookbackTurn;
        public float LookbackReturnStart => LookbackHoldStart + lookbackHold;
        public float LookbackEnd => LookbackReturnStart + lookbackReturn;
        public float WhiteoutStart => LiftStart + Mathf.Max(liftDuration, lookbackDelay + lookbackTurn + lookbackHold + lookbackReturn + 1f);
        public float CardStart => WhiteoutStart + whiteoutFade + whiteHold;
        public float EndTime => showEndCard ? CardStart + cardFadeIn + cardHold : CardStart;

        bool paused, ended;

        public static AnimationCurve DefaultSpeedCurve() => new AnimationCurve(
            new Keyframe(0f, 1.3f), new Keyframe(0.2f, 3f), new Keyframe(0.42f, 6.5f),
            new Keyframe(0.62f, 10f), new Keyframe(0.8f, 18f), new Keyframe(1f, 40f));

        /// <summary>Gentle ease-in: 0.03 (2.4 m) at 0.125, 0.12 at 0.46, 0.45 at 0.72, 1 at the end.</summary>
        public static AnimationCurve DefaultLiftCurve()
        {
            var c = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.125f, 0.03f), new Keyframe(0.46f, 0.12f),
                new Keyframe(0.72f, 0.45f), new Keyframe(1f, 1f));
            for (int i = 0; i < c.length; i++) c.SmoothTangents(i, 0f);
            var k0 = c[0]; k0.inTangent = k0.outTangent = 0f; c.MoveKey(0, k0);
            return c;
        }

        void Start()
        {
            if (!Application.isBatchMode)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            Restart();
        }

        public void Restart()
        {
            SequenceTime = 0;
            ended = false;
            State = Phase.Idle;
            if (runner != null) runner.ResetRig();
            Apply();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (debugKeys) DebugKeys(ref dt);
            if (paused) dt = 0;
            SequenceTime += dt;
            Apply();
        }

        void DebugKeys(ref float dt)
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.spaceKey.wasPressedThisFrame) paused = !paused;
            if (kb.rKey.wasPressedThisFrame) Restart();
            if (kb.pKey.wasPressedThisFrame && pixel != null) pixel.quantize = !pixel.quantize;
            if (kb.leftShiftKey.isPressed) dt *= 4f;
        }

        /// <summary>Fast then slowing (the front rushes in, then creeps up on the runner).</summary>
        static float EaseOut(float u) => 1f - Mathf.Pow(1f - Mathf.Clamp01(u), 2.2f);
        static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        /// <summary>
        /// Waking up. Breath b = 0 (out) .. 1 (in): breathing in pushes the dark edge back and lifts the darkness a little.
        /// </summary>
        void ApplyWake(float t)
        {
            if (wake == null) return;
            float b = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * Mathf.Max(0f, t - wakeBlack) / Mathf.Max(0.5f, breathPeriod));
            float lidEnd = wakeBlack + wakeLid, tunnelEnd = lidEnd + wakeTunnel, end = WakeEnd;
            if (t < wakeBlack) { wake.Apply(1f, 0f, 1f, 1f, 0f, t); return; }
            if (t < lidEnd)
            {
                float u = Smooth(wakeBlack, lidEnd, t);
                wake.Apply(1f, u * Mathf.Lerp(0.55f, 1f, b), 1f, 1f, 0f, t);
                return;
            }
            if (t < tunnelEnd)
            {
                // the eyelids part from the bottom up (half open, a small blink, then all the way), revealing the dark,
                // narrow picture, which breathes
                float open = EyeOpen((t - lidEnd) / Mathf.Max(0.1f, wakeOpen));
                float u = Smooth(lidEnd, tunnelEnd, t);
                float darkness = Mathf.Lerp(0.65f, 0.3f, u) - 0.12f * b;
                float tunnel = Mathf.Lerp(1f, 0.6f, u) - 0.22f * b;
                wake.Apply(open < 1f ? 1f : 0f, Mathf.Lerp(0.55f, 1f, b), darkness, tunnel, open, t);
                return;
            }
            if (t < end)
            {
                float u = Smooth(tunnelEnd, end, t);
                float k = 1f - u;
                // edges shrink to a faint rim over the first 60 %, then the rim fades away
                float rim = Mathf.Lerp(0.6f, 0.12f, Mathf.Clamp01(u / 0.6f)) * Mathf.Clamp01((1f - u) / 0.4f);
                wake.Apply(0f, 0f, Mathf.Lerp(0.3f, 0f, u) - 0.06f * b * k, rim - 0.12f * b * k, 1f, t);
                return;
            }
            wake.Apply(0f, 0f, 0f, 0f, 1f, t);
        }

        /// <summary>Eyelid opening over x = 0..1: up to half open, a small blink down, then fully open.</summary>
        static float EyeOpen(float x)
        {
            if (x <= 0f) return 0f;
            if (x >= 1f) return 1f;
            float E(float a) { a = Mathf.Clamp01(a); return a * a * (3f - 2f * a); }
            if (x < 0.35f) return 0.45f * E(x / 0.35f);
            if (x < 0.5f) return Mathf.Lerp(0.45f, 0.3f, E((x - 0.35f) / 0.15f));
            return Mathf.Lerp(0.3f, 1f, E((x - 0.5f) / 0.5f));
        }

        /// <summary>Sets every driven value from <see cref="SequenceTime"/>.</summary>
        void Apply()
        {
            float t = SequenceTime;
            State = t < PromptStart ? Phase.Idle
                  : t < WalkStart ? Phase.Prompt
                  : t < LiftStart ? Phase.Accelerate
                  : t < LookbackStart ? Phase.Liftoff
                  : t < LookbackEnd ? Phase.Lookback
                  : t < WhiteoutStart ? Phase.Climb
                  : t < CardStart ? Phase.Whiteout
                  : t < EndTime ? Phase.EndCard
                  : Phase.End;

            ApplyWake(t);

            // prompt alpha: "principle:" fades in, holds, fades out; then "move forward" fades in, holds, and the walk
            // starts as it fades out. Both lines sit in the same centred spot.
            float pa = 0;
            if (t >= PromptStart && t < PrincipleEnd)
            {
                float holdEnd = PrincipleEnd - promptFadeOut;
                if (t < PromptStart + promptFadeIn) pa = Smooth(PromptStart, PromptStart + promptFadeIn, t);
                else if (t < holdEnd) pa = 1;
                else pa = 1 - Smooth(holdEnd, PrincipleEnd, t);
            }
            if (principlePrompt != null) principlePrompt.alpha = pa;
            float a = 0;
            if (t >= PrincipleEnd && t < PromptEnd)
            {
                if (t < PrincipleEnd + promptFadeIn) a = Smooth(PrincipleEnd, PrincipleEnd + promptFadeIn, t);
                else if (t < WalkStart) a = 1;
                else a = 1 - Smooth(WalkStart, PromptEnd, t);
            }
            if (prompt != null) prompt.alpha = a;

            // speed
            float speed = 0;
            if (t >= WalkStart)
            {
                float u = Mathf.Clamp01((t - WalkStart) / Mathf.Max(0.01f, accelDuration));
                speed = speedCurve != null && speedCurve.length > 0 ? speedCurve.Evaluate(u) : Mathf.Lerp(1.3f, criticalSpeed, u);
            }
            // liftoff: l = 0..1 of the whole liftoff (stays 1 through the whiteout and the end: keep flying on);
            // k = 0..1 of the climb toward the sun, from halfway through the turn back to the whiteout
            bool lifted = t >= LiftStart;
            float liftLen = WhiteoutStart - LiftStart;
            float l = lifted ? Mathf.Clamp01((t - LiftStart) / liftLen) : 0f;
            float k = Smooth(LookbackReturnStart + lookbackReturn * 0.5f, WhiteoutStart, t);
            float height = lifted ? liftHeight * Mathf.Max(0f, liftCurve != null && liftCurve.length > 0 ? liftCurve.Evaluate(l) : l * l) : 0f;
            if (lifted)
            {
                float slow = Smooth(LiftStart, LookbackHoldStart, t) * (1f - Smooth(LookbackReturnStart, LookbackEnd + 2f, t));
                speed = Mathf.Lerp(criticalSpeed * Mathf.Lerp(1f, liftSpeedGain, k), lookbackSpeed, slow);
            }

            // look-back: scripted turn round and back; for the beat the mouse only nudges the view (small weight, soft
            // limits around the scripted direction) and lets go over the turn back
            float turn = Smooth(LookbackStart, LookbackHoldStart, t) - Smooth(LookbackReturnStart, LookbackEnd, t);
            float beat = Smooth(LookbackStart - 1f, LookbackStart, t) * (1f - Smooth(LookbackEnd, LookbackEnd + 0.8f, t));
            float beatLook = lookbackLookWeight * (1f - Smooth(LookbackReturnStart, LookbackReturnStart + lookbackReturn * 0.6f, t));

            float w = t >= WhiteoutStart ? Mathf.Clamp01((t - WhiteoutStart) / Mathf.Max(0.01f, whiteoutFade)) : 0f;

            if (runner != null)
            {
                runner.speed = speed;
                runner.lift = height;
                runner.scriptedYaw = lookbackYaw * turn;
                runner.scriptedPitch = Mathf.Lerp(liftPitch * k, lookbackPitch, turn);
                runner.bobWeight = 1f - Smooth(LiftStart, LiftStart + 3f, t);
                runner.lookWeight = Mathf.Lerp(Mathf.Lerp(1f, liftLookWeight, k), beatLook, beat);
                runner.lookLimit = beat;
                runner.lookLimitYaw = lookbackYawRange;
                runner.lookLimitPitch = lookbackPitchRange;
            }

            // shatter: the front appears far behind, closes in during the look-back, then passes under the runner
            bool shatter = t >= ShatterStart;
            float gap = t < LookbackReturnStart
                ? Mathf.Lerp(shatterStartGap, shatterHoldGap, EaseOut(Mathf.InverseLerp(ShatterStart, LookbackReturnStart, t)))
                : Mathf.Lerp(shatterHoldGap, shatterFinalGap, Smooth(LookbackReturnStart, WhiteoutStart, t));
            if (world != null)
            {
                world.shatter = shatter;
                world.shatterGap = gap;
                world.behindRange = shatter ? shatterBehindRange : 0f;
                world.cellSize = shatterCellSize;
                world.crackWidth = crackWidth;
                world.fallLength = fallLength;
                world.breakJitter = breakJitter;
                world.frontCurve = frontCurve;
                world.frontWobble = frontWobble;
                world.fallDepth = fallDepth;
                world.maxTilt = maxTilt;
            }

            float runN = Mathf.Clamp01(speed / Mathf.Max(0.01f, criticalSpeed));
            float glare = runGlare * runN * runN + (1f - runGlare) * k * k + w;   // 0 → runGlare → 1 → 2
            if (atmosphere != null)
            {
                atmosphere.sunElevation = Mathf.Lerp(sunElevationStart, sunElevationEnd, k);
                atmosphere.sunAzimuth = 0f;
                atmosphere.glare = glare;
                atmosphere.voidAmount = shatter ? Smooth(ShatterStart, ShatterStart + Mathf.Max(0.01f, voidFadeIn), t) : 0f;
                atmosphere.Apply();
            }
            float white = w * w;
            if (pixel != null)
            {
                pixel.horizontalFov = baseFov + fovGain * Mathf.SmoothStep(0f, 1f, runN) + liftFovGain * k;
                pixel.glare = glare;
                pixel.whiteout = t >= EndTime ? 1f : white;
            }
            if (whiteOverlay != null) whiteOverlay.alpha = t >= EndTime ? 1f : Smooth(0.6f, 1f, w);
            if (endCard != null) endCard.alpha = !showEndCard ? 0f : t >= EndTime ? 1f : Smooth(CardStart, CardStart + Mathf.Max(0.01f, cardFadeIn), t);

            if (State == Phase.End && !ended)
            {
                ended = true;
#if UNITY_EDITOR
                Debug.Log("[StyleB] End");
#else
                Application.Quit();
#endif
            }
        }
    }
}
