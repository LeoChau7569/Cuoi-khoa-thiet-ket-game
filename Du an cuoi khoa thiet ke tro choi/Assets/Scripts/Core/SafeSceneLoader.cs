using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

/// <summary>
/// Nạp scene theo tên. Trong Editor, nếu scene chưa nằm trong Build Settings thì vẫn nạp được
/// (chế độ test trực tiếp trong Unity, không cần build). Trong bản build thì dùng SceneManager bình thường.
/// </summary>
public static class SafeSceneLoader
{
    public static void Load(string sceneName)
    {
#if UNITY_EDITOR
        if (!Application.CanStreamedLevelBeLoaded(sceneName) && TryFindScenePath(sceneName, out string path))
        {
            EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
            return;
        }
#endif
        SceneManager.LoadScene(sceneName);
    }

    public static AsyncOperation LoadAdditiveAsync(string sceneName)
    {
#if UNITY_EDITOR
        if (!Application.CanStreamedLevelBeLoaded(sceneName) && TryFindScenePath(sceneName, out string path))
            return EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Additive));
#endif
        return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
    }

    public static bool Exists(string sceneName)
    {
        if (Application.CanStreamedLevelBeLoaded(sceneName)) return true;
#if UNITY_EDITOR
        return TryFindScenePath(sceneName, out _);
#else
        return false;
#endif
    }

#if UNITY_EDITOR
    static bool TryFindScenePath(string sceneName, out string path)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Scene " + sceneName))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(p) == sceneName) { path = p; return true; }
        }
        path = null;
        return false;
    }
#endif
}
