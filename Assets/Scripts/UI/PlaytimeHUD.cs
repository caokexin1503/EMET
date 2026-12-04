using System.Collections;
using Ink.Runtime;
using TMPro;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// Top-left timer: shows seconds played (1 second = 1 ship year).
    /// - Timeline event ShowYearHint: reads the hint text from the Ink knot hint_year, shows it for a few seconds then fades; afterwards YEAR stays beside the timer.
    /// - Dialogue lines tagged #show_year (when the protagonist doubts the doctor): flash the current year in the hint spot.
    /// Reads Ink with its own Story instance so it never interrupts dialogue that is playing.
    /// </summary>
    public class PlaytimeHUD : MonoBehaviour
    {
        public const string HintKnot = "hint_year";

        [SerializeField] TextAsset inkJson;   // the same main.json as DialogueRunner
        [SerializeField] TMP_Text counter;    // top-left timer
        [SerializeField] TMP_Text hint;       // hint below the timer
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
