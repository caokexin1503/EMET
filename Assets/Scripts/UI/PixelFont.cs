using System.Collections.Generic;
using UnityEngine;

namespace EMET.UI
{
    /// <summary>
    /// EMET Mono：自绘 5×7 等宽像素字（原创字模，无授权问题）。字形数据在 PixelFontData.cs，
    /// 由 Tools/PixelFont/glyphs.py 生成。每格 6×11 像素（5 宽 + 1 字距；7 行 + 2 行下伸部 + 2 行行距）。
    /// 用于守则、提示屏、标题、系统日志等所有“终端”文字；之后换正式字体时只改这里。
    /// </summary>
    public static partial class PixelFont
    {
        public const int GlyphWidth = 5;
        public const int GlyphRows = 9;      // 0–6 基线以上，7–8 下伸部
        public const int Advance = 6;        // 字宽 + 1 像素字距
        public const int LineHeight = 11;    // 9 行 + 2 行行距
        public const char Cursor = '█';

        static Dictionary<char, byte[]> map;

        static Dictionary<char, byte[]> Map
        {
            get
            {
                if (map != null) return map;
                map = new Dictionary<char, byte[]>(Data.Length);
                foreach (var (c, rows) in Data) map[c] = rows;
                return map;
            }
        }

        public static bool Has(char c) => Map.ContainsKey(c);

        public static byte[] Glyph(char c) =>
            Map.TryGetValue(c, out var g) ? g : Map.TryGetValue(char.ToUpperInvariant(c), out g) ? g : Map['?'];

        /// <summary>以字符格计的尺寸：最长一行的字数 × 行数。</summary>
        public static Vector2Int MeasureCells(string text)
        {
            if (string.IsNullOrEmpty(text)) return Vector2Int.zero;
            int cols = 0, cur = 0, lines = 1;
            foreach (char c in text)
            {
                if (c == '\n') { lines++; cur = 0; continue; }
                if (c == '\r') continue;
                cur++;
                if (cur > cols) cols = cur;
            }
            return new Vector2Int(cols, lines);
        }

        /// <summary>
        /// 把一个字形画进像素数组（原点在左下，Texture2D 约定）。(x, top) 是字格左上角，top 以“自上而下”的行号计。
        /// </summary>
        public static void Draw(Color32[] pixels, int texW, int texH, int x, int top, char c, Color32 color)
        {
            if (c == ' ') return;
            var rows = Glyph(c);
            for (int r = 0; r < GlyphRows; r++)
            {
                int bits = rows[r];
                if (bits == 0) continue;
                int y = texH - 1 - (top + r);
                if (y < 0 || y >= texH) continue;
                for (int col = 0; col < GlyphWidth; col++)
                {
                    if ((bits & (1 << (GlyphWidth - 1 - col))) == 0) continue;
                    int px = x + col;
                    if (px < 0 || px >= texW) continue;
                    pixels[y * texW + px] = color;
                }
            }
        }
    }
}
