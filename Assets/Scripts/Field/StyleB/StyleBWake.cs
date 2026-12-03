using UnityEngine;
using UnityEngine.UI;

namespace EMET.StyleB
{
    /// <summary>
    /// Waking up at the start of the field (PhilC 2026-12-03): black → light through the eyelids → eyes open on a dark
    /// picture with a breathing tunnel-vision vignette (like blood not yet back in the eyes) → only a faint darkness at
    /// the edges → normal. Sits over the 480x270 frame, under the prompt text. Driven by <see cref="StyleBSequence"/>
    /// through <see cref="Apply"/>, so fast-forward and restart work.
    ///
    /// Second pass (PhilC feedback): the eyelid glow sits where the sun is on screen and the rest stays dark; the
    /// vignette is smooth (bilinear, no dither), pure black and one continuous edge; breathing moves its inner edge out
    /// toward the screen border and back, never scaling the layer.
    /// </summary>
    public class StyleBWake : MonoBehaviour
    {
        [SerializeField] RawImage lid;       // opaque: black with the warm glow around the sun's screen position
        [SerializeField] Image dark;         // full-frame black over the open-eye picture
        [SerializeField] RawImage vignette;  // smooth black edge; its inner radius moves with strength and breath
        [SerializeField] Camera view;        // first-person camera, to find the sun on screen
        [SerializeField] StyleBAtmosphere atmosphere;

        [Tooltip("Light through closed eyelids, at the sun.")]
        public Color lidHot = new Color(0.95f, 0.42f, 0.16f);
        [Tooltip("Light through closed eyelids, around the hot spot.")]
        public Color lidWarm = new Color(0.45f, 0.08f, 0.03f);
        [Tooltip("Hot spot radius, fraction of the screen height.")] public float lidCore = 0.22f;
        [Tooltip("Red spread radius, fraction of the screen height.")] public float lidSpread = 0.6f;

        const int LidW = 160, LidH = 90, VigW = 192, VigH = 108;
        Texture2D lidTex, vigTex;
        Color32[] lidPx, vigPx;
        Vector2 lastSun = new Vector2(-99, -99);
        float lastGlow = -1, lastTunnel = -1;

        void Awake()
        {
            lidTex = NewTex(LidW, LidH, "WakeLid");
            vigTex = NewTex(VigW, VigH, "WakeVignette");
            lidPx = new Color32[LidW * LidH];
            vigPx = new Color32[VigW * VigH];
            if (lid != null) { lid.texture = lidTex; lid.color = Color.white; }
            if (vignette != null) { vignette.texture = vigTex; vignette.color = Color.white; vignette.rectTransform.localScale = Vector3.one; }
        }

        void OnDestroy()
        {
            if (lidTex != null) Destroy(lidTex);
            if (vigTex != null) Destroy(vigTex);
        }

        static Texture2D NewTex(int w, int h, string name) =>
            new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = name };

        /// <summary>Sun position in viewport space (0..1, may lie outside); default just above the centre.</summary>
        public Vector2 SunViewport()
        {
            if (view == null || atmosphere == null) return new Vector2(0.5f, 0.55f);
            var p = view.WorldToViewportPoint(view.transform.position + atmosphere.SunDirection * 1000f);
            if (p.z < 0f) p = new Vector3(1f - p.x, 1f - p.y, -p.z);   // behind: glow from the mirrored side
            return new Vector2(p.x, p.y);
        }

        /// <param name="lidAlpha">0..1 the eyelid layer is shown.</param>
        /// <param name="glow">0..1 black → glow on the eyelid layer, centred on the sun.</param>
        /// <param name="darkness">0..1 black over the open-eye picture.</param>
        /// <param name="tunnel">0..1 vignette strength (1 = narrow tunnel, 0 = gone): moves the inner edge in.</param>
        public void Apply(float lidAlpha, float glow, float darkness, float tunnel)
        {
            if (lidTex == null) Awake();
            if (lid != null)
            {
                float a = Mathf.Clamp01(lidAlpha);
                lid.enabled = a > 0.001f;
                lid.color = new Color(1, 1, 1, a);
                if (lid.enabled) DrawLid(Mathf.Clamp01(glow), SunViewport());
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
                vignette.rectTransform.localScale = Vector3.one;
                if (vignette.enabled) DrawVignette(s);
            }
        }

        void DrawLid(float glow, Vector2 sun)
        {
            if (Mathf.Abs(glow - lastGlow) < 0.002f && (sun - lastSun).sqrMagnitude < 1e-6f) return;
            lastGlow = glow; lastSun = sun;
            float aspect = (float)LidW / LidH;
            for (int y = 0; y < LidH; y++)
            for (int x = 0; x < LidW; x++)
            {
                float dx = ((x + 0.5f) / LidW - sun.x) * aspect, dy = (y + 0.5f) / LidH - sun.y;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float core = Mathf.Exp(-(d * d) / (lidCore * lidCore));
                float spread = Mathf.Exp(-(d * d) / (lidSpread * lidSpread));
                var c = (lidWarm * spread + (lidHot - lidWarm) * core) * glow;
                lidPx[y * LidW + x] = new Color(c.r, c.g, c.b, 1f);
            }
            lidTex.SetPixels32(lidPx);
            lidTex.Apply(false);
        }

        void DrawVignette(float s)
        {
            if (Mathf.Abs(s - lastTunnel) < 0.002f) return;
            lastTunnel = s;
            // elliptical distance: 1 at the middle of each edge, ~1.41 in the corners. The outer edge stays at the
            // screen border; the inner (clear) radius comes in as the strength rises.
            float inner = Mathf.Lerp(1.25f, 0.18f, s);
            float soft = Mathf.Lerp(0.3f, 0.65f, s);
            for (int y = 0; y < VigH; y++)
            for (int x = 0; x < VigW; x++)
            {
                float dx = (x + 0.5f) / VigW * 2f - 1f, dy = (y + 0.5f) / VigH * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01((d - inner) / soft);
                a = a * a * (3f - 2f * a);
                vigPx[y * VigW + x] = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(a * 255f));
            }
            vigTex.SetPixels32(vigPx);
            vigTex.Apply(false);
        }
    }
}
