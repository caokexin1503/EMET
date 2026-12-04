using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EMET
{
    /// <summary>
    /// Mirror close-up panel (UI layer). Picture 240×320, frame 272×360 (picture at 16,24 in the frame), all scaled 3× = 816×1080.
    /// State → picture:
    ///   0 young M00 / 1 middle-aged M01 / 2 old M02 / 3 decaying M03: each has a blink loop (eyes open 1.8 s, closed 0.13 s).
    ///   4 decaying + metal skull: same picture as M03; each time it opens, after a random 0.5–2 s one M04 frame (about 80 ms) + row-offset glitch is inserted, at most once.
    ///   5 tentacles: M05 6-frame tentacle loop (0.14 s per frame), with the EMET overlay on the forehead slowly breathing in brightness.
    /// Everything runs on real time; the world does not pause.
    ///
    /// PhilC 2026-12-04:
    ///   - No mutations for now: with showMutations off, states 4 and 5 look like 3 (decaying) and only blink. Code and art are kept; turn it on to bring them back.
    ///   - "Focus" on open: the face starts as a coarse mosaic (focusBlock texels per cell) and sharpens step by step over focusSeconds; closing reverses it.
    ///   - Breathing: moves 1 art pixel up and down every 3–4 s; a very faint diagonal glint slowly crosses the glass, and a few dust motes drift.
    /// </summary>
    public class MirrorCloseup : MonoBehaviour
    {
        [SerializeField] CanvasGroup group;
        [SerializeField] Image face;
        [SerializeField] Image emetOverlay;
        [SerializeField] RectTransform glitchTarget;   // object offset as a whole during the glitch (usually face)

        [Tooltip("M00–M03 eyes open.")]
        [SerializeField] Sprite[] open = new Sprite[4];
        [Tooltip("M00–M03 eyes closed.")]
        [SerializeField] Sprite[] blink = new Sprite[4];
        [SerializeField] Sprite skeleton;               // M04
        [SerializeField] Sprite[] tentacles = new Sprite[6];

        [Header("Timing")]
        [SerializeField] float blinkOpen = 1.8f;
        [SerializeField] float blinkClosed = 0.13f;
        [SerializeField] float tentacleFrame = 0.14f;
        [SerializeField] float skeletonFlash = 0.08f;
        [SerializeField] float emetBreathPeriod = 4f;
        [SerializeField, Range(0f, 1f)] float emetMinAlpha = 0.25f;
        [SerializeField] float fadeTime = 0.25f;

        [Header("Mutations (off for now)")]
        [Tooltip("Off: states 4 and 5 both show the decaying face (same as state 3): no skull flash, no tentacles, no EMET on the forehead.")]
        [SerializeField] bool showMutations = false;
        /// <summary>Whether mutations are currently shown (sound and other systems check this too).</summary>
        public static bool MutationsOn { get; private set; }

        [Header("Focus / breathing / glint")]
        [SerializeField] Shader mosaicShader;          // EMET/UIMosaic
        [SerializeField] int focusBlock = 8;
        [SerializeField] float focusSeconds = 0.4f;
        [SerializeField] float unfocusSeconds = 0.3f;
        [SerializeField] float breathPeriod = 3.6f;
        [SerializeField] float glintPeriod = 9f;
        [SerializeField] int dustCount = 5;
        const int Scale = 3;                            // close-up at 3×: 1 art pixel = 3 reference pixels

        public bool IsOpen { get; private set; }
        /// <summary>Focus animation in progress (0 = sharp).</summary>
        public float CurrentBlock { get; private set; } = 1f;
        int state;
        Coroutine loop;
        Material mosaic;
        Vector2 faceRest;
        RectTransform glint;
        readonly List<(RectTransform rt, Vector2 pos, Vector2 vel)> dust = new List<(RectTransform, Vector2, Vector2)>();
        float openedAt;

        void Awake()
        {
            // Hidden in the scene by default; we only get here when the first Open() activates it.
            if (group != null) { group.alpha = 0f; group.blocksRaycasts = false; }
            MutationsOn = showMutations;
            if (face != null)
            {
                faceRest = face.rectTransform.anchoredPosition;
                if (mosaicShader != null) mosaic = new Material(mosaicShader) { name = "MirrorMosaic" };
                if (face.GetComponent<RectMask2D>() == null) face.gameObject.AddComponent<RectMask2D>();
                BuildGlass();
            }
        }

        /// <summary>Things on the glass: a diagonal glint (two parallel faint white bands) and a few dust motes (1 art pixel).</summary>
        void BuildGlass()
        {
            var g = new GameObject("Glint", typeof(RectTransform));
            glint = (RectTransform)g.transform;
            glint.SetParent(face.transform, false);
            glint.localRotation = Quaternion.Euler(0, 0, -35f);
            foreach (var (w, x, a) in new[] { (8 * Scale, 0f, 0.07f), (3 * Scale, 14f * Scale, 0.05f) })
            {
                var band = new GameObject("Band", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                band.transform.SetParent(glint, false);
                band.rectTransform.sizeDelta = new Vector2(w, 1600);
                band.rectTransform.anchoredPosition = new Vector2(x, 0);
                band.color = new Color(1f, 1f, 1f, a);
                band.raycastTarget = false;
            }
            var size = face.rectTransform.sizeDelta;
            var rng = new System.Random(3);
            for (int i = 0; i < dustCount; i++)
            {
                var d = new GameObject("Dust", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                d.transform.SetParent(face.transform, false);
                d.rectTransform.sizeDelta = new Vector2(Scale, Scale);
                d.color = new Color(0.79f, 0.84f, 0.92f, 0.35f);   // Pale Star
                d.raycastTarget = false;
                var pos = new Vector2((float)(rng.NextDouble() - 0.5) * size.x, (float)(rng.NextDouble() - 0.5) * size.y);
                var vel = new Vector2((float)(rng.NextDouble() - 0.5) * 6f, -3f - (float)rng.NextDouble() * 5f);
                dust.Add((d.rectTransform, pos, vel));
            }
        }

        void Update()
        {
            if (face == null || !IsOpen && (group == null || group.alpha <= 0f)) return;
            float t = Time.unscaledTime - openedAt;
            // Breathing: every breathPeriod seconds, move up 1 art pixel on the in-breath
            float up = Mathf.Sin(t / breathPeriod * Mathf.PI * 2f) > 0.35f ? Scale : 0f;
            face.rectTransform.anchoredPosition = faceRest + new Vector2(0, up);
            // Glint: slowly crosses from bottom left to top right in whole pixels, once every glintPeriod seconds
            if (glint != null)
            {
                var size = face.rectTransform.sizeDelta;
                float u = Mathf.Repeat(t / glintPeriod + 0.15f, 1f);
                float x = Mathf.Lerp(-size.x * 0.9f, size.x * 0.9f, u);
                glint.anchoredPosition = new Vector2(Mathf.Round(x / Scale) * Scale, 0);
            }
            // Dust: drifts slowly and wraps around when it leaves the glass
            var half = face.rectTransform.sizeDelta / 2f;
            for (int i = 0; i < dust.Count; i++)
            {
                var (rt, p0, v) = dust[i];
                var p = p0 + v * t;
                p.x = Mathf.Repeat(p.x + half.x, half.x * 2f) - half.x;
                p.y = Mathf.Repeat(p.y + half.y, half.y * 2f) - half.y;
                rt.anchoredPosition = new Vector2(Mathf.Round(p.x / Scale) * Scale, Mathf.Round(p.y / Scale) * Scale);
            }
        }

        /// <summary>Mosaic: block texels per cell; 1 = unchanged (switch back to the default material).</summary>
        void SetBlock(float block)
        {
            CurrentBlock = block;
            if (face == null || mosaic == null) return;
            if (block <= 1f) { face.material = null; return; }
            mosaic.SetFloat("_Block", block);
            face.material = mosaic;
        }

        IEnumerator Focus(float from, float to, float seconds)
        {
            // Changes step by step (whole cells), like focusing
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = t / seconds;
                SetBlock(Mathf.Max(1f, Mathf.Round(Mathf.Lerp(from, to, k * k * (3f - 2f * k)))));
                yield return null;
            }
            SetBlock(to);
        }

        public void Open(int mirrorState)
        {
            state = Mathf.Clamp(mirrorState, 0, 5);
            MutationsOn = showMutations;
            if (!showMutations && state > 3) state = 3;   // no mutations for now: 4 and 5 show the decaying face
            openedAt = Time.unscaledTime;
            IsOpen = true;
            gameObject.SetActive(true);
            if (loop != null) StopCoroutine(loop);
            loop = StartCoroutine(Run());
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (isActiveAndEnabled) StartCoroutine(FadeOutAndHide());
        }

        IEnumerator FadeOutAndHide()
        {
            StartCoroutine(Focus(1f, focusBlock, unfocusSeconds));
            yield return Wait(unfocusSeconds * 0.4f);
            yield return Fade(0f);
            SetBlock(1f);
            if (!IsOpen) gameObject.SetActive(false);
        }

        IEnumerator Fade(float to)
        {
            if (group == null) yield break;
            float from = group.alpha;
            for (float t = 0; t < fadeTime; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, t / fadeTime);
                yield return null;
            }
            group.alpha = to;
        }

        IEnumerator Run()
        {
            if (emetOverlay != null) emetOverlay.gameObject.SetActive(state == 5);
            SetFace(state == 5 ? tentacles[0] : open[Mathf.Min(state, 3)]);
            SetBlock(focusBlock);
            StartCoroutine(Fade(1f));
            StartCoroutine(Focus(focusBlock, 1f, focusSeconds));

            if (state == 5) { yield return Tentacles(); yield break; }
            if (state == 4) StartCoroutine(FlashSkeletonOnce());
            int i = Mathf.Min(state, 3);
            while (IsOpen)
            {
                SetFace(open[i]);
                yield return Wait(blinkOpen * Random.Range(0.8f, 1.25f));
                if (!IsOpen) yield break;
                SetFace(blink[i] != null ? blink[i] : open[i]);
                yield return Wait(blinkClosed);
            }
        }

        IEnumerator Tentacles()
        {
            float t = 0f;
            int frame = 0;
            float next = tentacleFrame;
            while (IsOpen)
            {
                t += Time.unscaledDeltaTime;
                if (t >= next) { frame = (frame + 1) % tentacles.Length; next += tentacleFrame; SetFace(tentacles[frame]); }
                if (emetOverlay != null)
                {
                    float k = 0.5f - 0.5f * Mathf.Cos(t / emetBreathPeriod * Mathf.PI * 2f);
                    var c = emetOverlay.color; c.a = Mathf.Lerp(emetMinAlpha, 1f, k); emetOverlay.color = c;
                }
                yield return null;
            }
        }

        IEnumerator FlashSkeletonOnce()
        {
            yield return Wait(Random.Range(0.5f, 2f));
            if (!IsOpen || skeleton == null) yield break;
            var keep = face.sprite;
            SetFace(skeleton);
            Vector2 rest = glitchTarget != null ? glitchTarget.anchoredPosition : Vector2.zero;
            for (float t = 0; t < skeletonFlash; t += Time.unscaledDeltaTime)
            {
                // Whole-pixel horizontal offset (at 3×, 1 art pixel = 3 reference pixels)
                if (glitchTarget != null) glitchTarget.anchoredPosition = rest + new Vector2(3 * Random.Range(-2, 3), 0);
                yield return null;
            }
            if (glitchTarget != null) glitchTarget.anchoredPosition = rest;
            if (face.sprite == skeleton) SetFace(keep);
        }

        void SetFace(Sprite s) { if (face != null && s != null) face.sprite = s; }

        static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }
    }
}
