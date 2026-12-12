using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Mở / đóng bảng Settings dưới dạng một SCENE riêng (nạp Additive đè lên scene hiện tại).
/// Gọi từ bất kỳ đâu:  SettingsSceneLauncher.TryOpen(tab, onClosedCallback)  /  SettingsSceneLauncher.Close()
/// (SettingsPanelController cũ đã tự gọi hàm này nên MainMenu & PauseMenu không cần sửa.)
/// </summary>
public static class SettingsSceneLauncher
{
    public const string SceneName = "Settings";

    private static bool loading;
    private static bool opened;
    private static Action onClosed;

    /// <summary>Tab cần mở khi scene Settings vừa nạp xong (0 = Audio, 1 = Graphics, 2 = Gameplay, 3 = Controls).</summary>
    public static int PendingTab { get; private set; }

    /// <summary>Đang nạp hoặc đang mở.</summary>
    public static bool IsOpen => opened || loading;

    /// <summary>Scene "Settings" đã được thêm vào Build Settings chưa.</summary>
    public static bool IsAvailable => SafeSceneLoader.Exists(SceneName);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        loading = false;
        opened = false;
        onClosed = null;
        PendingTab = 0;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    private static void OnSceneUnloaded(Scene scene)
    {
        // Khi scene Settings bị gỡ (kể cả do load scene khác ở chế độ Single) thì coi như đã đóng
        if (scene.name != SceneName) return;
        loading = false;
        opened = false;
    }

    /// <returns>true nếu scene Settings được dùng (đang mở / vừa bắt đầu nạp); false nếu chưa có scene (dùng phương án dự phòng).</returns>
    public static bool TryOpen(int tab, Action closedCallback)
    {
        if (IsOpen) return true;
        if (!IsAvailable) return false;

        AsyncOperation op = SafeSceneLoader.LoadAdditiveAsync(SceneName);
        if (op == null) return false;

        PendingTab = tab;
        onClosed = closedCallback;
        loading = true;
        GamePauseManager.Instance?.RequestPause(PauseReason.Settings);

        op.completed += _ =>
        {
            loading = false;
            opened = true;
        };
        return true;
    }

    public static void Close()
    {
        if (!opened) return;
        opened = false;

        Scene s = SceneManager.GetSceneByName(SceneName);
        if (s.isLoaded) SceneManager.UnloadSceneAsync(s);

        GamePauseManager.Instance?.ReleasePause(PauseReason.Settings);

        Action cb = onClosed;
        onClosed = null;
        cb?.Invoke();
    }
}
