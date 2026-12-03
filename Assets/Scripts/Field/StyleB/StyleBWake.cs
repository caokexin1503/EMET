using UnityEngine;
using UnityEngine.UI;

namespace EMET.StyleB
{
    /// <summary>
    /// Waking up at the start of the field (PhilC 2026-12-03): black → light through the eyelids (warm red, breathing)
    /// → eyes open on a dark picture with a breathing tunnel-vision vignette (like blood not yet back in the eyes)
    /// → only a faint darkness at the edges → normal. Sits over the 480x270 frame, under the prompt text.
    /// Driven by <see cref="StyleBSequence"/> through <see cref="Apply"/>, so fast-forward and restart work.
    /// The vignette is a 240x135 point-filtered texture with 4x4 Bayer dithering, so its edge stays pixel-art.
    /// </summary>
    public class StyleBWake : MonoBehaviour
    {
        [SerializeField] Image lid;          // full-frame colour: black, then the red glow through the eyelids
        [SerializeField] Image dark;         // full-frame black over the open-eye picture
        [SerializeField] RawImage vignette;  // dithered radial darkness, scaled out as it weakens

        [Tooltip("Warm red of light through closed eyelids.")]
        public Color lidGlow = new Color(0.42f, 0.09f, 0.04f);

        Texture2D tex;
        static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        void Awake()
        {
            if (vignette != null && vignette.texture == null) vignette.texture = Build(240, 135);
        }

        void OnDestroy() { if (tex != null) Destroy(tex); }

        Texture2D Build(int w, int h)
        {
            tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "WakeVignette" };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x + 0.5f) / w * 2f - 1f, dy = (y + 0.5f) / h * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / Mathf.Sqrt(2f) * 1.25f;    // 0 centre, ~1.25 corners
                float a = Mathf.Clamp01((d - 0.28f) / 0.62f);
                a = a * a * (3f - 2f * a);
                // 5 dithered levels
                float level = a * 4f;
                int lo = Mathf.FloorToInt(level);
                float frac = level - lo;
                if (frac * 16f > Bayer[(y & 3) * 4 + (x & 3)]) lo++;
                px[y * w + x] = new Color32(0, 0, 0, (byte)Mathf.Clamp(lo * 64, 0, 255));
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        /// <param name="lidAlpha">0..1 the eyelid layer is shown.</param>
        /// <param name="glow">0..1 black → red glow on the eyelid layer.</param>
        /// <param name="darkness">0..1 black over the open-eye picture.</param>
        /// <param name="tunnel">0..1 vignette strength (1 = narrow tunnel, 0 = gone).</param>
        public void Apply(float lidAlpha, float glow, float darkness, float tunnel)
        {
            if (lid != null)
            {
                var c = Color.Lerp(Color.black, lidGlow, Mathf.Clamp01(glow));
                c.a = Mathf.Clamp01(lidAlpha);
                lid.color = c;
                lid.enabled = c.a > 0.001f;
            }
            if (dark != null)
            {
                dark.color = new Color(0, 0, 0, Mathf.Clamp01(darkness));
                dark.enabled = darkness > 0.001f;
            }
            if (vignette != null)
            {
                float s = Mathf.Clamp01(tunnel);
                vignette.enabled = s > 0.001f;
                vignette.color = new Color(1, 1, 1, Mathf.Clamp01(s * 1.4f));
                // strong = the dark edge reaches far in; weak = pushed out past the frame
                float scale = Mathf.Lerp(2.4f, 1f, s);
                vignette.rectTransform.localScale = new Vector3(scale, scale, 1f);
            }
        }
    }
}
