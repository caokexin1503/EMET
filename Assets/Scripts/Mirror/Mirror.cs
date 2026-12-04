using System.Collections;
using System;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 镜子：按 E 打开特写面板（MirrorCloseup，240×320 按 3 倍放大）并播放当前状态独白，再按 E 关闭。
    /// 0 年轻 / 1 中年 / 2 老人 / 3 衰朽 / 4 衰朽+金属骨架闪现 / 5 触手（额头 EMET 字样）。
    /// 场景里的镜面只有一个模糊的倒影（MirrorReflection）：想看清就必须按 E。
    ///
    /// 照镜子（PhilC 2026-12-04）：按 E → 主角转向镜子（暂用伸手动作）→ 世界画面以镜面为中心 pushSeconds 内推近、
    /// 周围变暗，推到镜面和特写面板对齐 → 特写“对焦”出现。关上时反过来：特写糊掉淡出 → 镜头拉回。
    /// 主角一动（或进入 AutoWalk）就关上。
    /// </summary>
    public class Mirror : MonoBehaviour, IInteractable
    {
        [SerializeField] Transform promptAnchor;
        [SerializeField] MirrorCloseup closeup;
        [SerializeField] Transform player;

        [Header("推近镜面")]
        [SerializeField] PixelZoomController screen;
        [Tooltip("镜面（世界坐标）：推近时对准它的中心，并让它的高度变成特写里脸的高度。")]
        [SerializeField] Rect glass = new Rect(-1.0625f, 0.75f, 1.8125f, 3.75f);
        [SerializeField] float pushSeconds = 0.6f;
        [SerializeField] float pullSeconds = 0.45f;
        [Tooltip("推近时周围压暗到多少。")]
        [SerializeField] float pushDim = 0.55f;
        [Tooltip("特写里脸的中心（UI 参考像素，相对屏幕中心）和高度。")]
        [SerializeField] Vector2 closeupCenter = new Vector2(0f, -12f);
        [SerializeField] float closeupHeight = 960f;

        float openedX;
        bool busy;
        Coroutine routine;

        public int State { get; private set; }
        public static event Action<int> Opened;   // 镜子状态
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
                // 推到七成时特写开始对焦出现
                if (!started && t >= pushSeconds * 0.7f) { started = true; ShowCloseup(); }
                yield return null;
            }
            Push(1f);
            if (!started) ShowCloseup();
            busy = false;
        }

        [Tooltip("特写打开时，独白气泡放在镜子右边（UI 参考像素，相对屏幕中心）。")]
        [SerializeField] Vector2 monologueAt = new Vector2(690f, 120f);

        void ShowCloseup()
        {
            if (DialogueRunner.Instance != null) DialogueRunner.Instance.ScreenAnchor = monologueAt;
            closeup.Open(State);
            Opened?.Invoke(State);
            DialogueRunner.Instance?.Play($"mirror_{State}");
        }

        /// <summary>0 = 正常画面，1 = 镜面和特写对齐、周围压暗。</summary>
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
