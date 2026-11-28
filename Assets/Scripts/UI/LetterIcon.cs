using UnityEngine;
using UnityEngine.UI;

namespace EMET.UI
{
    /// <summary>左上角信件图标：3 帧亮度循环闪烁（UI_Envelope_00–02），多于一封时右下角显示数量。</summary>
    public class LetterIcon : MonoBehaviour
    {
        [SerializeField] Image image;
        [SerializeField] Sprite[] frames = new Sprite[3];
        [SerializeField] float frameTime = 0.18f;
        [Tooltip("一轮闪完后静止多久。")]
        [SerializeField] float restTime = 0.9f;
        [SerializeField] PixelText count;

        float t;

        public void SetCount(int n)
        {
            if (count == null) return;
            count.gameObject.SetActive(n > 1);
            count.Text = n.ToString();
        }

        void OnEnable() => t = 0f;

        void Update()
        {
            if (image == null || frames.Length == 0) return;
            t += Time.unscaledDeltaTime;
            // 0 → 1 → 2 → 1 → 0，然后停一会儿
            float cycle = frameTime * 4f + restTime;
            float u = Mathf.Repeat(t, cycle);
            int step = Mathf.FloorToInt(u / frameTime);
            int f = step switch { 1 => 1, 2 => 2, 3 => 1, _ => 0 };
            f = Mathf.Min(f, frames.Length - 1);
            if (frames[f] != null && image.sprite != frames[f]) image.sprite = frames[f];
        }
    }
}
