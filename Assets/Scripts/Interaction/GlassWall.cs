using System;
using System.Collections;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// The glass: normally E plays the gazing monologue; after the last line of the Phase 5 doubt dialogue → AutoWalk + EmetFade,
    /// once the protagonist reaches the glass each pixel walked advances one crack frame, the last frame shatters (shards fly) → the room lights flicker twice and go out → the view slowly sinks to very dark
    /// → 10 s of black → Field3D_StyleB (PhilC 2026-12-04).
    /// </summary>
    public class GlassWall : MonoBehaviour, IInteractable
    {
        public const string DoubtFinalKnot = "doubt_final";
        public const string GazeKnot = "glass_gaze";

        [SerializeField] Transform promptAnchor;
        [SerializeField] PlayerController2D player;
        [SerializeField] SpriteRenderer crackRenderer;
        [SerializeField] Sprite[] crackFrames = new Sprite[6];
        [SerializeField] float contactX = 8f;  // x of the glass surface
        [Header("Shatter")]
        [SerializeField] Sprite[] shardSprites = new Sprite[0];
        [SerializeField] int shardCount = 28;
        [SerializeField] float shardSeconds = 0.9f;   // how long shards fly before black
        [SerializeField] string nextScene = SceneLoader.Field3DStyleB;
        [Header("Lights out → darken → black")]
        [SerializeField] PixelZoomController screen;
        [Tooltip("Brightness with only starlight left after the lights go out.")]
        [SerializeField] float lightsOffLevel = 0.3f;
        [Tooltip("How long (s) to sink from lights-out to very dark.")]
        [SerializeField] float dimSeconds = 4.5f;
        [Tooltip("How dark to sink.")]
        [SerializeField] float dimLevel = 0.05f;
        [SerializeField] float fadeToBlackSeconds = 1.5f;
        [Tooltip("How long (s) to hold full black before entering 3D.")]
        [SerializeField] float blackSeconds = 10f;

        bool walking, broken;
        int lastFrame = -1;

        public static event Action<int> CrackAdvanced;   // crack frame number
        public static event Action Shattered;
        /// <summary>The moment the shards finish and the room lights go out (sound can stop the ship hum etc. here).</summary>
        public static event Action LightsOut;

        /// <summary>
        /// Debug (when F fast-forwards to the end of 2D): skip the dialogue and the walk; the protagonist auto-walks straight into the glass → shatter → lights out → black → 3D.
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

        /// <summary>Only one left: control is lost and he walks slowly to the glass.</summary>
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
            // The E must finish fading (UNIT: MET) before the shatter, even if the protagonist reaches the glass within 3 s
            while (EmetFade.Alpha > 0f) yield return null;
            Shattered?.Invoke();
            if (crackRenderer != null) crackRenderer.enabled = false;
            if (player != null) player.GetComponent<SpriteRenderer>().enabled = false;   // he passes through the glass, into the stars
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

            // Lights flicker twice and go out: only starlight remains
            if (screen == null) screen = FindFirstObjectByType<PixelZoomController>();
            if (screen != null)
            {
                foreach (var (level, seconds) in new[] { (0.45f, 0.08f), (1f, 0.12f), (0.35f, 0.07f), (0.85f, 0.1f), (lightsOffLevel, 0.6f) })
                {
                    screen.WorldBrightness = level;
                    for (float t = 0; t < seconds; t += Time.unscaledDeltaTime) yield return null;
                }
                // Slowly sink to very dark (slower and slower)
                for (float t = 0; t < dimSeconds; t += Time.unscaledDeltaTime)
                {
                    float u = t / dimSeconds;
                    screen.WorldBrightness = Mathf.Lerp(lightsOffLevel, dimLevel, 1f - (1f - u) * (1f - u));
                    yield return null;
                }
                screen.WorldBrightness = dimLevel;
            }
            // Fade to full black, hold 10 s, then load 3D (3D wakes up from black on its own)
            SceneLoader.Load(nextScene, fadeOut: fadeToBlackSeconds, hold: 0f, fadeIn: 0.2f, blackBeforeLoad: blackSeconds);
        }
    }
}
