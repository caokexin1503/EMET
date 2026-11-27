using UnityEngine;

namespace EMET
{
    /// <summary>唯一写入磁盘的状态：已通关。不是存档，不记录任何进度。</summary>
    public static class CompletionFlag
    {
        const string Key = "emet_completed";

        public static bool IsCompleted => PlayerPrefs.GetInt(Key, 0) == 1;

        public static void MarkCompleted()
        {
            PlayerPrefs.SetInt(Key, 1);
            PlayerPrefs.Save();
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }
}
