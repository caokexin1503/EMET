using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace EMET
{
    /// <summary>
    /// Pixelated output for Field3D (ArtPipeline 2.7.1): the first-person camera renders at 480×270 (Point, 24-bit depth);
    /// after each frame Hidden/EMET/PaletteDither maps it to EMET 24 + 4×4 Bayer dithering, and a full-screen RawImage upscales it with Point filtering.
    /// URP's Render Scale is not used (its upscale is bilinear). The palette is always the last step.
    /// </summary>
    public class FieldPixelOutput : MonoBehaviour
    {
        public const int Width = 480, Height = 270;

        [SerializeField] Camera cam;
        [SerializeField] RawImage output;
        [SerializeField] Material paletteMaterial;
        [Tooltip("Off = show the unquantized image (for comparison).")]
        public bool quantize = true;
        [Tooltip("Camera horizontal field of view (degrees).")]
        [SerializeField] float horizontalFov = 70f;

        RenderTexture src, dst;
        Camera displayCamera;

        public RenderTexture Output => quantize ? dst : src;
        public Camera ViewCamera => cam;

        void OnEnable()
        {
            src = new RenderTexture(Width, Height, 24) { filterMode = FilterMode.Point, useMipMap = false, name = "Field_Raw" };
            dst = new RenderTexture(Width, Height, 0) { filterMode = FilterMode.Point, useMipMap = false, name = "Field_Palette" };
            src.Create(); dst.Create();
            if (cam != null)
            {
                cam.targetTexture = src;
                cam.fieldOfView = Camera.HorizontalToVerticalFieldOfView(horizontalFov, Width / (float)Height);
            }
            if (paletteMaterial == null) paletteMaterial = new Material(Shader.Find("Hidden/EMET/PaletteDither"));
            RenderPipelineManager.endCameraRendering += OnEndCamera;
            EnsureDisplayCamera();
        }

        void OnDisable()
        {
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
            if (cam != null) cam.targetTexture = null;
            if (src != null) { src.Release(); src = null; }
            if (dst != null) { dst.Release(); dst = null; }
        }

        void LateUpdate()
        {
            if (output != null) output.texture = Output;
        }

        void OnEndCamera(ScriptableRenderContext ctx, Camera c)
        {
            if (c != cam || !quantize || paletteMaterial == null) return;
            Graphics.Blit(src, dst, paletteMaterial);
        }

        /// <summary>For editor screenshots / tests: render and quantize one frame immediately.</summary>
        public void RenderNow()
        {
            if (cam == null) return;
            cam.Render();
            if (quantize && paletteMaterial != null) Graphics.Blit(src, dst, paletteMaterial);
        }

        /// <summary>Once the camera draws into the RT there's no camera on screen; a camera that draws nothing holds the screen to avoid "No cameras rendering".</summary>
        void EnsureDisplayCamera()
        {
            if (displayCamera != null) return;
            var go = new GameObject("DisplayCamera") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(transform, false);
            displayCamera = go.AddComponent<Camera>();
            displayCamera.cullingMask = 0;
            displayCamera.clearFlags = CameraClearFlags.SolidColor;
            displayCamera.backgroundColor = Color.black;
            displayCamera.depth = -100;
        }
    }
}
