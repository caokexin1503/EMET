using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EMET.UI
{
    /// <summary>
    /// Boot 场景（技术总纲·标题界面 / 剧情总纲·阶段一）：
    ///   标题：黑底，中央 Logo = [E] 键帽精灵 + MET（两个独立对象）。通关后键帽不在，只剩 MET。
    ///   BEGIN：鼠标点击或按 E。第一次按下的就是 E；通关后再玩，按下的瞬间键帽重新出现（玩家把它写了回去）。
    ///   提示屏：时长、无法暂停或存档、内容提示（自杀主题）。按 E / 点击继续。
    ///   黑屏守则：逐字打出、光标闪烁、停留两秒 → 黑屏切到 Ship2D，画面缓缓亮起。
    /// </summary>
    public class TitleScreen : MonoBehaviour
    {
        enum Step { Title, Notice, Principle, Leaving }

        [Header("标题")]
        [SerializeField] CanvasGroup titleGroup;
        [SerializeField] RectTransform keycap;          // [E] 键帽（UI_Keycap_E）
        [SerializeField] Image keycapImage;
        [SerializeField] PixelText met;
        [SerializeField] PixelButton begin;

        [Header("提示屏")]
        [SerializeField] CanvasGroup noticeGroup;
        [SerializeField] PixelText noticeText;
        [SerializeField] PixelText noticeContinue;
        [SerializeField, TextArea(3, 6)] string notice =
            "This journey takes about two hours.\nIt cannot be paused or saved.\n\nContent warning:\nthis story deals with suicide.";
        [SerializeField] float noticeMinSeconds = 3f;
        [Tooltip("main.json：提示屏文字以 Ink knot screen_notice 为准，上面的 notice 只是没接 Ink 时的后备。")]
        [SerializeField] TextAsset inkJson;

        [Header("守则")]
        [SerializeField] PrincipleSequence principle;

        [Header("节奏")]
        [SerializeField] float titleFadeOut = 0.8f;
        [SerializeField] float noticeFade = 0.8f;
        [SerializeField] float sceneFadeIn = 3f;         // 书房“缓缓亮起”

        [Header("音效（可空）")]
        [SerializeField] AudioSource keySound;
        [SerializeField] AudioSource typeSound;

        static readonly Color32 Dim = new Color32(0x8C, 0x88, 0x80, 0xFF);
        static readonly Color32 Bright = new Color32(0xF4, 0xF1, 0xE6, 0xFF);
        const int ArtPixel = 6;                          // 1 美术像素 = 6 个参考像素（1080 / 180）

        Step step = Step.Title;
        bool noticeReady;
        Vector2 keycapRest;

        void Start()
        {
            Application.runInBackground = true;
            InputGate.Set(InputGateState.Full);
            EmetFade.Reset();

            if (keycap != null)
            {
                keycapRest = keycap.anchoredPosition;
                keycap.gameObject.SetActive(!CompletionFlag.IsCompleted);
            }
            if (titleGroup != null) titleGroup.alpha = 1f;
            if (noticeGroup != null) { noticeGroup.alpha = 0f; noticeGroup.gameObject.SetActive(false); }
            notice = NoticeFromInk(inkJson) ?? notice;
            if (noticeText != null) noticeText.Text = notice;
            if (principle != null) principle.gameObject.SetActive(false);
            if (principle != null && typeSound != null) principle.CharTyped += _ => typeSound.Play();
            if (begin != null) begin.Clicked.AddListener(Begin);
        }

        /// <summary>读 Ink knot screen_notice；“Content …”一行前空一行。</summary>
        public static string NoticeFromInk(TextAsset json)
        {
            if (json == null) return null;
            var story = new Ink.Runtime.Story(json.text);
            if (!story.mainContentContainer.namedContent.ContainsKey("screen_notice")) return null;
            story.ChoosePathString("screen_notice");
            var lines = story.ContinueMaximally().Trim().Split('\n');
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < lines.Length; i++)
            {
                string l = lines[i].Trim();
                if (l.Length == 0) continue;
                if (sb.Length > 0) sb.Append(l.StartsWith("Content") ? "\n\n" : "\n");
                sb.Append(l);
            }
            return sb.Length > 0 ? sb.ToString() : null;
        }

        void Update()
        {
            var kb = Keyboard.current;
            bool e = kb != null && kb.eKey.wasPressedThisFrame;
            bool click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

            switch (step)
            {
                case Step.Title:
                    if (e) Begin();
                    break;
                case Step.Notice:
                    if (e || click) Continue();
                    break;
            }

#if UNITY_STANDALONE && !UNITY_EDITOR
            // 标题界面 Esc 直接退出（游戏内 Esc 才是“退出？”确认）。
            if (step == Step.Title && kb != null && kb.escapeKey.wasPressedThisFrame) Application.Quit();
#endif
        }

        /// <summary>BEGIN 按钮 onClick，或按 E。</summary>
        public void Begin()
        {
            if (step != Step.Title) return;
            step = Step.Notice;
            StartCoroutine(BeginRoutine());
        }

        IEnumerator BeginRoutine()
        {
            if (keySound != null) keySound.Play();
            yield return PressKeycap();
            yield return Typewriter.Wait(0.4f);
            yield return Typewriter.FadeGroup(titleGroup, 0f, titleFadeOut);
            if (titleGroup != null) titleGroup.gameObject.SetActive(false);

            // 提示屏
            noticeReady = false;
            if (noticeGroup != null) noticeGroup.gameObject.SetActive(true);
            if (noticeContinue != null) noticeContinue.gameObject.SetActive(false);
            yield return Typewriter.FadeGroup(noticeGroup, 1f, noticeFade);
            yield return Typewriter.Wait(noticeMinSeconds);
            noticeReady = true;
            if (noticeContinue != null)
            {
                noticeContinue.gameObject.SetActive(true);
                StartCoroutine(BlinkWhile(noticeContinue, () => step == Step.Notice));
            }
        }

        /// <summary>提示屏 → 黑屏守则（按 E 或点击；提示屏至少停留 noticeMinSeconds）。</summary>
        public void Continue()
        {
            if (step != Step.Notice || !noticeReady) return;
            StartCoroutine(ToPrinciple());
        }

        /// <summary>键帽按下 1 个美术像素再弹起；通关后的标题里键帽此刻重新出现。</summary>
        IEnumerator PressKeycap()
        {
            if (keycap == null) yield break;
            bool returning = !keycap.gameObject.activeSelf;
            keycap.gameObject.SetActive(true);
            if (returning && keycapImage != null)
            {
                // 写回去：两次闪现后稳定
                for (int i = 0; i < 2; i++)
                {
                    keycapImage.enabled = true; yield return Typewriter.Wait(0.06f);
                    keycapImage.enabled = false; yield return Typewriter.Wait(0.09f);
                }
                keycapImage.enabled = true;
            }
            keycap.anchoredPosition = keycapRest + Vector2.down * ArtPixel;
            if (keycapImage != null) keycapImage.color = new Color(0.8f, 0.8f, 0.8f, 1f);
            yield return Typewriter.Wait(0.12f);
            keycap.anchoredPosition = keycapRest;
            if (keycapImage != null) keycapImage.color = Color.white;
        }

        IEnumerator ToPrinciple()
        {
            step = Step.Principle;
            yield return Typewriter.FadeGroup(noticeGroup, 0f, noticeFade);
            if (noticeGroup != null) noticeGroup.gameObject.SetActive(false);

            if (principle != null)
            {
                principle.gameObject.SetActive(true);
                yield return principle.Play();
            }
            step = Step.Leaving;
            // 守则停留结束：黑屏切场景，书房缓缓亮起。
            SceneLoader.Load(SceneLoader.Ship2D, fadeOut: 0.6f, hold: 0.4f, fadeIn: sceneFadeIn);
        }

        static IEnumerator BlinkWhile(PixelText t, System.Func<bool> condition)
        {
            float time = 0f;
            while (t != null && condition())
            {
                t.Color = Mathf.Repeat(time, 1.2f) < 0.8f ? Dim : new Color32(0, 0, 0, 0);
                time += Time.unscaledDeltaTime;
                yield return null;
            }
        }
    }
}
