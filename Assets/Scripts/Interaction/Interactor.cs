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
        [Tooltip("世界相机（渲染到 RenderTexture）。设了它和 uiCanvas，[E] 会跟在交互物上方。")]
        [SerializeField] Camera worldCamera;
        [SerializeField] RectTransform uiCanvas;
        [Tooltip("主角的 Animator：按 E 互动时播一次 Interact（伸手）。")]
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

            if (letters != null && letters.HandleInteract()) return; // 信件优先级最高
            if (Current == null) return;
            Current.Interact();
            if (animator != null) animator.SetTrigger(InteractHash);
        }

        /// <summary>世界相机画满整个屏幕（RenderTexture 拉伸），所以视口坐标直接对应 UI 画布坐标。</summary>
        void PlacePrompt(Vector3 world)
        {
            if (worldCamera == null || uiCanvas == null) return;
            Vector3 vp = worldCamera.WorldToViewportPoint(world);
            var size = uiCanvas.rect.size;
            var rt = (RectTransform)prompt.transform;
            // 对齐到 6 参考像素（= 1 美术像素）的网格，避免提示跟随时亚像素抖动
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
