using UnityEngine;

namespace EMET.UI
{
    /// <summary>
    /// Applies EmetFade.Alpha to a CanvasGroup (the on-screen [E] prompt) or to one character of a PixelText (the E in the UNIT: EMET header).
    /// When control is lost they fade out over 3 s together with the E in the letter header.
    /// </summary>
    public class EmetFadeTarget : MonoBehaviour
    {
        [SerializeField] CanvasGroup group;
        [SerializeField] PixelText text;
        [Tooltip("Index of the character in text to fade (excluding line breaks); -1 = the whole text.")]
        [SerializeField] int charIndex = -1;

        void LateUpdate()
        {
            float a = EmetFade.Alpha;
            if (group != null) group.alpha = a;
            if (text == null) return;
            if (charIndex >= 0) text.SetCharAlpha(charIndex, a);
            else { var c = text.Color; c.a = (byte)(255 * a); text.Color = c; }
        }
    }
}
