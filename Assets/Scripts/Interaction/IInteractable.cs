using UnityEngine;

namespace EMET
{
    /// <summary>E interaction: bookshelf books, mirror, glass, doctor (dialogue), letters.</summary>
    public interface IInteractable
    {
        Transform PromptAnchor { get; }
        bool CanInteract { get; }
        void Interact();
    }
}
