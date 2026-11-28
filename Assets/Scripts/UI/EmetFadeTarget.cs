using UnityEngine;

namespace EMET.UI
{
    /// <summary>
    /// 把 EmetFade.Alpha 应用到一个 CanvasGroup（屏幕上的 [E] 提示）或 PixelText 的某个字（抬头 UNIT: EMET 的 E）。
    /// 失控时它们和信件抬头里的 E 一起在 3 秒内淡出。
    /// </summary>
    public class EmetFadeTarget : MonoBehaviour
    {
        [SerializeField] CanvasGroup group;
        [SerializeField] PixelText text;
        [Tooltip("text 里要淡出的字符下标（不含换行），-1 = 整段。")]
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
