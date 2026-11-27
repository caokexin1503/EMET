using System.Collections;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 镜子：按 E 打开特写面板（96×128 整数倍放大）并播放当前状态独白。
    /// 0 年轻 / 1 中年 / 2 老人 / 3 衰朽 / 4 衰朽+金属骨架闪现 / 5 触手（额头 EMET 字样）。
    /// </summary>
    public class Mirror : MonoBehaviour, IInteractable
    {
        [SerializeField] Transform promptAnchor;
        [SerializeField] GameObject closeupPanel;
        [SerializeField] Animator closeupAnimator;
        [SerializeField] GameObject skeletonFrame;   // 状态 4 闪现
        [SerializeField] GameObject foreheadEmet;    // 状态 5 叠加

        public int State { get; private set; }
        bool isOpen;
        static readonly int StateHash = Animator.StringToHash("state");

        public Transform PromptAnchor => promptAnchor != null ? promptAnchor : transform;
        public bool CanInteract => true;

        void OnEnable() => GameDirector.MirrorStateChanged += SetState;
        void OnDisable() => GameDirector.MirrorStateChanged -= SetState;

        public void SetState(int s) => State = Mathf.Clamp(s, 0, 5);

        public void Interact()
        {
            isOpen = !isOpen;
            if (closeupPanel != null) closeupPanel.SetActive(isOpen);
            if (!isOpen) return;

            if (closeupAnimator != null) closeupAnimator.SetInteger(StateHash, State);
            if (foreheadEmet != null) foreheadEmet.SetActive(State == 5);
            DialogueRunner.Instance?.Play($"mirror_{State}");
            if (State == 4) StartCoroutine(FlashSkeleton());
        }

        IEnumerator FlashSkeleton()
        {
            yield return new WaitForSecondsRealtime(Random.Range(0.5f, 2f));
            if (!isOpen || skeletonFrame == null) yield break;
            skeletonFrame.SetActive(true);
            yield return new WaitForSecondsRealtime(0.08f);
            skeletonFrame.SetActive(false);
        }
    }
}
