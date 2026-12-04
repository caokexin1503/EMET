using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace EMET
{
    /// <summary>
    /// Frame cracks (Story Outline: the 5th zoom-out reveals "cracks" beyond the frame).
    /// Overlaid on the upscaled world image, below the UI; at 1x one art pixel = one reference pixel, so the 1920×1080 mask fills the screen exactly.
    /// Three growth stages: 5th zoom-out (1:25) → Phase 5 doubt (1:35) → walking to the glass.
    /// The mask (white = inside the crack) is tinted void color, with bright lines along the crack edges on top.
    /// </summary>
    public class FrameCrackOverlay : MonoBehaviour
    {
        [SerializeField] Image mask;
        [SerializeField] Image edge;
        [SerializeField] Sprite[] maskStages = new Sprite[3];
        [SerializeField] Sprite[] edgeStages = new Sprite[3];
        [SerializeField] Color voidColor = new Color32(7, 6, 13, 255);
        [SerializeField] float zoomTransitionDelay = 3f;   // wait for the zoom transition to finish before cracking
        [SerializeField] float fadeTime = 1.5f;
        [Tooltip("PhilC 2026-12-04: no tentacle-like cracks on screen late in the game for now. While off, the cracks never appear (code and art are kept).")]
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
            // Catch up on skipped stages too (when debug jumps straight to Phase 5)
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
            float from = first ? 0f : 1f;   // already visible: switch straight to the next stage so the crack "grows"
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
