using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 驱动全屏像素特效（Assets/Art/Shaders/PixelFX.shader）的全局参数：
    ///   按 A 向左走超过 2 秒 → 横向波纹 + 色差逐渐增强（上限随阶段升高），松开后 1 秒内恢复；
    ///   拉远过渡 → 轻微色差 + 暗角；Desaturation 留给其它系统（如 3D 段颜色消散）设置。
    /// 所有全局参数默认 0 = 无效果，所以没挂这个组件时画面完全正常。
    /// 在 Renderer2D 上加 “Full Screen Pass Renderer Feature”，材质用 PixelFX，
    /// 注入点选 Before Rendering Post Processing；世界相机渲染的是低分辨率 RenderTexture，
    /// 所以失真也是像素粒度的。
    /// </summary>
    public class PixelFXController : MonoBehaviour
    {
        static readonly int AberrationId = Shader.PropertyToID("_EMET_Aberration");
        static readonly int WaveId = Shader.PropertyToID("_EMET_Wave");
        static readonly int VignetteId = Shader.PropertyToID("_EMET_Vignette");
        static readonly int DesaturateId = Shader.PropertyToID("_EMET_Desaturate");

        [SerializeField] PlayerController2D player;
        [SerializeField] PixelZoomController zoom;

        [Header("按 A 的失真")]
        [SerializeField] float leftHoldThreshold = 2f;
        [SerializeField] float rampTime = 4f;            // 从阈值到最大强度的时间
        [SerializeField] float recoverTime = 1f;
        [Tooltip("各阶段的最大波纹幅度（美术像素），索引 = GamePhase（Boot, Awake, Doctor, Voyage, Doubt, Field, End）。")]
        [SerializeField] float[] waveCapByPhase = { 0f, 1f, 1f, 2f, 3f, 0f, 0f };
        [SerializeField] float aberrationPerWave = 0.7f;

        [Header("拉远过渡")]
        [SerializeField] float zoomAberration = 1f;      // 像素
        [SerializeField, Range(0f, 1f)] float zoomVignette = 0.35f;

        /// <summary>0–1，由其它系统设置（例如 3D 段消散）。</summary>
        public static float Desaturate { get; set; }

        float distortion;   // 0–1

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float hold = player != null ? player.LeftHoldTime : 0f;
            if (hold > leftHoldThreshold)
                distortion = Mathf.MoveTowards(distortion, 1f, dt / Mathf.Max(0.01f, rampTime));
            else
                distortion = Mathf.MoveTowards(distortion, 0f, dt / Mathf.Max(0.01f, recoverTime));

            int phase = GameDirector.Instance != null ? (int)GameDirector.Instance.Phase : 0;
            float cap = waveCapByPhase.Length > 0 ? waveCapByPhase[Mathf.Clamp(phase, 0, waveCapByPhase.Length - 1)] : 0f;
            float wave = distortion * cap;

            float zt = zoom != null ? zoom.TransitionProgress : 0f;
            float zoomPulse = zt > 0f ? Mathf.Sin(zt * Mathf.PI) : 0f;   // 过渡中段最强

            Shader.SetGlobalFloat(WaveId, wave);
            Shader.SetGlobalFloat(AberrationId, wave * aberrationPerWave + zoomPulse * zoomAberration);
            Shader.SetGlobalFloat(VignetteId, zoomPulse * zoomVignette);
            Shader.SetGlobalFloat(DesaturateId, Mathf.Clamp01(Desaturate));
        }

        void OnDisable()
        {
            Shader.SetGlobalFloat(WaveId, 0f);
            Shader.SetGlobalFloat(AberrationId, 0f);
            Shader.SetGlobalFloat(VignetteId, 0f);
            Shader.SetGlobalFloat(DesaturateId, 0f);
        }
    }
}
