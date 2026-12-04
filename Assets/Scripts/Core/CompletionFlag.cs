using UnityEngine;

namespace EMET
{
    /// <summary>The only state written to disk: game completed. Not a save; no progress is recorded.</summary>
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
