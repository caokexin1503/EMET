using UnityEngine;

namespace EMET
{
    /// <summary>
    /// The doctor: stands at a fixed spot on the left of the room (standX), does not follow the protagonist, only turns to face him (PhilC 2026-12-04).
    /// Opacity is set by both DoctorMood and the observation value.
    /// Talk to him with E (doctor_talk); Ink tag #flicker makes him flicker for a while, #doctor_vanish dissolves him in pixel blocks and he never returns.
    /// </summary>
    public class DoctorFollower : MonoBehaviour, IInteractable
    {
        public const string TalkKnot = "doctor_talk";
        [SerializeField] Transform promptAnchor;
        [SerializeField] float vanishSeconds = 4f;
        [SerializeField] float flickerBurstSeconds = 1.6f;

        [SerializeField] PlayerController2D player;
        [Tooltip("Where the doctor stands (world x): left of center, in front of the bookshelf.")]
        [SerializeField] float standX = -7.5f;
        [SerializeField] SpriteRenderer spriteRenderer;
        [SerializeField] Animator animator;

        public DoctorMood Mood { get; private set; } = DoctorMood.Gentle;

        static readonly int OpacityId = Shader.PropertyToID("_Opacity");
        static readonly int FlickerId = Shader.PropertyToID("_Flicker");
        static readonly int DissolveId = Shader.PropertyToID("_Dissolve");
        float flickerBurstUntil, dissolve;
        bool vanishing;

        public bool Present => wasPresent && !vanishing;
        public Transform PromptAnchor => promptAnchor != null ? promptAnchor : transform;
        public bool CanInteract => Present && InputGate.State == InputGateState.Full && !GameDirector.DialogueBusy;
        public void Interact() => DialogueRunner.Instance?.Play(TalkKnot);

        void OnTag(string tag)
        {
            if (!Present) return;
            if (tag == "flicker") flickerBurstUntil = Time.unscaledTime + flickerBurstSeconds;
            else if (tag == "doctor_vanish") vanishing = true;
        }
        MaterialPropertyBlock block;

        void OnEnable() { GameDirector.DoctorMoodChanged += OnMood; GameDirector.PhaseChanged += OnPhase; DialogueRunner.TagRaised += OnTag; }
        void OnDisable() { GameDirector.DoctorMoodChanged -= OnMood; GameDirector.PhaseChanged -= OnPhase; DialogueRunner.TagRaised -= OnTag; }

        static readonly int SpeedHash = Animator.StringToHash("speed");
        static readonly int TalkingHash = Animator.StringToHash("talking");

        void Start() => OnPhase(GameDirector.Instance != null ? GameDirector.Instance.Phase : GamePhase.Boot);

        /// <summary>The doctor only exists from Phase 3 (appearing out of nowhere at minute 5) through Phase 5.</summary>
        void OnPhase(GamePhase p)
        {
            bool present = p >= GamePhase.Doctor && p <= GamePhase.Doubt && dissolve < 1f;
            if (spriteRenderer != null) spriteRenderer.enabled = present;
            foreach (var c in GetComponents<Collider2D>()) c.enabled = present;
            if (present && !wasPresent)
            {
                var pos = transform.position;
                pos.x = standX;
                transform.position = pos;
                if (TryGetComponent(out Rigidbody2D body)) body.position = pos;   // otherwise physics pulls him back
            }
            wasPresent = present;
        }

        bool wasPresent;
        void OnMood(DoctorMood m) => Mood = m;

        void LateUpdate()
        {
            var p = transform.position;
            if (animator != null)
            {
                animator.SetFloat(SpeedHash, 0f);
                var d = DialogueRunner.Instance;
                animator.SetBool(TalkingHash, d != null && GameDirector.DialogueBusy && d.CurrentSpeaker == "doctor");
            }

            if (spriteRenderer != null)
            {
                // Face the protagonist
                spriteRenderer.flipX = player != null && player.transform.position.x < p.x;
                block ??= new MaterialPropertyBlock();
                spriteRenderer.GetPropertyBlock(block);
                if (vanishing && dissolve < 1f)
                {
                    dissolve = Mathf.MoveTowards(dissolve, 1f, Time.unscaledDeltaTime / Mathf.Max(0.1f, vanishSeconds));
                    if (dissolve >= 1f) { spriteRenderer.enabled = false; foreach (var c in GetComponents<Collider2D>()) c.enabled = false; }
                }
                float flicker = Time.unscaledTime < flickerBurstUntil ? 1f : MoodFlicker(Mood);
                if (vanishing) flicker = Mathf.Max(flicker, 0.6f);
                block.SetFloat(OpacityId, Observation.Value);
                block.SetFloat(FlickerId, flicker);
                block.SetFloat(DissolveId, dissolve);
                spriteRenderer.SetPropertyBlock(block);
            }
        }

        static float MoodFlicker(DoctorMood m) => m switch
        {
            DoctorMood.Gentle => 0f,
            DoctorMood.Sermon => 0.1f,
            DoctorMood.Fanatic => 0.3f,
            _ => 0.6f,
        };
    }
}
