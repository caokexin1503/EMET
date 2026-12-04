#if DEVELOPMENT_BUILD || UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace EMET
{
    /// <summary>
    /// 开发版调试面板（F1 开关；F 键快进 1 分钟，按住连续快进）：时间倍率、跳转事件、加载 Field3D、显示状态、清除通关标记。
    /// 正式版整个文件被编译掉。
    /// </summary>
    public class DebugPanel : MonoBehaviour
    {
        bool visible;
        Vector2 scroll;
        string fieldStart = "0";
        static readonly float[] Multipliers = { 1f, 10f, 60f };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var go = new GameObject("[DebugPanel]");
            DontDestroyOnLoad(go);
            go.AddComponent<DebugPanel>();
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame) visible = !visible;
            // 测试用（PhilC 2026-12-03/04）：F 键快进 1 分钟；按住 F = 不停地单点 F（0.4 秒后每 0.25 秒一次）
            var kb = Keyboard.current;
            if (kb == null || GameDirector.Instance == null) { fHeld = -1f; return; }
            if (kb.fKey.wasPressedThisFrame) { GameDirector.Instance.DebugAdvance(60f); fHeld = 0f; nextRepeat = RepeatDelay; }
            else if (kb.fKey.isPressed && fHeld >= 0f)
            {
                fHeld += Time.unscaledDeltaTime;
                while (fHeld >= nextRepeat) { GameDirector.Instance.DebugAdvance(60f); nextRepeat += RepeatEvery; }
            }
            else fHeld = -1f;
        }

        const float RepeatDelay = 0.4f, RepeatEvery = 0.25f;
        float fHeld = -1f, nextRepeat;

        void OnGUI()
        {
            if (!visible) return;
            GUILayout.BeginArea(new Rect(10, 10, 360, Screen.height - 20), GUI.skin.box);
            var gd = GameDirector.Instance;
            var fd = FieldDirector.Instance;

            if (gd != null)
            {
                GUILayout.Label($"现实时间 {TimelineEvent.FormatTime(gd.Elapsed)}   飞船年 {gd.ShipYear:F0}");
                GUILayout.Label($"阶段 {gd.Phase}   门控 {InputGate.State}   观测值 {Observation.Value:F2}");
                var zoom = FindFirstObjectByType<PixelZoomController>();
                if (zoom != null) GUILayout.Label($"缩放 {zoom.ZoomValue:F2}x");

                GUILayout.BeginHorizontal();
                foreach (var m in Multipliers)
                    if (GUILayout.Button($"×{m}")) gd.timeMultiplier = m;
                GUILayout.EndHorizontal();

                if (gd.Config != null)
                {
                    scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(260));
                    for (int i = 0; i < gd.Config.events.Count; i++)
                    {
                        var e = gd.Config.events[i];
                        string mark = i < gd.NextEventIndex ? "✓ " : "  ";
                        if (GUILayout.Button(mark + e, GUI.skin.label)) gd.DebugJumpTo(e.time);
                    }
                    GUILayout.EndScrollView();
                }
            }

            if (fd != null)
            {
                var runner = FindFirstObjectByType<FieldRunner>();
                GUILayout.Label($"3D {fd.Elapsed:F1}s  {fd.Segment}  门控 {InputGate.State}");
                if (runner != null) GUILayout.Label($"速度 {runner.Speed:F1} m/s  距离 {runner.Distance:F0} m");
                GUILayout.BeginHorizontal();
                foreach (var m in Multipliers)
                    if (GUILayout.Button($"×{m}")) fd.timeMultiplier = m;
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(8);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Field3D 起始秒", GUILayout.Width(100));
            fieldStart = GUILayout.TextField(fieldStart);
            if (GUILayout.Button("加载 Field3D"))
            {
                float.TryParse(fieldStart, out var s);
                SceneManager.sceneLoaded += JumpField;
                pendingFieldStart = s;
                SceneManager.LoadScene(SceneLoader.Field3D);
            }
            GUILayout.EndHorizontal();

            if (GUILayout.Button($"清除通关标记（当前 {(CompletionFlag.IsCompleted ? "已通关" : "未通关")}）"))
                CompletionFlag.Clear();

            GUILayout.EndArea();
        }

        float pendingFieldStart;

        void JumpField(Scene s, LoadSceneMode m)
        {
            SceneManager.sceneLoaded -= JumpField;
            if (FieldDirector.Instance != null) FieldDirector.Instance.DebugJumpTo(pendingFieldStart);
        }
    }
}
#endif
