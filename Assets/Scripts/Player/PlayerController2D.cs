using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 主角：只在 x 轴移动，Kinematic Rigidbody2D + MovePosition。
    /// 约 2 单位/秒，0.1 秒加速；位置对齐像素网格；左右边界随缩放档位放宽。
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController2D : MonoBehaviour
    {
        public const int PixelsPerUnit = 16;

        [SerializeField] float speed = 2f;
        [SerializeField] float accelTime = 0.1f;
        [SerializeField, Range(0f, 1f)] float autoWalkSpeedFactor = 0.4f;
        [SerializeField] Animator animator;
        [Tooltip("精灵表朝右（east），向左走时 flipX。")]
        [SerializeField] SpriteRenderer spriteRenderer;

        [Header("可走范围（随缩放档位由 PixelZoomController 设置）")]
        public float minX = -8f;
        public float maxX = 8f;
        /// <summary>失控走向玻璃时由 GlassWall 设置：之后的拉远不再把右边界收回到玻璃前。</summary>
        public float? maxXOverride;
        float MaxX => maxXOverride ?? maxX;

        /// <summary>向左连续行走的时长，驱动“按 A 的反应”失真。</summary>
        public float LeftHoldTime { get; private set; }
        public int Facing { get; private set; } = 1;
        /// <summary>当前速度 / 正常速度（0–1），脚步声用。</summary>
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

        /// <summary>转身面向 x（照镜子等过场用）。</summary>
        public void FaceTowards(float x)
        {
            Facing = x >= transform.position.x ? 1 : -1;
            if (spriteRenderer != null) spriteRenderer.flipX = Facing < 0;
        }

        /// <summary>直接把主角放到 x（调试、测试、过场用）。</summary>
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

            // 渲染前对齐像素网格，防止行走时亮边抖动。
            float snapped = Mathf.Round(logicalX * PixelsPerUnit) / PixelsPerUnit;
            body.MovePosition(new Vector2(snapped, body.position.y));

            if (animator != null) animator.SetFloat(SpeedHash, Mathf.Abs(velocity) / speed);
            if (spriteRenderer != null) spriteRenderer.flipX = Facing < 0;
        }
    }
}
