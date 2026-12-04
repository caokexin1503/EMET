using System.Collections;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 拉远（6x→1x）。世界先渲染到可见像素大小的 RenderTexture（Point），再放大到屏幕。
    /// orthographic size = 可见高度像素 ÷ PPU ÷ 2。
    /// 连续模式（PhilC 2026-12-04，默认）：不再到点突然跳一档，镜头按时间轴一点一点拉远——
    ///   时间轴里每个 ZoomStep 事件是一个关键帧（时间 → 倍数），两帧之间按可见高度线性插值，
    ///   RenderTexture 高度每次只变 1 个像素；走路范围和 Confiner 边界跟着变大。没有过渡特效。
    /// 关掉 continuous 就回到旧的 6 档跳变（3 秒 ease-in-out + 色差暗角）。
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
        [Tooltip("按时间轴连续拉远（关键帧 = TimelineConfig 里的 ZoomStep 事件）。关掉 = 旧的 6 档跳变。")]
        [SerializeField] bool continuous = true;

        public int Zoom { get; private set; } = 6;
        /// <summary>当前倍数（连续模式下是小数，6 → 1）。</summary>
        public float ZoomValue { get; private set; } = 6f;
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
            if (continuous && GameDirector.Instance != null && GameDirector.Instance.Config != null) return;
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

        /// <summary>
        /// 把世界画面放大 scale 倍，让世界点 focus 落到屏幕 UI 坐标 target（参考分辨率 1920×1080、原点在屏幕中心）。
        /// scale = 1 复原。照镜子时镜头推近镜面用。
        /// </summary>
        public void SetPush(Vector3 focusWorld, float scale, Vector2 target)
        {
            if (output == null || worldCamera == null) return;
            var rt = output.rectTransform;
            if (scale <= 1.0001f) { rt.localScale = Vector3.one; rt.anchoredPosition = Vector2.zero; return; }
            var canvasSize = ((RectTransform)output.canvas.transform).rect.size;
            Vector3 vp = worldCamera.WorldToViewportPoint(focusWorld);
            var p = new Vector2((vp.x - 0.5f) * canvasSize.x, (vp.y - 0.5f) * canvasSize.y);
            rt.localScale = new Vector3(scale, scale, 1f);
            rt.anchoredPosition = target - p * scale;
        }

        /// <summary>世界里的一段高度（单位）现在在屏幕上有多高（参考像素）。</summary>
        public float ScreenHeightOf(float worldHeight)
        {
            if (output == null || worldCamera == null) return worldHeight;
            var canvasSize = ((RectTransform)output.canvas.transform).rect.size;
            return worldHeight / (worldCamera.orthographicSize * 2f) * canvasSize.y;
        }

        /// <summary>
        /// 整个世界画面的亮度（0 = 全黑，1 = 正常）：破窗后熄灯、画面变暗用。
        /// 在世界画面那张画布的最上层盖一块黑（连画框裂缝一起变暗），UI（信件、计时）不受影响。
        /// </summary>
        public float WorldBrightness
        {
            get => dimmer != null ? 1f - dimmer.color.a : 1f;
            set
            {
                if (output == null) return;
                if (dimmer == null)
                {
                    var go = new GameObject("Dimmer", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                    go.transform.SetParent(output.canvas.transform, false);
                    var r = (RectTransform)go.transform;
                    r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
                    dimmer = go.GetComponent<UnityEngine.UI.Image>();
                    dimmer.raycastTarget = false;
                }
                dimmer.transform.SetAsLastSibling();
                dimmer.color = new Color(0f, 0f, 0f, 1f - Mathf.Clamp01(value));
            }
        }
        UnityEngine.UI.Image dimmer;

        // ---------- 连续拉远 ----------
        readonly System.Collections.Generic.List<Vector2> keys = new System.Collections.Generic.List<Vector2>();  // (时间, 可见高度像素)
        int appliedHeight = -1;
        PolygonCollider2D liveBounds;

        void BuildKeys(TimelineConfig config)
        {
            keys.Clear();
            foreach (var e in config.events)
                if (e.type == TimelineEventType.ZoomStep)
                    keys.Add(new Vector2(e.time, VisiblePixels(Mathf.Clamp(e.intParam, 1, 6)).y));
            keys.Sort((a, b) => a.x.CompareTo(b.x));
        }

        /// <summary>时间 t 时的可见高度（像素，小数）：关键帧之间线性插值，第一帧之前 = 6x，最后一帧之后保持。</summary>
        public float HeightAt(float t)
        {
            if (keys.Count == 0) return BaseHeight;
            if (t <= keys[0].x) return keys[0].y;
            for (int i = 1; i < keys.Count; i++)
                if (t < keys[i].x)
                    return Mathf.Lerp(keys[i - 1].y, keys[i].y, Mathf.InverseLerp(keys[i - 1].x, keys[i].x, t));
            return keys[keys.Count - 1].y;
        }

        void Update()
        {
            if (!continuous) return;
            var gd = GameDirector.Instance;
            if (gd == null || gd.Config == null) return;
            if (keys.Count == 0) BuildKeys(gd.Config);
            float hf = HeightAt(gd.Elapsed);
            int h = Mathf.RoundToInt(hf);
            if (h == appliedHeight) return;
            appliedHeight = h;
            StopAllCoroutines();
            TransitionProgress = 0f;
            ZoomValue = OutputHeight / (float)h;
            // 走路范围和 Confiner 边界：在相邻两档之间按可见高度插值（边界高 = 画面高，镜头只横向跟随）
            int lower = Mathf.Clamp(Mathf.FloorToInt(ZoomValue + 1e-3f), 1, 6), upper = Mathf.Clamp(lower + 1, 1, 6);
            float k = Mathf.InverseLerp(VisiblePixels(upper).y, VisiblePixels(lower).y, h);
            Zoom = Mathf.Clamp(Mathf.RoundToInt(ZoomValue), 1, 6);
            if (player != null)
            {
                float half = Mathf.Lerp(walkHalfWidth[6 - upper], walkHalfWidth[6 - lower], k);
                player.minX = -half; player.maxX = Mathf.Min(half, rightLimit);
            }
            var a = confinerBounds[6 - upper] != null ? confinerBounds[6 - upper].bounds : default;
            var b = confinerBounds[6 - lower] != null ? confinerBounds[6 - lower].bounds : default;
            if (confiner != null && confinerBounds[6 - lower] != null)
            {
                if (liveBounds == null)
                {
                    var go = new GameObject("Bounds_Continuous");
                    go.transform.SetParent(confinerBounds[0].transform.parent, false);
                    liveBounds = go.AddComponent<PolygonCollider2D>();
                    liveBounds.isTrigger = true;
                }
                Vector2 min = Vector2.Lerp(a.min, b.min, k), max = Vector2.Lerp(a.max, b.max, k);
                liveBounds.SetPath(0, new[] { new Vector2(min.x, min.y), new Vector2(max.x, min.y), new Vector2(max.x, max.y), new Vector2(min.x, max.y) });
                confiner.BoundingShape2D = liveBounds;
                confiner.InvalidateBoundingShapeCache();
            }
            Apply(-1, h / (float)PPU / 2f, Mathf.RoundToInt(h * 16f / 9f), h);
        }
    }
}
