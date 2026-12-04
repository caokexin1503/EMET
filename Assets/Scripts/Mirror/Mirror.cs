using System.Collections;
using System;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// The mirror: E opens the close-up panel (MirrorCloseup, 240×320 at 3×) and plays the current state's monologue; E again closes it.
    /// 0 young / 1 middle-aged / 2 old / 3 decaying / 4 decaying + metal skull flash / 5 tentacles (EMET on the forehead).
    /// The mirror in the scene only shows a blurry reflection (MirrorReflection): to see clearly you have to press E.
    ///
    /// Looking in the mirror (PhilC 2026-12-04): E → the protagonist turns to the mirror (reach animation for now) → the world view pushes in on the mirror surface over pushSeconds,
    /// dimming the surroundings, until the surface lines up with the close-up panel → the close-up "focuses" in. Closing reverses it: the close-up blurs and fades → the camera pulls back.
    /// Any movement by the protagonist (or entering AutoWalk) closes it.
    /// </summary>
    public class Mirror : MonoBehaviour, IInteractable
    {
        [SerializeField] Transform promptAnchor;
        [SerializeField] MirrorCloseup closeup;
        [SerializeField] Transform player;

        [Header("Push in on the mirror")]
        [SerializeField] PixelZoomController screen;
        [Tooltip("Mirror surface (world coordinates): the push-in centers on it and scales its height to the face height in the close-up.")]
        [SerializeField] Rect glass = new Rect(-1.0625f, 0.75f, 1.8125f, 3.75f);
        [SerializeField] float pushSeconds = 0.6f;
        [SerializeField] float pullSeconds = 0.45f;
        [Tooltip("How dark the surroundings get during the push-in.")]
        [SerializeField] float pushDim = 0.55f;
        [Tooltip("Center (UI reference pixels, relative to screen center) and height of the face in the close-up.")]
        [SerializeField] Vector2 closeupCenter = new Vector2(0f, -12f);
        [SerializeField] float closeupHeight = 960f;

        float openedX;
        bool busy;
        Coroutine routine;

        public int State { get; private set; }
        public static event Action<int> Opened;   // mirror state
        public static event Action Closed;

        public Transform PromptAnchor => promptAnchor != null ? promptAnchor : transform;
        public bool CanInteract => true;

        void OnEnable() => GameDirector.MirrorStateChanged += SetState;
        void OnDisable() => GameDirector.MirrorStateChanged -= SetState;

        public void SetState(int s) => State = Mathf.Clamp(s, 0, 5);

        public void Interact()
        {
            if (closeup == null) return;
            if (closeup.IsOpen) { Close(); return; }
            if (busy) return;
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(OpenRoutine());
        }

        IEnumerator OpenRoutine()
        {
            busy = true;
            var pc = player != null ? player.GetComponent<PlayerController2D>() : null;
            if (pc != null) pc.FaceTowards(glass.center.x);
            openedX = player != null ? player.position.x : 0f;
            if (screen == null) screen = FindFirstObjectByType<PixelZoomController>();
            bool started = false;
            for (float t = 0; t < pushSeconds; t += Time.unscaledDeltaTime)
            {
                float k = Ease(t / pushSeconds);
                Push(k);
                // At 70% of the push-in the close-up starts focusing in
                if (!started && t >= pushSeconds * 0.7f) { started = true; ShowCloseup(); }
                yield return null;
            }
            Push(1f);
            if (!started) ShowCloseup();
            busy = false;
        }

        [Tooltip("While the close-up is open, the monologue bubble sits to the right of the mirror (UI reference pixels, relative to screen center).")]
        [SerializeField] Vector2 monologueAt = new Vector2(690f, 120f);

        void ShowCloseup()
        {
            if (DialogueRunner.Instance != null) DialogueRunner.Instance.ScreenAnchor = monologueAt;
            closeup.Open(State);
            Opened?.Invoke(State);
            DialogueRunner.Instance?.Play($"mirror_{State}");
        }

        /// <summary>0 = normal view, 1 = mirror surface aligned with the close-up and surroundings dimmed.</summary>
        void Push(float k)
        {
            if (screen == null) return;
            float full = closeupHeight / Mathf.Max(1f, screen.ScreenHeightOf(glass.height));
            float s = Mathf.Lerp(1f, Mathf.Max(1f, full), k);
            screen.SetPush(new Vector3(glass.center.x, glass.center.y, 0f), s, Vector2.Lerp(Vector2.zero, closeupCenter, k));
            screen.WorldBrightness = Mathf.Lerp(1f, pushDim, k);
        }

        IEnumerator CloseRoutine()
        {
            busy = true;
            if (DialogueRunner.Instance != null) DialogueRunner.Instance.ScreenAnchor = null;
            closeup.Close();
            Closed?.Invoke();
            yield return Wait(0.2f);
            for (float t = 0; t < pullSeconds; t += Time.unscaledDeltaTime)
            {
                Push(1f - Ease(t / pullSeconds));
                yield return null;
            }
            Push(0f);
            busy = false;
        }

        static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }

        void Update()
        {
            if (closeup == null || !closeup.IsOpen || busy) return;
            bool moved = player != null && Mathf.Abs(player.position.x - openedX) > 0.05f;
            if (moved || InputGate.State == InputGateState.AutoWalk) Close();
        }

        void Close()
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(CloseRoutine());
        }
    }
}
