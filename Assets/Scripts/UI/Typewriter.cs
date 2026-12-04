using System;
using System.Collections;
using UnityEngine;

namespace EMET.UI
{
    /// <summary>Terminal-style letter-by-letter typing and cursor blinking, shared by the principle, mov and system logs. Runs on real time, unaffected by timeScale.</summary>
    public static class Typewriter
    {
        /// <summary>
        /// Type out target.Text letter by letter. Leading indentation appears instantly; pauses after line breaks, periods and colons. The cursor stays lit while typing.
        /// </summary>
        public static IEnumerator Type(PixelText target, float charsPerSecond, float lineBreakPause = 0.5f,
                                       float punctuationPause = 0.35f, Action<char> onChar = null)
        {
            string text = target.Text.Replace("\r", "");
            float perChar = 1f / Mathf.Max(1f, charsPerSecond);
            target.VisibleCharacters = 0;
            target.CursorVisible = true;
            int shown = 0;
            bool lineStart = true;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '\n')
                {
                    lineStart = true;
                    yield return Wait(lineBreakPause);
                    continue;
                }
                shown++;
                target.VisibleCharacters = shown;
                if (lineStart && c == ' ') continue;     // indentation takes no time
                lineStart = false;
                if (c != ' ') onChar?.Invoke(c);
                float wait = perChar;
                if (c == '.' || c == ':' || c == '?' || c == '!' || c == '…') wait += punctuationPause;
                yield return Wait(wait);
            }
            target.VisibleCharacters = -1;
        }

        /// <summary>Blink the cursor times times (off→on counts as one), ending at endVisible.</summary>
        public static IEnumerator Blink(PixelText target, int times, float period = 0.5f, bool endVisible = true)
        {
            for (int i = 0; i < times; i++)
            {
                target.CursorVisible = false;
                yield return Wait(period * 0.5f);
                target.CursorVisible = true;
                yield return Wait(period * 0.5f);
            }
            target.CursorVisible = endVisible;
        }

        /// <summary>Keep the cursor blinking for seconds seconds.</summary>
        public static IEnumerator BlinkFor(PixelText target, float seconds, float period = 0.5f, bool endVisible = true)
        {
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                target.CursorVisible = Mathf.Repeat(t, period) < period * 0.5f;
                yield return null;
            }
            target.CursorVisible = endVisible;
        }

        public static IEnumerator Wait(float seconds)
        {
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime) yield return null;
        }

        public static IEnumerator FadeGroup(CanvasGroup g, float to, float seconds)
        {
            if (g == null) yield break;
            float from = g.alpha;
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                g.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            g.alpha = to;
        }
    }
}
