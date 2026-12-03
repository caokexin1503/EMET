using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 零散台词池（技术总纲·按 A 的反应 / 长时间不动）：
    ///   向左连续走超过 2 秒 → pool_dont_look_back。每个阶段第一次必定触发，之后冷却 90 秒。
    ///   不动超过 20 秒（博士变淡、星空变慢）后又有输入 → pool_idle_return。
    /// 只在没有别的对话时插一句（PlayIfIdle），从不打断时间轴上的对话。
    /// </summary>
    public class AmbientLines : MonoBehaviour
    {
        public const string DontLookBackKnot = "pool_dont_look_back";
        public const string IdleReturnKnot = "pool_idle_return";

        [SerializeField] PlayerController2D player;
        [SerializeField] float leftHoldThreshold = 2f;
        [SerializeField] float lookBackCooldown = 90f;
        [SerializeField] float idleThreshold = 20f;

        float lastLookBack = float.NegativeInfinity;
        bool lookBackFiredThisPhase;
        bool leftArmed = true;
        float lastIdle;

        void OnEnable() => GameDirector.PhaseChanged += OnPhase;
        void OnDisable() => GameDirector.PhaseChanged -= OnPhase;
        void OnPhase(GamePhase p) => lookBackFiredThisPhase = false;

        void Update()
        {
            var runner = DialogueRunner.Instance;
            if (runner == null || InputGate.State != InputGateState.Full) { lastIdle = 0f; return; }
            var gd = GameDirector.Instance;
            if (gd == null || gd.Phase < GamePhase.Awake || gd.Phase > GamePhase.Doubt) return;

            // 按 A：一次持续的向左只算一次
            float hold = player != null ? player.LeftHoldTime : 0f;
            if (hold <= 0f) leftArmed = true;
            if (leftArmed && hold > leftHoldThreshold)
            {
                bool cooled = Time.unscaledTime - lastLookBack >= lookBackCooldown;
                if ((!lookBackFiredThisPhase || cooled) && runner.PlayIfIdle(DontLookBackKnot))
                {
                    lastLookBack = Time.unscaledTime;
                    lookBackFiredThisPhase = true;
                }
                leftArmed = false;
            }

            // 长时间不动之后的第一次输入
            float idle = Observation.IdleTime;
            if (lastIdle > idleThreshold && idle < lastIdle) runner.PlayIfIdle(IdleReturnKnot);
            lastIdle = idle;
        }
    }
}
