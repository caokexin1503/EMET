using UnityEngine;

namespace EMET
{
    /// <summary>A glass shard: drifts into the starfield, slowly spinning and fading. Position snapped to pixels.</summary>
    public class GlassShard : MonoBehaviour
    {
        public Vector2 velocity;
        public float spin;
        Vector2 pos;
        float angle, age;
        SpriteRenderer sr;

        void Start() { pos = transform.position; sr = GetComponent<SpriteRenderer>(); }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            age += dt;
            velocity *= 1f - 0.6f * dt;               // it should slow down even in a vacuum: this is imagination, not physics
            pos += velocity * dt;
            angle += spin * dt;
            const float ppu = PlayerController2D.PixelsPerUnit;
            transform.position = new Vector3(Mathf.Round(pos.x * ppu) / ppu, Mathf.Round(pos.y * ppu) / ppu, 0);
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Round(angle / 90f) * 90f);   // 90° steps so pixels don't distort
            if (sr != null) { var c = sr.color; c.a = Mathf.Clamp01(1.5f - age); sr.color = c; }
        }
    }
}
