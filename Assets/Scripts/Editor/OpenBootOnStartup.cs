using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace EMET.EditorTools
{
    /// <summary>
    /// When the project opens and the editor is sitting on an empty Untitled scene, open Assets/Scenes/Boot.unity automatically.
    /// Only once per editor session; does nothing if another scene is already open.
    /// </summary>
    [InitializeOnLoad]
    static class OpenBootOnStartup
    {
        const string Key = "EMET.OpenBootOnStartup.Done";
        const string BootPath = "Assets/Scenes/Boot.unity";

        static OpenBootOnStartup() => EditorApplication.delayCall += TryOpen;

        static void TryOpen()
        {
            if (SessionState.GetBool(Key, false)) return;
            SessionState.SetBool(Key, true);
            if (UnityEngine.Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
            var active = SceneManager.GetActiveScene();
            if (!string.IsNullOrEmpty(active.path) || active.isDirty || SceneManager.sceneCount > 1) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(BootPath) == null) return;
            EditorSceneManager.OpenScene(BootPath);
        }
    }
}
