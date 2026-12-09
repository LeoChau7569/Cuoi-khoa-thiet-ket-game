using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum PauseReason
{
    MainMenu,
    PauseMenu,
    Settings,
    LevelUp,
    ChestRoulette,
    Victory,
    GameOver
}

public class GamePauseManager : MonoBehaviour
{
    public static GamePauseManager Instance { get; private set; }

    private readonly HashSet<PauseReason> activeReasons = new HashSet<PauseReason>();

    public event Action<bool> OnPauseStateChanged;

    public bool IsPaused => activeReasons.Count > 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("GamePauseManager");
        go.AddComponent<GamePauseManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            Instance = null;
        }
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return; // Scene phụ (vd. "Settings" nạp Additive) không được reset trận đấu
        ClearAllPauses();
    }

    public void RequestPause(PauseReason reason)
    {
        bool wasPaused = IsPaused;
        activeReasons.Add(reason);

        if (Time.timeScale != 0f)
            Time.timeScale = 0f;

        if (!wasPaused && IsPaused)
            OnPauseStateChanged?.Invoke(true);
    }

    public void ReleasePause(PauseReason reason)
    {
        if (!activeReasons.Remove(reason)) return;

        if (activeReasons.Count == 0)
        {
            Time.timeScale = 1f;
            OnPauseStateChanged?.Invoke(false);
        }
    }

    public bool HasReason(PauseReason reason)
    {
        return activeReasons.Contains(reason);
    }

    public void ClearAllPauses()
    {
        bool wasPaused = IsPaused;
        activeReasons.Clear();
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (wasPaused)
            OnPauseStateChanged?.Invoke(false);
    }
}