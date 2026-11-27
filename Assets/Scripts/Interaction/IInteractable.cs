using UnityEngine;

namespace EMET
{
    /// <summary>E 交互：书架书本、镜子、玻璃、博士（对话）、信件。</summary>
    public interface IInteractable
    {
        Transform PromptAnchor { get; }
        bool CanInteract { get; }
        void Interact();
    }
}
