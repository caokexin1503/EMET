using UnityEngine;
using UnityEngine.UI;

namespace EMET.UI
{
    /// <summary>Top-left letter icon: 3-frame brightness blink loop (UI_Envelope_00–02); shows a count at the bottom right when there is more than one letter.</summary>
    public class LetterIcon : MonoBehaviour
    {
        [SerializeField] Image image;
        [SerializeField] Sprite[] frames = new Sprite[3];
        [SerializeField] float frameTime = 0.18f;
        [Tooltip("How long to rest after each blink cycle.")]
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
            // 0 → 1 → 2 → 1 → 0, then rest for a while
            float cycle = frameTime * 4f + restTime;
            float u = Mathf.Repeat(t, cycle);
            int step = Mathf.FloorToInt(u / frameTime);
            int f = step switch { 1 => 1, 2 => 2, 3 => 1, _ => 0 };
            f = Mathf.Min(f, frames.Length - 1);
            if (frames[f] != null && image.sprite != frames[f]) image.sprite = frames[f];
        }
    }
}
