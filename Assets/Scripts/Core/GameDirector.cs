using System;
using System.Collections.Generic;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 2D 段主时钟。按 TimelineConfig 里的时间点向各子系统广播事件，子系统之间不直接调用。
    /// 用 unscaledDeltaTime 累加，不受 timeScale 影响；窗口失焦也继续走（runInBackground）。
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameDirector : MonoBehaviour
    {
        public static GameDirector Instance { get; private set; }

        [SerializeField] TimelineConfig config;
        [Tooltip("一帧最多计入多少现实秒。电脑休眠再唤醒时会有一帧几小时的间隔：按总纲推荐，从休眠前继续，不跳过剧情。")]
        [SerializeField] float maxFrameGap = 1f;

        // ---- 广播给子系统的事件（子系统只订阅，不互相调用）----
        public static event Action<GamePhase> PhaseChanged;
        public static event Action<int> LetterDelivered;
        public static event Action<string> DialogueRequested;
        public static event Action<int> MirrorStateChanged;
        public static event Action<int> ZoomStepRequested;
        public static event Action<DoctorMood> DoctorMoodChanged;
        public static event Action<InputGateState> InputGateRequested;
        public static event Action<string, float> MusicRequested;
        public static event Action YearHintRequested;

        /// <summary>对话系统在播放时置为 true；期间到点的事件排队。</summary>
        public static bool DialogueBusy { get; set; }

        public float Elapsed { get; private set; }
        /// <summary>飞船年 = 已游玩秒数（左上角计时与信件抬头一致）。</summary>
        public float ShipYear => Mathf.Max(0f, Elapsed);
        public GamePhase Phase { get; private set; } = GamePhase.Boot;
        public TimelineConfig Config => config;
        public int NextEventIndex => nextIndex;

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        [Tooltip("开发版时间倍率（×1 / ×10 / ×60）。正式版编译掉。")]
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

        /// <summary>从 Boot 结束后调用，开始走时间轴。</summary>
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

            // 对话进行中：对话、信件、年份提示排队，最多延迟 maxQueueDelay 秒后强制触发。
            // 状态型事件（阶段、镜子、缩放、博士情绪、输入门控、音乐）不等对话，到点就生效——
            // 比如第 5 分钟博士开场对话和“博士出现”在同一秒，博士要先出现再说话。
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
        /// <summary>调试：跳到指定时间，把之前的状态型事件（阶段/镜子/缩放/情绪/门控/音乐）补发一遍。</summary>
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
        [Header("调试快进（F 键，PhilC 2026-12-04）")]
        [Tooltip("快进跳过的对话、年份提示直接算作已经播过：不排队补播，正在播的对话也停掉。状态型事件和信件照常按顺序生效。")]
        public bool skipDialogueOnFastForward = true;
        [Tooltip("快进到 2D 结尾（最后一个事件 doubt_final 的时间）时，直接开始结尾：走进玻璃 → 碎裂 → 熄灯 → 黑屏 → 3D。")]
        public bool endOnFastForwardPastEnd = true;

        /// <summary>2D 段结尾的时间点：时间轴上最后一个事件。</summary>
        public float EndTime => config != null && config.events.Count > 0 ? config.events[config.events.Count - 1].time : float.PositiveInfinity;

        /// <summary>调试（F 键）：时间直接往前推 seconds 秒。</summary>
        public void DebugAdvance(float seconds)
        {
            if (config == null || !running) return;
            Elapsed += seconds;
            Debug.Log($"[GameDirector] fast-forward +{seconds:0}s → {TimelineEvent.FormatTime(Elapsed)}");
            if (skipDialogueOnFastForward)
            {
                // 已经排队的和这次跳过的：对话 / 年份提示丢掉（算播过），其余按顺序生效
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
