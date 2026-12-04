using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EMET.UI
{
    /// <summary>
    /// No pause (Technical Design · no pause, no saves): Esc only shows a "Quit?" confirmation and the game keeps running.
    /// Esc again within 4 s quits, and quitting loses progress; otherwise it disappears on its own. Shared by all scenes and attached automatically at startup.
    /// </summary>
    public class QuitPrompt : MonoBehaviour
    {
        const float Window = 4f;
        const string Text = "Leave the Nod?\nPress Esc again to quit. Nothing will be saved.";

        CanvasGroup group;
        float shownAt = float.NegativeInfinity;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (FindFirstObjectByType<QuitPrompt>() != null) return;
            var go = new GameObject("[QuitPrompt]");
            DontDestroyOnLoad(go);
            go.AddComponent<QuitPrompt>().Build();
        }

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue - 1;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;

            var bg = new GameObject("Backdrop", typeof(RectTransform)).AddComponent<Image>();
            bg.transform.SetParent(transform, false);
            bg.color = new Color(0f, 0f, 0f, 0.85f);
            bg.raycastTarget = false;
            bg.rectTransform.sizeDelta = new Vector2(1100, 180);
            bg.rectTransform.anchoredPosition = new Vector2(0, -380);

            var t = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            t.transform.SetParent(bg.transform, false);
            t.text = Text;
            t.fontSize = 34;
            t.alignment = TextAlignmentOptions.Center;
            t.color = new Color32(0xF4, 0xF1, 0xE6, 0xFF);
            t.raycastTarget = false;
            var rt = t.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        void Update()
        {
            var kb = Keyboard.current;
            float now = Time.unscaledTime;
            bool open = now - shownAt < Window;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (open)
                {
                    Debug.Log("[QuitPrompt] quit");
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                    return;
                }
                shownAt = now;
                open = true;
            }
            if (group != null)
                group.alpha = Mathf.MoveTowards(group.alpha, open ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        }
    }
}
