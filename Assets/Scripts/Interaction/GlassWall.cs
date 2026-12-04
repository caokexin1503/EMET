using System;
using System.Collections;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 玻璃：平时按 E 播放凝视独白；阶段五疑虑对话最后一句结束后 → AutoWalk + EmetFade，
    /// 主角到达玻璃后每走一个像素推进一帧裂纹，最后一帧碎裂（碎片飞散）→ 屋里的灯闪两下熄灭 → 画面慢慢拖到很暗
    /// → 黑屏 10 秒 → Field3D_StyleB（PhilC 2026-12-04）。
    /// </summary>
    public class GlassWall : MonoBehaviour, IInteractable
    {
        public const string DoubtFinalKnot = "doubt_final";
        public const string GazeKnot = "glass_gaze";

        [SerializeField] Transform promptAnchor;
        [SerializeField] PlayerController2D player;
        [SerializeField] SpriteRenderer crackRenderer;
        [SerializeField] Sprite[] crackFrames = new Sprite[6];
        [SerializeField] float contactX = 8f;  // 玻璃表面的 x
        [Header("碎裂")]
        [SerializeField] Sprite[] shardSprites = new Sprite[0];
        [SerializeField] int shardCount = 28;
        [SerializeField] float shardSeconds = 0.9f;   // 碎片飞多久再黑屏
        [SerializeField] string nextScene = SceneLoader.Field3DStyleB;
        [Header("熄灯 → 变暗 → 黑屏")]
        [SerializeField] PixelZoomController screen;
        [Tooltip("灯灭后只剩星光的亮度。")]
        [SerializeField] float lightsOffLevel = 0.3f;
        [Tooltip("从熄灯拖到很暗用多久（秒）。")]
        [SerializeField] float dimSeconds = 4.5f;
        [Tooltip("拖到多暗。")]
        [SerializeField] float dimLevel = 0.05f;
        [SerializeField] float fadeToBlackSeconds = 1.5f;
        [Tooltip("全黑停多久再进 3D（秒）。")]
        [SerializeField] float blackSeconds = 10f;

        bool walking, broken;
        int lastFrame = -1;

        public static event Action<int> CrackAdvanced;   // 裂纹帧号
        public static event Action Shattered;
        /// <summary>碎片飞完、屋里熄灯的那一刻（声音可以在这里停掉飞船低鸣等）。</summary>
        public static event Action LightsOut;

        /// <summary>
        /// 调试（F 快进到 2D 结尾时）：不等对话、不等走路，直接让主角贴着玻璃自动走进去 → 碎裂 → 熄灯 → 黑屏 → 3D。
        /// </summary>
        public void ForceEnding()
        {
            if (broken) return;
            BeginWalk();
            if (player != null && player.transform.position.x < contactX - 0.4f) player.Teleport(contactX - 0.4f);
        }

        public float ContactX => contactX;
        public Transform PromptAnchor => promptAnchor != null ? promptAnchor : transform;
        public bool CanInteract => !walking;

        void OnEnable() => DialogueRunner.KnotFinished += OnKnotFinished;
        void OnDisable() => DialogueRunner.KnotFinished -= OnKnotFinished;

        public void Interact() => DialogueRunner.Instance?.Play(GazeKnot);

        void OnKnotFinished(string knot)
        {
            if (knot != DoubtFinalKnot) return;
            BeginWalk();
        }

        /// <summary>只剩下一条了：失控，慢慢走向玻璃。</summary>
        public void BeginWalk()
        {
            if (walking) return;
            walking = true;
            InputGate.Set(InputGateState.AutoWalk);
            StartCoroutine(EmetFade.Run(3f));
            if (player != null) player.maxXOverride = contactX + crackFrames.Length / (float)PlayerController2D.PixelsPerUnit + 0.1f;
        }

        void Update()
        {
            if (!walking || broken || player == null) return;
            int px = Mathf.FloorToInt((player.transform.position.x - contactX) * PlayerController2D.PixelsPerUnit);
            if (px < 0) return;
            if (px < crackFrames.Length)
            {
                if (crackRenderer != null) crackRenderer.sprite = crackFrames[px];
                if (px != lastFrame) { lastFrame = px; CrackAdvanced?.Invoke(px); }
                return;
            }
            broken = true;
            StartCoroutine(Shatter());
        }

        IEnumerator Shatter()
        {
            // E 一定要先淡完（UNIT: MET），再碎：主角 3 秒内就走到玻璃时也一样
            while (EmetFade.Alpha > 0f) yield return null;
            Shattered?.Invoke();
            if (crackRenderer != null) crackRenderer.enabled = false;
            if (player != null) player.GetComponent<SpriteRenderer>().enabled = false;   // 他穿过玻璃，走进星空
            if (shardSprites != null && shardSprites.Length > 0)
            {
                var origin = crackRenderer != null ? crackRenderer.transform.position : transform.position;
                var rng = new System.Random(5);
                for (int i = 0; i < shardCount; i++)
                {
                    var go = new GameObject($"Shard_{i}");
                    go.transform.position = origin + new Vector3((float)rng.NextDouble() * 0.6f - 0.3f, (float)rng.NextDouble() * 4f - 2f, 0);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = shardSprites[i % shardSprites.Length];
                    sr.sortingLayerName = "Foreground";
                    var s = go.AddComponent<GlassShard>();
                    s.velocity = new Vector2(1.5f + (float)rng.NextDouble() * 5f, (float)rng.NextDouble() * 4f - 1f);
                    s.spin = (float)rng.NextDouble() * 720f - 360f;
                }
            }
            for (float t = 0; t < shardSeconds; t += Time.unscaledDeltaTime) yield return null;
            GameDirector.Instance?.SetPhase(GamePhase.Field);
            LightsOut?.Invoke();

            // 灯闪两下熄灭：只剩星光
            if (screen == null) screen = FindFirstObjectByType<PixelZoomController>();
            if (screen != null)
            {
                foreach (var (level, seconds) in new[] { (0.45f, 0.08f), (1f, 0.12f), (0.35f, 0.07f), (0.85f, 0.1f), (lightsOffLevel, 0.6f) })
                {
                    screen.WorldBrightness = level;
                    for (float t = 0; t < seconds; t += Time.unscaledDeltaTime) yield return null;
                }
                // 慢慢拖到很暗（越到后面越慢）
                for (float t = 0; t < dimSeconds; t += Time.unscaledDeltaTime)
                {
                    float u = t / dimSeconds;
                    screen.WorldBrightness = Mathf.Lerp(lightsOffLevel, dimLevel, 1f - (1f - u) * (1f - u));
                    yield return null;
                }
                screen.WorldBrightness = dimLevel;
            }
            // 淡到全黑，黑 10 秒，再加载 3D（3D 自己从黑开始醒来）
            SceneLoader.Load(nextScene, fadeOut: fadeToBlackSeconds, hold: 0f, fadeIn: 0.2f, blackBeforeLoad: blackSeconds);
        }
    }
}
