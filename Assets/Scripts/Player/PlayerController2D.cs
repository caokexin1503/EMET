using UnityEngine;

namespace EMET
{
    /// <summary>
    /// The protagonist: moves on the x axis only, Kinematic Rigidbody2D + MovePosition.
    /// About 2 units/s with 0.1 s acceleration; position snapped to the pixel grid; left/right bounds widen with the zoom level.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController2D : MonoBehaviour
    {
        public const int PixelsPerUnit = 16;

        [SerializeField] float speed = 2f;
        [SerializeField] float accelTime = 0.1f;
        [SerializeField, Range(0f, 1f)] float autoWalkSpeedFactor = 0.4f;
        [SerializeField] Animator animator;
        [Tooltip("The sprite sheet faces right (east); flipX when walking left.")]
        [SerializeField] SpriteRenderer spriteRenderer;

        [Header("Walkable range (set per zoom level by PixelZoomController)")]
        public float minX = -8f;
        public float maxX = 8f;
        /// <summary>Set by GlassWall during the out-of-control walk to the glass: later zoom-outs no longer pull the right bound back to the glass.</summary>
        public float? maxXOverride;
        float MaxX => maxXOverride ?? maxX;

        /// <summary>How long the protagonist has walked left continuously; drives the "reaction to A" distortion.</summary>
        public float LeftHoldTime { get; private set; }
        public int Facing { get; private set; } = 1;
        /// <summary>Current speed / normal speed (0–1), for footsteps.</summary>
        public float Speed01 => Mathf.Abs(velocity) / Mathf.Max(0.01f, speed);

        static readonly int ReadingHash = Animator.StringToHash("reading");

        void OnEnable() { LetterSystem.Opened += OnLetterOpened; LetterSystem.Closed += OnLetterClosed; }
        void OnDisable() { LetterSystem.Opened -= OnLetterOpened; LetterSystem.Closed -= OnLetterClosed; }
        void OnLetterOpened(int n) { if (animator != null) animator.SetBool(ReadingHash, true); }
        void OnLetterClosed(int n) { if (animator != null) animator.SetBool(ReadingHash, false); }

        Rigidbody2D body;
        float velocity, accelRef, logicalX;
        static readonly int SpeedHash = Animator.StringToHash("speed");

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.None;
            logicalX = body.position.x;
        }

        /// <summary>Turn to face x (for cutscenes such as the mirror).</summary>
        public void FaceTowards(float x)
        {
            Facing = x >= transform.position.x ? 1 : -1;
            if (spriteRenderer != null) spriteRenderer.flipX = Facing < 0;
        }

        /// <summary>Put the protagonist at x directly (debug, tests, cutscenes).</summary>
        public void Teleport(float x)
        {
            logicalX = Mathf.Clamp(x, minX, MaxX);
            velocity = 0f;
            var p = new Vector2(Mathf.Round(logicalX * PixelsPerUnit) / PixelsPerUnit, transform.position.y);
            transform.position = p;
            if (body != null) body.position = p;
        }

        void FixedUpdate()
        {
            var gate = InputGate.Instance;
            float input = 0f;
            float maxSpeed = speed;

            if (InputGate.State == InputGateState.AutoWalk)
            {
                input = 1f;
                maxSpeed = speed * autoWalkSpeedFactor;
            }
            else if (gate != null)
            {
                if (gate.Left) input -= 1f;
                if (gate.Right) input += 1f;
            }

            LeftHoldTime = input < 0f ? LeftHoldTime + Time.fixedDeltaTime : 0f;
            if (input != 0f) Facing = input > 0 ? 1 : -1;

            velocity = Mathf.SmoothDamp(velocity, input * maxSpeed, ref accelRef, accelTime, Mathf.Infinity, Time.fixedDeltaTime);
            logicalX = Mathf.Clamp(logicalX + velocity * Time.fixedDeltaTime, minX, MaxX);

            // Snap to the pixel grid before rendering, so bright edges don't shimmer while walking.
            float snapped = Mathf.Round(logicalX * PixelsPerUnit) / PixelsPerUnit;
            body.MovePosition(new Vector2(snapped, body.position.y));

            if (animator != null) animator.SetFloat(SpeedHash, Mathf.Abs(velocity) / speed);
            if (spriteRenderer != null) spriteRenderer.flipX = Facing < 0;
        }
    }
}
