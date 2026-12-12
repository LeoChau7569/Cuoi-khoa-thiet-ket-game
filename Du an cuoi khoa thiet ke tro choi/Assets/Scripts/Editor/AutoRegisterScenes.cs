#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>Tự thêm MainMenu / SampleScene / Settings vào Build Settings khi mở Unity (nếu file scene đã có) + menu test nhanh.</summary>
[InitializeOnLoad]
public static class AutoRegisterScenes
{
    static readonly string[] Paths = { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/GameTest.unity", "Assets/Scenes/Settings.unity" };

    const string StartFromMenuPref = "Survivor2D.StartFromMainMenu";
    const string MenuScenePath = "Assets/Scenes/MainMenu.unity";

    static AutoRegisterScenes()
    {
        EditorApplication.delayCall += Register;
        EditorApplication.delayCall += ApplyStartScene;
        EditorApplication.playModeStateChanged += st => { if (st == PlayModeStateChange.EnteredEditMode) ApplyStartScene(); };
    }

    /// <summary>Khi bật: bấm Play ở BẤT KỲ scene nào cũng bắt đầu từ MainMenu (giống bản build).</summary>
    static void ApplyStartScene()
    {
        bool on = EditorPrefs.GetBool(StartFromMenuPref, true);
        SceneAsset menu = on ? AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScenePath) : null;
        EditorSceneManager.playModeStartScene = menu;
    }

    [MenuItem("Survivor2D/Test Mode/Luôn bắt đầu Play từ MainMenu (bật/tắt)")]
    public static void ToggleStartFromMenu()
    {
        EditorPrefs.SetBool(StartFromMenuPref, !EditorPrefs.GetBool(StartFromMenuPref, true));
        ApplyStartScene();
    }

    [MenuItem("Survivor2D/Test Mode/Luôn bắt đầu Play từ MainMenu (bật/tắt)", true)]
    static bool ToggleStartFromMenuValidate()
    {
        Menu.SetChecked("Survivor2D/Test Mode/Luôn bắt đầu Play từ MainMenu (bật/tắt)", EditorPrefs.GetBool(StartFromMenuPref, true));
        return true;
    }

    [MenuItem("Survivor2D/Register Scenes In Build Settings")]
    public static void Register()
    {
        var list = new List<EditorBuildSettingsScene>();
        foreach (var p in Paths) if (File.Exists(p)) list.Add(new EditorBuildSettingsScene(p, true));
        foreach (var s in EditorBuildSettings.scenes)
            if (File.Exists(s.path) && s.path != "Assets/Scenes/SampleScene.unity" && !list.Exists(x => x.path == s.path)) list.Add(s);
        bool changed = list.Count != EditorBuildSettings.scenes.Length;
        if (!changed) for (int i = 0; i < list.Count; i++) if (list[i].path != EditorBuildSettings.scenes[i].path) { changed = true; break; }
        if (changed) EditorBuildSettings.scenes = list.ToArray();
    }

    [MenuItem("Survivor2D/Test Mode/Play GameTest (scene thử nhanh)")]
    public static void PlayTest() { QuickPlay("Assets/Scenes/GameTest.unity"); }

    [MenuItem("Survivor2D/Test Mode/Play SampleScene")]
    public static void PlayGameplay() { QuickPlay("Assets/Scenes/SampleScene.unity"); }

    [MenuItem("Survivor2D/Test Mode/Play From Main Menu")]
    public static void PlayMenu() { QuickPlay("Assets/Scenes/MainMenu.unity"); }

    static void QuickPlay(string path)
    {
        if (!File.Exists(path)) { EditorUtility.DisplayDialog("Survivor2D", "Chưa có " + path + ". Chạy Survivor2D > Build Game trước.", "OK"); return; }
        if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(path);
        EditorSceneManager.playModeStartScene = null;   // chạy đúng scene vừa chọn (lần Play thường kế tiếp vẫn bắt đầu từ MainMenu)
        EditorApplication.isPlaying = true;
    }
}
#endif
