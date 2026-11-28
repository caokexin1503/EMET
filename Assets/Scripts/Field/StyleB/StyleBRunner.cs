using UnityEngine;
using UnityEngine.InputSystem;

namespace EMET.StyleB
{
    /// <summary>
    /// Style-B test scene: first-person jog straight down the road (+Z) forever. Eye height 1.7 m, gentle head-bob,
    /// limited mouse look (±30° yaw, ±15° pitch). The rig wraps back by <see cref="WrapLength"/> to keep
    /// coordinates small; <see cref="Distance"/> is the total distance run, which StyleBWorld uses for placement.
    /// Keys: Space pauses, Shift runs faster, R resets the view.
    /// </summary>
    public class StyleBRunner : MonoBehaviour
    {
        public const float WrapLength = 1000f;

        [SerializeField] Transform head;
        public float speed = 6f;
        public float sprintMultiplier = 3f;
        public float eyeHeight = 1.7f;
        [Tooltip("Resting pitch, degrees (negative = looking down). The reference frame looks down 2.5°.")]
        public float restPitch = -2.5f;
        public float bobHeight = 0.035f;
        public float bobSway = 0.025f;
        public float stepsPerSecond = 2.7f;
        public float mouseSensitivity = 0.08f;
        public float maxYaw = 30f, maxPitch = 15f;

        float yaw, pitch, phase;
        bool paused;

        /// <summary>Total distance along +Z, including wraps.</summary>
        public double Distance => Wraps * (double)WrapLength + transform.position.z;
        public int Wraps { get; private set; }
        /// <summary>World z of local z = 0.</summary>
        public double OriginZ => Wraps * (double)WrapLength;
        public float Yaw => yaw;

        void Start() => ApplyHead();

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb != null)
            {
                if (kb.spaceKey.wasPressedThisFrame) paused = !paused;
                if (kb.rKey.wasPressedThisFrame) yaw = pitch = 0;
            }
            if (mouse != null)
            {
                Vector2 d = mouse.delta.ReadValue() * mouseSensitivity;
                yaw = Mathf.Clamp(yaw + d.x, -maxYaw, maxYaw);
                pitch = Mathf.Clamp(pitch + d.y, -maxPitch, maxPitch);
            }

            float v = paused ? 0f : speed * (kb != null && kb.leftShiftKey.isPressed ? sprintMultiplier : 1f);
            transform.position += Vector3.forward * (v * Time.deltaTime);
            phase += Time.deltaTime * stepsPerSecond * Mathf.PI * (v > 0 ? 1f : 0f);
            if (transform.position.z > WrapLength)
            {
                transform.position -= Vector3.forward * WrapLength;
                Wraps++;
            }
            ApplyHead();
        }

        void ApplyHead()
        {
            if (head == null) return;
            float bob = Mathf.Abs(Mathf.Sin(phase)) * bobHeight;
            float sway = Mathf.Sin(phase) * bobSway;   // half the step frequency
            head.localPosition = new Vector3(sway, eyeHeight + bob, 0);
            head.localRotation = Quaternion.Euler(-(restPitch + pitch), yaw, Mathf.Sin(phase) * 0.4f);
        }
    }
}
