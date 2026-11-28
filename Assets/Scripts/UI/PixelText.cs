using UnityEngine;
using UnityEngine.UI;

namespace EMET.UI
{
    /// <summary>
    /// 用 EMET Mono 像素字把一段文字画进一张 Point 贴图，挂在 RawImage 上按整数倍放大。
    /// UI Canvas 参考分辨率 1920×1080，像素基准 320×180，所以 pixelScale = 6 时 1 字像素 = 1 美术像素。
    /// 支持打字机（visibleCharacters）、方块光标、按行透明度（守则第二条褪去）和按字透明度（EMET 的 E 淡出）。
    /// 贴图尺寸始终按全文测量，打字过程中排版不跳动。
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RawImage))]
    public class PixelText : MonoBehaviour
    {
        public enum Align { Left, Center, Right }

        [SerializeField, TextArea(2, 8)] string text = "";
        [SerializeField] Color32 color = new Color32(0xE8, 0xE4, 0xD8, 0xFF);
        [SerializeField, Min(1)] int pixelScale = 6;
        [SerializeField] Align lineAlign = Align.Left;
        [Tooltip("-1 = 全部显示。")]
        [SerializeField] int visibleCharacters = -1;
        [SerializeField] bool cursorVisible;
        [Tooltip("给光标预留一格宽度，避免光标出现时排版变化。")]
        [SerializeField] bool reserveCursorCell = true;
        [SerializeField, Min(0)] int padding = 1;

        RawImage image;
        Texture2D tex;
        Color32[] pixels;
        float[] lineAlpha;
        float[] charAlpha;
        bool dirty = true;

        public RectTransform rectTransform => (RectTransform)transform;

        public string Text { get => text; set { if (text == value) return; text = value ?? ""; charAlpha = null; lineAlpha = null; dirty = true; } }
        public Color32 Color { get => color; set { color = value; dirty = true; } }
        public int PixelScale { get => pixelScale; set { pixelScale = Mathf.Max(1, value); dirty = true; } }
        public int VisibleCharacters { get => visibleCharacters; set { if (visibleCharacters == value) return; visibleCharacters = value; dirty = true; } }
        public bool CursorVisible { get => cursorVisible; set { if (cursorVisible == value) return; cursorVisible = value; dirty = true; } }
        /// <summary>可见字符数（不含换行）。</summary>
        public int CharacterCount { get { int n = 0; foreach (char c in text) if (c != '\n' && c != '\r') n++; return n; } }
        public int LineCount => PixelFont.MeasureCells(text).y;

        public void SetLineAlpha(int line, float a)
        {
            if (lineAlpha == null || lineAlpha.Length != LineCount) { lineAlpha = new float[LineCount]; for (int i = 0; i < lineAlpha.Length; i++) lineAlpha[i] = 1f; }
            if (line < 0 || line >= lineAlpha.Length || Mathf.Approximately(lineAlpha[line], a)) return;
            lineAlpha[line] = a; dirty = true;
        }

        /// <summary>按字符下标（不含换行）设置透明度，用于 UNIT: EMET 的 E 单独淡出。</summary>
        public void SetCharAlpha(int index, float a)
        {
            int n = CharacterCount;
            if (charAlpha == null || charAlpha.Length != n) { charAlpha = new float[n]; for (int i = 0; i < n; i++) charAlpha[i] = 1f; }
            if (index < 0 || index >= n || Mathf.Approximately(charAlpha[index], a)) return;
            charAlpha[index] = a; dirty = true;
        }

        void OnEnable() { image = GetComponent<RawImage>(); dirty = true; Rebuild(); }
        void OnValidate() => dirty = true;

        void OnDisable()
        {
            if (image != null) image.texture = null;
            if (tex != null) { if (Application.isPlaying) Destroy(tex); else DestroyImmediate(tex); tex = null; }
        }

        void LateUpdate() { if (dirty) Rebuild(); }

        public void Rebuild()
        {
            dirty = false;
            if (image == null) image = GetComponent<RawImage>();
            var cells = PixelFont.MeasureCells(text);
            int cols = Mathf.Max(1, cells.x + (reserveCursorCell ? 1 : 0));
            int lines = Mathf.Max(1, cells.y);
            int w = cols * PixelFont.Advance - 1 + padding * 2;
            int h = lines * PixelFont.LineHeight - 2 + padding * 2;

            if (tex == null || tex.width != w || tex.height != h)
            {
                if (tex != null) { if (Application.isPlaying) Destroy(tex); else DestroyImmediate(tex); }
                tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "PixelText", hideFlags = HideFlags.DontSave,
                };
                pixels = new Color32[w * h];
            }
            System.Array.Clear(pixels, 0, pixels.Length);

            string[] split = text.Replace("\r", "").Split('\n');
            int shown = visibleCharacters < 0 ? int.MaxValue : visibleCharacters;
            int idx = 0;
            int cursorX = padding, cursorTop = padding;
            for (int li = 0; li < split.Length; li++)
            {
                string line = split[li];
                int lineW = line.Length * PixelFont.Advance;
                int x0 = padding + lineAlign switch
                {
                    Align.Center => ((cols - (reserveCursorCell ? 1 : 0)) * PixelFont.Advance - lineW) / 2,
                    Align.Right => (cols - (reserveCursorCell ? 1 : 0)) * PixelFont.Advance - lineW,
                    _ => 0,
                };
                int top = padding + li * PixelFont.LineHeight;
                float la = lineAlpha != null && li < lineAlpha.Length ? lineAlpha[li] : 1f;
                for (int ci = 0; ci < line.Length; ci++, idx++)
                {
                    if (idx >= shown) break;
                    float a = la * (charAlpha != null && idx < charAlpha.Length ? charAlpha[idx] : 1f);
                    var c = color; c.a = (byte)(c.a * Mathf.Clamp01(a));
                    if (c.a > 0) PixelFont.Draw(pixels, w, h, x0 + ci * PixelFont.Advance, top, line[ci], c);
                    cursorX = x0 + (ci + 1) * PixelFont.Advance; cursorTop = top;
                }
                if (idx >= shown) break;
                if (li < split.Length - 1)
                {
                    // 已经打完这一行并换行：光标移到下一行行首（对齐方式下的行首）。
                    string next = split[li + 1];
                    int nextW = next.Length * PixelFont.Advance;
                    cursorX = padding + lineAlign switch
                    {
                        Align.Center => ((cols - (reserveCursorCell ? 1 : 0)) * PixelFont.Advance - nextW) / 2,
                        Align.Right => (cols - (reserveCursorCell ? 1 : 0)) * PixelFont.Advance - nextW,
                        _ => 0,
                    };
                    cursorTop = top + PixelFont.LineHeight;
                    // 行首空格（守则的缩进）直接跳过，光标落在第一个字上。
                }
            }
            if (cursorVisible) PixelFont.Draw(pixels, w, h, cursorX, cursorTop, PixelFont.Cursor, color);

            tex.SetPixels32(pixels);
            tex.Apply(false);
            image.texture = tex;
            image.rectTransform.sizeDelta = new Vector2(w * pixelScale, h * pixelScale);
        }
    }
}
