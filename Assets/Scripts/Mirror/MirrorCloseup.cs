using System.Collections;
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

        public bool IsOpen { get; private set; }
        int state;
        Coroutine loop;

        void Awake()
        {
            // 场景里默认是隐藏的；第一次 Open() 激活时才走到这里。
            if (group != null) { group.alpha = 0f; group.blocksRaycasts = false; }
        }

        public void Open(int mirrorState)
        {
            state = Mathf.Clamp(mirrorState, 0, 5);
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
            yield return Fade(0f);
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
            StartCoroutine(Fade(1f));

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
