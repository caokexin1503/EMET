using System;
using System.Collections;
using System.Collections.Generic;
using Ink.Runtime;
using TMPro;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 播放 Ink knot。打字机约 30 字/秒，句号和省略号后自动停顿；
    /// 不需按键翻页：每句停留 1.5 秒 + 每字 0.05 秒后淡出。E 不被对话占用。
    /// Ink tag：#speaker:doctor #mood:sermon #pause:1.5 #shake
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

        public Story Story { get; private set; }
        public string CurrentSpeaker { get; private set; }
        public static event Action<string> LineStarted;   // speaker
        public static event Action<string> KnotFinished;  // knot
        public static event Action<string> TagRaised;     // 每行的每个 tag，原样（如 "show_year"、"flicker"）

        readonly Queue<string> queue = new Queue<string>();
        Coroutine running;

        void Awake()
        {
            Instance = this;
            if (inkJson != null) Story = new Story(inkJson.text);
            if (bubble != null) bubble.alpha = 0f;
        }

        void OnEnable()
        {
            GameDirector.DialogueRequested += Play;
            GameDirector.PhaseChanged += p => SetVar("phase", (int)p);
            GameDirector.MirrorStateChanged += s => SetVar("mirror_state", s);
        }

        void OnDisable() => GameDirector.DialogueRequested -= Play;
        void OnDestroy() { if (Instance == this) Instance = null; }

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
                    yield return PlayLine(line, Story.currentTags);
                }
                KnotFinished?.Invoke(knot);
            }
            GameDirector.DialogueBusy = false;
            running = null;
        }

        IEnumerator PlayLine(string line, List<string> tags)
        {
            float extraPause = 0f;
            foreach (var tag in tags)
            {
                TagRaised?.Invoke(tag.Trim());
                var kv = tag.Split(':');
                switch (kv[0].Trim())
                {
                    case "speaker": CurrentSpeaker = kv.Length > 1 ? kv[1].Trim() : null; break;
                    case "pause": if (kv.Length > 1) float.TryParse(kv[1], out extraPause); break;
                    // "mood" / "shake" 由表现层监听 LineStarted 后读取 Story.currentTags 处理。
                }
            }
            if (string.IsNullOrEmpty(line)) { yield return new WaitForSecondsRealtime(extraPause); yield break; }

            LineStarted?.Invoke(CurrentSpeaker);
            text.text = line;
            text.maxVisibleCharacters = 0;
            text.ForceMeshUpdate();
            int total = text.textInfo.characterCount;
            if (bubble != null) bubble.alpha = 1f;

            for (int i = 1; i <= total; i++)
            {
                text.maxVisibleCharacters = i;
                char c = text.textInfo.characterInfo[i - 1].character;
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
    }
}
