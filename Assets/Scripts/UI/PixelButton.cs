using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace EMET.UI
{
    /// <summary>
    /// Pixel-font button (BEGIN etc.): dim "  BEGIN  " normally, brighter with "> BEGIN <" on hover; the character count stays the same so nothing jumps.
    /// Needs a Graphic on the same object (PixelText's RawImage) to receive raycasts.
    /// </summary>
    [RequireComponent(typeof(PixelText))]
    public class PixelButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [SerializeField] string label = "BEGIN";
        [SerializeField] Color32 normal = new Color32(0x8C, 0x88, 0x80, 0xFF);
        [SerializeField] Color32 highlighted = new Color32(0xF4, 0xF1, 0xE6, 0xFF);
        [SerializeField] UnityEvent clicked = new UnityEvent();

        PixelText text;
        bool hover;

        public UnityEvent Clicked => clicked;

        void Awake() { text = GetComponent<PixelText>(); Refresh(); }
        void OnEnable() { hover = false; if (text != null) Refresh(); }

        public void OnPointerEnter(PointerEventData _) { hover = true; Refresh(); }
        public void OnPointerExit(PointerEventData _) { hover = false; Refresh(); }
        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) clicked.Invoke();
        }

        void Refresh()
        {
            text.Text = hover ? $"> {label} <" : $"  {label}  ";
            text.Color = hover ? highlighted : normal;
        }
    }
}
