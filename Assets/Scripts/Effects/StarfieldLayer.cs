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
    ///
    /// PhilC 2026-12-04：星空要有远近、要有恒星的光、要有连成片的银河。所以层的种类：
    ///   Stars    —— 普通星点（starPixels = 2 的近层星点是 2×2，更大更亮、视差更大）；
    ///   Glow     —— 少数几颗亮恒星：核心 + 十字光芒 + 几圈量化 alpha 的柔光晕；
    ///   MilkyWay —— 一条横贯的银河带：云雾状（周期噪声，左右无缝）、中间一道暗尘带、带里密密的暗星，
    ///               颜色全部取自 EMET 24（Space Blue / Steel Blue / Starlight / Pale Star / Robe），alpha 分 4 档。
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class StarfieldLayer : MonoBehaviour
    {
        const int PPU = PlayerController2D.PixelsPerUnit;

        public enum Kind { Stars, Glow, MilkyWay }

        [Header("种类")]
        [SerializeField] Kind kind = Kind.Stars;
        [Tooltip("Stars：星点边长（美术像素）。近层用 2。")]
        [SerializeField, Range(1, 2)] int starPixels = 1;
        [Tooltip("Glow：每张平铺纹理里几颗带光晕的亮星。")]
        [SerializeField] int glowCount = 4;
        [Tooltip("MilkyWay：纹理高度（宽 = tileSize）。")]
        [SerializeField] int bandHeight = 384;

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
        [Tooltip("纵向固定在世界里（不随相机上下走）：银河带固定在窗户的高度。")]
        [SerializeField] bool lockY;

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
            tex = kind switch
            {
                Kind.Glow => GenerateGlow(tileSize, seed, glowCount, brightness),
                Kind.MilkyWay => GenerateMilkyWay(tileSize, bandHeight, seed, brightness),
                _ => Generate(tileSize, seed, density, crossStarChance, starColors, brightness, starPixels),
            };
            if (kind == Kind.Stars && stamps != null && stampCount > 0) Stamp(tex, stamps, stampCount, seed);
            sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f),
                                   PPU, 0, SpriteMeshType.FullRect);
            sprite.name = $"Starfield_{seed}";
            tex.hideFlags = sprite.hideFlags = HideFlags.DontSave;
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            // 横向至少盖住“画面 + 一整块纹理”，滚动偏移在 ±半块之间，任何时候都铺满；银河只铺一行（纵向不重复）
            float tileW = tex.width / (float)PPU;
            float w = Mathf.Max(coverage.x, 120f + tileW * 1.5f);
            sr.size = kind == Kind.MilkyWay ? new Vector2(w, tex.height / (float)PPU) : new Vector2(w, coverage.y);
        }

        void LateUpdate()
        {
            float speed = baseSpeed * parallax * (followObservation ? Observation.Value : 1f);
            float tileUnits = (tex != null ? tex.width : tileSize) / (float)PPU;
            offset = Mathf.Repeat(offset + speed * Time.unscaledDeltaTime + tileUnits / 2f, tileUnits) - tileUnits / 2f;

            var cam = viewCamera != null ? viewCamera : Camera.main;
            Vector3 camPos = cam != null ? cam.transform.position : Vector3.zero;
            // 远层跟着相机走 (1 - depth)：相对屏幕只移动 depth 倍的房间位移
            float x = home.x + (camPos.x - home.x) * (1f - depth) + offset;
            float y = lockY ? home.y : home.y + (camPos.y - home.y) * (1f - depth);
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
        public static Texture2D Generate(int size, int seed, float density, float crossChance, Color[] colors, float brightness = 1f, int starPixels = 1)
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
                if (starPixels > 1) { Put(x + 1, y, Dimmed(colors[ci])); Put(x, y + 1, Dimmed(colors[ci])); Put(x + 1, y + 1, Dimmed(colors[Mathf.Max(0, ci - 1)])); }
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

        // ---------- EMET 24 ----------
        static readonly Color32 SpaceBlue = new Color32(0x26, 0x2B, 0x4A, 0xFF);
        static readonly Color32 SteelBlue = new Color32(0x3E, 0x4A, 0x72, 0xFF);
        static readonly Color32 Starlight = new Color32(0x6F, 0x86, 0xB0, 0xFF);
        static readonly Color32 PaleStar = new Color32(0xC9, 0xD6, 0xEA, 0xFF);
        static readonly Color32 PaperWhite = new Color32(0xF4, 0xF1, 0xE6, 0xFF);
        static readonly Color32 RobeDark = new Color32(0x3A, 0x2D, 0x3F, 0xFF);
        static readonly Color32 Robe = new Color32(0x6B, 0x50, 0x70, 0xFF);
        static readonly Color32 LampGold = new Color32(0xE3, 0xB4, 0x6A, 0xFF);
        static readonly int[] Bayer4 = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        static Texture2D NewTex(int w, int h, int seed, string kind) => new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Repeat,
            name = $"Starfield{kind}_{seed}",
        };

        static Color32 WithAlpha(Color32 c, float a, float brightness)
        {
            return new Color32((byte)(c.r * brightness), (byte)(c.g * brightness), (byte)(c.b * brightness), (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
        }

        /// <summary>亮恒星：核心 2×2 + 十字光芒 + 3 圈量化 alpha 的柔光晕（环绕，无缝）。</summary>
        public static Texture2D GenerateGlow(int size, int seed, int count, float brightness = 1f)
        {
            var t = NewTex(size, size, seed, "Glow");
            var px = new Color32[size * size];
            var rng = new System.Random(seed);
            Color32[] tints = { PaleStar, Starlight, LampGold, PaleStar };
            void Blend(int x, int y, Color32 c, float a)
            {
                x = ((x % size) + size) % size; y = ((y % size) + size) % size;
                ref var d = ref px[y * size + x];
                float da = d.a / 255f;
                if (a <= da) return;   // 叠加取较亮的一层，避免光晕互相加深出色带
                d = WithAlpha(c, a, brightness);
            }
            for (int i = 0; i < count; i++)
            {
                int cx = rng.Next(size), cy = rng.Next(size);
                var tint = tints[rng.Next(tints.Length)];
                int r = 6 + rng.Next(6);              // 光晕半径 6–11 像素
                int arm = 3 + rng.Next(4);            // 光芒长 3–6
                for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                {
                    float d = Mathf.Sqrt(x * x + y * y) / r;
                    if (d > 1f) continue;
                    // 3 档：外圈 20%、中圈 38%、内圈 60%
                    float a = d > 0.72f ? 0.20f : d > 0.42f ? 0.38f : 0.60f;
                    Blend(cx + x, cy + y, d > 0.72f ? SteelBlue : d > 0.42f ? Starlight : tint, a);
                }
                for (int k = 1; k <= arm; k++)
                {
                    float a = k <= arm / 2 ? 0.85f : 0.5f;
                    var c = k <= 1 ? PaperWhite : tint;
                    Blend(cx + k + 1, cy, c, a); Blend(cx - k, cy, c, a);
                    Blend(cx, cy + k + 1, c, a); Blend(cx, cy - k, c, a);
                }
                Blend(cx, cy, PaperWhite, 1f); Blend(cx + 1, cy, PaperWhite, 1f);
                Blend(cx, cy + 1, PaperWhite, 1f); Blend(cx + 1, cy + 1, PaleStar, 1f);
            }
            t.SetPixels32(px);
            t.Apply(false, false);
            return t;
        }

        /// <summary>周期噪声（x 方向以 period 为周期，左右无缝）：x 映射到圆上取 2D Perlin。</summary>
        static float PeriodicNoise(float x, float y, float period, float freq, float seed)
        {
            float a = x / period * Mathf.PI * 2f, r = period * freq / (Mathf.PI * 2f);
            // 圆上取两次 Perlin 混合 y，得到 x 周期、y 自由的噪声
            return Mathf.PerlinNoise(seed + Mathf.Cos(a) * r + y * freq * 0.5f, seed * 1.7f + Mathf.Sin(a) * r)
                 * 0.5f + Mathf.PerlinNoise(seed * 2.3f + Mathf.Cos(a) * r, seed + 13.1f + Mathf.Sin(a) * r + y * freq) * 0.5f;
        }

        /// <summary>银河：横贯的云雾带（左右无缝），中间一道暗尘带，带内密集暗星；4 档 alpha + Bayer 抖动。</summary>
        public static Texture2D GenerateMilkyWay(int width, int height, int seed, float brightness = 1f)
        {
            var t = NewTex(width, height, seed, "MilkyWay");
            var px = new Color32[width * height];
            var rng = new System.Random(seed);
            float s = seed * 3.17f;
            float phase = (float)rng.NextDouble() * 6.28f;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float u = x / (float)width * Mathf.PI * 2f;
                float yc = height * (0.5f + 0.16f * Mathf.Sin(u + phase) + 0.05f * Mathf.Sin(2f * u + phase * 1.3f));
                float halfW = height * (0.17f + 0.05f * PeriodicNoise(x, 0, width, 0.01f, s + 5f));
                float d = (y - yc) / halfW;
                float band = Mathf.Exp(-d * d * 1.6f);
                float cloud = PeriodicNoise(x, y, width, 0.018f, s) * 0.6f + PeriodicNoise(x, y, width, 0.05f, s + 9f) * 0.4f;
                float lane = Mathf.Exp(-Mathf.Pow((y - yc - height * 0.02f * Mathf.Sin(3f * u)) / (height * 0.035f), 2f))
                           * Mathf.Clamp01(PeriodicNoise(x, y, width, 0.03f, s + 21f) * 1.6f - 0.3f);
                float I = band * (0.25f + 0.95f * cloud) * (1f - 0.75f * lane);
                I += (Bayer4[(y & 3) * 4 + (x & 3)] / 16f - 0.5f) * 0.12f;   // 抖动，让档位之间是像素点过渡
                Color32 c; float a;
                if (I < 0.16f) continue;
                else if (I < 0.30f) { c = SpaceBlue; a = 0.35f; }
                else if (I < 0.46f) { c = cloud > 0.62f ? RobeDark : SpaceBlue; a = 0.6f; }
                else if (I < 0.64f) { c = cloud > 0.66f ? Robe : SteelBlue; a = 0.7f; }
                else { c = Starlight; a = 0.75f; }
                px[y * width + x] = WithAlpha(c, a, brightness);
            }
            // 带内密密的暗星 + 少量亮星
            int stars = width * height / 40;
            for (int i = 0; i < stars; i++)
            {
                int x = rng.Next(width), y = rng.Next(height);
                float u = x / (float)width * Mathf.PI * 2f;
                float yc = height * (0.5f + 0.16f * Mathf.Sin(u + phase) + 0.05f * Mathf.Sin(2f * u + phase * 1.3f));
                float d = (y - yc) / (height * 0.2f);
                if (rng.NextDouble() > Mathf.Exp(-d * d * 1.4f)) continue;
                double r = rng.NextDouble();
                px[y * width + x] = WithAlpha(r < 0.75 ? Starlight : r < 0.95 ? PaleStar : PaperWhite, 1f, brightness);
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
