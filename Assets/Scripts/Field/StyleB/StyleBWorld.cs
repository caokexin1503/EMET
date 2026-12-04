using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EMET.StyleB
{
    /// <summary>
    /// Style-B test scene: the endless world, drawn every frame with Graphics.RenderMeshInstanced — no GameObjects.
    /// Everything is placed in fixed slots along the road (10 m road tiles, 40 m ground tiles, poles every 32 m,
    /// 100 m city blocks…) and seeded by its slot index, so tiles "recycle" by construction: the slots in range
    /// are drawn, the ones behind simply stop being drawn, and the same stretch always looks the same.
    /// Wheat lives in 8 m cells (cached), LOD0 near, LOD1 far, culled by distance and view angle.
    /// The layout of the first 800 m follows the Blender test scene of style_B.png.
    /// Ending shatter (driven by StyleBSequence): once <see cref="shatter"/> is on, the world behind the runner is kept
    /// (drawn back to <see cref="behindRange"/>, nothing is recycled until the front has consumed it) and a glass-shatter
    /// front sweeps toward the runner (EMET/StyleB/FieldLit + StyleBShatter.hlsl): cracks, then cells breaking off and
    /// falling. The falling cells of ground/road are drawn here as instanced shard plates.
    /// </summary>
    [ExecuteAlways]
    public class StyleBWorld : MonoBehaviour
    {
        [SerializeField] StyleBRunner runner;
        [SerializeField] Transform viewCamera;

        [Header("Materials (EMET/StyleB/FieldLit)")]
        [SerializeField] Material solid;
        [SerializeField] Material twoSided;
        [SerializeField] Material wheat;
        [SerializeField] Material roadMaterial;
        [SerializeField] Material groundMaterial;
        [Tooltip("Optional: one material per Road_Segment submesh (road / ruts / verges), else roadMaterial for all.")]
        [SerializeField] Material[] roadSubmeshMaterials = new Material[0];

        [Header("Meshes")]
        [SerializeField] Mesh road;
        [SerializeField] Mesh ground;
        [SerializeField] Mesh pole;
        [SerializeField] Mesh wireSpan;
        [SerializeField] Mesh car;
        [SerializeField] Mesh overpass;
        [SerializeField] Mesh[] towers = new Mesh[3];
        [SerializeField] Mesh[] debris = new Mesh[4];
        [SerializeField] Mesh[] wheatLod0 = new Mesh[3];
        [SerializeField] Mesh[] wheatLod1 = new Mesh[3];

        [Header("Ranges (m)")]
        public float roadAhead = 900f;
        public float groundAhead = 360f;
        public float poleAhead = 700f;
        public float cityAhead = 1000f;
        [Tooltip("The city starts this far down the road (Blender scene: 330 m).")]
        public float cityStart = 330f;
        [Tooltip("Half-width of the tower-free corridor on the road's axis: 16 m + slope x (z - cityStart), capped.")]
        public float sunCorridorSlope = 0.08f;
        public float sunCorridorMax = 140f;
        [Tooltip("At speed, every range above grows by speed x this many seconds (capped by aheadMaxExtra), so the road ahead never runs out.")]
        public float aheadSeconds = 12f;
        public float aheadMaxExtra = 1500f;
        [Tooltip("Extra range per metre of lift (higher = more ground visible).")]
        public float aheadPerLift = 6f;

        [Header("Wheat")]
        public bool drawWheat = true;
        public float wheatCell = 8f;
        public float lod0Distance = 25f;
        public float lod1Distance = 150f;
        [Tooltip("Clumps per m² by distance from the road centre: 3–22 m, 22–70 m, beyond. (Blender: 5, 1.6, 1.2)")]
        public Vector3 wheatDensity = new Vector3(5f, 1.6f, 1.2f);
        public float roadClear = 3.0f;
        [Tooltip("Half-angle of the view cone used for culling, degrees (70° FOV / 2 + margin).")]
        public float cullHalfAngle = 46f;

        [Header("Shatter (driven by StyleBSequence)")]
        [Tooltip("The glass-shatter front is active.")] public bool shatter;
        [Tooltip("Distance of the front behind the runner, m (negative = ahead of the runner).")] public float shatterGap = 170f;
        [Tooltip("While > 0, the world is also drawn this far behind the runner, m (the look-back).")] public float behindRange = 0f;
        [Tooltip("Voronoi cell size, m.")] public float cellSize = 4.5f;
        [Tooltip("Cracks spread this far ahead of the front, m.")] public float crackWidth = 40f;
        [Tooltip("A cell drops, tilts and fades out over this many metres of front travel after it breaks.")] public float fallLength = 32f;
        [Tooltip("Random extra delay before each cell breaks, m of front travel (cells go one by one).")] public float breakJitter = 16f;
        [Tooltip("The front lags behind at the sides by this many m per m of |x|.")] public float frontCurve = 0.12f;
        [Tooltip("Wobble of the front line, m.")] public float frontWobble = 10f;
        [Tooltip("How far a cell drops by the time it has faded, m.")] public float fallDepth = 22f;
        [Tooltip("Largest tilt of a falling cell, degrees.")] public float maxTilt = 55f;
        [Tooltip("Shard plates are drawn out to this |x|, m; further out the cells simply vanish.")] public float shardHalfWidth = 160f;
        [Tooltip("Crack colours (sRGB): Pale Star #c9d6ea and Paper White #f4f1e6.")]
        public Color crackPale = new Color32(0xc9, 0xd6, 0xea, 0xff), crackBright = new Color32(0xf4, 0xf1, 0xe6, 0xff);
        [SerializeField] Material shardMaterial;

        static readonly Color GroundColour = new Color32(0xd8, 0xc2, 0x7a, 0xff);   // same as Ground_Tile's vertex colour

        class Batch
        {
            public Mesh mesh; public Material mat; public int sub = -1;   // -1 = all submeshes
            public readonly List<Matrix4x4> list = new List<Matrix4x4>();
        }

        readonly List<Batch> batches = new List<Batch>();
        readonly Dictionary<(Mesh, Material), Batch> lookup = new Dictionary<(Mesh, Material), Batch>();
        readonly Dictionary<long, Matrix4x4[][]> cells = new Dictionary<long, Matrix4x4[][]>();
        readonly Matrix4x4[] chunk = new Matrix4x4[1023];
        Mesh farPlane, shardMesh;
        double originZ, shatterAnchor, cutZ = double.NegativeInfinity;
        bool anchored;
        float extra;   // speed / height dependent look-ahead, m

        public int LastInstanceCount { get; private set; }
        public int LastShardCount { get; private set; }
        /// <summary>Absolute road distance of the shatter front (valid while <see cref="shatter"/> is on).</summary>
        public double ShatterFront { get; private set; }

        void LateUpdate() => Draw();

        void OnDisable() { cells.Clear(); }

        // ---------------------------------------------------------------- helpers

        static uint Hash(int a, int b, int c)
        {
            uint h = (uint)a * 0x8da6b343u ^ (uint)b * 0xd8163841u ^ (uint)c * 0xcb1ab31fu;
            h ^= h >> 15; h *= 0x2c1b3c6du; h ^= h >> 12; h *= 0x297a2d39u; h ^= h >> 15;
            return h;
        }
        /// <summary>Deterministic random in [0,1) for (kind, slot, k).</summary>
        static float R(int kind, int slot, int k) => (Hash(kind, slot, k) & 0xffffff) / 16777216f;
        static float R(int kind, int slot, int k, float a, float b) => Mathf.Lerp(a, b, R(kind, slot, k));

        void Add(Mesh mesh, Material mat, Matrix4x4 m)
        {
            if (mesh == null || mat == null) return;
            if (!lookup.TryGetValue((mesh, mat), out var b))
            {
                b = new Batch { mesh = mesh, mat = mat };
                lookup[(mesh, mat)] = b;
                batches.Add(b);
            }
            b.list.Add(m);
        }

        Batch GetBatch(Mesh mesh, Material mat)
        {
            if (!lookup.TryGetValue((mesh, mat), out var b))
            {
                b = new Batch { mesh = mesh, mat = mat };
                lookup[(mesh, mat)] = b;
                batches.Add(b);
            }
            return b;
        }

        readonly Dictionary<(Mesh, Material, int), Batch> subLookup = new Dictionary<(Mesh, Material, int), Batch>();
        Batch SubBatch(Mesh mesh, Material mat, int sub)
        {
            if (!subLookup.TryGetValue((mesh, mat, sub), out var b))
            {
                b = new Batch { mesh = mesh, mat = mat, sub = sub };
                subLookup[(mesh, mat, sub)] = b;
                batches.Add(b);
            }
            return b;
        }

        /// <summary>Absolute road distance → local z.</summary>
        float Z(double absZ) => (float)(absZ - originZ);

        // ---------------------------------------------------------------- frame

        public void Draw()
        {
            if (runner == null || solid == null) return;
            foreach (var b in batches) b.list.Clear();

            originZ = runner.OriginZ;
            extra = Mathf.Min(aheadMaxExtra, Mathf.Max(0f, runner.speed) * aheadSeconds + Mathf.Max(0f, runner.lift) * aheadPerLift);
            double D = runner.Distance;
            float t = Application.isPlaying ? Time.time : 0f;
            Vector3 eye = viewCamera != null ? viewCamera.position : runner.transform.position + Vector3.up * 1.7f;
            Vector3 fwd = viewCamera != null ? viewCamera.forward : Vector3.forward;

            UpdateShatter(D);
            DrawRoadAndGround(D);
            DrawPoles(D);
            DrawCars(D);
            DrawCity(D, t);
            DrawFloatingDebris(D, t);
            DrawWheat(D, eye, fwd);
            DrawShards();

            int total = 0;
            var bounds = new Bounds(eye, Vector3.one * 5000f);
            foreach (var b in batches)
            {
                if (b.list.Count == 0) continue;
                total += b.list.Count;
                var rp = new RenderParams(b.mat)
                {
                    shadowCastingMode = ShadowCastingMode.Off,
                    receiveShadows = false,
                    worldBounds = bounds,
                    layer = gameObject.layer,
                };
                int s0 = b.sub < 0 ? 0 : b.sub, s1 = b.sub < 0 ? b.mesh.subMeshCount : b.sub + 1;
                for (int sub = s0; sub < s1; sub++)
                    for (int start = 0; start < b.list.Count; start += chunk.Length)
                    {
                        int n = Mathf.Min(chunk.Length, b.list.Count - start);
                        b.list.CopyTo(start, chunk, 0, n);
                        Graphics.RenderMeshInstanced(rp, b.mesh, sub, chunk, n);
                    }
            }
            LastInstanceCount = total;
        }

        void DrawRoadAndGround(double D)
        {
            bool perSub = road != null && roadSubmeshMaterials != null && roadSubmeshMaterials.Length == road.subMeshCount;
            for (long i = (long)System.Math.Floor(Lo(D, 20) / 10); i * 10 < D + roadAhead + extra; i++)
            {
                var m = Matrix4x4.Translate(new Vector3(0, 0, Z(i * 10 + 5)));
                if (!perSub) { Add(road, roadMaterial ? roadMaterial : solid, m); continue; }
                for (int sub = 0; sub < road.subMeshCount; sub++) SubBatch(road, roadSubmeshMaterials[sub], sub).list.Add(m);
            }

            for (long iz = (long)System.Math.Floor(Lo(D, 40) / 40); iz * 40 < D + groundAhead + extra * 0.5; iz++)
                for (int ix = -5; ix <= 5; ix++)
                    Add(ground, groundMaterial ? groundMaterial : solid, Matrix4x4.Translate(new Vector3(ix * 40, 0, Z(iz * 40 + 20))));

            if (farPlane == null) farPlane = BuildFarPlane();
            Add(farPlane, groundMaterial ? groundMaterial : solid, Matrix4x4.TRS(new Vector3(0, -0.13f, runner.transform.position.z), Quaternion.identity, new Vector3(6000, 1, 6000)));
        }

        void DrawPoles(double D)
        {
            const int K = 1;
            for (long k = (long)System.Math.Floor((Lo(D, 40) - 8) / 32); k * 32 + 8 < D + poleAhead + extra; k++)
            {
                int s = (int)k;
                var pos = new Vector3(-4.6f, 0, Z(k * 32 + 8));
                float lean = R(K, s, 0, -2.5f, 2.5f), leanF = R(K, s, 1, -2f, 2f);
                Add(pole, solid, Matrix4x4.TRS(pos, Quaternion.Euler(leanF, R(K, s, 2, -4f, 4f), lean), Vector3.one));
                Add(wireSpan, twoSided, Matrix4x4.Translate(pos));
            }
        }

        void DrawCars(double D)
        {
            const int K = 2;
            for (long i = (long)System.Math.Floor(Lo(D, 20) / 10); i * 10 < D + 400 + extra * 0.5; i++)
            {
                int s = (int)i;
                Vector3 p; float yaw, sink;
                if (s == 2) { p = new Vector3(4.4f, 0, 21); yaw = -31.5f; sink = 0.12f; }        // Blender: CarRust
                else if (s == 9) { p = new Vector3(-1.0f, 0, 95); yaw = 14.3f; sink = 0.05f; }   // Blender: CarRoad
                else
                {
                    if (s < 12 || R(K, s, 0) > 0.035f) continue;
                    bool onRoad = R(K, s, 1) < 0.4f;
                    float side = R(K, s, 2) < 0.5f ? -1 : 1;
                    p = new Vector3(onRoad ? R(K, s, 3, -1.8f, 1.8f) : side * R(K, s, 3, 3.6f, 9f), 0, i * 10 + R(K, s, 4, 0, 10));
                    yaw = R(K, s, 5, -40f, 40f) + (R(K, s, 6) < 0.3f ? 180f : 0f);
                    sink = onRoad ? 0.04f : R(K, s, 7, 0.08f, 0.35f);
                }
                p.y = -sink;
                p.z = Z(p.z);
                Add(car, solid, Matrix4x4.TRS(p, Quaternion.Euler(R(K, s, 8, -3f, 3f), yaw, R(K, s, 9, -4f, 4f)), Vector3.one));
            }
        }

        void DrawCity(double D, float t)
        {
            const int K = 3;
            for (long b = (long)System.Math.Floor(Lo(D, 150) / 100); b * 100 < D + cityAhead + extra; b++)
            {
                int s = (int)b;
                double z0 = b * 100.0;
                if (z0 + 100 <= cityStart) continue;
                int count = 7;
                for (int k = 0; k < count; k++)
                {
                    double z = z0 + R(K, s, k * 16 + 0) * 100.0;
                    if (z < cityStart) continue;
                    float spread = 260f + Mathf.Clamp((float)(z - cityStart), 0, 430) * 0.4f;
                    float x = R(K, s, k * 16 + 1, -spread, spread);
                    // keep a corridor down the road's axis open so the low sun straight ahead shows between the towers
                    float corridor = Mathf.Min(sunCorridorMax, 16f + sunCorridorSlope * (float)(z - cityStart));
                    if (Mathf.Abs(x) < corridor) x = Mathf.Sign(x == 0 ? 1 : x) * (corridor + Mathf.Abs(x) * 0.5f + 10f);
                    float far = Mathf.Clamp01((float)(z - cityStart) / 430f);
                    float h = R(K, s, k * 16 + 2, Mathf.Lerp(35, 80, far), Mathf.Lerp(90, 210, far));
                    float w = R(K, s, k * 16 + 3, 14f, 34f), d = R(K, s, k * 16 + 4, 14f, 30f);
                    int v = (int)(R(K, s, k * 16 + 5) * 3) % 3;
                    var m = towers[v];
                    if (m == null) continue;
                    var size = m.bounds.size;
                    var rot = Quaternion.Euler(R(K, s, k * 16 + 6, -4.6f, 4.6f), R(K, s, k * 16 + 7, -17f, 17f) + 90f * (int)(R(K, s, k * 16 + 8) * 4), R(K, s, k * 16 + 9, -4.6f, 4.6f));
                    Add(m, solid, Matrix4x4.TRS(new Vector3(x, -1f, Z(z)), rot, new Vector3(w / size.x, h / size.y, d / size.z)));

                    // a big chunk drifting above some of the towers
                    if (R(K, s, k * 16 + 10) < 0.12f)
                    {
                        var dm = debris[(int)(R(K, s, k * 16 + 11) * 4) % 4];
                        float sc = R(K, s, k * 16 + 12, 5f, 14f);
                        var p = new Vector3(x + R(K, s, k * 16 + 13, -20, 20), h * R(K, s, k * 16 + 14, 0.5f, 0.9f) + Mathf.Sin(t * 0.3f + k) * 1.5f, Z(z));
                        var r = Quaternion.Euler(R(K, s, k * 16 + 15, 0, 360) + t * 2f, k * 37f + t * 3f, k * 11f);
                        Add(dm, solid, Matrix4x4.TRS(p, r, Vector3.one * sc));
                    }
                }
                // rubble mounds along the city edge and between towers
                for (int k = 0; k < 8; k++)
                {
                    double z = z0 + R(K + 10, s, k * 4) * 100.0;
                    if (z < cityStart - 30) continue;
                    float sc = R(K + 10, s, k * 4 + 1, 3f, 12f);
                    var m = debris[1 + (k & 1)];
                    var p = new Vector3(R(K + 10, s, k * 4 + 2, -200, 200), 0, Z(z));
                    if (Mathf.Abs(p.x) < 8) p.x += 16 * Mathf.Sign(p.x == 0 ? 1 : p.x);
                    Add(m, solid, Matrix4x4.TRS(p, Quaternion.Euler(0, R(K + 10, s, k * 4 + 3, 0, 360), 0), new Vector3(sc * 1.8f, sc * 0.45f, sc)));
                }
            }

            // collapsed overpass every 700 m, first one at 150 m like the Blender scene
            for (long k = (long)System.Math.Floor((Lo(D, 60) - 150) / 700); 150 + k * 700 < D + cityAhead + extra; k++)
                if (k >= 0) Add(overpass, solid, Matrix4x4.Translate(new Vector3(0, 0, Z(150 + k * 700))));
        }

        void DrawFloatingDebris(double D, float t)
        {
            const int K = 4;
            for (long i = (long)System.Math.Floor(Lo(D, 30) / 20); i * 20 < D + 500 + extra * 0.5; i++)
            {
                int s = (int)i;
                for (int k = 0; k < 2; k++)
                {
                    if (i < 1 || R(K, s, k * 12) > 0.4f) continue;
                    float z = i * 20 + R(K, s, k * 12 + 1, 0, 20);
                    float x = (R(K, s, k * 12 + 2) < 0.5f ? -1 : 1) * R(K, s, k * 12 + 3, 6f, 50f);
                    float y = R(K, s, k * 12 + 4, 3f, 16f) + Mathf.Sin(t * 0.6f + s * 1.7f + k) * 0.5f;
                    float sc = R(K, s, k * 12 + 5, 0.6f, 2.2f) * 1.6f;
                    var m = debris[(int)(R(K, s, k * 12 + 6) * 4) % 4];
                    var spin = new Vector3(R(K, s, k * 12 + 7, -12, 12), R(K, s, k * 12 + 8, -12, 12), R(K, s, k * 12 + 9, -12, 12));
                    var rot = Quaternion.Euler(R(K, s, k * 12 + 10, 0, 360) + spin.x * t, R(K, s, k * 12 + 11, 0, 360) + spin.y * t, spin.z * t);
                    Add(m, solid, Matrix4x4.TRS(new Vector3(x, y, Z(z)), rot, Vector3.one * sc));
                }
            }
        }

        // ---------------------------------------------------------------- shatter

        /// <summary>Start of a slot range: <paramref name="back"/> m behind the runner (or behindRange), but never
        /// further back than the shatter front has already consumed.</summary>
        double Lo(double D, double back) => System.Math.Max(D - System.Math.Max(back, behindRange), cutZ);

        void UpdateShatter(double D)
        {
            if (!shatter)
            {
                anchored = false;
                cutZ = double.NegativeInfinity;
                Shader.SetGlobalVector("_SB_Shatter", Vector4.zero);
                return;
            }
            if (!anchored) { shatterAnchor = System.Math.Floor(D); anchored = true; }
            ShatterFront = D - shatterGap;
            // everything further back than this is gone for good (sides lag by frontCurve x |x|)
            cutZ = ShatterFront - (fallLength + breakJitter + frontWobble + frontCurve * 600f + 20f);
            float zOff = (float)(originZ - shatterAnchor);
            Shader.SetGlobalVector("_SB_Shatter", new Vector4(1f, (float)(ShatterFront - shatterAnchor), zOff, Mathf.Max(0.5f, cellSize)));
            Shader.SetGlobalVector("_SB_ShatterB", new Vector4(Mathf.Max(0.01f, crackWidth), Mathf.Max(0.01f, fallLength), breakJitter, frontCurve));
            Shader.SetGlobalVector("_SB_ShatterC", new Vector4(fallDepth, maxTilt, frontWobble, 0));
            Shader.SetGlobalVector("_SB_CrackPale", (Vector4)crackPale.linear);
            Shader.SetGlobalVector("_SB_CrackBright", (Vector4)crackBright.linear);
        }

        /// <summary>One plate per grid cell around the front's falling band; the shader keeps only the cells that are
        /// falling and clips each plate to its own Voronoi cell.</summary>
        void DrawShards()
        {
            LastShardCount = 0;
            if (!shatter || shardMaterial == null) return;
            float g = Mathf.Max(0.5f, cellSize);
            if (shardMesh == null || Mathf.Abs(shardMesh.bounds.size.x - 3.2f * g) > 0.01f) shardMesh = BuildShardPlate(g);
            var b = GetBatch(shardMesh, shardMaterial);
            double front = ShatterFront - shatterAnchor;   // shatter frame
            float zOff = (float)(originZ - shatterAnchor);
            int cx = Mathf.CeilToInt(shardHalfWidth / g);
            for (int ix = -cx; ix < cx; ix++)
            {
                float x = (ix + 0.5f) * g;
                double lag = frontCurve * Mathf.Abs(x);
                double hi = front - lag + frontWobble + 2 * g;
                double lo = front - lag - frontWobble - fallLength - breakJitter - 2 * g;
                for (long iz = (long)System.Math.Floor(lo / g); iz * g < hi; iz++)
                    b.list.Add(Matrix4x4.Translate(new Vector3(x, 0, (float)((iz + 0.5) * g) - zOff)));
            }
            LastShardCount = b.list.Count;
        }

        /// <summary>A flat two-sided square, 3.2 cells wide (covers any jittered Voronoi cell around its grid centre).</summary>
        static Mesh BuildShardPlate(float g)
        {
            float h = 1.6f * g;
            var m = new Mesh { name = "StyleB_ShardPlate", hideFlags = HideFlags.DontSave };
            m.vertices = new[] { new Vector3(-h, 0, -h), new Vector3(-h, 0, h), new Vector3(h, 0, h), new Vector3(h, 0, -h) };
            m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            m.uv = new Vector2[4];
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.bounds = new Bounds(Vector3.zero, new Vector3(2 * h, 0.01f, 2 * h));
            return m;
        }

        // ---------------------------------------------------------------- wheat

        void DrawWheat(double D, Vector3 eye, Vector3 fwd)
        {
            if (wheat == null || !drawWheat) return;
            var near = new Batch[3];
            var far = new Batch[3];
            for (int v = 0; v < 3; v++)
            {
                near[v] = wheatLod0[v] != null ? GetBatch(wheatLod0[v], wheat) : null;
                far[v] = wheatLod1[v] != null ? GetBatch(wheatLod1[v], wheat) : null;
            }
            Vector2 f2 = new Vector2(fwd.x, fwd.z).normalized;
            float cosCull = Mathf.Cos(cullHalfAngle * Mathf.Deg2Rad);
            float cell = wheatCell;
            float lod0Sq = lod0Distance * lod0Distance;
            double eyeAbsZ = originZ + eye.z;
            long cz0 = (long)System.Math.Floor(System.Math.Max(eyeAbsZ - (behindRange > 0 ? lod1Distance : 6), cutZ) / cell);
            long cz1 = (long)System.Math.Floor((eyeAbsZ + lod1Distance) / cell);
            int cxr = Mathf.CeilToInt(lod1Distance / cell);
            float cellR = cell * 0.7072f;

            for (long cz = cz0; cz <= cz1; cz++)
            {
                float zLocal = Z(cz * cell);
                for (int cx = -cxr; cx < cxr; cx++)
                {
                    // cell centre relative to the eye
                    float dx = cx * cell + cell * 0.5f - eye.x, dz = zLocal + cell * 0.5f - eye.z;
                    float dist = Mathf.Sqrt(dx * dx + dz * dz);
                    if (dist - cellR > lod1Distance) continue;
                    if (dist > cellR * 1.5f && (dx * f2.x + dz * f2.y) < cosCull * dist - cellR) continue;
                    var data = GetCell(cx, cz);
                    bool allNear = dist + cellR < lod0Distance, allFar = dist - cellR > lod0Distance;
                    for (int v = 0; v < 3; v++)
                    {
                        var arr = data[v];
                        for (int j = 0; j < arr.Length; j++)
                        {
                            var m = arr[j];
                            m.m23 += zLocal;
                            bool isNear = allNear || (!allFar && SqrXZ(m, eye) < lod0Sq);
                            (isNear ? near[v] : far[v])?.list.Add(m);
                        }
                    }
                }
            }
        }

        static float SqrXZ(in Matrix4x4 m, Vector3 e)
        {
            float x = m.m03 - e.x, z = m.m23 - e.z;
            return x * x + z * z;
        }

        Matrix4x4[][] GetCell(int cx, long cz)
        {
            long key = (cz << 16) ^ (cx & 0xffff);
            if (cells.TryGetValue(key, out var data)) return data;
            if (cells.Count > 6000) cells.Clear();

            const int K = 5;
            int seedA = cx, seedB = (int)cz;
            float cell = wheatCell;
            float maxD = Mathf.Max(wheatDensity.x, Mathf.Max(wheatDensity.y, wheatDensity.z));
            int tries = Mathf.RoundToInt(cell * cell * maxD);
            var lists = new[] { new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>() };
            for (int i = 0; i < tries; i++)
            {
                uint h = Hash(K * 7919 + seedA, seedB, i);
                float rx = (h & 0x3ff) / 1024f, rz = ((h >> 10) & 0x3ff) / 1024f;
                float x = (cx + rx) * cell, z = rz * cell;
                float ax = Mathf.Abs(x);
                if (ax < roadClear) continue;
                float dens = ax < 22 ? wheatDensity.x : ax < 70 ? wheatDensity.y : wheatDensity.z;
                uint h2 = Hash(K * 7919 + seedA, seedB, i + 100000);
                if ((h2 & 0xffff) / 65536f * maxD > dens) continue;
                float rot = ((h2 >> 16) & 0x3ff) / 1024f * 360f;
                float sc = 0.85f + ((h >> 20) & 0xff) / 256f * 0.35f;
                int v = (int)((h2 >> 26) % 3);
                lists[v].Add(Matrix4x4.TRS(new Vector3(x, 0, z), Quaternion.Euler(0, rot, 0), Vector3.one * sc));
            }
            data = new[] { lists[0].ToArray(), lists[1].ToArray(), lists[2].ToArray() };
            cells[key] = data;
            return data;
        }

        static Mesh BuildFarPlane()
        {
            var m = new Mesh { name = "StyleB_FarGround", hideFlags = HideFlags.DontSave };
            m.vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(-0.5f, 0, 0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(0.5f, 0, -0.5f) };
            m.colors = new[] { GroundColour, GroundColour, GroundColour, GroundColour };
            m.uv = new Vector2[4];
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.bounds = new Bounds(Vector3.zero, new Vector3(1, 0.01f, 1));
            return m;
        }
    }
}
