using System.Collections.Generic;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 40 m chunks, 6 kept ahead and 1 behind; all from an object pool, no Instantiate at runtime.
    /// Above about 1000 m/s chunk generation stops and only particles remain. Ruin assembly uses fixed seeds so it looks the same every time.
    /// </summary>
    public class ChunkStreamer : MonoBehaviour
    {
        [SerializeField] FieldRunner runner;
        [SerializeField] GameObject[] chunkPrefabs;   // by chunk type: wheat field / field + ruins / ruined street / floating debris
        [SerializeField] int poolPerType = 8;
        [SerializeField] float chunkLength = 40f;
        [SerializeField] int ahead = 6, behind = 1;
        [SerializeField] float stopSpawningAboveSpeed = 1000f;
        [SerializeField] int seed = 20261126;

        readonly List<Queue<GameObject>> pools = new List<Queue<GameObject>>();
        readonly LinkedList<(GameObject go, int type)> live = new LinkedList<(GameObject, int)>();
        float nextZ;
        System.Random rng;

        /// <summary>Chunk type to generate (index into chunkPrefabs); -1 = stop generating.</summary>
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
                go.SetActive(false); // TODO: play the dissolve before recycling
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

    /// <summary>Chunk prefabs can implement this interface to reassemble with a deterministic seed (e.g. random rotation and scale of ruin modules).</summary>
    public interface IChunk { void Build(int seed); }
}
