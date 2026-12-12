using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    public const string MainMenuSceneName = "MainMenu";
    public const string GameplaySceneName = "GameTest";

    private Canvas transitionCanvas;
    private Image curtainImage;
    private bool isTransitioning;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("SceneTransitionManager");
        go.AddComponent<SceneTransitionManager>();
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
        BuildCurtainUI();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return; // Scene phụ (vd. "Settings" nạp Additive) không được reset trận đấu
        HideCurtainImmediately();
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (GamePauseManager.Instance != null)
            GamePauseManager.Instance.ClearAllPauses();

        // Tắt sạch toàn bộ object đang active trong PoolManager (EXP, Bình máu, Đạn, Quái...) từ trận trước
        if (MyPooler.ObjectPooler.Instance != null)
        {
            Transform poolRoot = MyPooler.ObjectPooler.Instance.transform;
            for (int i = 0; i < poolRoot.childCount; i++)
            {
                Transform poolGroup = poolRoot.GetChild(i);
                for (int j = 0; j < poolGroup.childCount; j++)
                {
                    GameObject pooledItem = poolGroup.GetChild(j).gameObject;
                    if (pooledItem.activeSelf)
                        pooledItem.SetActive(false);
                }
            }
        }
    }

    private void BuildCurtainUI()
    {
        GameObject canvasObj = new GameObject("TransitionCanvas");
        canvasObj.transform.SetParent(transform, false);
        transitionCanvas = canvasObj.AddComponent<Canvas>();
        transitionCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        transitionCanvas.sortingOrder = 999;

        GameObject imgObj = new GameObject("FadeCurtain", typeof(RectTransform));
        imgObj.transform.SetParent(canvasObj.transform, false);
        RectTransform rt = imgObj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        curtainImage = imgObj.AddComponent<Image>();
        curtainImage.color = new Color(0.03f, 0.04f, 0.07f, 0f);
        curtainImage.raycastTarget = false;
    }

    public void HideCurtainImmediately()
    {
        if (curtainImage != null)
        {
            curtainImage.color = new Color(0.03f, 0.04f, 0.07f, 0f);
            curtainImage.raycastTarget = false;
        }
        isTransitioning = false;
    }

    public void LoadGameplayScene() => LoadSceneWithTransition(GameplaySceneName);
    public void LoadMainMenuScene() => LoadSceneWithTransition(MainMenuSceneName);
    public void ReloadCurrentGameplayScene() => LoadSceneWithTransition(SceneManager.GetActiveScene().name);

    public void LoadSceneWithTransition(string sceneName)
    {
        if (isTransitioning) return;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Time.timeScale = 1f;
            SafeSceneLoader.Load(sceneName);
            return;
        }
        StartCoroutine(TransitionRoutine(sceneName));
    }

    private IEnumerator TransitionRoutine(string targetSceneName)
    {
        isTransitioning = true;
        try
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (GamePauseManager.Instance != null)
                GamePauseManager.Instance.ClearAllPauses();

            if (curtainImage != null)
            {
                curtainImage.raycastTarget = true;
                curtainImage.color = new Color(0.03f, 0.04f, 0.07f, 0.85f);
            }
            yield return null;

            // Load đồng bộ 1 frame để tránh kẹt màn đen 10s do async stall trên Editor
            SafeSceneLoader.Load(targetSceneName);
            yield return null;
        }
        finally
        {
            HideCurtainImmediately();
            Time.timeScale = 1f;
        }
    }
}