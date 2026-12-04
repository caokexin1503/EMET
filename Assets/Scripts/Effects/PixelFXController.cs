using UnityEngine;

namespace EMET
{
    /// <summary>
    /// Drives the global parameters of the full-screen pixel effect (Assets/Art/Shaders/PixelFX.shader):
    ///   Holding A to walk left for more than 2 s → horizontal ripple + chromatic aberration build up (cap rises with the phase), recovering within 1 s of release;
    ///   zoom-out transition → slight aberration + vignette; Desaturation is left for other systems to set (e.g. color fading in the 3D section).
    /// Every global defaults to 0 = no effect, so the image is completely normal without this component.
    /// Add a "Full Screen Pass Renderer Feature" to Renderer2D with the PixelFX material,
    /// injection point Before Rendering Post Processing; the world camera renders a low-resolution RenderTexture,
    /// so the distortion is pixel-sized too.
    /// </summary>
    public class PixelFXController : MonoBehaviour
    {
        static readonly int AberrationId = Shader.PropertyToID("_EMET_Aberration");
        static readonly int WaveId = Shader.PropertyToID("_EMET_Wave");
        static readonly int VignetteId = Shader.PropertyToID("_EMET_Vignette");
        static readonly int DesaturateId = Shader.PropertyToID("_EMET_Desaturate");

        [SerializeField] PlayerController2D player;
        [SerializeField] PixelZoomController zoom;

        [Header("A-key distortion")]
        [SerializeField] float leftHoldThreshold = 2f;
        [SerializeField] float rampTime = 4f;            // time from threshold to full strength
        [SerializeField] float recoverTime = 1f;
        [Tooltip("Maximum ripple amplitude per phase (art pixels), index = GamePhase (Boot, Awake, Doctor, Voyage, Doubt, Field, End).")]
        [SerializeField] float[] waveCapByPhase = { 0f, 1f, 1f, 2f, 3f, 0f, 0f };
        [SerializeField] float aberrationPerWave = 0.7f;

        [Header("Zoom transition")]
        [SerializeField] float zoomAberration = 1f;      // pixels
        [SerializeField, Range(0f, 1f)] float zoomVignette = 0.35f;

        /// <summary>0–1, set by other systems (e.g. fading in the 3D section).</summary>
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
            float zoomPulse = zt > 0f ? Mathf.Sin(zt * Mathf.PI) : 0f;   // strongest mid-transition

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
