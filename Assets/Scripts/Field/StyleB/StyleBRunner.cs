using UnityEngine;
using UnityEngine.InputSystem;

namespace EMET.StyleB
{
    /// <summary>
    /// Style-B first-person rig on the road (+Z). No keys: <see cref="StyleBSequence"/> sets the speed, lift, scripted
    /// pitch and how much the mouse may still look around; the player can only look (±70° yaw, ±40° pitch, smoothed).
    /// Head-bob and step cadence scale with speed. The rig wraps back by <see cref="WrapLength"/> to keep coordinates
    /// small; <see cref="Distance"/> is the total distance run, which StyleBWorld uses for placement.
    /// </summary>
    public class StyleBRunner : MonoBehaviour
    {
        public const float WrapLength = 1000f;

        [SerializeField] Transform head;

        [Header("Driven by StyleBSequence")]
        [Tooltip("Forward speed, m/s.")] public float speed = 0f;
        [Tooltip("Height above the road, m (liftoff).")] public float lift = 0f;
        [Tooltip("Scripted pitch added to the rest pitch, degrees (positive = up).")] public float scriptedPitch = 0f;
        [Tooltip("Scripted yaw, degrees (180 = looking back down the road).")] public float scriptedYaw = 0f;
        [Tooltip("How much the mouse look counts: 1 = free, 0 = fully scripted.")] [Range(0f, 1f)] public float lookWeight = 1f;
        [Tooltip("Multiplier on the head-bob (fades out during liftoff).")] [Range(0f, 1f)] public float bobWeight = 1f;

        [Header("Body")]
        public float eyeHeight = 1.7f;
        [Tooltip("Resting pitch, degrees (negative = looking down). The reference frame looks down 2.5°.")]
        public float restPitch = -2.5f;

        [Header("Head-bob (scales with speed)")]
        [Tooltip("Bob height per m/s of speed, m.")] public float bobPerSpeed = 0.012f;
        public float bobMax = 0.09f;
        [Tooltip("Sideways sway as a fraction of the bob height.")] public float swayRatio = 0.7f;
        [Tooltip("Steps per second at 0 m/s and added per m/s; capped at cadenceMax.")]
        public float cadenceBase = 1.6f, cadencePerSpeed = 0.25f, cadenceMax = 3.4f;
        [Tooltip("Roll per step at full bob, degrees.")] public float rollMax = 0.8f;

        [Header("Mouse look (optional)")]
        public float mouseSensitivity = 0.08f;
        public float maxYaw = 70f, maxPitch = 40f;
        [Tooltip("Exponential smoothing rate, 1/s (higher = snappier).")] public float lookSmoothing = 10f;
        [Tooltip("While lookWeight < 1, the mouse offset also drifts back to centre at this rate, 1/s.")]
        public float lookRecenter = 1.5f;

        float targetYaw, targetPitch, yaw, pitch, phase;

        /// <summary>Total distance along +Z, including wraps.</summary>
        public double Distance => Wraps * (double)WrapLength + transform.position.z;
        public int Wraps { get; private set; }
        /// <summary>World z of local z = 0.</summary>
        public double OriginZ => Wraps * (double)WrapLength;
        public float Yaw => yaw * lookWeight;
        public float Pitch => pitch * lookWeight;

        void Start() => ApplyHead();

        public void ResetLook() { targetYaw = targetPitch = yaw = pitch = 0; }

        /// <summary>Back to the start of the road, standing still.</summary>
        public void ResetRig()
        {
            transform.position = Vector3.zero;
            Wraps = 0;
            phase = 0;
            speed = lift = scriptedPitch = scriptedYaw = 0;
            lookWeight = bobWeight = 1;
            ResetLook();
            ApplyHead();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var mouse = Mouse.current;
            if (mouse != null && Application.isFocused)
            {
                Vector2 d = mouse.delta.ReadValue() * mouseSensitivity;
                targetYaw = Mathf.Clamp(targetYaw + d.x, -maxYaw, maxYaw);
                targetPitch = Mathf.Clamp(targetPitch + d.y, -maxPitch, maxPitch);
            }
            if (lookWeight < 1f)
            {
                float k = 1f - Mathf.Exp(-lookRecenter * (1f - lookWeight) * dt);
                targetYaw = Mathf.Lerp(targetYaw, 0, k);
                targetPitch = Mathf.Lerp(targetPitch, 0, k);
            }
            float s = 1f - Mathf.Exp(-lookSmoothing * Time.unscaledDeltaTime);
            yaw = Mathf.Lerp(yaw, targetYaw, s);
            pitch = Mathf.Lerp(pitch, targetPitch, s);

            var p = transform.position;
            p.z += speed * dt;
            p.y = lift;
            transform.position = p;
            if (transform.position.z > WrapLength)
            {
                transform.position -= Vector3.forward * WrapLength;
                Wraps++;
            }
            float cadence = Mathf.Min(cadenceMax, cadenceBase + cadencePerSpeed * speed);
            if (speed > 0.01f) phase += dt * cadence * Mathf.PI;
            ApplyHead();
        }

        void ApplyHead()
        {
            if (head == null) return;
            float amp = Mathf.Min(bobMax, bobPerSpeed * speed) * bobWeight;
            float full = bobMax > 0 ? amp / bobMax : 0;
            float bob = Mathf.Abs(Mathf.Sin(phase)) * amp;
            float sway = Mathf.Sin(phase) * amp * swayRatio;   // half the step frequency
            head.localPosition = new Vector3(sway, eyeHeight + bob, 0);
            head.localRotation = Quaternion.Euler(-(restPitch + scriptedPitch + pitch * lookWeight), scriptedYaw + yaw * lookWeight,
                Mathf.Sin(phase) * rollMax * full);
        }
    }
}
