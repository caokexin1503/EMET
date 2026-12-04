using System;
using System.Collections.Generic;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// Master clock for the 2D section. Broadcasts events to subsystems at the times in TimelineConfig; subsystems never call each other directly.
    /// Accumulates unscaledDeltaTime, so it ignores timeScale; it keeps running when the window loses focus (runInBackground).
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameDirector : MonoBehaviour
    {
        public static GameDirector Instance { get; private set; }

        [SerializeField] TimelineConfig config;
        [Tooltip("Maximum real seconds counted per frame. When the computer wakes from sleep one frame can span hours: as the design doc recommends, resume from before sleep without skipping story.")]
        [SerializeField] float maxFrameGap = 1f;

        // ---- Events broadcast to subsystems (subsystems only subscribe, never call each other) ----
        public static event Action<GamePhase> PhaseChanged;
        public static event Action<int> LetterDelivered;
        public static event Action<string> DialogueRequested;
        public static event Action<int> MirrorStateChanged;
        public static event Action<int> ZoomStepRequested;
        public static event Action<DoctorMood> DoctorMoodChanged;
        public static event Action<InputGateState> InputGateRequested;
        public static event Action<string, float> MusicRequested;
        public static event Action YearHintRequested;

        /// <summary>Set to true by the dialogue system while it is playing; events that come due meanwhile are queued.</summary>
        public static bool DialogueBusy { get; set; }

        public float Elapsed { get; private set; }
        /// <summary>Ship year = seconds played (matches the top-left timer and the letter headers).</summary>
        public float ShipYear => Mathf.Max(0f, Elapsed);
        public GamePhase Phase { get; private set; } = GamePhase.Boot;
        public TimelineConfig Config => config;
        public int NextEventIndex => nextIndex;

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        [Tooltip("Dev-build time multiplier (×1 / ×10 / ×60). Compiled out of release builds.")]
        public float timeMultiplier = 1f;
#endif

        int nextIndex;
        readonly Queue<(TimelineEvent evt, float dueAt)> pending = new Queue<(TimelineEvent, float)>();
        bool running;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Application.runInBackground = true;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Called after Boot finishes; starts running the timeline.</summary>
        public void Begin(float startAt = 0f)
        {
            Elapsed = startAt;
            nextIndex = 0;
            pending.Clear();
            running = true;
            SetPhase(GamePhase.Awake);
            SkipEventsBefore(startAt);
        }

        void Update()
        {
            if (!running || config == null) return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, maxFrameGap);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            dt *= timeMultiplier;
#endif
            Elapsed += dt;

            var events = config.events;
            while (nextIndex < events.Count && events[nextIndex].time <= Elapsed)
            {
                // queue deadline counts from when it is enqueued, so a debug fast-forward doesn't force every skipped
                // dialogue to fire at once
                pending.Enqueue((events[nextIndex], Mathf.Max(events[nextIndex].time, Elapsed) + config.maxQueueDelay));
                nextIndex++;
            }

            // While dialogue is playing: dialogue, letters and year hints are queued and forced after at most maxQueueDelay seconds.
            // State events (phase, mirror, zoom, doctor mood, input gate, music) do not wait for dialogue and take effect on time.
            // For example, at minute 5 the doctor's opening dialogue and "doctor appears" share a second; he must appear before he speaks.
            int n = pending.Count;
            bool blocked = false;
            for (int i = 0; i < n; i++)
            {
                var item = pending.Dequeue();
                bool waits = item.evt.type == TimelineEventType.StartDialogue || item.evt.type == TimelineEventType.DeliverLetter
                          || item.evt.type == TimelineEventType.ShowYearHint;
                if (waits && (blocked || (DialogueBusy && Elapsed < item.dueAt))) { blocked = true; pending.Enqueue(item); continue; }
                Dispatch(item.evt);
            }
        }

        public void SetPhase(GamePhase phase)
        {
            if (Phase == phase) return;
            Phase = phase;
            Debug.Log($"[GameDirector] {TimelineEvent.FormatTime(Elapsed)} Phase → {phase}");
            PhaseChanged?.Invoke(phase);
        }

        public void Dispatch(TimelineEvent e)
        {
            Debug.Log($"[GameDirector] dispatch {e}");
            switch (e.type)
            {
                case TimelineEventType.PhaseChange: SetPhase((GamePhase)e.intParam); break;
                case TimelineEventType.DeliverLetter: LetterDelivered?.Invoke(e.intParam); break;
                case TimelineEventType.StartDialogue: DialogueRequested?.Invoke(e.stringParam); break;
                case TimelineEventType.MirrorState: MirrorStateChanged?.Invoke(e.intParam); break;
                case TimelineEventType.ZoomStep: ZoomStepRequested?.Invoke(e.intParam); break;
                case TimelineEventType.DoctorMood: DoctorMoodChanged?.Invoke((DoctorMood)e.intParam); break;
                case TimelineEventType.InputGate: InputGateRequested?.Invoke((InputGateState)e.intParam); break;
                case TimelineEventType.Music: MusicRequested?.Invoke(e.stringParam, e.floatParam); break;
                case TimelineEventType.ShowYearHint: YearHintRequested?.Invoke(); break;
            }
        }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        /// <summary>Debug: jump to a given time and re-send earlier state events (phase/mirror/zoom/mood/gate/music).</summary>
        public void DebugJumpTo(float seconds)
        {
            if (config == null) return;
            if (!running) Begin(0f);
            pending.Clear();
            Elapsed = seconds;
            SkipEventsBefore(seconds);
        }
#endif

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        [Header("Debug fast-forward (F key, PhilC 2026-12-04)")]
        [Tooltip("Dialogue and year hints skipped by fast-forward count as already played: they are not queued for later, and any playing dialogue stops. State events and letters still take effect in order.")]
        public bool skipDialogueOnFastForward = true;
        [Tooltip("When fast-forwarding reaches the end of the 2D section (the time of the last event, doubt_final), start the ending directly: walk into the glass → shatter → lights out → black → 3D.")]
        public bool endOnFastForwardPastEnd = true;

        /// <summary>Time of the end of the 2D section: the last event on the timeline.</summary>
        public float EndTime => config != null && config.events.Count > 0 ? config.events[config.events.Count - 1].time : float.PositiveInfinity;

        /// <summary>Debug (F key): push time forward by seconds.</summary>
        public void DebugAdvance(float seconds)
        {
            if (config == null || !running) return;
            Elapsed += seconds;
            Debug.Log($"[GameDirector] fast-forward +{seconds:0}s → {TimelineEvent.FormatTime(Elapsed)}");
            if (skipDialogueOnFastForward)
            {
                // Already queued plus skipped now: dialogue / year hints are dropped (count as played), everything else takes effect in order
                DialogueRunner.Instance?.StopAll();
                while (pending.Count > 0)
                {
                    var e = pending.Dequeue().evt;
                    if (!IsSkippable(e)) Dispatch(e);
                }
                var events = config.events;
                while (nextIndex < events.Count && events[nextIndex].time <= Elapsed)
                {
                    var e = events[nextIndex++];
                    if (!IsSkippable(e)) Dispatch(e);
                }
            }
            if (endOnFastForwardPastEnd && Elapsed >= EndTime && !endingForced)
            {
                endingForced = true;
                Debug.Log("[GameDirector] fast-forward reached the end of 2D → ending");
                FindFirstObjectByType<GlassWall>()?.ForceEnding();
            }
        }

        bool endingForced;
        static bool IsSkippable(TimelineEvent e) =>
            e.type == TimelineEventType.StartDialogue || e.type == TimelineEventType.ShowYearHint;
#endif

        void SkipEventsBefore(float t)
        {
            var latest = new Dictionary<TimelineEventType, TimelineEvent>();
            nextIndex = 0;
            while (nextIndex < config.events.Count && config.events[nextIndex].time < t)
            {
                var e = config.events[nextIndex++];
                if (e.type != TimelineEventType.DeliverLetter && e.type != TimelineEventType.StartDialogue && e.type != TimelineEventType.ShowYearHint)
                    latest[e.type] = e;
            }
            foreach (var e in latest.Values) Dispatch(e);
        }
    }
}
