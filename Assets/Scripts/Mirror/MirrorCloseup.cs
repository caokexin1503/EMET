using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EMET
{
    /// <summary>
    /// 镜子特写面板（UI 层）。画面 240×320、外框 272×360（画面放在外框的 16,24），整体按 3 倍放大 = 816×1080。
    /// 状态 → 画面：
    ///   0 年轻 M00 / 1 中年 M01 / 2 老人 M02 / 3 衰朽 M03：各自眨眼循环（睁眼 1.8 秒，闭眼 0.13 秒）。
    ///   4 衰朽 + 金属骨架：画面同 M03；每次打开随机 0.5–2 秒后插入一帧 M04（约 80 毫秒）+ 行错位 glitch，最多一次。
    ///   5 触手：M05 触手 6 帧循环（每帧 0.14 秒），额头 EMET 叠加层缓慢呼吸式明暗。
    /// 全部用现实时间，世界不暂停。
    ///
    /// PhilC 2026-12-04：
    ///   - 变异先不要：showMutations 关着时，状态 4、5 都和 3（衰朽）一样，只眨眼。代码和美术都留着，打开就回来。
    ///   - 打开时“对焦”：脸先是粗马赛克（focusBlock 个纹理像素一格），focusSeconds 内一级一级变清楚；关上时反过来。
    ///   - 呼吸：每 3–4 秒上下动 1 美术像素；镜面上一道很淡的斜向反光慢慢划过，几颗灰尘慢慢飘。
    /// </summary>
    public class MirrorCloseup : MonoBehaviour
    {
        [SerializeField] CanvasGroup group;
        [SerializeField] Image face;
        [SerializeField] Image emetOverlay;
        [SerializeField] RectTransform glitchTarget;   // glitch 时整体错位的对象（一般是 face）

        [Tooltip("M00–M03 睁眼。")]
        [SerializeField] Sprite[] open = new Sprite[4];
        [Tooltip("M00–M03 闭眼。")]
        [SerializeField] Sprite[] blink = new Sprite[4];
        [SerializeField] Sprite skeleton;               // M04
        [SerializeField] Sprite[] tentacles = new Sprite[6];

        [Header("节奏")]
        [SerializeField] float blinkOpen = 1.8f;
        [SerializeField] float blinkClosed = 0.13f;
        [SerializeField] float tentacleFrame = 0.14f;
        [SerializeField] float skeletonFlash = 0.08f;
        [SerializeField] float emetBreathPeriod = 4f;
        [SerializeField, Range(0f, 1f)] float emetMinAlpha = 0.25f;
        [SerializeField] float fadeTime = 0.25f;

        [Header("变异（先关掉）")]
        [Tooltip("关：状态 4、5 都显示衰朽的脸（同状态 3），不闪骨架、不长触手、额头不出 EMET。")]
        [SerializeField] bool showMutations = false;
        /// <summary>当前是否显示变异（声音等其它系统也看这个）。</summary>
        public static bool MutationsOn { get; private set; }

        [Header("对焦 / 呼吸 / 反光")]
        [SerializeField] Shader mosaicShader;          // EMET/UIMosaic
        [SerializeField] int focusBlock = 8;
        [SerializeField] float focusSeconds = 0.4f;
        [SerializeField] float unfocusSeconds = 0.3f;
        [SerializeField] float breathPeriod = 3.6f;
        [SerializeField] float glintPeriod = 9f;
        [SerializeField] int dustCount = 5;
        const int Scale = 3;                            // 特写 3 倍放大：1 美术像素 = 3 参考像素

        public bool IsOpen { get; private set; }
        /// <summary>对焦动画进行中（0 = 清楚）。</summary>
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
            // 场景里默认是隐藏的；第一次 Open() 激活时才走到这里。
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

        /// <summary>镜面上的东西：一道斜向反光（两条平行的淡白带）和几颗灰尘（1 美术像素）。</summary>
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
            // 呼吸：每 breathPeriod 秒，吸气时上移 1 美术像素
            float up = Mathf.Sin(t / breathPeriod * Mathf.PI * 2f) > 0.35f ? Scale : 0f;
            face.rectTransform.anchoredPosition = faceRest + new Vector2(0, up);
            // 反光：从左下慢慢划到右上，整像素移动，每 glintPeriod 秒一次
            if (glint != null)
            {
                var size = face.rectTransform.sizeDelta;
                float u = Mathf.Repeat(t / glintPeriod + 0.15f, 1f);
                float x = Mathf.Lerp(-size.x * 0.9f, size.x * 0.9f, u);
                glint.anchoredPosition = new Vector2(Mathf.Round(x / Scale) * Scale, 0);
            }
            // 灰尘：慢慢飘，出了镜面从另一边回来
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

        /// <summary>马赛克：block 个纹理像素一格；1 = 原样（换回默认材质）。</summary>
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
            // 一级一级（整数格）变化，像对焦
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
            if (!showMutations && state > 3) state = 3;   // 变异先不要：4、5 都显示衰朽的脸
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
                // 整像素横向错位（3 倍放大下 1 美术像素 = 3 参考像素）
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
