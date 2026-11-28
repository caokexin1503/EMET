using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace EMET.StyleB
{
    /// <summary>
    /// Style-B test scene output: the first-person camera renders into a 480x270 RenderTexture (point, depth 24);
    /// after it renders, EMET/StyleB/PalettePresent maps the frame to EMET 24 + 4x4 Bayer into a second 480x270
    /// texture, which a full-screen RawImage (letterboxed 16:9) shows with point filtering.
    /// </summary>
    public class StyleBPixelOutput : MonoBehaviour
    {
        public const int Width = 480, Height = 270;

        [SerializeField] Camera cam;
        [SerializeField] RawImage output;
        [SerializeField] Material paletteMaterial;
        [SerializeField] float horizontalFov = 70f;
        [Tooltip("Off = show the raw render (for comparison). Key P toggles it in Play mode.")]
        public bool quantize = true;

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
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.pKey.wasPressedThisFrame) quantize = !quantize;
        }

        void OnEndCamera(ScriptableRenderContext ctx, Camera c)
        {
            if (c == cam) Present();
        }

        void Present()
        {
            if (paletteMaterial == null || src == null) return;
            paletteMaterial.SetFloat("_Quantize", quantize ? 1f : 0f);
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
