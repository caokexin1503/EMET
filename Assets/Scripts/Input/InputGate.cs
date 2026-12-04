using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EMET
{
    /// <summary>Gate states (Technical Design · input gating and the two losses of control).</summary>
    public enum InputGateState
    {
        Full = 0,      // A D E active (Phase 2 through the first half of Phase 5)
        NoA = 1,       // cannot go left
        AutoWalk = 2,  // Phase 5 walk to the glass: A D E inactive, but the "click" still plays
        WOnly = 3,     // first half of Phase 6: walk only while W is held
        Driven = 4,    // middle of Phase 6: releasing W does not slow down
        None = 5,      // nothing active
    }

    /// <summary>
    /// The single input entry point. Pressing a key and getting no response is itself part of the intended experience,
    /// so presses swallowed by the gate still fire SwallowedPress (used to play the "click").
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
        /// <summary>Esc ignores the gate: it only shows the "Quit?" confirmation and the game keeps running.</summary>
        public bool QuitPressed => quit.WasPressedThisFrame();
    }
}
