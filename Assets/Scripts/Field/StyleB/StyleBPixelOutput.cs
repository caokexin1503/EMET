using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace EMET.StyleB
{
    /// <summary>
    /// Style-B test scene output: the first-person camera renders into a 480x270 RenderTexture (point, depth 24);
    /// after it renders, EMET/StyleB/PalettePresent adds the sun glare (god-rays, halo, veil, ghosts, whiteout) and,
    /// if <see cref="quantize"/> is on, maps the frame to EMET 24 + 4x4 Bayer, into a second 480x270 texture, which a
    /// full-screen RawImage (letterboxed 16:9) shows with point filtering.
    /// </summary>
    public class StyleBPixelOutput : MonoBehaviour
    {
        public const int Width = 480, Height = 270;

        [SerializeField] Camera cam;
        [SerializeField] RawImage output;
        [SerializeField] Material paletteMaterial;
        [Tooltip("Horizontal FOV, degrees. StyleBSequence widens it with speed.")]
        public float horizontalFov = 70f;
        [Tooltip("EMET 24 palette + Bayer dither. Off for the ending sequence (the \"P off\" look).")]
        public bool quantize = false;

        [Header("Glare post pass")]
        public float rayStrength = 0.45f;
        [Range(0f, 1f)] public float rayLength = 0.75f;
        [Range(0f, 1f)] public float rayThreshold = 0.8f;
        public float haloStrength = 0.22f;
        public float veilStrength = 0.1f;
        public float ghostStrength = 0.04f;
        public Color glareTint = new Color(1.0f, 0.86f, 0.62f);
        [Tooltip("Scripted glare ramp (0 normal, 1 liftoff, 2 whiteout); set by StyleBSequence.")]
        public float glare = 0f;
        [Range(0f, 1f)] public float whiteout = 0f;

        RenderTexture src, dst;

        public Camera ViewCamera => cam;
        public RenderTexture Raw => src;
        public RenderTexture Final => dst;

        void OnEnable() => Setup();

        public void Setup()
        {
            if (src == null)
            {
                src = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                { filterMode = FilterMode.Point, useMipMap = false, antiAliasing = 1, name = "StyleB_Raw" };
                dst = new RenderTexture(Width, Height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                { filterMode = FilterMode.Point, useMipMap = false, name = "StyleB_Final" };
                src.Create(); dst.Create();
            }
            if (cam != null)
            {
                cam.targetTexture = src;
                cam.fieldOfView = Camera.HorizontalToVerticalFieldOfView(horizontalFov, Width / (float)Height);
            }
            if (paletteMaterial == null) paletteMaterial = new Material(Shader.Find("EMET/StyleB/PalettePresent"));
            if (output != null) output.texture = dst;
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
            RenderPipelineManager.endCameraRendering += OnEndCamera;
        }

        void OnDisable()
        {
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
            if (cam != null) cam.targetTexture = null;
            if (src != null) { src.Release(); src = null; }
            if (dst != null) { dst.Release(); dst = null; }
        }

        void Update()
        {
            if (cam != null) cam.fieldOfView = Camera.HorizontalToVerticalFieldOfView(horizontalFov, Width / (float)Height);
        }

        void OnEndCamera(ScriptableRenderContext ctx, Camera c)
        {
            if (c == cam) Present();
        }

        void Present()
        {
            if (paletteMaterial == null || src == null) return;
            paletteMaterial.SetFloat("_Quantize", quantize ? 1f : 0f);
            Vector3 sun = ((Vector3)Shader.GetGlobalVector("_SB_SunDir")).normalized;
            Vector4 sp = new Vector4(0.5f, 0.5f, 0f, 0f);
            if (cam != null && sun != Vector3.zero)
            {
                Vector3 vp = cam.WorldToViewportPoint(cam.transform.position + sun * 1000f);
                sp = new Vector4(vp.x, vp.y, vp.z > 0 ? 1f : 0f, Vector3.Dot(cam.transform.forward, sun));
            }
            paletteMaterial.SetVector("_SunScreen", sp);
            paletteMaterial.SetVector("_GlareTint", (Vector4)glareTint);
            paletteMaterial.SetFloat("_Glare", glare);
            paletteMaterial.SetFloat("_Whiteout", whiteout);
            paletteMaterial.SetFloat("_RayStrength", rayStrength);
            paletteMaterial.SetFloat("_RayLength", rayLength);
            paletteMaterial.SetFloat("_RayThreshold", rayThreshold);
            paletteMaterial.SetFloat("_HaloStrength", haloStrength);
            paletteMaterial.SetFloat("_VeilStrength", veilStrength);
            paletteMaterial.SetFloat("_GhostStrength", ghostStrength);
            Graphics.Blit(src, dst, paletteMaterial);
        }

        /// <summary>Editor capture: render one frame now and quantize it.</summary>
        public void RenderNow()
        {
            Setup();
            cam.Render();
            Present();
        }
    }
}
