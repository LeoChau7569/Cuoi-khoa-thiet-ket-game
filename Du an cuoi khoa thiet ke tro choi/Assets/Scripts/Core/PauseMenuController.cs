using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class PauseMenuController : MonoBehaviour
{
    public static PauseMenuController Instance { get; private set; }

    private Canvas pauseCanvas;
    private GameObject overlayRoot;
    private GameObject pauseCard;
    private bool isPausedMenuOpen = false;
    private bool pauseBtnBound = false;
    private float ignoreFocusPauseUntil = 0f;

    public bool IsPausedMenuOpen => isPausedMenuOpen;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneHook()
    {
        SceneManager.sceneLoaded -= OnAnySceneLoaded;
        SceneManager.sceneLoaded += OnAnySceneLoaded;
    }

    private static void OnAnySceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return; // Scene phụ (vd. "Settings" nạp Additive) không được reset trận đấu
        if (scene.name == SceneTransitionManager.MainMenuSceneName)
            return;

        if (Instance == null && FindAnyObjectByType<PauseMenuController>() == null)
        {
            GameObject go = new GameObject("PauseMenu_Controller");
            go.AddComponent<PauseMenuController>();
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        ignoreFocusPauseUntil = Time.unscaledTime + 2.0f; // Chặn auto-pause trong 2s đầu lúc load scene
        EnsureActiveEventSystem();
        BuildUI();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void EnsureActiveEventSystem()
    {
        EventSystem[] systems = FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (systems == null || systems.Length == 0)
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();
            return;
        }

        EventSystem primary = systems[0];
        primary.gameObject.SetActive(true);
        primary.enabled = true;
        if (primary.GetComponent<BaseInputModule>() == null)
            primary.gameObject.AddComponent<InputSystemUIInputModule>();

        for (int i = 1; i < systems.Length; i++)
        {
            if (systems[i] != null)
                Destroy(systems[i].gameObject);
        }
    }

    private void Update()
    {
        if (SceneManager.GetActiveScene().name == SceneTransitionManager.MainMenuSceneName)
            return;

        if (!pauseBtnBound)
            TryBindHudPauseButton();

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (AudioSettingsPanelController.Instance != null && AudioSettingsPanelController.Instance.IsOpen)
            {
                AudioSettingsPanelController.Instance.Close();
                return;
            }
            if (SettingsPanelController.Instance != null && SettingsPanelController.Instance.IsOpen)
            {
                SettingsPanelController.Instance.Close();
                return;
            }

            if (isPausedMenuOpen)
                ResumeGame();
            else if (Time.timeScale > 0f)
                OpenPauseMenu();
        }
    }

    private void TryBindHudPauseButton()
    {
        GameObject topPauseObj = GameObject.Find("TopRight_PauseBtn");
        if (topPauseObj == null)
        {
            Button[] allBtns = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allBtns.Length; i++)
            {
                if (allBtns[i] == null) continue;
                string n = allBtns[i].gameObject.name.ToLowerInvariant();
                if (n.Contains("pause") && (pauseCanvas == null || allBtns[i].transform.root != pauseCanvas.transform))
                {
                    topPauseObj = allBtns[i].gameObject;
                    break;
                }
            }
        }

        if (topPauseObj != null)
        {
            Button topPauseBtn = topPauseObj.GetComponent<Button>() ?? topPauseObj.AddComponent<Button>();
            topPauseBtn.interactable = true;

            Graphic g = topPauseBtn.targetGraphic ?? topPauseBtn.GetComponent<Graphic>();
            if (g != null) g.raycastTarget = true;

            topPauseBtn.onClick.RemoveAllListeners();
            topPauseBtn.onClick.AddListener(OpenPauseMenu);
            pauseBtnBound = true;
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (Time.unscaledTime < ignoreFocusPauseUntil) return;

        if (!hasFocus && PlayerProgressStore.AutoPauseOnFocusLoss &&
            SceneManager.GetActiveScene().name != SceneTransitionManager.MainMenuSceneName &&
            Time.timeScale > 0f && !isPausedMenuOpen)
        {
            OpenPauseMenu();
        }
    }

    private void BuildUI()
    {
        GameObject cObj = new GameObject("GameplayPauseCanvas");
        pauseCanvas = cObj.AddComponent<Canvas>();
        pauseCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        pauseCanvas.sortingOrder = 150;
        CanvasScaler scaler = cObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;
        cObj.AddComponent<GraphicRaycaster>();

        overlayRoot = new GameObject("PauseMenu_Overlay", typeof(RectTransform));
        overlayRoot.transform.SetParent(pauseCanvas.transform, false);
        RectTransform rootRt = overlayRoot.GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        Image dim = overlayRoot.AddComponent<Image>();
        dim.color = new Color(0.02f, 0.03f, 0.06f, 0.72f);

        pauseCard = new GameObject("Paused_Window", typeof(RectTransform));
        pauseCard.transform.SetParent(overlayRoot.transform, false);
        RectTransform cardRt = pauseCard.GetComponent<RectTransform>();
        cardRt.sizeDelta = new Vector2(380f, 400f);
        PixelArtUITheme.ApplyPanelFrame(pauseCard.AddComponent<Image>(), true);
        pauseCard.AddComponent<PixelPanelAnimator>();

        GameObject titleBanner = new GameObject("TitleBanner", typeof(RectTransform));
        titleBanner.transform.SetParent(pauseCard.transform, false);
        RectTransform tbRt = titleBanner.GetComponent<RectTransform>();
        tbRt.anchoredPosition = new Vector2(0f, 150f);
        tbRt.sizeDelta = new Vector2(300f, 46f);
        PixelArtUITheme.ApplyPanelFrame(titleBanner.AddComponent<Image>(), false);

        CreateText(titleBanner.transform, "Title", "PAUSED", 26f, FontStyles.Bold,
            PixelArtUITheme.GoldHighlight, Vector2.zero, new Vector2(280f, 40f), TextAlignmentOptions.Center);

        Button resumeBtn = CreatePixelButton(pauseCard.transform, "ResumeBtn", "Resume", PixelButtonStyle.EmeraldSuccess,
            new Vector2(0f, 76f), new Vector2(290f, 52f), 20f);
        resumeBtn.onClick.AddListener(ResumeGame);

        Button settingsBtn = CreatePixelButton(pauseCard.transform, "SettingsBtn", "Settings", PixelButtonStyle.GoldPrimary,
            new Vector2(0f, 12f), new Vector2(290f, 52f), 19f);
        settingsBtn.onClick.AddListener(() =>
        {
            SettingsPanelController.EnsureInstance(pauseCanvas.transform).Open(1);
        });

        Button audioBtn = CreatePixelButton(pauseCard.transform, "AudioSettingsBtn", "Audio Settings", PixelButtonStyle.SlateNeutral,
            new Vector2(0f, -52f), new Vector2(290f, 52f), 19f);
        audioBtn.onClick.AddListener(() =>
        {
            AudioSettingsPanelController.EnsureInstance(pauseCanvas.transform).Open();
        });

        Button quitMenuBtn = CreatePixelButton(pauseCard.transform, "QuitToMenuBtn", "Quit to Menu", PixelButtonStyle.CrimsonDanger,
            new Vector2(0f, -118f), new Vector2(290f, 52f), 18f);
        quitMenuBtn.onClick.AddListener(QuitToMainMenu);

        overlayRoot.SetActive(false);
        TryBindHudPauseButton();
    }

    public void OpenPauseMenu()
    {
        if (isPausedMenuOpen) return;
        isPausedMenuOpen = true;
        GamePauseManager.Instance?.RequestPause(PauseReason.PauseMenu);

        if (overlayRoot != null)
        {
            overlayRoot.transform.SetAsLastSibling();
            overlayRoot.SetActive(true);
        }
        AudioManager.Instance?.PlayMenuTransition();
    }

    public void ResumeGame()
    {
        if (!isPausedMenuOpen) return;
        isPausedMenuOpen = false;
        AudioManager.Instance?.PlayConfirm();

        if (overlayRoot != null)
            overlayRoot.SetActive(false);

        GamePauseManager.Instance?.ReleasePause(PauseReason.PauseMenu);
    }

    public void QuitToMainMenu()
    {
        isPausedMenuOpen = false;
        AudioManager.Instance?.PlayConfirm();
        if (overlayRoot != null)
            overlayRoot.SetActive(false);

        // Đánh dấu có trận bỏ dở để nút CONTINUE ở Menu hiển thị đúng trạng thái
        PlayerPrefs.SetInt("Survivor2D_HasAbandonedRun", 1);
        PlayerPrefs.Save();

        if (SceneTransitionManager.Instance != null)
            SceneTransitionManager.Instance.LoadMainMenuScene();
        else
            SafeSceneLoader.Load("MainMenu");
    }

    private TextMeshProUGUI CreateText(Transform parent, string objName, string text, float size, FontStyles style, Color color, Vector2 pos, Vector2 boxSize, TextAlignmentOptions align)
    {
        GameObject obj = new GameObject(objName, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = boxSize;

        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        return tmp;
    }

    private Button CreatePixelButton(Transform parent, string objName, string label, PixelButtonStyle style, Vector2 pos, Vector2 size, float fontSize)
    {
        GameObject btnObj = new GameObject(objName, typeof(RectTransform));
        btnObj.transform.SetParent(parent, false);
        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        btnObj.AddComponent<Image>();
        Button btn = btnObj.AddComponent<Button>();
        CreateText(btnObj.transform, "Label", label, fontSize, FontStyles.Bold, Color.white, Vector2.zero, size, TextAlignmentOptions.Center);
        PixelArtUITheme.ApplyPixelButton(btn, style, fontSize);
        return btn;
    }
}