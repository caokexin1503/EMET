using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EMET
{
    /// <summary>
    /// 麦田：大量麦丛用 Graphics.RenderMeshInstanced 画，不建 GameObject、不加碰撞体（《ArtPipeline》2.7.1 第 6 条）。
    /// 主角前方按 cellSize 分格，每格用格坐标做种子撒点（每次游玩一样），公路两侧留空。
    /// 0–25 m 画 LOD0，25–80 m 画 LOD1，再远不画（雾和地面的 Wheat Dark 代替）。主角不能回头，身后的格子不画。
    /// density 由 FieldDirector 随片段调低（麦田 → 废墟 → 无）。浮动原点平移时清空缓存重算。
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
        [Tooltip("每平方米的麦丛数。")]
        [SerializeField] float clumpsPerSquareMeter = 2.2f;
        [Tooltip("公路中心两侧不种（米）。")]
        [SerializeField] float roadHalfWidth = 3.4f;
        [SerializeField] bool castShadows = true;
        [Range(0f, 1f)] public float density = 1f;

        struct Clump { public Vector3 pos; public float rot, scale; public int variant; public float keep; }

        readonly Dictionary<Vector2Int, Clump[]> cells = new Dictionary<Vector2Int, Clump[]>();
        readonly List<Matrix4x4>[] near = { new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>() };
        readonly List<Matrix4x4>[] far = { new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>() };
        readonly Matrix4x4[] batch = new Matrix4x4[1023];
        Vector3 shift;   // 浮动原点累计平移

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
            if (cells.Count > 4000) cells.Clear();   // 跑远之后丢掉身后的缓存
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
