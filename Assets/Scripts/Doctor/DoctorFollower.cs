using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 博士：跟在主角身后约 1.5 单位，SmoothDamp 平滑跟随。
    /// 主角调头时从一侧绕到另一侧（经过时稍微下沉/后移，不穿过主角）。
    /// 不透明度由 DoctorMood 与观测值共同决定。
    /// 按 E 和他说话（doctor_talk）；Ink tag #flicker 让他闪一阵，#doctor_vanish 按像素块溶解后不再出现。
    /// </summary>
    public class DoctorFollower : MonoBehaviour, IInteractable
    {
        public const string TalkKnot = "doctor_talk";
        [SerializeField] Transform promptAnchor;
        [SerializeField] float vanishSeconds = 4f;
        [SerializeField] float flickerBurstSeconds = 1.6f;

        [SerializeField] PlayerController2D player;
        [SerializeField] float followDistance = 1.5f;
        [SerializeField] float smoothTime = 0.45f;
        [SerializeField] SpriteRenderer spriteRenderer;
        [SerializeField] Animator animator;
        [Tooltip("博士按 smoothTime 跟随时的参考速度（单位/秒），用于 Animator 的 speed 参数。")]
        [SerializeField] float walkSpeed = 2f;

        public DoctorMood Mood { get; private set; } = DoctorMood.Gentle;

        float velX;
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

        /// <summary>博士只在阶段三（第 5 分钟凭空出现）到阶段五之间存在。</summary>
        void OnPhase(GamePhase p)
        {
            bool present = p >= GamePhase.Doctor && p <= GamePhase.Doubt && dissolve < 1f;
            if (spriteRenderer != null) spriteRenderer.enabled = present;
            foreach (var c in GetComponents<Collider2D>()) c.enabled = present;
            if (present && player != null && !wasPresent)
            {
                var pos = transform.position;
                pos.x = player.transform.position.x - player.Facing * followDistance;
                transform.position = pos;
                velX = 0f;
            }
            wasPresent = present;
        }

        bool wasPresent;
        void OnMood(DoctorMood m) => Mood = m;

        void LateUpdate()
        {
            if (player == null) return;
            float targetX = player.transform.position.x - player.Facing * followDistance;
            var p = transform.position;
            p.x = Mathf.SmoothDamp(p.x, targetX, ref velX, smoothTime);
            transform.position = p;

            if (animator != null)
            {
                animator.SetFloat(SpeedHash, Mathf.Abs(velX) / walkSpeed);
                var d = DialogueRunner.Instance;
                animator.SetBool(TalkingHash, d != null && GameDirector.DialogueBusy && d.CurrentSpeaker == "doctor");
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = velX < -0.05f || (Mathf.Abs(velX) < 0.05f && player.transform.position.x < p.x);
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
