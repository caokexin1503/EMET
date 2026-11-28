using UnityEngine;
using UnityEngine.InputSystem;

namespace EMET.StyleB
{
    /// <summary>
    /// Field3D style-B scripted ending. No keys; the player can only look around with the mouse.
    /// Idle on the road facing the low sun → "move forward" fades in and out → the walk starts by itself and keeps
    /// speeding up (walk, jog, run, faster than a human; head-bob and FOV grow with speed) → at the critical speed the
    /// runner lifts off, rising smoothly while the view tilts up toward the climbing sun and the glare ramps up →
    /// the glare washes the screen to white → hold → End (Application.Quit in a build; in the editor it stays white
    /// and logs "[StyleB] End"). Every timing and speed is here.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class StyleBSequence : MonoBehaviour
    {
        public enum Phase { Idle, Prompt, Accelerate, Liftoff, Whiteout, End }

        [SerializeField] StyleBRunner runner;
        [SerializeField] StyleBAtmosphere atmosphere;
        [SerializeField] StyleBPixelOutput pixel;
        [Tooltip("The \"move forward\" line (alpha is faded).")]
        [SerializeField] CanvasGroup prompt;
        [Tooltip("Full-screen white image over everything, letterbox included (alpha follows the whiteout).")]
        [SerializeField] CanvasGroup whiteOverlay;

        [Header("1. Idle")]
        [Tooltip("Standing still before the text, s.")] public float idleDuration = 4f;

        [Header("2. Prompt (\"move forward\")")]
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

        [Header("4. Liftoff")]
        public float liftDuration = 10f;
        [Tooltip("Height reached at the end of the liftoff, m.")] public float liftHeight = 80f;
        [Tooltip("Speed multiplier reached at the end of the liftoff.")] public float liftSpeedGain = 1.5f;
        [Tooltip("Scripted upward tilt at the end of the liftoff, degrees.")] public float liftPitch = 32f;
        [Tooltip("Sun elevation at the start (low on the horizon) and at the end of the liftoff, degrees.")]
        public float sunElevationStart = 4f, sunElevationEnd = 30f;
        [Tooltip("Mouse-look weight at the end of the liftoff (the scripted tilt wins).")] [Range(0f, 1f)] public float liftLookWeight = 0.12f;
        public float liftFovGain = 6f;

        [Header("5. Whiteout")]
        [Tooltip("Glare ramps up and washes to white over this long, s.")] public float whiteoutFade = 3f;
        [Tooltip("Hold the white before the end, s.")] public float whiteHold = 2f;

        [Header("Debug")]
        [Tooltip("Off by default. On: Space pauses, Shift fast-forwards x4, R restarts, P toggles the palette.")]
        public bool debugKeys = false;

        public Phase State { get; private set; } = Phase.Idle;
        /// <summary>Seconds since the scene opened (sequence time).</summary>
        public float SequenceTime { get; private set; }
        public float Speed => runner != null ? runner.speed : 0f;

        public float PromptStart => idleDuration;
        public float WalkStart => idleDuration + promptFadeIn + promptHold;
        public float PromptEnd => WalkStart + promptFadeOut;
        public float LiftStart => WalkStart + accelDuration;
        public float WhiteoutStart => LiftStart + liftDuration;
        public float EndTime => WhiteoutStart + whiteoutFade + whiteHold;

        bool paused, ended;

        public static AnimationCurve DefaultSpeedCurve() => new AnimationCurve(
            new Keyframe(0f, 1.3f), new Keyframe(0.2f, 3f), new Keyframe(0.42f, 6.5f),
            new Keyframe(0.62f, 10f), new Keyframe(0.8f, 18f), new Keyframe(1f, 40f));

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

        static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        /// <summary>Sets every driven value from <see cref="SequenceTime"/>.</summary>
        void Apply()
        {
            float t = SequenceTime;
            State = t < PromptStart ? Phase.Idle
                  : t < WalkStart ? Phase.Prompt
                  : t < LiftStart ? Phase.Accelerate
                  : t < WhiteoutStart ? Phase.Liftoff
                  : t < EndTime ? Phase.Whiteout
                  : Phase.End;

            // prompt alpha
            float a = 0;
            if (t >= PromptStart && t < PromptEnd)
            {
                if (t < PromptStart + promptFadeIn) a = Smooth(PromptStart, PromptStart + promptFadeIn, t);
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
            // liftoff (u stays at 1 through the whiteout and the end: keep flying on)
            float l = t >= LiftStart ? Mathf.Clamp01((t - LiftStart) / Mathf.Max(0.01f, liftDuration)) : 0f;
            float le = l * l * (3 - 2 * l);
            if (l > 0) speed = criticalSpeed * Mathf.Lerp(1f, liftSpeedGain, le);

            float w = t >= WhiteoutStart ? Mathf.Clamp01((t - WhiteoutStart) / Mathf.Max(0.01f, whiteoutFade)) : 0f;

            if (runner != null)
            {
                runner.speed = speed;
                runner.lift = liftHeight * le;
                runner.scriptedPitch = liftPitch * le;
                runner.bobWeight = 1f - Smooth(0f, 0.4f, l);
                runner.lookWeight = Mathf.Lerp(1f, liftLookWeight, Smooth(0f, 0.5f, l));
            }

            float runN = Mathf.Clamp01(speed / Mathf.Max(0.01f, criticalSpeed));
            float glare = runGlare * runN * runN + (1f - runGlare) * l * l + w;   // 0 → runGlare → 1 → 2
            if (atmosphere != null)
            {
                atmosphere.sunElevation = Mathf.Lerp(sunElevationStart, sunElevationEnd, le);
                atmosphere.sunAzimuth = 0f;
                atmosphere.glare = glare;
                atmosphere.Apply();
            }
            float white = w * w;
            if (pixel != null)
            {
                pixel.horizontalFov = baseFov + fovGain * Mathf.SmoothStep(0f, 1f, runN) + liftFovGain * le;
                pixel.glare = glare;
                pixel.whiteout = t >= EndTime ? 1f : white;
            }
            if (whiteOverlay != null) whiteOverlay.alpha = t >= EndTime ? 1f : Smooth(0.6f, 1f, w);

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
