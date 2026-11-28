using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace EMET
{
    /// <summary>
    /// Field3D 的像素化输出（《ArtPipeline》2.7.1）：第一人称相机渲染到 480×270（Point、深度 24），
    /// 每帧渲染完后用 Hidden/EMET/PaletteDither 映射到 EMET 24 + 4×4 Bayer 抖动，再由全屏 RawImage 按 Point 放大。
    /// 不用 URP 的 Render Scale（那是双线性放大）。调色板永远是最后一步。
    /// </summary>
    public class FieldPixelOutput : MonoBehaviour
    {
        public const int Width = 480, Height = 270;

        [SerializeField] Camera cam;
        [SerializeField] RawImage output;
        [SerializeField] Material paletteMaterial;
        [Tooltip("关掉 = 看未量化的原图（对比用）。")]
        public bool quantize = true;
        [Tooltip("相机的水平视角（度）。")]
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

        /// <summary>编辑器截图 / 测试用：立刻渲染一帧并量化。</summary>
        public void RenderNow()
        {
            if (cam == null) return;
            cam.Render();
            if (quantize && paletteMaterial != null) Graphics.Blit(src, dst, paletteMaterial);
        }

        /// <summary>相机画到 RT 后屏幕上就没有相机了；放一个什么都不画的相机占住屏幕，避免 “No cameras rendering”。</summary>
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
