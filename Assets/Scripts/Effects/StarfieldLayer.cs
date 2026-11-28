using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 程序生成的一层星空：启动时按种子画一张可平铺的小纹理（Point、对齐像素），
    /// 用 SpriteRenderer 的 Tiled 模式铺满 1x 档的可见范围，并按“观测值”横向流动。
    /// 2–3 层叠用（远层慢、星点暗；近层快、星点亮），即为技术总纲里的视差星空。
    /// 位移始终取整到 1/16 单位，星点永远落在美术像素格上。
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class StarfieldLayer : MonoBehaviour
    {
        const int PPU = PlayerController2D.PixelsPerUnit;

        [Header("纹理")]
        [SerializeField] int tileSize = 256;              // 平铺纹理边长（美术像素）
        [SerializeField] int seed = 1;
        [SerializeField, Range(0f, 0.05f)] float density = 0.006f;  // 每像素出现星点的概率
        [SerializeField, Range(0f, 1f)] float crossStarChance = 0.04f; // 十字亮星比例
        [SerializeField] Color[] starColors =
        {
            new Color32(0x6F, 0x86, 0xB0, 0xFF), // Starlight
            new Color32(0xC9, 0xD6, 0xEA, 0xFF), // Pale Star
            new Color32(0xF4, 0xF1, 0xE6, 0xFF), // Paper White
        };

        [Header("覆盖范围（单位）")]
        [Tooltip("默认 2560×1440 像素，盖住 1x 档 1920×1080 并留余量。")]
        [SerializeField] Vector2 coverage = new Vector2(160f, 90f);

        [Header("流动")]
        [Tooltip("观测值为 1 时的速度（单位/秒）。负数 = 星星向左退，飞船向右走。")]
        [SerializeField] float baseSpeed = -0.25f;
        [Tooltip("视差倍率：远层 0.3，中层 0.6，近层 1。")]
        [SerializeField] float parallax = 1f;
        [Tooltip("观测值下限时的速度比例（不动时星空变慢）。")]
        [SerializeField] bool followObservation = true;

        SpriteRenderer sr;
        Texture2D tex;
        float offset;

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            tex = Generate(tileSize, seed, density, crossStarChance, starColors);
            var sprite = Sprite.Create(tex, new Rect(0, 0, tileSize, tileSize), new Vector2(0.5f, 0.5f),
                                       PPU, 0, SpriteMeshType.FullRect);
            sprite.name = $"Starfield_{seed}";
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = coverage;
        }

        void Update()
        {
            float speed = baseSpeed * parallax * (followObservation ? Observation.Value : 1f);
            float tileUnits = tileSize / (float)PPU;
            offset = Mathf.Repeat(offset + speed * Time.unscaledDeltaTime, tileUnits);
            var p = transform.localPosition;
            p.x = Mathf.Round(offset * PPU) / PPU;   // 对齐像素
            transform.localPosition = p;
        }

        void OnDestroy()
        {
            if (sr != null && sr.sprite != null) Destroy(sr.sprite);
            if (tex != null) Destroy(tex);
        }

        /// <summary>生成可无缝平铺的星点纹理（透明底）。编辑器工具也可以调用它导出 PNG。</summary>
        public static Texture2D Generate(int size, int seed, float density, float crossChance, Color[] colors)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat,
                name = $"StarfieldTex_{seed}",
            };
            var px = new Color32[size * size];
            var rng = new System.Random(seed);
            void Put(int x, int y, Color32 c)
            {
                x = ((x % size) + size) % size;   // 环绕，保证平铺无缝
                y = ((y % size) + size) % size;
                px[y * size + x] = c;
            }
            int count = Mathf.RoundToInt(size * size * density);
            for (int i = 0; i < count; i++)
            {
                int x = rng.Next(size), y = rng.Next(size);
                // 越亮的颜色越少
                double r = rng.NextDouble();
                int ci = r < 0.65 ? 0 : r < 0.92 ? 1 : 2;
                ci = Mathf.Min(ci, colors.Length - 1);
                Color32 c = colors[ci];
                Put(x, y, c);
                if (rng.NextDouble() < crossChance)
                {
                    Color32 dim = colors[0];
                    Put(x + 1, y, dim); Put(x - 1, y, dim); Put(x, y + 1, dim); Put(x, y - 1, dim);
                }
            }
            t.SetPixels32(px);
            t.Apply(false, false);
            return t;
        }
    }
}
