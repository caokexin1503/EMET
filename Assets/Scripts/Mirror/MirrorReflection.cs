using System.Collections.Generic;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// The reflection in the room's mirror (PhilC 2026-12-04): the protagonist's current sprite frame, mirrored, slightly smaller, darkened, tinted blue and semi-transparent,
    /// clipped to the mirror surface by a SpriteMask, so when the protagonist walks past, his image shows in the glass. The mirror is treated as slightly angled:
    /// with the protagonist left of the mirror the reflection sits on the right of the glass, and it moves left when he walks to the right.
    /// Later on (from mirror state 2) the reflection lags behind: it uses the position and frame from lag seconds ago.
    /// </summary>
    public class MirrorReflection : MonoBehaviour
    {
        [SerializeField] SpriteRenderer source;           // the protagonist
        [Tooltip("Mirror surface (world coordinates, S01 x 143–171, y 74–133).")]
        [SerializeField] Rect glass = new Rect(-1.0625f, 0.75f, 1.8125f, 3.75f);
        [SerializeField] Color tint = new Color(0.30f, 0.38f, 0.56f, 0.55f);
        [Tooltip("The reflection is slightly smaller than the person (it is behind the mirror).")]
        [SerializeField] float scale = 0.85f;
        [Tooltip("Height of the reflection's feet (world y).")]
        [SerializeField] float footY = 0.35f;
        [Tooltip("The mirror is slightly angled: reflection x = surface center + (surface center - protagonist x) × this value. Approaching from the left, the reflection appears on the right of the glass and isn't blocked by him.")]
        [SerializeField] float angle = 0.45f;
        [Tooltip("How many seconds the reflection lags in each mirror state (0 young … 5).")]
        [SerializeField] float[] lagByState = { 0f, 0f, 0.18f, 0.35f, 0.5f, 0.5f };

        SpriteRenderer sr;
        int state;
        readonly List<(float t, float x, Sprite s, bool flip)> history = new List<(float, float, Sprite, bool)>();

        public float Lag => lagByState.Length > 0 ? lagByState[Mathf.Clamp(state, 0, lagByState.Length - 1)] : 0f;

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
            sr.color = tint;
            sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;

            // Mirror mask: a 1-unit white square stretched to the surface size
            var maskGo = new GameObject("GlassMask");
            maskGo.transform.SetParent(transform.parent, false);
            maskGo.transform.position = new Vector3(glass.center.x, glass.center.y, 0f);
            maskGo.transform.localScale = new Vector3(glass.width, glass.height, 1f);
            var mask = maskGo.AddComponent<SpriteMask>();
            var tex = Texture2D.whiteTexture;
            mask.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
        }

        void OnEnable() => GameDirector.MirrorStateChanged += OnState;
        void OnDisable() => GameDirector.MirrorStateChanged -= OnState;
        void OnState(int s) => state = s;

        void LateUpdate()
        {
            if (source == null || sr == null) return;
            float now = Time.unscaledTime;
            history.Add((now, source.transform.position.x, source.sprite, source.flipX));
            float lag = Lag;
            // Find the frame from lag seconds ago (or the oldest one available)
            int i = history.Count - 1;
            while (i > 0 && history[i].t > now - lag) i--;
            var h = history[i];
            if (i > 0) history.RemoveRange(0, i);

            sr.enabled = source.enabled && h.s != null;
            sr.sprite = h.s;
            sr.flipX = !h.flip;
            float x = glass.center.x + (glass.center.x - h.x) * angle;
            transform.position = new Vector3(Mathf.Round(x * 16f) / 16f, footY, 0f);
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
