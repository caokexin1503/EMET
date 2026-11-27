using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EMET
{
    /// <summary>门控状态（技术总纲·输入门控与两次失控）。</summary>
    public enum InputGateState
    {
        Full = 0,      // A D E 有效（阶段二至五前半）
        NoA = 1,       // 不能向左
        AutoWalk = 2,  // 阶段五走向玻璃：A D E 无效，但仍播放“咔嗒”
        WOnly = 3,     // 阶段六前半：按住 W 才走
        Driven = 4,    // 阶段六中段：松开 W 速度不降
        None = 5,      // 全部无效
    }

    /// <summary>
    /// 唯一的输入入口。玩家按了键但没有反应，本身就是要传达的体验，
    /// 所以被门控吞掉的按键仍会触发 SwallowedPress（用于播放“咔嗒”声）。
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public class InputGate : MonoBehaviour
    {
        public static InputGate Instance { get; private set; }
        public static InputGateState State { get; private set; } = InputGateState.Full;
        public static event Action<InputGateState> StateChanged;
        public static event Action SwallowedPress;

        [SerializeField] InputActionAsset actions;

        InputAction left, right, interact, forward, quit;

        void Awake()
        {
            Instance = this;
            var ship = actions.FindActionMap("Ship2D", true);
            left = ship.FindAction("Left", true);
            right = ship.FindAction("Right", true);
            interact = ship.FindAction("Interact", true);
            quit = ship.FindAction("Quit", true);
            forward = actions.FindActionMap("Field3D", true).FindAction("Forward", true);
            actions.Enable();
        }

        void OnEnable() => GameDirector.InputGateRequested += Set;
        void OnDisable() => GameDirector.InputGateRequested -= Set;
        void OnDestroy() { if (Instance == this) Instance = null; }

        public static void Set(InputGateState s)
        {
            if (State == s) return;
            Debug.Log($"[InputGate] {State} → {s} @ {Time.realtimeSinceStartup:F1}s");
            State = s;
            StateChanged?.Invoke(s);
        }

        void Update()
        {
            bool any = left.IsPressed() || right.IsPressed() || interact.IsPressed() || forward.IsPressed();
            if (any) Observation.NotifyInput();

            if (State == InputGateState.AutoWalk || State == InputGateState.None)
            {
                if (left.WasPressedThisFrame() || right.WasPressedThisFrame() || interact.WasPressedThisFrame()
                    || forward.WasPressedThisFrame())
                    SwallowedPress?.Invoke();
            }
        }

        public bool Left => State == InputGateState.Full && left.IsPressed();
        public bool Right => (State == InputGateState.Full || State == InputGateState.NoA) && right.IsPressed();
        public bool InteractPressed =>
            (State == InputGateState.Full || State == InputGateState.NoA) && interact.WasPressedThisFrame();
        public bool Forward => (State == InputGateState.WOnly || State == InputGateState.Driven) && forward.IsPressed();
        /// <summary>Esc 不受门控：只弹“退出？”确认，游戏继续。</summary>
        public bool QuitPressed => quit.WasPressedThisFrame();
    }
}
