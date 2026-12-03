using System;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 镜子：按 E 打开特写面板（MirrorCloseup，240×320 按 3 倍放大）并播放当前状态独白，再按 E 关闭。
    /// 0 年轻 / 1 中年 / 2 老人 / 3 衰朽 / 4 衰朽+金属骨架闪现 / 5 触手（额头 EMET 字样）。
    /// 场景里的镜面只是书房背景上的色块，不实时反射主角：想看清就必须按 E。
    /// </summary>
    public class Mirror : MonoBehaviour, IInteractable
    {
        [SerializeField] Transform promptAnchor;
        [SerializeField] MirrorCloseup closeup;
        [Tooltip("主角离开镜子这么远（单位）时自动关上特写。")]
        [SerializeField] float autoCloseDistance = 2.5f;
        [SerializeField] Transform player;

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
            closeup.Open(State);
            Opened?.Invoke(State);
            DialogueRunner.Instance?.Play($"mirror_{State}");
        }

        void Update()
        {
            if (closeup == null || !closeup.IsOpen) return;
            bool walkedAway = player != null && Mathf.Abs(player.position.x - PromptAnchor.position.x) > autoCloseDistance;
            if (walkedAway || InputGate.State == InputGateState.AutoWalk) Close();
        }

        void Close()
        {
            closeup.Close();
            Closed?.Invoke();
        }
    }
}
