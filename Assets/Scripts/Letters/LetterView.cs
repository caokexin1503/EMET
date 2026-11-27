using Ink.Runtime;
using TMPro;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// 信件面板 Prefab 的根组件。抬头：NOD ARCHIVE · YEAR {shipYear} · UNIT: [E]MET，
    /// 其中 E 是单独的 TMP 字符，可单独淡出（EmetFade）。正文从 Ink knot letter_NN 读出。
    /// </summary>
    public class LetterView : MonoBehaviour
    {
        [SerializeField] TMP_Text header;
        [SerializeField] TMP_Text headerE;   // 单独的 “E”
        [SerializeField] TMP_Text body;
        [SerializeField, Range(0f, 0.5f)] float corruptRatio = 0f; // 情报 10：每帧替换部分字符

        string source;
        const string Glyphs = "#%&@$*+=?!<>/\\|01";

        public void Show(int number, int shipYear, Story story)
        {
            if (header != null)
                header.text = number == 10 ? "NOD ARCHIVE · YEAR ?#?? · UNIT: " : $"NOD ARCHIVE · YEAR {shipYear} · UNIT: ";
            if (headerE != null) headerE.alpha = EmetFade.Alpha;

            if (story != null)
            {
                story.ChoosePathString(LetterSystem.KnotFor(number));
                source = story.ContinueMaximally();
            }
            if (body != null) body.text = source;
        }

        void Update()
        {
            if (headerE != null) headerE.alpha = EmetFade.Alpha;
            if (corruptRatio <= 0f || body == null || string.IsNullOrEmpty(source)) return;
            // 只改显示，不改 Ink 原文。
            var chars = source.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
                if (!char.IsWhiteSpace(chars[i]) && Random.value < corruptRatio)
                    chars[i] = Glyphs[Random.Range(0, Glyphs.Length)];
            body.text = new string(chars);
        }
    }
}
