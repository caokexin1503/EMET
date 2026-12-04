using System;
using System.Collections;
using System.Collections.Generic;
using Ink.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EMET
{
    /// <summary>
    /// Plays Ink knots. Typewriter at about 30 characters/s, with automatic pauses after periods and ellipses.
    /// No key press to advance: each line stays for 1.5 s + 0.05 s per character, then fades. E is not taken by dialogue.
    /// Bubbles pop up beside the speaker's head (PhilC 2026-12-04: close to the character, no doctor portrait), rendered on the UI layer so they don't shrink with zoom-out;
    /// a small tail underneath points at the speaker; protagonist and doctor have different styles.
    /// Ink tags (see main.ink):
    ///   #speaker:player|doctor  #mood:gentle|sermon|fanatic|gloomy  #pause:1.5  #shake
    ///   #flicker  #voice:player (doctor speaks in the protagonist's style)  #thought (protagonist's inner voice: italic, bracketed, dimmer)
    ///   #doctor_vanish  #show_year — the last few are handled by DoctorFollower / PlaytimeHUD listening to TagRaised.
    /// </summary>
    public class DialogueRunner : MonoBehaviour
    {
        public static DialogueRunner Instance { get; private set; }

        [SerializeField] TextAsset inkJson;     // JSON compiled from main.ink
        [SerializeField] TMP_Text text;
        [SerializeField] CanvasGroup bubble;
        [SerializeField] float charsPerSecond = 30f;
        [SerializeField] float baseHold = 1.5f;
        [SerializeField] float holdPerChar = 0.05f;
        [SerializeField] float punctuationPause = 0.35f;
        [SerializeField] float fadeTime = 0.4f;

        [Header("Bubble follow (optional: if unset, fixed at the top of the screen)")]
        [SerializeField] Camera worldCamera;
        [SerializeField] RectTransform uiCanvas;
        [SerializeField] Transform playerHead;
        [SerializeField] Transform doctorHead;
        [SerializeField] Image bubbleBackground;
        [SerializeField] float bubbleLift = 18f;      // extra reference pixels above the head
        [SerializeField] float screenMargin = 24f;
        [SerializeField] Image bubbleTail;            // small tail under the bubble pointing at the speaker (optional)
        [SerializeField] float popSeconds = 0.14f;    // pop: scale from 70% to 100%

        [Header("Style")]
        [SerializeField] Color playerColor = new Color32(0xF4, 0xF1, 0xE6, 0xFF);   // Paper White
        [SerializeField] Color doctorColor = new Color32(0xE8, 0xC1, 0x7A, 0xFF);   // warm amber
        [SerializeField] Color thoughtColor = new Color32(0x9A, 0x9A, 0x96, 0xFF);  // Dust
        [SerializeField] Color playerBubble = new Color(0.05f, 0.05f, 0.09f, 0.82f);
        [SerializeField] Color doctorBubble = new Color(0.12f, 0.08f, 0.04f, 0.82f);

        public Story Story { get; private set; }
        public string CurrentSpeaker { get; private set; }
        public bool IsPlaying => running != null;
        public static event Action<string> LineStarted;   // speaker
        public static event Action<string> KnotFinished;  // knot
        public static event Action<string> TagRaised;     // every tag on every line, verbatim (e.g. "show_year", "flicker")
        public static event Action CharTyped;

        readonly Queue<string> queue = new Queue<string>();
        Coroutine running;
        Transform follow;
        float shakeUntil;
        float popStart = -99f;

        /// <summary>
        /// Fixed somewhere on screen instead of following a character (UI reference pixels, relative to screen center); null = follow the speaker.
        /// While the mirror close-up is open, the monologue sits beside the mirror so the close-up does not cover it.
        /// </summary>
        public Vector2? ScreenAnchor { get; set; }

        void Awake()
        {
            Instance = this;
            if (bubble != null) bubble.transform.SetAsLastSibling();   // on top of letters and the mirror close-up
            if (inkJson != null) Story = new Story(inkJson.text);
            if (bubble != null) bubble.alpha = 0f;
        }

        void OnEnable()
        {
            GameDirector.DialogueRequested += Play;
            GameDirector.PhaseChanged += OnPhase;
            GameDirector.MirrorStateChanged += OnMirror;
            GameDirector.DoctorMoodChanged += OnMood;
        }

        void OnDisable()
        {
            GameDirector.DialogueRequested -= Play;
            GameDirector.PhaseChanged -= OnPhase;
            GameDirector.MirrorStateChanged -= OnMirror;
            GameDirector.DoctorMoodChanged -= OnMood;
            GameDirector.DialogueBusy = false;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void OnPhase(GamePhase p) => SetVar("phase", (int)p);
        void OnMirror(int s) => SetVar("mirror_state", s);
        void OnMood(DoctorMood m) { }

        public void SetVar(string name, int value)
        {
            if (Story != null && Story.variablesState.GlobalVariableExistsWithName(name))
                Story.variablesState[name] = value;
        }

        public bool HasKnot(string knot) =>
            Story != null && Story.mainContentContainer.namedContent.ContainsKey(knot);

        public void Play(string knot)
        {
            if (Story == null || string.IsNullOrEmpty(knot)) return;
            queue.Enqueue(knot);
            if (running == null) running = StartCoroutine(RunQueue());
        }

        /// <summary>For debug fast-forward: clear the queue, stop the current line and hide the bubble (does not fire KnotFinished).</summary>
        public void StopAll()
        {
            queue.Clear();
            if (running != null) { StopCoroutine(running); running = null; }
            GameDirector.DialogueBusy = false;
            if (bubble != null) bubble.alpha = 0f;
        }

        /// <summary>For line pools: if dialogue is playing or queued, don't interrupt; just give up. Returns whether it played.</summary>
        public bool PlayIfIdle(string knot)
        {
            if (running != null || queue.Count > 0 || GameDirector.DialogueBusy) return false;
            Play(knot);
            return true;
        }

        IEnumerator RunQueue()
        {
            GameDirector.DialogueBusy = true;
            while (queue.Count > 0)
            {
                string knot = queue.Dequeue();
                if (!HasKnot(knot)) { Debug.LogWarning($"[Dialogue] Missing knot: {knot}"); continue; }
                Story.ChoosePathString(knot);
                while (Story.canContinue)
                {
                    string line = Story.Continue().Trim();
                    yield return PlayLine(line, new List<string>(Story.currentTags));
                }
                KnotFinished?.Invoke(knot);
            }
            GameDirector.DialogueBusy = false;
            running = null;
        }

        IEnumerator PlayLine(string line, List<string> tags)
        {
            float extraPause = 0f;
            bool thought = false, playerVoice = false, shake = false;
            foreach (var raw in tags)
            {
                string tag = raw.Trim();
                TagRaised?.Invoke(tag);
                var kv = tag.Split(':');
                string key = kv[0].Trim(), val = kv.Length > 1 ? kv[1].Trim() : null;
                switch (key)
                {
                    case "speaker": CurrentSpeaker = val; break;
                    case "pause": if (val != null) float.TryParse(val, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out extraPause); break;
                    case "thought": thought = true; break;
                    case "voice": playerVoice = val == "player"; break;
                    case "shake": shake = true; break;
                }
            }
            // Silent lines like "..." are shown too: a bubble with only an ellipsis reads more like a pause than nothing
            if (string.IsNullOrEmpty(line)) { yield return new WaitForSecondsRealtime(extraPause); yield break; }

            LineStarted?.Invoke(CurrentSpeaker);
            bool doctor = CurrentSpeaker == "doctor";
            follow = doctor ? doctorHead : playerHead;
            ApplyStyle(doctor, thought, playerVoice);
            if (shake) shakeUntil = Time.unscaledTime + 0.6f;

            text.text = thought ? $"<i>({line})</i>" : line;
            text.maxVisibleCharacters = 0;
            text.ForceMeshUpdate();
            int total = text.textInfo.characterCount;
            FitBackground();
            if (bubble != null) bubble.alpha = 1f;
            popStart = Time.unscaledTime;

            for (int i = 1; i <= total; i++)
            {
                text.maxVisibleCharacters = i;
                char c = text.textInfo.characterInfo[i - 1].character;
                if (!char.IsWhiteSpace(c)) CharTyped?.Invoke();
                float wait = 1f / charsPerSecond;
                if (c == '.' || c == '。' || c == '…' || c == '?' || c == '!') wait += punctuationPause;
                yield return new WaitForSecondsRealtime(wait);
            }

            yield return new WaitForSecondsRealtime(baseHold + holdPerChar * total + extraPause);
            for (float t = 0; t < fadeTime && bubble != null; t += Time.unscaledDeltaTime)
            {
                bubble.alpha = 1f - t / fadeTime;
                yield return null;
            }
            if (bubble != null) bubble.alpha = 0f;
        }

        void ApplyStyle(bool doctor, bool thought, bool playerVoice)
        {
            bool lookLikePlayer = !doctor || playerVoice;
            if (text != null)
            {
                text.color = thought ? thoughtColor : lookLikePlayer ? playerColor : doctorColor;
                text.fontStyle = FontStyles.Normal;
            }
            if (bubbleBackground != null)
            {
                var c = lookLikePlayer ? playerBubble : doctorBubble;
                if (thought) c.a *= 0.4f;
                bubbleBackground.color = c;
                if (bubbleTail != null) foreach (var g in bubbleTail.GetComponentsInChildren<Image>(true)) g.color = c;
            }
        }

        /// <summary>The bubble background is sized to the fully laid-out line (it doesn't change while typing, so it doesn't jitter with the text).</summary>
        void FitBackground()
        {
            if (bubbleBackground == null || text == null) return;
            float maxW = text.rectTransform.rect.width;
            Vector2 pref = text.GetPreferredValues(text.text, maxW, 0f);
            var size = new Vector2(Mathf.Min(pref.x, maxW) + 48f, pref.y + 30f);
            size = new Vector2(Mathf.Ceil(size.x / 6f) * 6f, Mathf.Ceil(size.y / 6f) * 6f);
            bubbleBackground.rectTransform.sizeDelta = size;
            bubbleHalfHeight = size.y / 2f;
            bubbleHalfWidth = size.x / 2f;
        }

        float bubbleHalfHeight = 40f, bubbleHalfWidth = 300f;

        /// <summary>
        /// The bubble pops up just above the speaker's head (world → on-screen UI coordinates) with the tail pointing at the head; snapped to a 6 reference-pixel grid and kept on screen.
        /// </summary>
        void LateUpdate()
        {
            if (bubble == null || bubble.alpha <= 0f) return;
            var rt = (RectTransform)bubble.transform;
            Vector2 pos = rt.anchoredPosition;
            float headX = pos.x;
            if (bubbleTail != null) bubbleTail.gameObject.SetActive(ScreenAnchor == null);
            if (ScreenAnchor is Vector2 fixedPos)
            {
                pos = fixedPos;
                if (uiCanvas != null) pos.x = Mathf.Min(pos.x, uiCanvas.rect.width / 2f - bubbleHalfWidth - screenMargin);
                headX = pos.x;
            }
            else if (follow != null && worldCamera != null && uiCanvas != null)
            {
                Vector3 vp = worldCamera.WorldToViewportPoint(follow.position);
                var size = uiCanvas.rect.size;
                headX = (vp.x - 0.5f) * size.x;
                float headY = (vp.y - 0.5f) * size.y;
                pos = new Vector2(headX, headY + bubbleLift + TailHeight + bubbleHalfHeight);
                pos.x = Mathf.Clamp(pos.x, -size.x / 2f + bubbleHalfWidth + screenMargin, size.x / 2f - bubbleHalfWidth - screenMargin);
                pos.y = Mathf.Min(pos.y, size.y / 2f - bubbleHalfHeight - screenMargin);
            }
            if (Time.unscaledTime < shakeUntil) pos += new Vector2(UnityEngine.Random.Range(-1, 2), UnityEngine.Random.Range(-1, 2)) * 6f;
            rt.anchoredPosition = new Vector2(Mathf.Round(pos.x / 6f) * 6f, Mathf.Round(pos.y / 6f) * 6f);

            // Pop: pivot at the tail, scale from 70% to 100% (slight overshoot)
            float u = Mathf.Clamp01((Time.unscaledTime - popStart) / Mathf.Max(0.01f, popSeconds));
            float sc = u >= 1f ? 1f : Mathf.LerpUnclamped(0.7f, 1f, 1f + 2.2f * Mathf.Pow(u - 1f, 3) + 1.2f * Mathf.Pow(u - 1f, 2));
            rt.localScale = new Vector3(sc, sc, 1f);

            if (bubbleTail != null)
            {
                // The tail sits on the bubble's bottom edge and follows the speaker horizontally (it still points at the head when the screen edge pushes the bubble aside)
                float tx = Mathf.Clamp(headX - rt.anchoredPosition.x, -bubbleHalfWidth + 18f, bubbleHalfWidth - 18f);
                bubbleTail.rectTransform.anchoredPosition = new Vector2(Mathf.Round(tx / 6f) * 6f, -bubbleHalfHeight - TailHeight / 2f + 3f);
            }
        }

        const float TailHeight = 12f;
    }
}
