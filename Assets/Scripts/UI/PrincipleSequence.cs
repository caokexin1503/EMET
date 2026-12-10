using System;
using System.Collections;
using UnityEngine;

namespace EMET.UI
{
    /// <summary>
    /// Black-screen principle (Story Outline · Phase 1 / Phase 6 step 1):
    ///   principle:
    ///       move forward
    ///       do not harm humans
    /// Typed letter by letter in the monospaced pixel font with a blinking cursor, holding on black for holdSeconds.
    /// At the start of Phase 6, fadeSecondRule = true: "do not harm humans" slowly fades, leaving only "move forward".
    /// </summary>
    public class PrincipleSequence : MonoBehaviour
    {
        public const string DefaultText = "principle:\n    move forward\n    do not harm humans";

        [SerializeField] PixelText text;
        [SerializeField] CanvasGroup group;
        [SerializeField, TextArea(3, 5)] string principle = DefaultText;

        [Header("Timing (real seconds)")]
        [SerializeField] float leadIn = 1.2f;          // after black, before the first character
        [SerializeField] float charsPerSecond = 12f;
        [SerializeField] float lineBreakPause = 0.7f;
        [SerializeField] float holdSeconds = 2f;        // hold on black for two seconds after typing (cursor blinking)

        [Header("Phase 6: second rule fades")]
        [SerializeField] bool fadeSecondRule;
        [SerializeField] int secondRuleLine = 2;
        [SerializeField] float ruleFadeSeconds = 4f;
        [SerializeField] float holdAfterFade = 2.5f;

        /// <summary>Fired for each character typed (for the typing sound).</summary>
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

        /// <summary>After playing, fade out the whole black panel (used in Phase 6; in Boot, SceneLoader's black screen takes over).</summary>
        public IEnumerator FadeOut(float seconds)
        {
            yield return Typewriter.FadeGroup(group, 0f, seconds);
            if (group != null) group.gameObject.SetActive(false);
        }
    }
}
