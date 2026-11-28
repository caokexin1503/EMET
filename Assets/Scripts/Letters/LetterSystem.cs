using System.Collections.Generic;
using UnityEngine;

namespace EMET
{
    public enum LetterStyle { SystemLog, ArchiveReport, Manuscript, Corrupted }

    /// <summary>
    /// 情报：DeliverLetter(n) → 左上角图标闪烁 + 提示音；按 E 打开全屏信件（世界不暂停），再按 E 关闭。
    /// 关闭时触发 letter_0N_reaction。未读的信一直挂着，图标显示数量。
    /// </summary>
    public class LetterSystem : MonoBehaviour
    {
        [SerializeField] GameObject icon;
        [SerializeField] LetterView[] stylePrefabs = new LetterView[4]; // 按 LetterStyle 顺序
        [SerializeField] Transform panelRoot;
        [SerializeField] AudioSource notifySound;

        readonly Queue<int> unread = new Queue<int>();
        LetterView open;
        int openNumber;

        public int UnreadCount => unread.Count;
        public int LettersRead { get; private set; }

        public static LetterStyle StyleFor(int n) =>
            n <= 3 ? LetterStyle.SystemLog : n <= 6 ? LetterStyle.ArchiveReport : n <= 9 ? LetterStyle.Manuscript : LetterStyle.Corrupted;

        public static string KnotFor(int n) => $"letter_{n:00}";
        public static string ReactionKnotFor(int n) => $"letter_{n:00}_reaction";

        void OnEnable() => GameDirector.LetterDelivered += Deliver;
        void OnDisable() => GameDirector.LetterDelivered -= Deliver;

        public void Deliver(int n)
        {
            unread.Enqueue(n);
            if (notifySound != null) notifySound.Play();
            RefreshIcon();
        }

        /// <summary>由 Interactor 在按 E 时优先调用。返回 true 表示 E 已被信件消耗。</summary>
        public bool HandleInteract()
        {
            if (open != null) { Close(); return true; }
            if (unread.Count == 0) return false;
            Open(unread.Dequeue());
            return true;
        }

        void Open(int n)
        {
            openNumber = n;
            var prefab = stylePrefabs[(int)StyleFor(n)];
            if (prefab != null)
            {
                open = Instantiate(prefab, panelRoot);
                float shipYear = GameDirector.Instance != null ? GameDirector.Instance.ShipYear : 0f;
                open.Show(n, Mathf.FloorToInt(shipYear), DialogueRunner.Instance != null ? DialogueRunner.Instance.Story : null);
            }
            RefreshIcon();
        }

        void Close()
        {
            Destroy(open.gameObject);
            open = null;
            LettersRead++;
            DialogueRunner.Instance?.SetVar("letters_read", LettersRead);
            DialogueRunner.Instance?.Play(ReactionKnotFor(openNumber));
            RefreshIcon();
        }

        void RefreshIcon()
        {
            if (icon == null) return;
            icon.SetActive(unread.Count > 0);
            if (icon.TryGetComponent(out UI.LetterIcon li)) li.SetCount(unread.Count);
        }
    }
}
