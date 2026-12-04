using System.Collections;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// Zoom-out (6x→1x). The world renders into a RenderTexture the size of the visible pixels (Point), then is upscaled to the screen.
    /// orthographic size = visible height in pixels ÷ PPU ÷ 2.
    /// Continuous mode (PhilC 2026-12-04, default): instead of jumping a level at a time, the camera zooms out gradually along the timeline.
    ///   Each ZoomStep event in the timeline is a keyframe (time → multiplier); between keyframes the visible height is interpolated linearly,
    ///   and the RenderTexture height changes 1 pixel at a time; walking range and Confiner bounds grow with it. No transition effect.
    /// Turning off continuous restores the old 6-level stepped zoom (3 s ease-in-out + aberration and vignette).
    /// </summary>
    public class PixelZoomController : MonoBehaviour
    {
        public const int PPU = 16;
        public const int BaseWidth = 320, BaseHeight = 180;  // 6x level
        public const int OutputWidth = 1920, OutputHeight = 1080;

        [SerializeField] Camera worldCamera;
        [SerializeField] UnityEngine.UI.RawImage output;      // upscaled image on screen
        [SerializeField] float transitionTime = 3f;
        [SerializeField] PlayerController2D player;
        [Tooltip("Half-width (units) the protagonist can walk at each level. Index = 6 - multiplier.")]
        [SerializeField] float[] walkHalfWidth = { 9f, 11f, 14f, 19f, 29f, 59f };
        [Tooltip("Bounds used by the Cinemachine Confiner at each level, same index.")]
        [SerializeField] Collider2D[] confinerBounds = new Collider2D[6];
        [SerializeField] Unity.Cinemachine.CinemachineConfiner2D confiner;
        [Tooltip("With Cinemachine, its Lens sets the orthographic size.")]
        [SerializeField] Unity.Cinemachine.CinemachineCamera vcam;
        [Tooltip("How far right the protagonist can walk (in front of the glass). Zooming out only widens the left side and the view; the glass is always the right edge. GlassWall releases it in Phase 5.")]
        [SerializeField] float rightLimit = float.PositiveInfinity;
        [Tooltip("Zoom out continuously along the timeline (keyframes = ZoomStep events in TimelineConfig). Off = old 6-level stepped zoom.")]
        [SerializeField] bool continuous = true;

        public int Zoom { get; private set; } = 6;
        /// <summary>Current multiplier (fractional in continuous mode, 6 → 1).</summary>
        public float ZoomValue { get; private set; } = 6f;
        /// <summary>0 = not transitioning, 0–1 = transition progress (drives aberration + vignette).</summary>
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
        /// At runtime the world camera renders into a RenderTexture, so no camera renders to the screen and the Game view shows
        /// "No cameras rendering" (the image is actually drawn by a RawImage on the Overlay Canvas).
        /// A camera that draws nothing holds the screen and clears it to black, so the message goes away; it renders no layers and costs almost nothing.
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
                // Non-integer multipliers during transitions: RT size follows size.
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
        /// Magnify the world image by scale so that world point focus lands on screen UI coordinate target (reference resolution 1920×1080, origin at screen center).
        /// scale = 1 restores it. Used to push in on the mirror surface.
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

        /// <summary>How tall (reference pixels) a world height (units) currently is on screen.</summary>
        public float ScreenHeightOf(float worldHeight)
        {
            if (output == null || worldCamera == null) return worldHeight;
            var canvasSize = ((RectTransform)output.canvas.transform).rect.size;
            return worldHeight / (worldCamera.orthographicSize * 2f) * canvasSize.y;
        }

        /// <summary>
        /// Brightness of the whole world image (0 = black, 1 = normal): used for lights-out and darkening after the glass breaks.
        /// A black panel covers the top of the world-image canvas (darkening the frame cracks too); UI (letters, timer) is unaffected.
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

        // ---------- Continuous zoom-out ----------
        readonly System.Collections.Generic.List<Vector2> keys = new System.Collections.Generic.List<Vector2>();  // (time, visible height in pixels)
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

        /// <summary>Visible height (pixels, fractional) at time t: linear between keyframes, 6x before the first, held after the last.</summary>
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
            // Walking range and Confiner bounds: interpolated by visible height between the two neighbouring levels (bounds height = view height; the camera only follows horizontally)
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
