using System;
using System.Collections;
using UnityEngine;

namespace EMET.UI
{
    /// <summary>终端式逐字打出与光标闪烁，守则、mov、系统日志共用。全部用现实时间，不受 timeScale 影响。</summary>
    public static class Typewriter
    {
        /// <summary>
        /// 逐字打出 target.Text。行首缩进瞬间出现；换行、句号、冒号后停顿。打字过程中光标常亮。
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
                if (lineStart && c == ' ') continue;     // 缩进不占时间
                lineStart = false;
                if (c != ' ') onChar?.Invoke(c);
                float wait = perChar;
                if (c == '.' || c == ':' || c == '?' || c == '!' || c == '…') wait += punctuationPause;
                yield return Wait(wait);
            }
            target.VisibleCharacters = -1;
        }

        /// <summary>光标闪烁 times 次（灭→亮为一次），最后停在 endVisible。</summary>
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

        /// <summary>光标持续闪烁 seconds 秒。</summary>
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
