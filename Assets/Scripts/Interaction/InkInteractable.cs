using UnityEngine;

namespace EMET
{
    /// <summary>最简单的 E 交互：播放一个 Ink knot（书架等）。台词按阶段切换写在 Ink 里。</summary>
    public class InkInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] string knot = "bookshelf";
        [SerializeField] Transform promptAnchor;

        public Transform PromptAnchor => promptAnchor != null ? promptAnchor : transform;
        public bool CanInteract => InputGate.State == InputGateState.Full;
        public void Interact() => DialogueRunner.Instance?.Play(knot);
    }
}
