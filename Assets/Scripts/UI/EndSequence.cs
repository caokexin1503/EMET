using System.Collections;
using UnityEngine;

namespace EMET.UI
{
    /// <summary>
    /// 结尾序列（技术总纲·结尾序列）：全黑 2 秒 → 等宽字逐字打出 mov → 光标闪烁 3 次后停住
    /// → 写入通关标记 → 回到标题（[E] 键帽已经不在，只剩 MET）。没有 The End。
    /// </summary>
    public class EndSequence : MonoBehaviour
    {
        [SerializeField] CanvasGroup group;
        [SerializeField] PixelText text;
        [SerializeField] string word = "mov";
        [SerializeField] float blackSeconds = 2f;
        [SerializeField] float charsPerSecond = 4f;
        [SerializeField] float holdSeconds = 2.5f;

        public bool Playing { get; private set; }

        void Awake()
        {
            if (group != null) { group.alpha = 0f; group.gameObject.SetActive(false); }
        }

        public void Play()
        {
            if (Playing) return;
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            Playing = true;
            if (group != null) { group.gameObject.SetActive(true); group.alpha = 1f; }
            text.Text = word;
            text.VisibleCharacters = 0;
            text.CursorVisible = false;
            yield return Typewriter.Wait(blackSeconds);
            yield return Typewriter.Type(text, charsPerSecond, 0f, 0f);
            yield return Typewriter.Blink(text, 3, 0.9f, endVisible: true);
            CompletionFlag.MarkCompleted();
            yield return Typewriter.Wait(holdSeconds);
            SceneLoader.Load(SceneLoader.Boot, fadeOut: 0.01f, hold: 1f, fadeIn: 2f);
        }
    }
}
