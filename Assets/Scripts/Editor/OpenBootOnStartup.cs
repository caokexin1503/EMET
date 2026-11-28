using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace EMET.EditorTools
{
    /// <summary>
    /// 打开项目时如果编辑器停在一个空的 Untitled 场景，就自动打开 Assets/Scenes/Boot.unity。
    /// 每次编辑器会话只做一次；已经打开了别的场景就不动。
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
