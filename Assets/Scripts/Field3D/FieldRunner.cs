using UnityEngine;

namespace EMET
{
    /// <summary>
    /// First-person running in a straight line. No turning, no looking back; the mouse is ignored.
    /// Exponential acceleration v(t) = v0·e^(k·t), v0 = 3 m/s, k = ln(100)/90 ≈ 0.051; capped at 2000 m/s.
    /// WOnly: acceleration time only accumulates while W is held; Driven: releasing does not slow down; None: the script keeps accumulating.
    /// </summary>
    public class FieldRunner : MonoBehaviour
    {
        public float v0 = 3f;
        public float vDrive = 25f;
        public float vMax = 2000f;
        public static readonly float K = Mathf.Log(100f) / 90f;

        [SerializeField] Camera cam;
        [Tooltip("Horizontal field of view (degrees): 70° at the start, 110° at high speed.")]
        [SerializeField] float fovMin = 70f, fovMax = 110f;
        [SerializeField] float bobAmplitude = 0.04f;

        public float AccelTime { get; private set; }
        public float Speed { get; private set; }
        public float Distance { get; private set; }
        [Range(0f, 1f)] public float groundedness = 1f; // eased to 0 externally during lift-off

        float bobPhase, baseHeight;

        public static float SpeedAt(float t, float v0 = 3f) => v0 * Mathf.Exp(K * t);

        void Start() { if (cam != null) baseHeight = cam.transform.localPosition.y; }

        void Update()
        {
            float dt = Time.deltaTime;
            var gate = InputGate.Instance;
            bool pushing = gate != null && gate.Forward;

            switch (InputGate.State)
            {
                case InputGateState.WOnly:
                    if (pushing) AccelTime += dt;
                    Speed = pushing ? SpeedAt(AccelTime, v0) : Mathf.MoveTowards(Speed, 0f, v0 * 2f * dt);
                    break;
                case InputGateState.Driven:
                    if (pushing) AccelTime += dt;
                    Speed = Mathf.Max(Speed, SpeedAt(AccelTime, v0));
                    break;
                case InputGateState.None:
                    if (FieldDirector.Instance != null && FieldDirector.Instance.Segment >= FieldSegment.Airborne)
                    {
                        AccelTime += dt;
                        Speed = SpeedAt(AccelTime, v0);
                    }
                    break;
            }
            Speed = Mathf.Min(Speed, vMax);

            float step = Speed * dt;
            Distance += step;
            transform.position += Vector3.forward * step;

            if (cam != null)
            {
                float t = Mathf.InverseLerp(v0, 300f, Speed);
                cam.fieldOfView = Camera.HorizontalToVerticalFieldOfView(Mathf.Lerp(fovMin, fovMax, t), 16f / 9f);
                bobPhase += step * 1.5f;
                var lp = cam.transform.localPosition;
                lp.y = baseHeight + Mathf.Sin(bobPhase) * bobAmplitude * groundedness;
                cam.transform.localPosition = lp;
            }
        }
    }
}
