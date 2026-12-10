using System.Text;
using Ink.Runtime;
using TMPro;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// Full-screen panel for one letter style (one per style in the scene, hidden by default).
    /// Header: NOD ARCHIVE · YEAR {shipYear} · UNIT: EMET — the E is controlled separately with TMP's &lt;alpha&gt;,
    /// and fades with EmetFade when control is lost, leaving UNIT: MET. The body is read from Ink knot letter_NN.
    /// Style differences (Story Outline · letter styles):
    ///   System log 1–3: green on black, typed in
    ///   Archive report 4–6: paper texture, reference number, stamp
    ///   Manuscript 7–9: handwritten feel (placeholder: italic + slight slant), keeps &lt;s&gt; strikethrough, heavier with each later letter
    ///   Garbled 10: random character substitution + jitter, unreadable year (display only; the Ink source is untouched)
    /// </summary>
    public class LetterView : MonoBehaviour
    {
        [SerializeField] LetterStyle style;
        [SerializeField] TMP_Text header;
        [SerializeField] TMP_Text body;
        [SerializeField] TMP_Text footer;        // "[E] close" prompt, optional
        [Tooltip("Typewriter speed (characters/s); 0 = show the full text at once.")]
        [SerializeField] float charsPerSecond = 0f;
        [Tooltip("Share of characters replaced per frame (letter 10).")]
        [SerializeField, Range(0f, 0.5f)] float corruptRatio = 0f;
        [Tooltip("Body jitter amplitude (reference pixels, letter 10).")]
        [SerializeField] float jitter = 0f;
        [Tooltip("Slant added per manuscript letter (degrees).")]
        [SerializeField] float tiltPerLetter = 0f;

        public LetterStyle Style => style;
        public bool IsOpen => gameObject.activeSelf;

        /// <summary>Fired once per visible character while a system log types (for sound).</summary>
        public static event System.Action CharTyped;

        const string Glyphs = "#%&@$*+=?!/\\|01";   // no < or >, so they aren't parsed as rich-text tags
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

        /// <summary>Letter 10: the year is a string of unreadable characters about as long as the real year.</summary>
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
            // Separate alpha for the E: <alpha=#xx>E<alpha=#FF>MET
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
                    corruptTimer = 0.08f;   // about 12 times/s; changing every frame is too jittery in a pixel game
                    body.text = Corrupt(source, corruptRatio);
                }
            }

            if (jitter > 0f)
            {
                var off = new Vector2(Mathf.Round(Random.Range(-jitter, jitter) / 6f) * 6f, Mathf.Round(Random.Range(-jitter, jitter) / 6f) * 6f);
                body.rectTransform.anchoredPosition = bodyRest + (Random.value < 0.15f ? off : Vector2.zero);
            }
        }

        /// <summary>Replace some characters, skipping TMP rich-text tags and whitespace.</summary>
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
