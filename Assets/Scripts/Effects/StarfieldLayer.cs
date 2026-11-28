using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 程序生成的一层星空，放在玻璃墙后面（Sorting Layer "Starfield"，最远）。
    /// 做法：
    ///   1. 启动时按种子画一张可无缝平铺的小纹理（Point）：随机星点，越亮越少，少数带十字光芒；
    ///      近层再“盖印”几颗手绘的大星 / 星云 / 行星（Art/Sprites/Starfield/Space_*.png）。
    ///   2. SpriteRenderer 用 Tiled 模式铺满 1x 档的可见范围。
    ///   3. 流动：每层按 baseSpeed × 视差倍率 × 观测值 横向滚动（玩家不动 → 观测值下降 → 星空变慢）。
    ///   4. 视差：图层整体跟随世界相机移动 (1 - depth) 倍——远层几乎贴着屏幕不动，像在无限远处；
    ///      近层更多地随房间移动。主角走动、镜头拉远时，几层星星相对错动，就有了纵深。
    ///   5. 所有位移取整到 1/16 单位，星点永远落在美术像素格上。
    /// 2–3 层叠用（远层慢、暗、密；近层快、亮、稀）即为技术总纲里的视差星空。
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
        [Range(0f, 1f)]
        [Tooltip("整层亮度（远层调暗）。")]
        [SerializeField] float brightness = 1f;

        [Header("手绘点缀（可空）")]
        [Tooltip("Art/Sprites/Starfield 下的大星、星云、行星。贴图需可读（PixelArtImporter 已对该目录打开 Read/Write）。")]
        [SerializeField] Sprite[] stamps;
        [SerializeField] int stampCount = 0;

        [Header("覆盖范围（单位）")]
        [Tooltip("默认 2560×1440 像素，盖住 1x 档 1920×1080 并留出滚动余量。")]
        [SerializeField] Vector2 coverage = new Vector2(160f, 90f);

        [Header("流动")]
        [Tooltip("观测值为 1 时的速度（单位/秒）。负数 = 星星向左退，飞船向右走。")]
        [SerializeField] float baseSpeed = -0.25f;
        [Tooltip("流动速度倍率：远层 0.3，中层 0.6，近层 1。")]
        [SerializeField] float parallax = 1f;
        [Tooltip("观测值越低星空越慢（不动时星空变慢）。")]
        [SerializeField] bool followObservation = true;

        [Header("视差")]
        [Tooltip("0 = 无限远（贴着屏幕）；1 = 和房间一起动。")]
        [SerializeField, Range(0f, 1f)] float depth = 0.1f;
        [Tooltip("空 = 用 Camera.main。")]
        [SerializeField] Camera viewCamera;

        SpriteRenderer sr;
        Texture2D tex;
        Sprite sprite;
        float offset;
        Vector3 home;

        public void SetCamera(Camera cam) => viewCamera = cam;

        void Awake()
        {
            home = transform.position;
            Build();
        }

        /// <summary>生成纹理并铺好（编辑器截图工具在不进 Play 模式时也会调用）。</summary>
        public void Build()
        {
            sr = GetComponent<SpriteRenderer>();
            Release();
            tex = Generate(tileSize, seed, density, crossStarChance, starColors, brightness);
            if (stamps != null && stampCount > 0) Stamp(tex, stamps, stampCount, seed);
            sprite = Sprite.Create(tex, new Rect(0, 0, tileSize, tileSize), new Vector2(0.5f, 0.5f),
                                   PPU, 0, SpriteMeshType.FullRect);
            sprite.name = $"Starfield_{seed}";
            tex.hideFlags = sprite.hideFlags = HideFlags.DontSave;
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = coverage;
        }

        void LateUpdate()
        {
            float speed = baseSpeed * parallax * (followObservation ? Observation.Value : 1f);
            float tileUnits = tileSize / (float)PPU;
            offset = Mathf.Repeat(offset + speed * Time.unscaledDeltaTime, tileUnits);

            var cam = viewCamera != null ? viewCamera : Camera.main;
            Vector3 camPos = cam != null ? cam.transform.position : Vector3.zero;
            // 远层跟着相机走 (1 - depth)：相对屏幕只移动 depth 倍的房间位移
            float x = home.x + (camPos.x - home.x) * (1f - depth) + offset;
            float y = home.y + (camPos.y - home.y) * (1f - depth);
            transform.position = new Vector3(Snap(x), Snap(y), home.z);
        }

        static float Snap(float v) => Mathf.Round(v * PPU) / PPU;

        void OnDestroy() => Release();

        void Release()
        {
            if (sprite != null) { if (Application.isPlaying) Destroy(sprite); else DestroyImmediate(sprite); }
            if (tex != null) { if (Application.isPlaying) Destroy(tex); else DestroyImmediate(tex); }
            sprite = null; tex = null;
        }

        /// <summary>生成可无缝平铺的星点纹理（透明底）。编辑器工具也可以调用它导出 PNG。</summary>
        public static Texture2D Generate(int size, int seed, float density, float crossChance, Color[] colors, float brightness = 1f)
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
            Color32 Dimmed(Color c) => (Color32)new Color(c.r * brightness, c.g * brightness, c.b * brightness, 1f);
            int count = Mathf.RoundToInt(size * size * density);
            for (int i = 0; i < count; i++)
            {
                int x = rng.Next(size), y = rng.Next(size);
                // 越亮的颜色越少
                double r = rng.NextDouble();
                int ci = r < 0.65 ? 0 : r < 0.92 ? 1 : 2;
                ci = Mathf.Min(ci, colors.Length - 1);
                Put(x, y, Dimmed(colors[ci]));
                if (rng.NextDouble() < crossChance)
                {
                    Color32 dim = Dimmed(colors[0]);
                    Put(x + 1, y, dim); Put(x - 1, y, dim); Put(x, y + 1, dim); Put(x, y - 1, dim);
                }
            }
            t.SetPixels32(px);
            t.Apply(false, false);
            return t;
        }

        /// <summary>把手绘的大星 / 星云随机盖印进纹理（环绕，保持无缝）。</summary>
        static void Stamp(Texture2D t, Sprite[] stamps, int count, int seed)
        {
            int size = t.width;
            var px = t.GetPixels32();
            var rng = new System.Random(seed * 31 + 7);
            for (int i = 0; i < count; i++)
            {
                var s = stamps[rng.Next(stamps.Length)];
                if (s == null || !s.texture.isReadable) continue;
                var r = s.textureRect;
                var src = s.texture.GetPixels32();
                int sw = s.texture.width;
                int ox = rng.Next(size), oy = rng.Next(size);
                for (int y = 0; y < (int)r.height; y++)
                    for (int x = 0; x < (int)r.width; x++)
                    {
                        var c = src[((int)r.y + y) * sw + (int)r.x + x];
                        if (c.a < 128) continue;
                        int tx = (ox + x) % size, ty = (oy + y) % size;
                        px[ty * size + tx] = c;
                    }
            }
            t.SetPixels32(px);
            t.Apply(false, false);
        }
    }
}
