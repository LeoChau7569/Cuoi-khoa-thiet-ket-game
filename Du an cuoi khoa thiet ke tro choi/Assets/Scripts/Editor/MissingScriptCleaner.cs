using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class MissingScriptCleaner
{
    [MenuItem("Tools/Survivor2D/Clean Missing Scripts (Scene + Prefabs)")]
    public static void CleanAll()
    {
        int removedCount = 0;

        // 1. Dọn trong Scene đang mở
        GameObject[] sceneObjs = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (GameObject go in sceneObjs)
        {
            removedCount += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
        }
        EditorSceneManager.MarkAllScenesDirty();

        // 2. Dọn trong toàn bộ Prefab của thư mục _Project
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project" });
        foreach (string guid in prefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;

            int count = 0;
            foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
            {
                count += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            }

            if (count > 0)
            {
                removedCount += count;
                EditorUtility.SetDirty(prefab);
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"Đã dọn sạch {removedCount} Missing Script trên Scene và Prefabs!");
    }
}