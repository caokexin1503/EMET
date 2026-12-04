using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace EMET
{
    /// <summary>
    /// 画框裂缝（剧情总纲·第 5 次拉远时露出画框外的“裂缝”）。
    /// 叠在放大后的世界画面上、UI 下面；1x 档时 1 美术像素 = 1 参考像素，所以 1920×1080 的遮罩正好铺满。
    /// 三个生长阶段：第 5 次拉远（1:25）→ 阶段五疑虑（1:35）→ 走向玻璃。
    /// 遮罩（白 = 裂缝内部）染成虚空色，裂缝边缘的亮线叠在上面。
    /// </summary>
    public class FrameCrackOverlay : MonoBehaviour
    {
        [SerializeField] Image mask;
        [SerializeField] Image edge;
        [SerializeField] Sprite[] maskStages = new Sprite[3];
        [SerializeField] Sprite[] edgeStages = new Sprite[3];
        [SerializeField] Color voidColor = new Color32(7, 6, 13, 255);
        [SerializeField] float zoomTransitionDelay = 3f;   // 等拉远过渡结束再裂
        [SerializeField] float fadeTime = 1.5f;
        [Tooltip("PhilC 2026-12-04：后期画面上像触手一样的裂缝先不要。关着时裂缝不出现（代码和美术都留着）。")]
        [SerializeField] bool show = false;

        int stage = -1;

        void Awake()
        {
            if (mask != null) { mask.color = Transparent(voidColor); mask.raycastTarget = false; }
            if (edge != null) { edge.color = new Color(1, 1, 1, 0); edge.raycastTarget = false; }
        }

        void OnEnable()
        {
            GameDirector.ZoomStepRequested += OnZoom;
            GameDirector.PhaseChanged += OnPhase;
            InputGate.StateChanged += OnGate;
        }

        void OnDisable()
        {
            GameDirector.ZoomStepRequested -= OnZoom;
            GameDirector.PhaseChanged -= OnPhase;
            InputGate.StateChanged -= OnGate;
        }

        void OnZoom(int z) { if (z == 1) StartCoroutine(After(zoomTransitionDelay, 0)); }
        void OnPhase(GamePhase p) { if (p == GamePhase.Doubt) Grow(1); }
        void OnGate(InputGateState s) { if (s == InputGateState.AutoWalk) Grow(2); }

        IEnumerator After(float seconds, int s)
        {
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime) yield return null;
            Grow(s);
        }

        public void Grow(int s)
        {
            if (!show) return;
            // 跳过的阶段也补上（调试跳转直接到阶段五时）
            if (s <= stage || maskStages == null || maskStages.Length == 0) return;
            stage = Mathf.Min(s, maskStages.Length - 1);
            StopAllCoroutines();
            StartCoroutine(FadeTo(stage));
        }

        IEnumerator FadeTo(int s)
        {
            var m = maskStages[s];
            var e = edgeStages != null && edgeStages.Length > s ? edgeStages[s] : null;
            bool first = mask != null && mask.sprite == null;
            if (mask != null && m != null) mask.sprite = m;
            if (edge != null && e != null) edge.sprite = e;
            float from = first ? 0f : 1f;   // 已经可见时直接换下一阶段，裂缝“长出来”
            for (float t = 0; t < fadeTime; t += Time.unscaledDeltaTime)
            {
                SetAlpha(Mathf.Lerp(from, 1f, t / fadeTime));
                yield return null;
            }
            SetAlpha(1f);
        }

        void SetAlpha(float a)
        {
            if (mask != null && mask.sprite != null) { var c = voidColor; c.a = a; mask.color = c; }
            if (edge != null && edge.sprite != null) edge.color = new Color(1, 1, 1, a);
        }

        static Color Transparent(Color c) { c.a = 0f; return c; }
    }
}
