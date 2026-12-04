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
    /// 播放 Ink knot。打字机约 30 字/秒，句号和省略号后自动停顿；
    /// 不需按键翻页：每句停留 1.5 秒 + 每字 0.05 秒后淡出。E 不被对话占用。
    /// 气泡从说话人头顶旁边弹出（PhilC 2026-12-04：贴着人物，不出博士头像），渲染在 UI 层，不随拉远变小；
    /// 底下有一个小尖角指向说话人；主角和博士两种样式。
    /// Ink tag（见 main.ink）：
    ///   #speaker:player|doctor  #mood:gentle|sermon|fanatic|gloomy  #pause:1.5  #shake
    ///   #flicker  #voice:player（博士用主角的样式说话）  #thought（主角心里话：斜体、括号、偏暗）
    ///   #doctor_vanish  #show_year —— 后几个由 DoctorFollower / PlaytimeHUD 监听 TagRaised 处理。
    /// </summary>
    public class DialogueRunner : MonoBehaviour
    {
        public static DialogueRunner Instance { get; private set; }

        [SerializeField] TextAsset inkJson;     // main.ink 编译出的 JSON
        [SerializeField] TMP_Text text;
        [SerializeField] CanvasGroup bubble;
        [SerializeField] float charsPerSecond = 30f;
        [SerializeField] float baseHold = 1.5f;
        [SerializeField] float holdPerChar = 0.05f;
        [SerializeField] float punctuationPause = 0.35f;
        [SerializeField] float fadeTime = 0.4f;

        [Header("气泡跟随（可空：不设就固定在屏幕上方）")]
        [SerializeField] Camera worldCamera;
        [SerializeField] RectTransform uiCanvas;
        [SerializeField] Transform playerHead;
        [SerializeField] Transform doctorHead;
        [SerializeField] Image bubbleBackground;
        [SerializeField] float bubbleLift = 18f;      // 头顶再往上多少参考像素
        [SerializeField] float screenMargin = 24f;
        [SerializeField] Image bubbleTail;            // 气泡下方指向说话人的小尖角（可空）
        [SerializeField] float popSeconds = 0.14f;    // 弹出：从 70% 放大到 100%

        [Header("样式")]
        [SerializeField] Color playerColor = new Color32(0xF4, 0xF1, 0xE6, 0xFF);   // Paper White
        [SerializeField] Color doctorColor = new Color32(0xE8, 0xC1, 0x7A, 0xFF);   // 暖琥珀
        [SerializeField] Color thoughtColor = new Color32(0x9A, 0x9A, 0x96, 0xFF);  // Dust
        [SerializeField] Color playerBubble = new Color(0.05f, 0.05f, 0.09f, 0.82f);
        [SerializeField] Color doctorBubble = new Color(0.12f, 0.08f, 0.04f, 0.82f);

        public Story Story { get; private set; }
        public string CurrentSpeaker { get; private set; }
        public bool IsPlaying => running != null;
        public static event Action<string> LineStarted;   // speaker
        public static event Action<string> KnotFinished;  // knot
        public static event Action<string> TagRaised;     // 每行的每个 tag，原样（如 "show_year"、"flicker"）
        public static event Action CharTyped;

        readonly Queue<string> queue = new Queue<string>();
        Coroutine running;
        Transform follow;
        float shakeUntil;
        float popStart = -99f;

        /// <summary>
        /// 不跟人物、固定在屏幕某处（UI 参考像素，相对屏幕中心）；null = 跟着说话人。
        /// 照镜子特写打开时，独白放在镜子旁边，不被特写挡住。
        /// </summary>
        public Vector2? ScreenAnchor { get; set; }

        void Awake()
        {
            Instance = this;
            if (bubble != null) bubble.transform.SetAsLastSibling();   // 盖在信件、镜子特写上面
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

        /// <summary>调试快进用：清空队列、停掉正在播的这句，气泡收起（不触发 KnotFinished）。</summary>
        public void StopAll()
        {
            queue.Clear();
            if (running != null) { StopCoroutine(running); running = null; }
            GameDirector.DialogueBusy = false;
            if (bubble != null) bubble.alpha = 0f;
        }

        /// <summary>台词池用：有对话在播或在排队就不插嘴，直接放弃。返回是否播放了。</summary>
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
                if (!HasKnot(knot)) { Debug.LogWarning($"[Dialogue] 缺少 knot: {knot}"); continue; }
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
            // "..." 这样的沉默行也显示：气泡里只有省略号，比空白更像停顿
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

        /// <summary>气泡底板按整句排版后的大小撑开（打字过程中不再变，避免底板跟着字一抖一抖）。</summary>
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
        /// 气泡贴着说话人的头顶弹出（世界坐标 → 屏幕上的 UI 坐标），尖角指着头；对齐 6 参考像素的网格，并留在屏幕内。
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

            // 弹出：轴心放在尖角处，从 70% 放大到 100%（略微回弹）
            float u = Mathf.Clamp01((Time.unscaledTime - popStart) / Mathf.Max(0.01f, popSeconds));
            float sc = u >= 1f ? 1f : Mathf.LerpUnclamped(0.7f, 1f, 1f + 2.2f * Mathf.Pow(u - 1f, 3) + 1.2f * Mathf.Pow(u - 1f, 2));
            rt.localScale = new Vector3(sc, sc, 1f);

            if (bubbleTail != null)
            {
                // 尖角在气泡底边，水平位置跟着说话人（气泡被屏幕边缘推开时尖角仍指向头）
                float tx = Mathf.Clamp(headX - rt.anchoredPosition.x, -bubbleHalfWidth + 18f, bubbleHalfWidth - 18f);
                bubbleTail.rectTransform.anchoredPosition = new Vector2(Mathf.Round(tx / 6f) * 6f, -bubbleHalfHeight - TailHeight / 2f + 3f);
            }
        }

        const float TailHeight = 12f;
    }
}
