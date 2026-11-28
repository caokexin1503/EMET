using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 一块 40 m 地块（ChunkStreamer 从对象池取出时调用 Build）。地面、公路、电线杆是固定的；
    /// 楼、锈车、碎块、断桥按种子摆放，所以每次游玩画面一样。floating = 悬浮碎块段：没有地面，碎块散在空中慢慢自转。
    /// </summary>
    public class FieldChunk : MonoBehaviour, IChunk
    {
        public const float Length = 40f;

        [SerializeField] Transform[] towers = new Transform[0];
        [SerializeField] Transform[] debris = new Transform[0];
        [SerializeField] Transform car;
        [SerializeField] Transform overpass;

        [Header("摆放")]
        [SerializeField, Range(0f, 1f)] float towerChance = 0f;
        [SerializeField] Vector2 towerDistance = new Vector2(24f, 60f);   // 离公路中心
        [SerializeField, Range(0f, 1f)] float carChance = 0f;
        [SerializeField, Range(0f, 1f)] float overpassChance = 0f;
        [SerializeField] bool floating;

        void Update()
        {
            if (!floating) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < debris.Length; i++)
                if (debris[i] != null) debris[i].Rotate(new Vector3(7f + i, 11f - i, 5f) * dt, Space.Self);
        }

        public void Build(int seed)
        {
            var r = new System.Random(seed);
            float Range(float a, float b) => a + (float)r.NextDouble() * (b - a);
            float Side() => r.NextDouble() < 0.5 ? -1f : 1f;

            foreach (var t in towers)
            {
                if (t == null) continue;
                bool on = r.NextDouble() < towerChance;
                t.gameObject.SetActive(on);
                if (!on) continue;
                t.localPosition = new Vector3(Side() * Range(towerDistance.x, towerDistance.y), 0, Range(0f, Length));
                t.localRotation = Quaternion.Euler(Range(-4.5f, 4.5f), Range(0f, 360f), Range(-4.5f, 4.5f));   // ±0.08 rad
            }

            if (car != null)
            {
                bool on = r.NextDouble() < carChance;
                car.gameObject.SetActive(on);
                if (on)
                {
                    car.localPosition = new Vector3(Side() * Range(3.2f, 5f), 0, Range(4f, Length - 4f));
                    car.localRotation = Quaternion.Euler(0, Range(-25f, 25f) + (r.NextDouble() < 0.5 ? 0 : 180), Range(-6f, 6f));
                }
            }

            if (overpass != null)
            {
                bool on = r.NextDouble() < overpassChance;
                overpass.gameObject.SetActive(on);
                if (on) overpass.localPosition = new Vector3(0, 0, Length / 2f);
            }

            foreach (var d in debris)
            {
                if (d == null) continue;
                if (floating)
                {
                    d.gameObject.SetActive(true);
                    d.localPosition = new Vector3(Side() * Range(4f, 70f), Range(-25f, 30f), Range(0f, Length));
                    d.localRotation = Quaternion.Euler(Range(0, 360), Range(0, 360), Range(0, 360));
                    d.localScale = Vector3.one * Range(0.8f, 3f);
                }
                else
                {
                    bool on = r.NextDouble() < 0.6;
                    d.gameObject.SetActive(on);
                    if (!on) continue;
                    // 碎块原点在包围盒中心：放在地上时抬高约半个高度，再往下埋一点
                    d.localPosition = new Vector3(Side() * Range(4f, 28f), Range(0.1f, 0.6f), Range(0f, Length));
                    d.localRotation = Quaternion.Euler(Range(-20, 20), Range(0, 360), Range(-20, 20));
                    d.localScale = Vector3.one;
                }
            }
        }
    }
}
