using System.Collections.Generic;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 地块 40 m，前方保持 6 块，身后保留 1 块；全部来自对象池，运行时不 Instantiate。
    /// 超过约 1000 m/s 停止生成地块，只留粒子。废墟拼装用固定种子，保证每次画面一样。
    /// </summary>
    public class ChunkStreamer : MonoBehaviour
    {
        [SerializeField] FieldRunner runner;
        [SerializeField] GameObject[] chunkPrefabs;   // 按地块类型：麦田/麦田+废墟/废墟街道/悬浮碎块
        [SerializeField] int poolPerType = 8;
        [SerializeField] float chunkLength = 40f;
        [SerializeField] int ahead = 6, behind = 1;
        [SerializeField] float stopSpawningAboveSpeed = 1000f;
        [SerializeField] int seed = 20261126;

        readonly List<Queue<GameObject>> pools = new List<Queue<GameObject>>();
        readonly LinkedList<(GameObject go, int type)> live = new LinkedList<(GameObject, int)>();
        float nextZ;
        System.Random rng;

        /// <summary>要生成的地块类型（chunkPrefabs 的下标）；-1 = 不再生成。</summary>
        public int CurrentType { get; set; }

        void Awake()
        {
            rng = new System.Random(seed);
            foreach (var prefab in chunkPrefabs)
            {
                var q = new Queue<GameObject>();
                for (int i = 0; i < poolPerType && prefab != null; i++)
                {
                    var go = Instantiate(prefab, transform);
                    go.SetActive(false);
                    q.Enqueue(go);
                }
                pools.Add(q);
            }
            FloatingOrigin.Shifted += o => nextZ += o.z;
        }

        void Update()
        {
            if (runner == null || pools.Count == 0) return;
            float z = runner.transform.position.z;

            if (runner.Speed < stopSpawningAboveSpeed && CurrentType >= 0)
                while (nextZ < z + ahead * chunkLength) Spawn();

            while (live.Count > 0 && live.First.Value.go.transform.position.z + chunkLength < z - behind * chunkLength)
            {
                var (go, type) = live.First.Value;
                live.RemoveFirst();
                go.SetActive(false); // TODO: 先播放溶解再回收
                pools[type].Enqueue(go);
            }
        }

        void Spawn()
        {
            int type = Mathf.Clamp(CurrentType, 0, pools.Count - 1);
            if (pools[type].Count == 0) { nextZ += chunkLength; return; }
            var go = pools[type].Dequeue();
            go.transform.SetPositionAndRotation(new Vector3(0, 0, nextZ), Quaternion.identity);
            go.SetActive(true);
            if (go.TryGetComponent(out IChunk chunk)) chunk.Build(rng.Next());
            live.AddLast((go, type));
            nextZ += chunkLength;
        }
    }

    /// <summary>地块 Prefab 可实现此接口，用确定性种子重新拼装（例如废墟模块随机旋转缩放）。</summary>
    public interface IChunk { void Build(int seed); }
}
