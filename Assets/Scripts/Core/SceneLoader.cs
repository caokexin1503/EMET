using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EMET
{
    /// <summary>黑屏异步切场景：Boot / Ship2D / Field3D。</summary>
    public class SceneLoader : MonoBehaviour
    {
        public const string Boot = "Boot";
        public const string Ship2D = "Ship2D";
        public const string Field3D = "Field3D";
        /// <summary>走进玻璃之后的 3D 段（PhilC 2026-12-03 选定：像素黄昏麦田 + 腾空 + 结尾画）。</summary>
        public const string Field3DStyleB = "Field3D_StyleB";

        static SceneLoader instance;
        Image fade;

        /// <param name="blackBeforeLoad">淡到全黑后、开始加载前先停多久（现实秒）。2D → 3D 用它黑屏 10 秒：
        /// 3D 场景一加载就开始自己的开场，所以黑屏要放在加载之前。</param>
        public static void Load(string scene, float fadeOut = 1f, float hold = 0.5f, float fadeIn = 1f, float blackBeforeLoad = 0f)
        {
            if (instance == null)
            {
                var go = new GameObject("[SceneLoader]");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<SceneLoader>();
                instance.BuildOverlay();
            }
            instance.StopAllCoroutines();
            instance.StartCoroutine(instance.Run(scene, fadeOut, hold, fadeIn, blackBeforeLoad));
        }

        void BuildOverlay()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            var img = new GameObject("Fade").AddComponent<Image>();
            img.transform.SetParent(transform, false);
            img.color = new Color(0, 0, 0, 0);
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            fade = img;
        }

        IEnumerator Run(string scene, float fadeOut, float hold, float fadeIn, float blackBeforeLoad)
        {
            yield return Fade(1f, fadeOut);
            if (blackBeforeLoad > 0f) yield return new WaitForSecondsRealtime(blackBeforeLoad);
            var op = SceneManager.LoadSceneAsync(scene);
            while (!op.isDone) yield return null;
            yield return new WaitForSecondsRealtime(hold);
            yield return Fade(0f, fadeIn);
        }

        IEnumerator Fade(float to, float duration)
        {
            float from = fade.color.a;
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                fade.color = new Color(0, 0, 0, Mathf.Lerp(from, to, t / duration));
                yield return null;
            }
            fade.color = new Color(0, 0, 0, to);
        }
    }
}
