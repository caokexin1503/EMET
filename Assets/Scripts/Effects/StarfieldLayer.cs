using UnityEngine;

namespace EMET
{
    /// <summary>
    /// One procedural starfield layer behind the glass wall (Sorting Layer "Starfield", farthest back).
    /// Approach:
    ///   1. At startup, draw a small seamless tiling texture (Point) from the seed: random stars, fewer the brighter they are, a few with cross flares;
    ///      near layers also get a few hand-drawn large stars / nebulae / planets stamped in (Art/Sprites/Starfield/Space_*.png).
    ///   2. A SpriteRenderer in Tiled mode covers the 1x level's visible area.
    ///   3. Drift: each layer scrolls horizontally at baseSpeed × parallax factor × observation (player idle → observation drops → stars slow).
    ///   4. Parallax: the layer follows the world camera by (1 - depth): far layers barely move against the screen, as if infinitely far;
    ///      near layers move more with the room. When the protagonist walks or the camera zooms out, the layers shift against each other, giving depth.
    ///   5. All offsets are rounded to 1/16 unit, so stars always land on the art pixel grid.
    /// Stacking 2–3 layers (far: slow, dim, dense; near: fast, bright, sparse) gives the parallax starfield from the technical design.
    ///
    /// PhilC 2026-12-04: the starfield needs depth, glowing stars and a continuous milky way. So the layer kinds are:
    ///   Stars    — ordinary stars (with starPixels = 2, near-layer stars are 2×2: bigger, brighter, more parallax);
    ///   Glow     — a few bright stars: core + cross flare + several soft halo rings with quantized alpha;
    ///   MilkyWay — a band across the sky: hazy (periodic noise, seamless left-right), a dark dust lane through the middle, dense dim stars inside,
    ///               all colors from EMET 24 (Space Blue / Steel Blue / Starlight / Pale Star / Robe), alpha in 4 levels.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class StarfieldLayer : MonoBehaviour
    {
        const int PPU = PlayerController2D.PixelsPerUnit;

        public enum Kind { Stars, Glow, MilkyWay }

        [Header("Kind")]
        [SerializeField] Kind kind = Kind.Stars;
        [Tooltip("Stars: star size (art pixels). Use 2 for near layers.")]
        [SerializeField, Range(1, 2)] int starPixels = 1;
        [Tooltip("Glow: how many haloed bright stars per tile texture.")]
        [SerializeField] int glowCount = 4;
        [Tooltip("MilkyWay: texture height (width = tileSize).")]
        [SerializeField] int bandHeight = 384;

        [Header("Texture")]
        [SerializeField] int tileSize = 256;              // tile texture side (art pixels)
        [SerializeField] int seed = 1;
        [SerializeField, Range(0f, 0.05f)] float density = 0.006f;  // chance of a star per pixel
        [SerializeField, Range(0f, 1f)] float crossStarChance = 0.04f; // share of bright cross stars
        [SerializeField] Color[] starColors =
        {
            new Color32(0x6F, 0x86, 0xB0, 0xFF), // Starlight
            new Color32(0xC9, 0xD6, 0xEA, 0xFF), // Pale Star
            new Color32(0xF4, 0xF1, 0xE6, 0xFF), // Paper White
        };
        [Range(0f, 1f)]
        [Tooltip("Brightness of the whole layer (dim the far layers).")]
        [SerializeField] float brightness = 1f;

        [Header("Hand-drawn accents (optional)")]
        [Tooltip("Large stars, nebulae and planets under Art/Sprites/Starfield. Textures must be readable (PixelArtImporter enables Read/Write for that folder).")]
        [SerializeField] Sprite[] stamps;
        [SerializeField] int stampCount = 0;

        [Header("Coverage (units)")]
        [Tooltip("Default 2560×1440 pixels, covering the 1x level's 1920×1080 with room to scroll.")]
        [SerializeField] Vector2 coverage = new Vector2(160f, 90f);

        [Header("Drift")]
        [Tooltip("Speed (units/s) at observation 1. Negative = stars recede left as the ship moves right.")]
        [SerializeField] float baseSpeed = -0.25f;
        [Tooltip("Drift speed factor: far 0.3, middle 0.6, near 1.")]
        [SerializeField] float parallax = 1f;
        [Tooltip("The lower the observation value, the slower the stars (the starfield slows when idle).")]
        [SerializeField] bool followObservation = true;

        [Header("Parallax")]
        [Tooltip("0 = infinitely far (fixed to the screen); 1 = moves with the room.")]
        [SerializeField, Range(0f, 1f)] float depth = 0.1f;
        [Tooltip("Empty = use Camera.main.")]
        [SerializeField] Camera viewCamera;
        [Tooltip("Fixed vertically in the world (does not move up and down with the camera): keeps the milky way at window height.")]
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

        /// <summary>Generate the texture and lay it out (the editor screenshot tool also calls this outside Play mode).</summary>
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
            // Horizontally cover at least "view + one full tile"; the scroll offset stays within ±half a tile, so it is always covered; the milky way is a single row (no vertical repeat)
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
            // Far layers follow the camera by (1 - depth): relative to the screen they move only depth × the room's displacement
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

        /// <summary>Generate a seamless tiling star texture (transparent background). Editor tools can also call it to export a PNG.</summary>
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
                x = ((x % size) + size) % size;   // wrap so tiling is seamless
                y = ((y % size) + size) % size;
                px[y * size + x] = c;
            }
            Color32 Dimmed(Color c) => (Color32)new Color(c.r * brightness, c.g * brightness, c.b * brightness, 1f);
            int count = Mathf.RoundToInt(size * size * density);
            for (int i = 0; i < count; i++)
            {
                int x = rng.Next(size), y = rng.Next(size);
                // The brighter the color, the rarer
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

        /// <summary>Bright star: 2×2 core + cross flare + 3 soft halo rings with quantized alpha (wrapping, seamless).</summary>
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
                if (a <= da) return;   // keep the brighter layer when overlapping, so halos don't deepen into bands
                d = WithAlpha(c, a, brightness);
            }
            for (int i = 0; i < count; i++)
            {
                int cx = rng.Next(size), cy = rng.Next(size);
                var tint = tints[rng.Next(tints.Length)];
                int r = 6 + rng.Next(6);              // halo radius 6–11 pixels
                int arm = 3 + rng.Next(4);            // flare length 3–6
                for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                {
                    float d = Mathf.Sqrt(x * x + y * y) / r;
                    if (d > 1f) continue;
                    // 3 levels: outer 20%, middle 38%, inner 60%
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

        /// <summary>Periodic noise (period in x, seamless left-right): map x onto a circle and sample 2D Perlin.</summary>
        static float PeriodicNoise(float x, float y, float period, float freq, float seed)
        {
            float a = x / period * Mathf.PI * 2f, r = period * freq / (Mathf.PI * 2f);
            // Two Perlin samples on the circle blended with y give noise periodic in x and free in y
            return Mathf.PerlinNoise(seed + Mathf.Cos(a) * r + y * freq * 0.5f, seed * 1.7f + Mathf.Sin(a) * r)
                 * 0.5f + Mathf.PerlinNoise(seed * 2.3f + Mathf.Cos(a) * r, seed + 13.1f + Mathf.Sin(a) * r + y * freq) * 0.5f;
        }

        /// <summary>Milky way: a hazy band across (seamless left-right), a dark dust lane through the middle, dense dim stars inside; 4 alpha levels + Bayer dithering.</summary>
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
                I += (Bayer4[(y & 3) * 4 + (x & 3)] / 16f - 0.5f) * 0.12f;   // dithering, so levels transition through pixel dots
                Color32 c; float a;
                if (I < 0.16f) continue;
                else if (I < 0.30f) { c = SpaceBlue; a = 0.35f; }
                else if (I < 0.46f) { c = cloud > 0.62f ? RobeDark : SpaceBlue; a = 0.6f; }
                else if (I < 0.64f) { c = cloud > 0.66f ? Robe : SteelBlue; a = 0.7f; }
                else { c = Starlight; a = 0.75f; }
                px[y * width + x] = WithAlpha(c, a, brightness);
            }
            // Dense dim stars inside the band + a few bright ones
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

        /// <summary>Randomly stamp hand-drawn large stars / nebulae into the texture (wrapping, stays seamless).</summary>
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
