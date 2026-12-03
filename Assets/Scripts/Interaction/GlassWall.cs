using System;
using System.Collections;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 玻璃：平时按 E 播放凝视独白；阶段五疑虑对话最后一句结束后 → AutoWalk + EmetFade，
    /// 主角到达玻璃后每走一个像素推进一帧裂纹，最后一帧碎裂（碎片飞散）→ 黑屏 → Field3D。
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

        bool walking, broken;
        int lastFrame = -1;

        public static event Action<int> CrackAdvanced;   // 裂纹帧号
        public static event Action Shattered;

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
            SceneLoader.Load(nextScene, fadeOut: 0.05f, hold: 2f, fadeIn: 1f);
        }
    }
}
