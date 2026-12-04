using UnityEngine;

namespace EMET
{
    /// <summary>
    /// Ambient line pools (Technical Design · reactions to A / long idle):
    ///   Walking left continuously for more than 2 s → pool_dont_look_back. Always fires the first time in each phase, then a 90 s cooldown.
    ///   Input again after more than 20 s idle (doctor faded, starfield slowed) → pool_idle_return.
    /// Only slips in a line when no other dialogue is playing (PlayIfIdle); never interrupts timeline dialogue.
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

            // Pressing A: one continuous walk left counts once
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

            // First input after a long idle
            float idle = Observation.IdleTime;
            if (lastIdle > idleThreshold && idle < lastIdle) runner.PlayIfIdle(IdleReturnKnot);
            lastIdle = idle;
        }
    }
}
