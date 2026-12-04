using UnityEngine;
using UnityEngine.UI;

namespace EMET.StyleB
{
    /// <summary>
    /// The 2D end card of the style-B ending: keeps the RawImage at the largest integer multiple of its texture
    /// (320x180 → x6 = 1920x1080) that fits the screen, centred; the black backing around it is the letterbox.
    /// The texture is point-filtered (PixelArtImporter). The rect is set with anchors as a fraction of the full-screen
    /// canvas, so it stays pixel-exact whatever the canvas scaler does. StyleBSequence fades the CanvasGroup in.
    /// </summary>
    public class StyleBEndCard : MonoBehaviour
    {
        [SerializeField] RawImage image;

        /// <summary>Integer scale currently applied (screen pixels per art pixel).</summary>
        public int Scale { get; private set; } = 1;
        public RawImage Image => image;

        void LateUpdate() => Fit(Screen.width, Screen.height);

        /// <summary>Sizes the image for a target of <paramref name="w"/>x<paramref name="h"/> screen pixels.</summary>
        public void Fit(int w, int h)
        {
            if (image == null || image.texture == null) return;
            var tex = image.texture;
            Scale = Mathf.Max(1, Mathf.Min(w / tex.width, h / tex.height));
            var f = new Vector2(tex.width * Scale / (float)w, tex.height * Scale / (float)h);
            var rt = image.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f) - f * 0.5f;
            rt.anchorMax = new Vector2(0.5f, 0.5f) + f * 0.5f;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
