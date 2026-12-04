using UnityEngine;

namespace EMET
{
    /// <summary>
    /// The "observation" value, 0–1: where the idealism theme lands in code. Tends toward 1 with input and toward 0.3 after a long idle.
    /// Drives starfield speed, doctor opacity and ambience volume.
    /// </summary>
    public class Observation : MonoBehaviour
    {
        public static float Value { get; private set; } = 1f;
        public static float IdleTime { get; private set; }

        [SerializeField] float idleThreshold = 20f;  // starts dropping after 20 s
        [SerializeField] float idleFloorAt = 60f;    // reaches the floor at 60 s
        [SerializeField] float floor = 0.3f;
        [SerializeField] float recoverSpeed = 2f;

        /// <summary>Call once on any input.</summary>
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
