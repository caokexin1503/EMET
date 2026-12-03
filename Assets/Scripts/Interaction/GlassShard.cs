using UnityEngine;

namespace EMET
{
    /// <summary>一片玻璃碎片：向星空里飘，慢慢旋转、变淡。位置对齐像素。</summary>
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
            velocity *= 1f - 0.6f * dt;               // 真空里也该慢慢停下：这是想象，不是物理
            pos += velocity * dt;
            angle += spin * dt;
            const float ppu = PlayerController2D.PixelsPerUnit;
            transform.position = new Vector3(Mathf.Round(pos.x * ppu) / ppu, Mathf.Round(pos.y * ppu) / ppu, 0);
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Round(angle / 90f) * 90f);   // 90° 一跳，像素不变形
            if (sr != null) { var c = sr.color; c.a = Mathf.Clamp01(1.5f - age); sr.color = c; }
        }
    }
}
