using UnityEngine;

namespace EMET
{
    /// <summary>
    /// “观测值”0–1：唯心主题在程序里的落点。有输入时趋向 1，长时间不动时趋向 0.3。
    /// 驱动星空速度、博士不透明度和环境音量。
    /// </summary>
    public class Observation : MonoBehaviour
    {
        public static float Value { get; private set; } = 1f;
        public static float IdleTime { get; private set; }

        [SerializeField] float idleThreshold = 20f;  // 超过 20 秒开始下降
        [SerializeField] float idleFloorAt = 60f;    // 60 秒时降到底
        [SerializeField] float floor = 0.3f;
        [SerializeField] float recoverSpeed = 2f;

        /// <summary>任何输入调用一次。</summary>
        public static void NotifyInput() => IdleTime = 0f;

        void Update()
        {
            IdleTime += Time.unscaledDeltaTime;
            float target = IdleTime <= idleThreshold
                ? 1f
                : Mathf.Lerp(1f, floor, Mathf.InverseLerp(idleThreshold, idleFloorAt, IdleTime));
            Value = target > Value
                ? Mathf.MoveTowards(Value, target, recoverSpeed * Time.unscaledDeltaTime)
                : target;
        }
    }
}
