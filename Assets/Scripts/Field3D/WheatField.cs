using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EMET
{
    /// <summary>
    /// Wheat field: large numbers of clumps drawn with Graphics.RenderMeshInstanced, no GameObjects, no colliders (ArtPipeline 2.7.1 item 6).
    /// The area ahead of the player is divided into cellSize cells, each scattered using its cell coordinates as a seed (identical every playthrough), with the road kept clear.
    /// LOD0 at 0–25 m, LOD1 at 25–80 m, nothing beyond (fog and the Wheat Dark ground stand in). The player can't look back, so cells behind are not drawn.
    /// FieldDirector lowers density by section (wheat field → ruins → none). The cache is cleared and rebuilt when the floating origin shifts.
    /// </summary>
    public class WheatField : MonoBehaviour
    {
        [SerializeField] Transform viewer;
        [SerializeField] Mesh[] lod0 = new Mesh[3];
        [SerializeField] Mesh[] lod1 = new Mesh[3];
        [SerializeField] Material material;
        [SerializeField] float cellSize = 8f;
        [SerializeField] float lod0Distance = 25f;
        [SerializeField] float lod1Distance = 80f;
        [Tooltip("Wheat clumps per square meter.")]
        [SerializeField] float clumpsPerSquareMeter = 2.2f;
        [Tooltip("Keep clear on each side of the road center (meters).")]
        [SerializeField] float roadHalfWidth = 3.4f;
        [SerializeField] bool castShadows = true;
        [Range(0f, 1f)] public float density = 1f;

        struct Clump { public Vector3 pos; public float rot, scale; public int variant; public float keep; }

        readonly Dictionary<Vector2Int, Clump[]> cells = new Dictionary<Vector2Int, Clump[]>();
        readonly List<Matrix4x4>[] near = { new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>() };
        readonly List<Matrix4x4>[] far = { new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>() };
        readonly Matrix4x4[] batch = new Matrix4x4[1023];
        Vector3 shift;   // accumulated floating-origin shift

        void OnEnable() => FloatingOrigin.Shifted += OnShift;
        void OnDisable() => FloatingOrigin.Shifted -= OnShift;
        void OnShift(Vector3 offset) { shift += offset; cells.Clear(); }

        void LateUpdate() => Draw();

        public void Draw()
        {
            if (viewer == null || material == null || density <= 0f) return;
            foreach (var l in near) l.Clear();
            foreach (var l in far) l.Clear();

            Vector3 v = viewer.position;
            int r = Mathf.CeilToInt(lod1Distance / cellSize);
            int cz0 = Mathf.FloorToInt((v.z - shift.z - 4f) / cellSize);
            int cx0 = Mathf.FloorToInt((v.x - shift.x) / cellSize);
            float lod0Sq = lod0Distance * lod0Distance, lod1Sq = lod1Distance * lod1Distance;
            for (int cz = cz0; cz <= cz0 + r; cz++)
                for (int cx = cx0 - r; cx <= cx0 + r; cx++)
                {
                    var key = new Vector2Int(cx, cz);
                    if (!cells.TryGetValue(key, out var clumps)) { clumps = Build(key); cells[key] = clumps; }
                    foreach (var c in clumps)
                    {
                        if (c.keep > density) continue;
                        Vector3 p = c.pos + shift;
                        Vector3 d = p - v; d.y = 0;
                        float sq = d.sqrMagnitude;
                        if (sq > lod1Sq || d.z < -4f) continue;
                        var m = Matrix4x4.TRS(p, Quaternion.Euler(0, c.rot, 0), Vector3.one * c.scale);
                        (sq < lod0Sq ? near : far)[c.variant].Add(m);
                    }
                }
            for (int i = 0; i < 3; i++)
            {
                Submit(lod0.Length > i ? lod0[i] : null, near[i], castShadows);
                Submit(lod1.Length > i ? lod1[i] : null, far[i], false);
            }
            if (cells.Count > 4000) cells.Clear();   // drop the cache behind after running far
        }

        void Submit(Mesh mesh, List<Matrix4x4> list, bool shadows)
        {
            if (mesh == null || list.Count == 0) return;
            var rp = new RenderParams(material)
            {
                shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
                receiveShadows = true,
                worldBounds = new Bounds(viewer.position, Vector3.one * (lod1Distance * 2.5f)),
            };
            for (int start = 0; start < list.Count; start += batch.Length)
            {
                int n = Mathf.Min(batch.Length, list.Count - start);
                list.CopyTo(start, batch, 0, n);
                Graphics.RenderMeshInstanced(rp, mesh, 0, batch, n);
            }
        }

        Clump[] Build(Vector2Int key)
        {
            var rng = new System.Random(key.x * 73856093 ^ key.y * 19349663);
            int count = Mathf.RoundToInt(cellSize * cellSize * clumpsPerSquareMeter);
            var list = new List<Clump>(count);
            for (int i = 0; i < count; i++)
            {
                float x = (key.x + (float)rng.NextDouble()) * cellSize;
                float z = (key.y + (float)rng.NextDouble()) * cellSize;
                float keep = (float)rng.NextDouble();
                if (Mathf.Abs(x) < roadHalfWidth) continue;
                list.Add(new Clump
                {
                    pos = new Vector3(x, 0, z),
                    rot = (float)rng.NextDouble() * 360f,
                    scale = 0.85f + (float)rng.NextDouble() * 0.35f,
                    variant = rng.Next(3),
                    keep = keep,
                });
            }
            return list.ToArray();
        }
    }
}
