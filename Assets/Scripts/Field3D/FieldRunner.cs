using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 第一人称直线奔跑。不能转向、不能回头；鼠标忽略。
    /// 指数加速 v(t) = v0·e^(k·t)，v0 = 3 m/s，k = ln(100)/90 ≈ 0.051；上限 2000 m/s。
    /// WOnly：只有按住 W 才累计加速时间；Driven：松开不降速；None：脚本继续累计。
    /// </summary>
    public class FieldRunner : MonoBehaviour
    {
        public float v0 = 3f;
        public float vDrive = 25f;
        public float vMax = 2000f;
        public static readonly float K = Mathf.Log(100f) / 90f;

        [SerializeField] Camera cam;
        [Tooltip("水平视角（度）：起步 70°，高速 110°。")]
        [SerializeField] float fovMin = 70f, fovMax = 110f;
        [SerializeField] float bobAmplitude = 0.04f;

        public float AccelTime { get; private set; }
        public float Speed { get; private set; }
        public float Distance { get; private set; }
        [Range(0f, 1f)] public float groundedness = 1f; // 腾空时由外部缓动到 0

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
