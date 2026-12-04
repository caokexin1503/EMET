using UnityEngine;

namespace EMET
{
    /// <summary>The simplest E interaction: play one Ink knot (bookshelf etc.). Phase-dependent lines are written in Ink.</summary>
    public class InkInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] string knot = "bookshelf";
        [SerializeField] Transform promptAnchor;

        public Transform PromptAnchor => promptAnchor != null ? promptAnchor : transform;
        public bool CanInteract => InputGate.State == InputGateState.Full;
        public void Interact() => DialogueRunner.Instance?.Play(knot);
    }
}
