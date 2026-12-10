using System.Collections;
using UnityEngine;

namespace EMET
{
    /// <summary>When control is lost, the [E] prompt and the E in the header fade out together over 3 s, leaving only MET.</summary>
    public static class EmetFade
    {
        public static float Alpha { get; private set; } = 1f;

        public static IEnumerator Run(float duration = 3f)
        {
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                Alpha = 1f - t / duration;
                yield return null;
            }
            Alpha = 0f;
        }

        public static void Reset() => Alpha = 1f;
    }
}
