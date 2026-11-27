using System.Collections;
using UnityEngine;

namespace EMET
{
    /// <summary>失控时 [E] 提示和抬头里的 E 在 3 秒内一起淡出，只剩 MET。</summary>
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
