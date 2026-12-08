using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>
/// When the editor starts with an empty Untitled scene (fresh clone, deleted Library/),
/// opens the first enabled scene from Build Settings (falls back to FallbackScene).
/// Runs once per editor session and never replaces a scene the user already has open.
/// </summary>
[InitializeOnLoad]
public static class DefaultSceneLoader
{
    const string FallbackScene = "Assets/Scenes/LOTUSim/lotusim.unity";
    const string SessionKey = "LOTUSim.DefaultSceneLoader.Done";

    static DefaultSceneLoader()
    {
        if (SessionState.GetBool(SessionKey, false))
            return;

        // Wait until Unity has finished restoring the previous scene setup.
        EditorApplication.delayCall += TryOpenDefaultScene;
    }

    static void TryOpenDefaultScene()
    {
        SessionState.SetBool(SessionKey, true);

        if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            return;

        // Only act if the sole loaded scene is an unsaved, untouched Untitled scene.
        if (SceneManager.sceneCount != 1)
            return;
        Scene active = SceneManager.GetActiveScene();
        if (!string.IsNullOrEmpty(active.path) || active.isDirty)
            return;

        string path = EditorBuildSettings.scenes
            .Where(s => s.enabled && System.IO.File.Exists(s.path))
            .Select(s => s.path)
            .FirstOrDefault() ?? FallbackScene;

        if (string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(path, AssetPathToGUIDOptions.OnlyExistingAssets)))
        {
            UnityEngine.Debug.LogWarning($"[DefaultSceneLoader] Scene '{path}' is not in the AssetDatabase; not opening it.");
            return;
        }

        EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
    }
}
