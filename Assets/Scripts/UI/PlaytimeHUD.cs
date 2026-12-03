using System.Collections;
using Ink.Runtime;
using TMPro;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 左上角计时：显示已游玩秒数（1 秒 = 1 飞船年）。
    /// - 时间轴事件 ShowYearHint：从 Ink knot hint_year 读出提示文字，显示几秒后淡出，此后计时旁边常驻 YEAR。
    /// - 对话行带 #show_year（主角怀疑博士时）：在提示位闪出当前年份。
    /// 用自己的 Story 实例读 Ink，不打断正在播放的对话。
    /// </summary>
    public class PlaytimeHUD : MonoBehaviour
    {
        public const string HintKnot = "hint_year";

        [SerializeField] TextAsset inkJson;   // 与 DialogueRunner 同一份 main.json
        [SerializeField] TMP_Text counter;    // 左上角计时
        [SerializeField] TMP_Text hint;       // 计时下方的提示
        [SerializeField] float hintSeconds = 6f;
        [SerializeField] float yearFlashSeconds = 4f;
        [SerializeField] float fadeTime = 1f;

        Story story;
        bool yearRevealed;
        Coroutine showing;

        void Awake()
        {
            if (inkJson != null) story = new Story(inkJson.text);
            if (hint != null) hint.alpha = 0f;
        }

        void OnEnable()
        {
            GameDirector.YearHintRequested += ShowYearHint;
            DialogueRunner.TagRaised += OnTag;
        }

        void OnDisable()
        {
            GameDirector.YearHintRequested -= ShowYearHint;
            DialogueRunner.TagRaised -= OnTag;
        }

        static int Seconds => GameDirector.Instance != null ? Mathf.FloorToInt(GameDirector.Instance.Elapsed) : 0;

        void Update()
        {
            if (counter == null) return;
            int s = Seconds;
            counter.text = yearRevealed ? $"{s}s  ·  YEAR {s}" : $"{s}s";
            counter.alpha = EmetFade.Alpha < 1f ? Mathf.Max(0.35f, EmetFade.Alpha) : 1f;
        }

        public void ShowYearHint()
        {
            string text = $"{Seconds} years.";
            if (story != null && story.mainContentContainer.namedContent.ContainsKey(HintKnot))
            {
                if (story.variablesState.GlobalVariableExistsWithName("ship_year"))
                    story.variablesState["ship_year"] = Seconds;
                story.ChoosePathString(HintKnot);
                text = story.ContinueMaximally().Trim();
            }
            yearRevealed = true;
            Show(text, hintSeconds);
        }

        void OnTag(string tag)
        {
            if (tag == "show_year") Show($"YEAR {Seconds}", yearFlashSeconds);
        }

        void Show(string text, float seconds)
        {
            if (hint == null) return;
            if (showing != null) StopCoroutine(showing);
            showing = StartCoroutine(Run(text, seconds));
        }

        IEnumerator Run(string text, float seconds)
        {
            hint.text = text;
            for (float t = 0; t < fadeTime; t += Time.unscaledDeltaTime) { hint.alpha = t / fadeTime; yield return null; }
            hint.alpha = 1f;
            yield return new WaitForSecondsRealtime(seconds);
            for (float t = 0; t < fadeTime; t += Time.unscaledDeltaTime) { hint.alpha = 1f - t / fadeTime; yield return null; }
            hint.alpha = 0f;
            showing = null;
        }
    }
}
