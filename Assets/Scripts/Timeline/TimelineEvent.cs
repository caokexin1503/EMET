using System;
using UnityEngine;

namespace EMET
{
    public enum TimelineEventType
    {
        PhaseChange,    // intParam = GamePhase
        DeliverLetter,  // intParam = 信件编号 1–10
        StartDialogue,  // stringParam = Ink knot 名称
        MirrorState,    // intParam = 0–5
        ZoomStep,       // intParam = 缩放倍数 6…1
        DoctorMood,     // intParam = DoctorMood
        InputGate,      // intParam = InputGateState
        Music,          // stringParam = 曲目, floatParam = 淡入时长
        ShowYearHint,   // 左上角提示"过了多少年"（Ink knot hint_year），此后计时旁常驻 YEAR
    }

    /// <summary>时间轴上的一行：触发时间 + 事件类型 + 参数。</summary>
    [Serializable]
    public struct TimelineEvent
    {
        [Tooltip("触发时间，现实秒（从 Awake 阶段开始计）。")]
        public float time;
        public TimelineEventType type;
        public int intParam;
        public float floatParam;
        public string stringParam;
        [Tooltip("策划备注，不参与逻辑。")]
        public string note;

        public override string ToString() =>
            $"[{FormatTime(time)}] {type} int={intParam} float={floatParam} str={stringParam}";

        public static string FormatTime(float seconds)
        {
            var t = TimeSpan.FromSeconds(seconds);
            return $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}";
        }
    }
}
