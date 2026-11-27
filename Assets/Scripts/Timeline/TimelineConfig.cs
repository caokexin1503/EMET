using System.Collections.Generic;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 全部 2D 段节奏的唯一来源。策划调节奏只改这张表，事件不散落在各脚本里。
    /// </summary>
    [CreateAssetMenu(fileName = "TimelineConfig", menuName = "EMET/Timeline Config")]
    public class TimelineConfig : ScriptableObject
    {
        [Tooltip("主角苏醒的现实秒数，用于 shipYear = elapsed - wakeTime（1 秒 = 1 年）。")]
        public float wakeTime = 60f;

        [Tooltip("对话占用时事件最多排队多久（秒），避免整体节奏漂移。")]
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
