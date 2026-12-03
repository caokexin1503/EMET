using System;
using System.Collections.Generic;
using Ink.Runtime;
using UnityEngine;

namespace EMET
{
    public enum LetterStyle { SystemLog, ArchiveReport, Manuscript, Corrupted }

    /// <summary>
    /// 情报：DeliverLetter(n) → 左上角图标闪烁 + 提示音；按 E 打开全屏信件（世界不暂停），再按 E 关闭。
    /// 关闭时触发 letter_0N_reaction。未读的信一直挂着，图标显示数量。一封都不读，剧情照样推进。
    /// 信件正文用自己的 Story 实例读，不打断正在播放的对话。
    /// </summary>
    public class LetterSystem : MonoBehaviour
    {
        [SerializeField] GameObject icon;
        [Tooltip("按 LetterStyle 顺序：系统日志 / 档案报告 / 手写稿 / 乱码。场景里的面板，平时隐藏。")]
        [SerializeField] LetterView[] stylePanels = new LetterView[4];
        [SerializeField] TextAsset inkJson;   // 与 DialogueRunner 同一份 main.json

        readonly Queue<int> unread = new Queue<int>();
        LetterView open;
        int openNumber;
        Story story;

        public int UnreadCount => unread.Count;
        public int LettersRead { get; private set; }
        public bool IsOpen => open != null;

        public static event Action<int> Delivered;
        public static event Action<int> Opened;
        public static event Action<int> Closed;

        public static LetterStyle StyleFor(int n) =>
            n <= 3 ? LetterStyle.SystemLog : n <= 6 ? LetterStyle.ArchiveReport : n <= 9 ? LetterStyle.Manuscript : LetterStyle.Corrupted;

        public static string KnotFor(int n) => $"letter_{n:00}";
        public static string ReactionKnotFor(int n) => $"letter_{n:00}_reaction";

        void Awake()
        {
            if (inkJson != null) story = new Story(inkJson.text);
            foreach (var p in stylePanels) if (p != null) p.Hide();
            RefreshIcon();
        }

        void OnEnable()
        {
            GameDirector.LetterDelivered += Deliver;
            InputGate.StateChanged += OnGate;
        }

        void OnDisable()
        {
            GameDirector.LetterDelivered -= Deliver;
            InputGate.StateChanged -= OnGate;
        }

        public void Deliver(int n)
        {
            unread.Enqueue(n);
            Delivered?.Invoke(n);
            RefreshIcon();
        }

        /// <summary>由 Interactor 在按 E 时优先调用。返回 true 表示 E 已被信件消耗。</summary>
        public bool HandleInteract()
        {
            if (open != null) { Close(react: true); return true; }
            if (unread.Count == 0) return false;
            Open(unread.Dequeue());
            return true;
        }

        void Open(int n)
        {
            openNumber = n;
            var panel = stylePanels != null && stylePanels.Length > (int)StyleFor(n) ? stylePanels[(int)StyleFor(n)] : null;
            if (panel == null) { Debug.LogWarning($"[Letters] 缺少样式面板 {StyleFor(n)}"); return; }
            open = panel;
            float shipYear = GameDirector.Instance != null ? GameDirector.Instance.ShipYear : 0f;
            var s = story ?? (DialogueRunner.Instance != null ? DialogueRunner.Instance.Story : null);
            open.Show(n, Mathf.FloorToInt(shipYear), s);
            Opened?.Invoke(n);
            RefreshIcon();
        }

        void Close(bool react)
        {
            if (open == null) return;
            open.Hide();
            open = null;
            LettersRead++;
            DialogueRunner.Instance?.SetVar("letters_read", LettersRead);
            Closed?.Invoke(openNumber);
            if (react) DialogueRunner.Instance?.Play(ReactionKnotFor(openNumber));
            RefreshIcon();
        }

        /// <summary>走向玻璃时信件不再能读：开着的直接收起（不触发反应），图标随 E 一起淡出。</summary>
        void OnGate(InputGateState s)
        {
            if (s == InputGateState.AutoWalk || s == InputGateState.None) Close(react: false);
        }

        void Update()
        {
            if (icon == null || unread.Count == 0) return;
            if (InputGate.State == InputGateState.AutoWalk && icon.TryGetComponent(out CanvasGroup g)) g.alpha = EmetFade.Alpha;
        }

        void RefreshIcon()
        {
            if (icon == null) return;
            icon.SetActive(unread.Count > 0);
            if (icon.TryGetComponent(out UI.LetterIcon li)) li.SetCount(unread.Count);
        }
    }
}
