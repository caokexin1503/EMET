using System;
using UnityEngine;

namespace EMET
{
    public enum FieldSegment { Rules, Waking, Ruins, Airborne, Geometry, Footsteps, Done }

    /// <summary>
    /// 3D 麦田段（约 4 分钟）自己的计时器。进入 Field3D 后接管 GameDirector。
    /// 0:00 守则 → 0:20 麦田 → 1:00 废墟 → 1:50 腾空 → 2:30 几何体 → 3:40 只剩脚步 → 4:00 mov。
    /// </summary>
    public class FieldDirector : MonoBehaviour
    {
        public static FieldDirector Instance { get; private set; }
        public static event Action<FieldSegment> SegmentChanged;

        [SerializeField] FieldRunner runner;
        [Tooltip("开头黑屏守则：do not harm humans 褪去，只剩 move forward。")]
        [SerializeField] UI.PrincipleSequence principle;
        [Tooltip("结尾：全黑 → mov → 写通关标记 → 回到标题。")]
        [SerializeField] UI.EndSequence ending;

        [Header("世界")]
        [SerializeField] ChunkStreamer streamer;
        [SerializeField] WheatField wheat;
        [SerializeField] FieldFarGround farGround;
        [Tooltip("调试用：从第几秒开始（20 = 跳过开头守则，直接按 W 跑）。正式流程保持 0。")]
        [SerializeField] float startAt = 0f;
        [SerializeField] float[] segmentStarts = { 0f, 20f, 60f, 110f, 150f, 220f, 240f };

        public float Elapsed { get; private set; }
        public FieldSegment Segment { get; private set; } = FieldSegment.Rules;

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        public float timeMultiplier = 1f;
        public void DebugJumpTo(float seconds)
        {
            Elapsed = seconds;
            if (seconds >= segmentStarts[1]) SkipPrinciple();
        }
#endif

        void Awake()
        {
            Instance = this;
            InputGate.Set(InputGateState.None);
        }

        void Start()
        {
            if (startAt > 0f) { Elapsed = startAt; if (startAt >= segmentStarts[1]) { SkipPrinciple(); return; } }
            if (principle != null) StartCoroutine(PlayPrinciple());
        }

        void SkipPrinciple()
        {
            StopAllCoroutines();
            if (principle != null) principle.gameObject.SetActive(false);
        }

        /// <summary>
        /// 世界随时间变化：地块类型 0 麦田 → 1 麦田夹废墟 → 2 废墟街道 → 3 悬浮碎块 → 不再生成；
        /// 麦田密度 1 → 0.3 → 0.05 → 0；悬浮段开始后远处地面消失。
        /// </summary>
        void UpdateWorld()
        {
            float t = Elapsed;
            if (streamer != null)
                streamer.CurrentType = t < 60f ? 0 : t < 80f ? 1 : t < 110f ? 2 : t < 150f ? 3 : -1;
            if (wheat != null)
                wheat.density = t < 60f ? 1f : t < 80f ? Mathf.Lerp(1f, 0.3f, (t - 60f) / 20f) : t < 110f ? 0.05f : 0f;
            if (farGround != null) farGround.visible = t < 110f;
        }

        System.Collections.IEnumerator PlayPrinciple()
        {
            yield return principle.Play();
            yield return principle.FadeOut(3f);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            dt *= timeMultiplier;
#endif
            Elapsed += dt;

            var seg = Segment;
            for (int i = segmentStarts.Length - 1; i >= 0; i--)
                if (Elapsed >= segmentStarts[i]) { seg = (FieldSegment)i; break; }
            if (seg != Segment) Enter(seg);
            UpdateWorld();

            // WOnly → Driven：速度超过 vDrive
            if (InputGate.State == InputGateState.WOnly && runner != null && runner.Speed >= runner.vDrive)
                InputGate.Set(InputGateState.Driven);
        }

        void Enter(FieldSegment s)
        {
            Segment = s;
            Debug.Log($"[FieldDirector] {Elapsed:F1}s → {s}");
            switch (s)
            {
                case FieldSegment.Waking: InputGate.Set(InputGateState.WOnly); break;
                case FieldSegment.Airborne: InputGate.Set(InputGateState.None); break;
                case FieldSegment.Done:
                    if (ending != null) ending.Play();
                    else
                    {
                        CompletionFlag.MarkCompleted();
                        SceneLoader.Load(SceneLoader.Boot);
                    }
                    break;
            }
            SegmentChanged?.Invoke(s);
        }
    }
}
