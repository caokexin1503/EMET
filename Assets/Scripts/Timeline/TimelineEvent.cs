using System;
using UnityEngine;

namespace EMET
{
    public enum TimelineEventType
    {
        PhaseChange,    // intParam = GamePhase
        DeliverLetter,  // intParam = letter number 1–10
        StartDialogue,  // stringParam = Ink knot name
        MirrorState,    // intParam = 0–5
        ZoomStep,       // intParam = zoom multiplier 6…1
        DoctorMood,     // intParam = DoctorMood
        InputGate,      // intParam = InputGateState
        Music,          // stringParam = track, floatParam = fade-in duration
        ShowYearHint,   // top-left "how many years have passed" hint (Ink knot hint_year); afterwards YEAR stays beside the timer
    }

    /// <summary>One row of the timeline: trigger time + event type + parameters.</summary>
    [Serializable]
    public struct TimelineEvent
    {
        [Tooltip("Trigger time in real seconds (counted from the start of the Awake phase).")]
        public float time;
        public TimelineEventType type;
        public int intParam;
        public float floatParam;
        public string stringParam;
        [Tooltip("Designer note; not used by logic.")]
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
