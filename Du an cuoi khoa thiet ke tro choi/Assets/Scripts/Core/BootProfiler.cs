using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

public static class BootProfiler
{
    private static readonly Stopwatch sw = new Stopwatch();
    private static bool waitingFirstFrame = false;
    private static bool hooked = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void HookBeforeSceneLoad()
    {
        sw.Restart();
        EnsureHooks();
        Debug.Log($"[TRACE +0ms] BeforeSceneLoad | ActiveScene='{SceneManager.GetActiveScene().name}'");
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void HookAfterSceneLoad()
    {
        EnsureHooks();
        Debug.Log($"[TRACE +{sw.ElapsedMilliseconds}ms] AfterSceneLoad | ActiveScene='{SceneManager.GetActiveScene().name}'");
        DumpStateSnapshot($"AfterSceneLoad:{SceneManager.GetActiveScene().name}");
    }

    private static void EnsureHooks()
    {
        if (hooked) return;
        hooked = true;

        Application.logMessageReceived -= OnLogReceived;
        Application.logMessageReceived += OnLogReceived;

        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        SceneManager.activeSceneChanged += OnActiveSceneChanged;

        SceneManager.sceneUnloaded -= OnUnloaded;
        SceneManager.sceneUnloaded += OnUnloaded;

        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
    }

    private static void OnLogReceived(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error || type == LogType.Warning)
        {
            long ms = sw.IsRunning ? sw.ElapsedMilliseconds : 0;
            if (type == LogType.Exception || type == LogType.Error)
            {
                Debug.Log($"[TRACE +{ms}ms] [{type}] {condition}\n{stackTrace}");
            }
            else if (condition.Contains("missing") || condition.Contains("Fixing!") || condition.Contains("NullReference"))
            {
                Debug.Log($"[TRACE +{ms}ms] [WARN] {condition}");
            }
        }
    }

    private static void OnActiveSceneChanged(Scene oldScene, Scene newScene)
    {
        string oldName = string.IsNullOrEmpty(oldScene.name) ? "<none>" : oldScene.name;
        string newName = string.IsNullOrEmpty(newScene.name) ? "<none>" : newScene.name;
        Debug.Log($"[TRACE +{sw.ElapsedMilliseconds}ms] ActiveSceneChanged: '{oldName}' -> '{newName}'");
    }

    private static void OnUnloaded(Scene s)
    {
        Debug.Log($"[TRACE +{sw.ElapsedMilliseconds}ms] SceneUnloaded: '{s.name}'");
    }

    private static void OnLoaded(Scene s, LoadSceneMode mode)
    {
        Debug.Log($"[TRACE +{sw.ElapsedMilliseconds}ms] SceneLoaded: '{s.name}' (mode={mode}, timeScale={Time.timeScale})");
        DumpStateSnapshot($"Loaded:{s.name}");

        if (s.name == "SampleScene")
        {
            waitingFirstFrame = true;
            GameObject go = new GameObject("BootFrameProbe");
            go.AddComponent<BootFrameProbe>();
        }
    }

    private static void DumpStateSnapshot(string tag)
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine($"[SNAPSHOT @ {tag} +{sw.ElapsedMilliseconds}ms] timeScale={Time.timeScale}");

        // 1. Liệt kê các object đang sống trong DontDestroyOnLoad
        GameObject ddolMarker = new GameObject("DDOL_Probe");
        UnityEngine.Object.DontDestroyOnLoad(ddolMarker);
        Scene ddolScene = ddolMarker.scene;
        UnityEngine.Object.DestroyImmediate(ddolMarker);

        if (ddolScene.IsValid())
        {
            GameObject[] ddolRoots = ddolScene.GetRootGameObjects();
            List<string> ddolNames = new List<string>();
            for (int i = 0; i < ddolRoots.Length; i++)
            {
                if (ddolRoots[i] != null && ddolRoots[i].name != "DDOL_Probe")
                    ddolNames.Add($"{ddolRoots[i].name}(active={ddolRoots[i].activeSelf})");
            }
            sb.AppendLine($"  DDOL objects ({ddolNames.Count}): {string.Join(", ", ddolNames)}");
        }

        // 2. Liệt kê các UI Canvas / Panel đang bật (activeInHierarchy)
        Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        List<string> activePanels = new List<string>();
        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas c = canvases[i];
            if (c == null) continue;
            if (c.gameObject.activeInHierarchy)
            {
                for (int j = 0; j < c.transform.childCount; j++)
                {
                    Transform child = c.transform.GetChild(j);
                    if (child != null && child.gameObject.activeInHierarchy)
                        activePanels.Add($"{c.name}/{child.name}");
                }
            }
        }
        sb.AppendLine($"  Active UI children ({activePanels.Count}): {string.Join(" | ", activePanels)}");

        Debug.Log(sb.ToString());
    }

    private class BootFrameProbe : MonoBehaviour
    {
        private void Start()
        {
            if (waitingFirstFrame)
                Debug.Log($"[TRACE +{sw.ElapsedMilliseconds}ms] SampleScene Frame 1 Start() | timeScale={Time.timeScale}");
        }

        private void LateUpdate()
        {
            if (waitingFirstFrame)
            {
                waitingFirstFrame = false;
                Debug.Log($"[TRACE +{sw.ElapsedMilliseconds}ms] SampleScene Frame 1 LateUpdate() | timeScale={Time.timeScale}");
                DumpStateSnapshot("Frame1_End");
                Destroy(gameObject);
            }
        }
    }
}