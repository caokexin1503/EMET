using System.Collections.Generic;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// Attached to the protagonist. Shows [E] when inside a trigger, picking the nearest of several overlaps; unread letters take priority.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Interactor : MonoBehaviour
    {
        [SerializeField] LetterSystem letters;
        [SerializeField] GameObject prompt; // [E] prompt above the head (UI layer)
        [Tooltip("World camera (renders into a RenderTexture). With this and uiCanvas set, [E] follows above the interactable.")]
        [SerializeField] Camera worldCamera;
        [SerializeField] RectTransform uiCanvas;
        [Tooltip("The protagonist's Animator: plays Interact (reach) once when interacting with E.")]
        [SerializeField] Animator animator;

        static readonly int InteractHash = Animator.StringToHash("interact");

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
            bool show = Current != null && InputGate.State == InputGateState.Full;
            if (prompt != null)
            {
                prompt.SetActive(show);
                if (show) PlacePrompt(Current.PromptAnchor.position);
            }

            var gate = InputGate.Instance;
            if (gate == null || !gate.InteractPressed) return;

            if (letters != null && letters.HandleInteract()) return; // letters have the highest priority
            if (Current == null) return;
            Current.Interact();
            if (animator != null) animator.SetTrigger(InteractHash);
        }

        /// <summary>The world camera fills the whole screen (RenderTexture stretched), so viewport coordinates map directly to UI canvas coordinates.</summary>
        void PlacePrompt(Vector3 world)
        {
            if (worldCamera == null || uiCanvas == null) return;
            Vector3 vp = worldCamera.WorldToViewportPoint(world);
            var size = uiCanvas.rect.size;
            var rt = (RectTransform)prompt.transform;
            // Snap to the 6 reference-pixel (= 1 art pixel) grid so the prompt doesn't jitter at sub-pixel positions while following
            Vector2 pos = new Vector2((vp.x - 0.5f) * size.x, (vp.y - 0.5f) * size.y);
            rt.anchoredPosition = new Vector2(Mathf.Round(pos.x / 6f) * 6f, Mathf.Round(pos.y / 6f) * 6f);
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
