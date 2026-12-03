using System.Text;
using Ink.Runtime;
using TMPro;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 一种信件样式的全屏面板（场景里每种样式一个，平时隐藏）。
    /// 抬头：NOD ARCHIVE · YEAR {shipYear} · UNIT: EMET —— E 用 TMP 的 &lt;alpha&gt; 单独控制，
    /// 失控时随 EmetFade 淡出，只剩 UNIT: MET。正文从 Ink knot letter_NN 读出。
    /// 样式差异（总纲·信件样式）：
    ///   系统日志 1–3：黑底绿字，打字机出现
    ///   档案报告 4–6：纸张底纹、编号、印章
    ///   手写稿 7–9：手写感（占位：斜体 + 微倾），保留 &lt;s&gt; 删除线，后面的信越往后越重
    ///   乱码 10：字符随机替换 + 抖动，年份无法读（只改显示，不改 Ink 原文）
    /// </summary>
    public class LetterView : MonoBehaviour
    {
        [SerializeField] LetterStyle style;
        [SerializeField] TMP_Text header;
        [SerializeField] TMP_Text body;
        [SerializeField] TMP_Text footer;        // “[E] close” 提示，可空
        [Tooltip("打字机速度（字/秒），0 = 直接显示全文。")]
        [SerializeField] float charsPerSecond = 0f;
        [Tooltip("每帧替换的字符比例（情报 10）。")]
        [SerializeField, Range(0f, 0.5f)] float corruptRatio = 0f;
        [Tooltip("正文抖动幅度（参考像素，情报 10）。")]
        [SerializeField] float jitter = 0f;
        [Tooltip("手写稿每封递增的倾斜角（度）。")]
        [SerializeField] float tiltPerLetter = 0f;

        public LetterStyle Style => style;
        public bool IsOpen => gameObject.activeSelf;

        /// <summary>系统日志打字时每个可见字符一次（音效用）。</summary>
        public static event System.Action CharTyped;

        const string Glyphs = "#%&@$*+=?!/\\|01";   // 不含 < >，以免被当成富文本标签
        string source;
        string headerPrefix;
        int number;
        float typed;
        Vector2 bodyRest;
        float corruptTimer;

        void Awake()
        {
            if (body != null) bodyRest = body.rectTransform.anchoredPosition;
        }

        public void Show(int letterNumber, int shipYear, Story story)
        {
            number = letterNumber;
            gameObject.SetActive(true);

            string year = letterNumber == 10 ? UnreadableYear(shipYear) : shipYear.ToString();
            headerPrefix = $"NOD ARCHIVE · YEAR {year} · UNIT: ";
            if (style == LetterStyle.ArchiveReport) headerPrefix = $"FILE {letterNumber:000}  ·  " + headerPrefix;

            source = "";
            if (story != null)
            {
                string knot = LetterSystem.KnotFor(letterNumber);
                if (story.mainContentContainer.namedContent.ContainsKey(knot))
                {
                    story.ChoosePathString(knot);
                    source = story.ContinueMaximally().TrimEnd();
                }
            }
            if (style == LetterStyle.Manuscript) source = "<i>" + source + "</i>";

            if (body != null)
            {
                body.text = source;
                body.maxVisibleCharacters = charsPerSecond > 0f ? 0 : 99999;
                body.ForceMeshUpdate();
                if (tiltPerLetter != 0f)
                    body.rectTransform.localRotation = Quaternion.Euler(0, 0, -tiltPerLetter * Mathf.Max(1, letterNumber - 6));
            }
            typed = 0f;
            RefreshHeader();
            if (footer != null) footer.alpha = 0f;
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>第 10 封：年份是一串无法读的字符，长度和真实年份差不多。</summary>
        static string UnreadableYear(int year)
        {
            var sb = new StringBuilder();
            int len = Mathf.Max(4, year.ToString().Length);
            for (int i = 0; i < len; i++) sb.Append("?#%&7?1#"[(year * 7 + i * 13) % 8]);
            return sb.ToString();
        }

        void RefreshHeader()
        {
            if (header == null) return;
            // E 单独透明度：<alpha=#xx>E<alpha=#FF>MET
            int a = Mathf.Clamp(Mathf.RoundToInt(EmetFade.Alpha * 255f), 0, 255);
            header.text = $"{headerPrefix}<alpha=#{a:X2}>E<alpha=#FF>MET";
        }

        void Update()
        {
            RefreshHeader();
            if (body == null) return;

            if (charsPerSecond > 0f && body.maxVisibleCharacters < body.textInfo.characterCount)
            {
                int before = body.maxVisibleCharacters;
                typed += Time.unscaledDeltaTime * charsPerSecond;
                body.maxVisibleCharacters = Mathf.FloorToInt(typed);
                if (body.maxVisibleCharacters > before) CharTyped?.Invoke();
            }
            else if (footer != null && footer.alpha < 1f)
            {
                footer.alpha = Mathf.MoveTowards(footer.alpha, 1f, Time.unscaledDeltaTime * 2f);
            }

            if (corruptRatio > 0f && !string.IsNullOrEmpty(source))
            {
                corruptTimer -= Time.unscaledDeltaTime;
                if (corruptTimer <= 0f)
                {
                    corruptTimer = 0.08f;   // 约 12 次/秒，像素游戏里每帧都换太晃
                    body.text = Corrupt(source, corruptRatio);
                }
            }

            if (jitter > 0f)
            {
                var off = new Vector2(Mathf.Round(Random.Range(-jitter, jitter) / 6f) * 6f, Mathf.Round(Random.Range(-jitter, jitter) / 6f) * 6f);
                body.rectTransform.anchoredPosition = bodyRest + (Random.value < 0.15f ? off : Vector2.zero);
            }
        }

        /// <summary>替换部分字符，跳过 TMP 富文本标签和空白。</summary>
        static string Corrupt(string s, float ratio)
        {
            var chars = s.ToCharArray();
            bool inTag = false;
            for (int i = 0; i < chars.Length; i++)
            {
                char c = chars[i];
                if (c == '<') { inTag = true; continue; }
                if (c == '>') { inTag = false; continue; }
                if (inTag || char.IsWhiteSpace(c)) continue;
                if (Random.value < ratio) chars[i] = Glyphs[Random.Range(0, Glyphs.Length)];
            }
            return new string(chars);
        }
    }
}
