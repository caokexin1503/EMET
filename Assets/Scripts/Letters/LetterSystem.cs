using System;
using System.Collections.Generic;
using Ink.Runtime;
using UnityEngine;

namespace EMET
{
    public enum LetterStyle { SystemLog, ArchiveReport, Manuscript, Corrupted }

    /// <summary>
    /// Letters: DeliverLetter(n) → the top-left icon blinks + a chime; E opens the full-screen letter (the world doesn't pause), E again closes it.
    /// Closing fires letter_0N_reaction. Unread letters wait, with the count on the icon. If none are read, the story still moves on.
    /// Letter bodies are read with a separate Story instance so they never interrupt dialogue that is playing.
    /// </summary>
    public class LetterSystem : MonoBehaviour
    {
        [SerializeField] GameObject icon;
        [Tooltip("In LetterStyle order: system log / archive report / manuscript / garbled. Panels in the scene, hidden by default.")]
        [SerializeField] LetterView[] stylePanels = new LetterView[4];
        [SerializeField] TextAsset inkJson;   // the same main.json as DialogueRunner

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

        /// <summary>Called first by Interactor when E is pressed. Returns true if the letter consumed the E.</summary>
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
            if (panel == null) { Debug.LogWarning($"[Letters] Missing style panel {StyleFor(n)}"); return; }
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

        /// <summary>Letters can no longer be read during the walk to the glass: an open one closes (without a reaction), and the icon fades with the E.</summary>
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
