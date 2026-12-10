using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EMET.UI
{
    /// <summary>
    /// Boot scene (Technical Design · title screen / Story Outline · Phase 1):
    ///   Title: black background, centered logo = [E] keycap sprite + MET (two separate objects). After completion the keycap is gone and only MET remains.
    ///   BEGIN: mouse click or E. The first key you ever press is E; on a replay after completion, the keycap reappears the moment it is pressed (the player wrote it back).
    ///   Notice screen: playtime, no pausing or saving, content warning (suicide themes). E / click to continue.
    ///   Black-screen principle: typed out letter by letter, blinking cursor, holds two seconds → cut to Ship2D through black, the scene slowly brightens.
    /// </summary>
    public class TitleScreen : MonoBehaviour
    {
        enum Step { Title, Notice, Principle, Leaving }

        [Header("Title")]
        [SerializeField] CanvasGroup titleGroup;
        [SerializeField] RectTransform keycap;          // [E] keycap (UI_Keycap_E)
        [SerializeField] Image keycapImage;
        [SerializeField] PixelText met;
        [SerializeField] PixelButton begin;

        [Header("Notice screen")]
        [SerializeField] CanvasGroup noticeGroup;
        [SerializeField] PixelText noticeText;
        [SerializeField] PixelText noticeContinue;
        [SerializeField, TextArea(3, 6)] string notice =
            "This journey takes about two hours.\nIt cannot be paused or saved.\n\nContent warning:\nthis story deals with suicide.";
        [SerializeField] float noticeMinSeconds = 3f;
        [Tooltip("main.json: the notice text comes from the Ink knot screen_notice; notice above is only a fallback when Ink isn't wired.")]
        [SerializeField] TextAsset inkJson;

        [Header("Principle")]
        [SerializeField] PrincipleSequence principle;

        [Header("Timing")]
        [SerializeField] float titleFadeOut = 0.8f;
        [SerializeField] float noticeFade = 0.8f;
        [SerializeField] float sceneFadeIn = 3f;         // the study "slowly brightens"

        [Header("Sound effects (optional)")]
        [SerializeField] AudioSource keySound;
        [SerializeField] AudioSource typeSound;

        static readonly Color32 Dim = new Color32(0x8C, 0x88, 0x80, 0xFF);
        static readonly Color32 Bright = new Color32(0xF4, 0xF1, 0xE6, 0xFF);
        const int ArtPixel = 6;                          // 1 art pixel = 6 reference pixels (1080 / 180)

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

        /// <summary>Read the Ink knot screen_notice; insert a blank line before the "Content …" line.</summary>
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
            // Esc on the title screen quits immediately (in game, Esc shows the "Quit?" confirmation).
            if (step == Step.Title && kb != null && kb.escapeKey.wasPressedThisFrame) Application.Quit();
#endif
        }

        /// <summary>BEGIN button onClick, or E.</summary>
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

            // Notice screen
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

        /// <summary>Notice screen → black-screen principle (E or click; the notice stays at least noticeMinSeconds).</summary>
        public void Continue()
        {
            if (step != Step.Notice || !noticeReady) return;
            StartCoroutine(ToPrinciple());
        }

        /// <summary>The keycap presses down 1 art pixel and springs back; on the post-completion title, this is when the keycap reappears.</summary>
        IEnumerator PressKeycap()
        {
            if (keycap == null) yield break;
            bool returning = !keycap.gameObject.activeSelf;
            keycap.gameObject.SetActive(true);
            if (returning && keycapImage != null)
            {
                // Written back: settles after two flashes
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
            // Principle hold finished: cut through black, the study slowly brightens.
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
