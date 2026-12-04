using System;
using UnityEngine;

namespace EMET
{
    public enum FieldSegment { Rules, Waking, Ruins, Airborne, Geometry, Footsteps, Done }

    /// <summary>
    /// The 3D wheat field section's own timer (about 4 minutes). Takes over from GameDirector on entering Field3D.
    /// 0:00 principle → 0:20 wheat field → 1:00 ruins → 1:50 lift-off → 2:30 geometry → 3:40 only footsteps → 4:00 mov.
    /// </summary>
    public class FieldDirector : MonoBehaviour
    {
        public static FieldDirector Instance { get; private set; }
        public static event Action<FieldSegment> SegmentChanged;

        [SerializeField] FieldRunner runner;
        [Tooltip("Opening black-screen principle: \"do not harm humans\" fades, leaving only \"move forward\".")]
        [SerializeField] UI.PrincipleSequence principle;
        [Tooltip("Ending: full black → mov → write the completion flag → back to the title.")]
        [SerializeField] UI.EndSequence ending;

        [Header("World")]
        [SerializeField] ChunkStreamer streamer;
        [SerializeField] WheatField wheat;
        [SerializeField] FieldFarGround farGround;
        [Tooltip("Debug: start at this second (20 = skip the opening principle and run with W right away). Keep 0 for the real flow.")]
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
        /// The world changes over time: chunk type 0 wheat field → 1 field with ruins → 2 ruined street → 3 floating debris → no more chunks;
        /// wheat density 1 → 0.3 → 0.05 → 0; the distant ground disappears once the floating section begins.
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

            // WOnly → Driven: speed above vDrive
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
