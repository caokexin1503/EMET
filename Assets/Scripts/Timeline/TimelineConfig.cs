using System.Collections.Generic;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// The single source of truth for all 2D pacing. Designers change pacing only in this table; events are not scattered across scripts.
    /// </summary>
    [CreateAssetMenu(fileName = "TimelineConfig", menuName = "EMET/Timeline Config")]
    public class TimelineConfig : ScriptableObject
    {
        [Tooltip("Real second at which the protagonist wakes: Ship2D starts its clock here. Ship year = seconds played (1 second = 1 year).")]
        public float wakeTime = 60f;

        [Tooltip("Maximum time (s) an event may be queued while dialogue is busy, so overall pacing doesn't drift.")]
        public float maxQueueDelay = 60f;

        public List<TimelineEvent> events = new List<TimelineEvent>();

        public void SortByTime() => events.Sort((a, b) => a.time.CompareTo(b.time));

        public bool IsSorted()
        {
            for (int i = 1; i < events.Count; i++)
                if (events[i].time < events[i - 1].time) return false;
            return true;
        }

#if UNITY_EDITOR
        void OnValidate() { if (!IsSorted()) SortByTime(); }
#endif
    }
}
