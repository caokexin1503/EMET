using System.Collections;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 6 档整数倍拉远（6x→1x）。世界先渲染到当前档位可见像素大小的 RenderTexture（Point），
    /// 再整数倍放大到屏幕。每档停在整数倍，只在 2–4 秒 ease-in-out 过渡时使用非整数倍。
    /// orthographic size = 可见高度像素 ÷ PPU ÷ 2。
    /// </summary>
    public class PixelZoomController : MonoBehaviour
    {
        public const int PPU = 16;
        public const int BaseWidth = 320, BaseHeight = 180;  // 6x 档
        public const int OutputWidth = 1920, OutputHeight = 1080;

        [SerializeField] Camera worldCamera;
        [SerializeField] UnityEngine.UI.RawImage output;      // 屏幕上的放大图
        [SerializeField] float transitionTime = 3f;
        [SerializeField] PlayerController2D player;
        [Tooltip("每档主角可走的半宽（单位）。索引 = 6 - 倍数。")]
        [SerializeField] float[] walkHalfWidth = { 9f, 11f, 14f, 19f, 29f, 59f };
        [Tooltip("每档 Cinemachine Confiner 用的边界，索引同上。")]
        [SerializeField] Collider2D[] confinerBounds = new Collider2D[6];
        [SerializeField] Unity.Cinemachine.CinemachineConfiner2D confiner;
        [Tooltip("有 Cinemachine 时由它的 Lens 决定 orthographic size。")]
        [SerializeField] Unity.Cinemachine.CinemachineCamera vcam;
        [Tooltip("主角向右最远走到哪（玻璃前）。拉远只让左边和画面变大，玻璃始终是右边界；阶段五由 GlassWall 放开。")]
        [SerializeField] float rightLimit = float.PositiveInfinity;

        public int Zoom { get; private set; } = 6;
        /// <summary>0 = 不在过渡，0–1 = 过渡进度（驱动色差 + 暗角）。</summary>
        public float TransitionProgress { get; private set; }

        RenderTexture rt;

        public static Vector2Int VisiblePixels(int zoom) =>
            new Vector2Int(OutputWidth / zoom, OutputHeight / zoom);

        public static float OrthoSize(int zoom) => VisiblePixels(zoom).y / (float)PPU / 2f;

        void OnEnable() => GameDirector.ZoomStepRequested += StepTo;
        void OnDisable() => GameDirector.ZoomStepRequested -= StepTo;

        void Start()
        {
            EnsureDisplayCamera();
            Apply(Zoom, OrthoSize(Zoom));
        }

        /// <summary>
        /// 世界相机运行时改为渲染到 RenderTexture，屏幕上就没有任何相机了，Game 视图会显示
        /// “No cameras rendering”（画面其实由 Overlay Canvas 上的 RawImage 画出来）。
        /// 放一个什么都不画的相机占住屏幕，清成黑色，提示就消失；它不渲染任何图层，几乎没有开销。
        /// </summary>
        void EnsureDisplayCamera()
        {
            if (displayCamera != null) return;
            var go = new GameObject("DisplayCamera");
            go.transform.SetParent(transform, false);
            displayCamera = go.AddComponent<Camera>();
            displayCamera.cullingMask = 0;
            displayCamera.clearFlags = CameraClearFlags.SolidColor;
            displayCamera.backgroundColor = Color.black;
            displayCamera.depth = -100;
            displayCamera.orthographic = true;
        }

        Camera displayCamera;

        public void StepTo(int zoom)
        {
            zoom = Mathf.Clamp(zoom, 1, 6);
            if (zoom == Zoom) return;
            StopAllCoroutines();
            StartCoroutine(Transition(Zoom, zoom));
        }

        IEnumerator Transition(int from, int to)
        {
            float a = OrthoSize(from), b = OrthoSize(to);
            for (float t = 0; t < transitionTime; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / transitionTime);
                TransitionProgress = Mathf.Max(0.0001f, k);
                float size = Mathf.Lerp(a, b, k);
                // 过渡中按非整数倍渲染：RT 尺寸跟随 size。
                int h = Mathf.RoundToInt(size * 2f * PPU);
                Apply(-1, size, Mathf.RoundToInt(h * 16f / 9f), h);
                yield return null;
            }
            TransitionProgress = 0f;
            Apply(to, b);
        }

        void Apply(int zoom, float orthoSize, int w = 0, int h = 0)
        {
            if (zoom > 0)
            {
                Zoom = zoom;
                var px = VisiblePixels(zoom);
                w = px.x; h = px.y;
                int idx = 6 - zoom;
                if (player != null) { player.minX = -walkHalfWidth[idx]; player.maxX = Mathf.Min(walkHalfWidth[idx], rightLimit); }
                if (confiner != null && confinerBounds[idx] != null)
                {
                    confiner.BoundingShape2D = confinerBounds[idx];
                    confiner.InvalidateBoundingShapeCache();
                }
            }
            if (vcam != null)
            {
                var lens = vcam.Lens;
                lens.OrthographicSize = orthoSize;
                vcam.Lens = lens;
            }
            if (worldCamera == null) return;
            worldCamera.orthographicSize = orthoSize;

            if (rt == null || rt.width != w || rt.height != h)
            {
                if (rt != null) rt.Release();
                rt = new RenderTexture(w, h, 16) { filterMode = FilterMode.Point, name = $"WorldRT_{w}x{h}" };
                worldCamera.targetTexture = rt;
                if (output != null) output.texture = rt;
            }
        }

        void OnDestroy() { if (rt != null) rt.Release(); }
    }
}
