using System;
using System.Collections;
using UnityEngine;

namespace EMET.UI
{
    /// <summary>
    /// 黑屏守则（剧情总纲·阶段一 / 阶段六第 1 步）：
    ///   principle:
    ///       move forward
    ///       do not harm humans
    /// 等宽像素字逐字打出、光标闪烁，黑屏停留 holdSeconds。
    /// 阶段六开头 fadeSecondRule = true：do not harm humans 缓缓褪去，只剩 move forward。
    /// </summary>
    public class PrincipleSequence : MonoBehaviour
    {
        public const string DefaultText = "principle:\n    move forward\n    do not harm humans";

        [SerializeField] PixelText text;
        [SerializeField] CanvasGroup group;
        [SerializeField, TextArea(3, 5)] string principle = DefaultText;

        [Header("节奏（现实秒）")]
        [SerializeField] float leadIn = 1.2f;          // 黑屏后，第一个字出现前
        [SerializeField] float charsPerSecond = 12f;
        [SerializeField] float lineBreakPause = 0.7f;
        [SerializeField] float holdSeconds = 2f;        // 打完后黑屏停留两秒（光标闪烁）

        [Header("阶段六：第二条褪去")]
        [SerializeField] bool fadeSecondRule;
        [SerializeField] int secondRuleLine = 2;
        [SerializeField] float ruleFadeSeconds = 4f;
        [SerializeField] float holdAfterFade = 2.5f;

        /// <summary>每打出一个字（用于打字声）。</summary>
        public event Action<char> CharTyped;
        public bool Playing { get; private set; }

        void Awake()
        {
            if (text != null) { text.Text = principle; text.VisibleCharacters = 0; text.CursorVisible = false; }
        }

        public IEnumerator Play()
        {
            Playing = true;
            if (group != null) { group.alpha = 1f; group.gameObject.SetActive(true); }
            text.Text = principle;
            text.VisibleCharacters = 0;
            text.CursorVisible = false;

            yield return Typewriter.BlinkFor(text, leadIn, 0.5f, endVisible: false);
            yield return Typewriter.Type(text, charsPerSecond, lineBreakPause, 0.35f, c => CharTyped?.Invoke(c));
            yield return Typewriter.BlinkFor(text, holdSeconds);

            if (fadeSecondRule)
            {
                for (float t = 0; t < ruleFadeSeconds; t += Time.unscaledDeltaTime)
                {
                    text.SetLineAlpha(secondRuleLine, 1f - t / ruleFadeSeconds);
                    text.CursorVisible = Mathf.Repeat(t, 1f) < 0.5f;
                    yield return null;
                }
                text.SetLineAlpha(secondRuleLine, 0f);
                yield return Typewriter.BlinkFor(text, holdAfterFade);
            }
            text.CursorVisible = false;
            Playing = false;
        }

        /// <summary>播完后把整块黑屏淡出（阶段六用；Boot 由 SceneLoader 的黑屏接管）。</summary>
        public IEnumerator FadeOut(float seconds)
        {
            yield return Typewriter.FadeGroup(group, 0f, seconds);
            if (group != null) group.gameObject.SetActive(false);
        }
    }
}
