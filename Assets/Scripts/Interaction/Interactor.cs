using System.Collections.Generic;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 挂在主角身上。进入触发区时显示 [E]，多个重叠取最近的；有未读信件时信件优先。
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Interactor : MonoBehaviour
    {
        [SerializeField] LetterSystem letters;
        [SerializeField] GameObject prompt; // 头顶 [E] 提示（UI 层）

        readonly List<IInteractable> inRange = new List<IInteractable>();

        public IInteractable Current { get; private set; }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent(out IInteractable i) && !inRange.Contains(i)) inRange.Add(i);
        }

        void OnTriggerExit2D(Collider2D other)
        {
            if (other.TryGetComponent(out IInteractable i)) inRange.Remove(i);
        }

        void Update()
        {
            Current = Nearest();
            if (prompt != null) prompt.SetActive(Current != null && InputGate.State == InputGateState.Full);

            var gate = InputGate.Instance;
            if (gate == null || !gate.InteractPressed) return;

            if (letters != null && letters.HandleInteract()) return; // 信件优先级最高
            Current?.Interact();
        }

        IInteractable Nearest()
        {
            IInteractable best = null;
            float bestDist = float.MaxValue;
            for (int i = inRange.Count - 1; i >= 0; i--)
            {
                var it = inRange[i];
                if (it == null || (it as Object) == null) { inRange.RemoveAt(i); continue; }
                if (!it.CanInteract) continue;
                float d = Mathf.Abs(it.PromptAnchor.position.x - transform.position.x);
                if (d < bestDist) { bestDist = d; best = it; }
            }
            return best;
        }
    }
}
