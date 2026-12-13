using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using TMPro;

public partial class MainMenuController : MonoBehaviour
{
    public static MainMenuController Instance { get; private set; }

    [Header("1. Thương hiệu & Phiên bản")]
    [SerializeField] private string mainTitle = "PIXEL SURVIVOR";
    [SerializeField] private string subTitle = "ROGUELIKE ADVENTURE";
    [SerializeField] private string versionLabel = "v1.0.0";

    [Header("2. Ảnh Nền (Kéo thả Sprite nền mới vào đây)")]
    [SerializeField] private Sprite backgroundSprite;
    [SerializeField] private Color backgroundTint = Color.white;
    [SerializeField] private bool preserveBackgroundAspect = false;

    [Header("3. Nhân Vật Cử Động (Kéo thả các frame Sprite)")]
    [SerializeField] private Sprite[] heroMoveFrames;
    [SerializeField] private float heroAnimFps = 8f;
    [SerializeField] private bool enableHeroPatrol = true;
    [SerializeField] private float heroMoveSpeed = 110f;
    [SerializeField] private float heroMinX = -520f;
    [SerializeField] private float heroMaxX = -210f;
    [SerializeField] private float heroPosY = -175f;
    [SerializeField] private Vector2 heroSize = new Vector2(140f, 140f);

    [Header("4. Ảnh Nút & Khung Pixel Art (Cắt 9-Slice Border = 20)")]
    [SerializeField] private Sprite panelFrameSprite;
    [SerializeField] private Sprite goldButtonSprite;
    [SerializeField] private Sprite slateButtonSprite;
    [SerializeField] private Sprite dangerButtonSprite;
    [SerializeField] private Sprite emeraldButtonSprite;
    [SerializeField] private bool useSlicedButtons = true;

    [Header("5. Font Chữ Pixel & Icon 4 Thẻ Arcana (Kéo thả vào đây)")]
    [SerializeField] private TMP_FontAsset pixelFont;
    [SerializeField] private Sprite iconSongTia;
    [SerializeField] private Sprite iconHuyetKhe;
    [SerializeField] private Sprite iconThanToc;
    [SerializeField] private Sprite iconLienXa;

    private Canvas menuCanvas;
    private RectTransform heroTransform;
    private Image heroImage;
    private float heroDir = 1f;
    private RectTransform playPointerArrow;
    private TextMeshProUGUI durationSummaryText;
    private TextMeshProUGUI arcanaStatusSummaryText;

    private GameObject collectionOverlay;
    private RectTransform collectionBody;
    private Button[] collectionTabButtons;
    private TextMeshProUGUI goldHeaderText;
    private int formulaSubPageIndex = 0;

    public bool IsOpen => menuCanvas != null && menuCanvas.gameObject.activeInHierarchy;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBootstrapOnMenuScene()
    {
        if (SceneManager.GetActiveScene().name != "MainMenu")
            return;

        if (Instance != null || FindAnyObjectByType<MainMenuController>() != null)
            return;

        GameObject go = new GameObject("MainMenu_Controller");
        go.AddComponent<MainMenuController>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        PlayerProgressStore.ApplySystemSettingsOnBoot();
        BuildMainMenuSceneUI();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (GamePauseManager.Instance != null)
            GamePauseManager.Instance.ClearAllPauses();
        AudioManager.Instance?.PlayMenuMusic();
    }

    private void Update()
    {
        float t = Time.unscaledTime;
        float dt = Time.unscaledDeltaTime;

        if (heroTransform != null && heroImage != null)
        {
            if (heroMoveFrames != null && heroMoveFrames.Length > 0)
            {
                int frameIdx = Mathf.FloorToInt(t * Mathf.Max(1f, heroAnimFps)) % heroMoveFrames.Length;
                if (heroMoveFrames[frameIdx] != null)
                    heroImage.sprite = heroMoveFrames[frameIdx];
            }

            if (enableHeroPatrol)
            {
                Vector2 pos = heroTransform.anchoredPosition;
                pos.x += heroDir * heroMoveSpeed * dt;

                if (pos.x >= heroMaxX)
                {
                    pos.x = heroMaxX;
                    heroDir = -1f;
                }
                else if (pos.x <= heroMinX)
                {
                    pos.x = heroMinX;
                    heroDir = 1f;
                }

                pos.y = heroPosY;
                heroTransform.anchoredPosition = pos;
                heroTransform.localScale = new Vector3(heroDir >= 0f ? 1f : -1f, 1f, 1f);
            }
        }

        if (playPointerArrow != null)
        {
            float nudgeX = Mathf.Round(Mathf.Sin(t * 6f) * 4f);
            playPointerArrow.anchoredPosition = new Vector2(-178f + nudgeX, 0f);
        }
    }

    private void EnsureEventSystem()
    {
        // Chỉ giữ ĐÚNG 1 EventSystem dùng InputSystemUIInputModule (project dùng Input System mới).
        // Nhiều EventSystem hoặc StandaloneInputModule (đọc Input cũ) khiến mọi nút bấm không phản hồi.
        EventSystem[] systems = FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        EventSystem primary = null;
        for (int i = 0; i < systems.Length; i++)
        {
            if (systems[i] == null) continue;
            if (primary == null) primary = systems[i];
            else Destroy(systems[i].gameObject);
        }
        if (primary == null)
            primary = new GameObject("EventSystem").AddComponent<EventSystem>();

        primary.gameObject.SetActive(true);
        primary.enabled = true;
        foreach (StandaloneInputModule legacy in primary.GetComponents<StandaloneInputModule>())
            Destroy(legacy);
        if (primary.GetComponent<InputSystemUIInputModule>() == null)
            primary.gameObject.AddComponent<InputSystemUIInputModule>();

        // Chắc chắn không còn pause / màn chắn nào còn sót từ trận trước
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (SceneTransitionManager.Instance != null)
            SceneTransitionManager.Instance.HideCurtainImmediately();
    }

    private Sprite GetArcanaIconById(string arcanaId, Sprite fallback = null)
    {
        string norm = PlayerProgressStore.NormalizeArcanaId(arcanaId);
        Sprite inspectorIcon = norm switch
        {
            "SongTia" => iconSongTia,
            "HuyetKhe" => iconHuyetKhe,
            "ThanToc" => iconThanToc,
            "LienXa" => iconLienXa,
            _ => null
        };
        if (inspectorIcon != null) return inspectorIcon;
        if (fallback != null) return fallback;
        return PlayerProgressStore.GetCachedArcanaIcon(norm);
    }

    private List<ArcanaCardConfig> GetSanitizedArcanaDeck()
    {
        return PlayerProgressStore.GetAvailableArcanaDeck();
    }

    private int CountValidUnlockedArcanas(List<ArcanaCardConfig> cleanDeck)
    {
        int count = 0;
        for (int i = 0; i < cleanDeck.Count; i++)
        {
            if (PlayerProgressStore.IsArcanaUnlocked(cleanDeck[i].arcanaId))
                count++;
        }
        return Mathf.Clamp(count, 0, cleanDeck.Count);
    }

    private void BuildMainMenuSceneUI()
    {
        EnsureEventSystem();

        GameObject cObj = new GameObject("MainMenuCanvas");
        menuCanvas = cObj.AddComponent<Canvas>();
        menuCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        menuCanvas.sortingOrder = 10;
        CanvasScaler scaler = cObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;
        cObj.AddComponent<GraphicRaycaster>();

        Transform root = menuCanvas.transform;

        BuildBackground(root);
        BuildHeroShowcase(root);
        BuildLogoBanner(root);

        // Vàng góc trên phải
        GameObject goldBadge = new GameObject("TopRight_GoldBadge", typeof(RectTransform));
        goldBadge.transform.SetParent(root, false);
        RectTransform gbRt = goldBadge.GetComponent<RectTransform>();
        gbRt.anchorMin = new Vector2(1f, 1f);
        gbRt.anchorMax = new Vector2(1f, 1f);
        gbRt.pivot = new Vector2(1f, 1f);
        gbRt.anchoredPosition = new Vector2(-24f, -20f);
        gbRt.sizeDelta = new Vector2(226f, 48f);
        ApplyCustomPanel(goldBadge.AddComponent<Image>(), false);
        goldHeaderText = CreateText(goldBadge.transform, "GoldVal", $"GOLD: {PlayerProgressStore.Gold:N0}", 18f, FontStyles.Bold,
            new Color32(255, 224, 92, 255), Vector2.zero, new Vector2(204f, 36f), TextAlignmentOptions.Center);

        // Vùng Giữa-Trái (x = -125, mép trái = -265 -> cách xa vùng nhân vật -410 tới 145px)
        float btnX = -125f;
        float startY = 42f;
        float gapY = 68f;
        Vector2 mainBtnSize = new Vector2(280f, 54f);

        Button playBtn = CreatePixelButton(root, "Btn_PLAY", "PLAY", PixelButtonStyle.GoldPrimary,
            new Vector2(btnX, startY), mainBtnSize, 23f, out _);
        playBtn.onClick.AddListener(OnPlayNewRunClicked);

        GameObject arrowObj = new GameObject("PlayArrow", typeof(RectTransform));
        arrowObj.transform.SetParent(playBtn.transform, false);
        playPointerArrow = arrowObj.GetComponent<RectTransform>();
        playPointerArrow.anchoredPosition = new Vector2(-162f, 0f);
        playPointerArrow.sizeDelta = new Vector2(28f, 28f);
        CreateText(arrowObj.transform, "Glyph", ">", 26f, FontStyles.Bold,
            new Color32(255, 224, 92, 255), Vector2.zero, new Vector2(28f, 28f), TextAlignmentOptions.Center);

        Button settingsBtn = CreatePixelButton(root, "Btn_SETTINGS", "SETTINGS", PixelButtonStyle.SlateNeutral,
            new Vector2(btnX, startY - gapY), mainBtnSize, 19f, out _);
        settingsBtn.onClick.AddListener(() => OpenSyncedSettings(root));

        Button collectionBtn = CreatePixelButton(root, "Btn_COLLECTION", "COLLECTION", PixelButtonStyle.SlateNeutral,
            new Vector2(btnX, startY - gapY * 2f), mainBtnSize, 19f, out _);
        collectionBtn.onClick.AddListener(() => OpenCollectionModal(root));

        Button libraryBtn = CreatePixelButton(root, "Btn_LIBRARY", "LIBRARY", PixelButtonStyle.SlateNeutral,
            new Vector2(btnX, startY - gapY * 3f), mainBtnSize, 19f, out _);
        libraryBtn.onClick.AddListener(() => OpenLibraryScreen());

        Button exitBtn = CreatePixelButton(root, "Btn_EXIT", "EXIT", PixelButtonStyle.CrimsonDanger,
            new Vector2(btnX, startY - gapY * 4f), mainBtnSize, 19f, out _);
        exitBtn.onClick.AddListener(OnExitClicked);

        BuildRunDurationSelectorPanel(root);
        SetupKonami(root);

        // Version góc dưới trái (dùng anchor góc để không bị lệch khi đổi tỉ lệ cửa sổ)
        TextMeshProUGUI verTmp = CreateText(root, "VersionText", versionLabel, 15f, FontStyles.Bold,
            new Color32(215, 224, 240, 220), Vector2.zero, new Vector2(110f, 28f), TextAlignmentOptions.Left);
        RectTransform verRt = verTmp.rectTransform;
        verRt.anchorMin = new Vector2(0f, 0f);
        verRt.anchorMax = new Vector2(0f, 0f);
        verRt.pivot = new Vector2(0f, 0f);
        verRt.anchoredPosition = new Vector2(20f, 16f);
    }

    private void OpenSyncedSettings(Transform root)
    {
        SettingsPanelController ctrl = SettingsPanelController.EnsureInstance(root);
        ctrl.Open(0);

        SettingsThemeAutoSyncer syncer = ctrl.GetComponent<SettingsThemeAutoSyncer>()
            ?? ctrl.gameObject.AddComponent<SettingsThemeAutoSyncer>();
        syncer.Init(() => SyncSettingsPanelVisuals(ctrl.gameObject));
        SyncSettingsPanelVisuals(ctrl.gameObject);
    }

    /// <summary>
    /// Đồng bộ khung, nút bấm (dùng chung bộ nút mới, hết lỗi biến thành màu phẳng) & font chữ cho bảng Settings.
    /// </summary>
    private void SyncSettingsPanelVisuals(GameObject settingsRoot)
    {
        if (settingsRoot == null) return;

        foreach (TextMeshProUGUI tmp in settingsRoot.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (pixelFont != null) tmp.font = pixelFont;
            ApplyReadableOutline(tmp);
        }

        foreach (Button btn in settingsRoot.GetComponentsInChildren<Button>(true))
        {
            string n = btn.name.ToLowerInvariant();
            TextMeshProUGUI lbl = btn.GetComponentInChildren<TextMeshProUGUI>(true);
            string txt = lbl != null ? lbl.text.ToLowerInvariant() : "";

            PixelButtonStyle style = PixelButtonStyle.SlateNeutral;
            if (n.Contains("close") || txt == "x") style = PixelButtonStyle.CrimsonDanger;
            else if (n.Contains("back") || txt.Contains("back")) style = PixelButtonStyle.GoldPrimary;
            else if (txt == "on") style = PixelButtonStyle.EmeraldSuccess;

            float fs = lbl != null ? lbl.fontSize : 16f;
            ApplyCustomButtonStyle(btn, style, fs);
        }
    }

    private void BuildBackground(Transform root)
    {
        GameObject bgObj = new GameObject("MainMenu_Background", typeof(RectTransform));
        bgObj.transform.SetParent(root, false);
        RectTransform rt = bgObj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = bgObj.AddComponent<Image>();
        img.raycastTarget = false;
        if (backgroundSprite == null)
            backgroundSprite = UIKit.Get("main_menu_bg");
        if (backgroundSprite != null)
        {
            img.sprite = backgroundSprite;
            img.color = backgroundTint;
            img.preserveAspect = preserveBackgroundAspect;
        }
        else
        {
            img.color = new Color32(18, 22, 38, 255);
        }

        // Lớp tối viền màn hình để chữ & nút nổi hơn trên nền
        Sprite vig = UIKit.Get("vignette");
        if (vig != null)
        {
            GameObject vObj = new GameObject("MainMenu_Vignette", typeof(RectTransform));
            vObj.transform.SetParent(root, false);
            RectTransform vRt = vObj.GetComponent<RectTransform>();
            vRt.anchorMin = Vector2.zero;
            vRt.anchorMax = Vector2.one;
            vRt.offsetMin = Vector2.zero;
            vRt.offsetMax = Vector2.zero;
            Image vImg = vObj.AddComponent<Image>();
            vImg.sprite = vig;
            vImg.raycastTarget = false;
            vImg.color = Color.white;
        }
    }

    private void BuildHeroShowcase(Transform root)
    {
        // Bỏ các frame trống (None) để không vẽ ô trắng khi chưa gán sprite
        if (heroMoveFrames != null)
            heroMoveFrames = System.Array.FindAll(heroMoveFrames, f => f != null);
        if (heroMoveFrames == null || heroMoveFrames.Length == 0)
            return;

        GameObject heroObj = new GameObject("Hero_AnimatedShowcase", typeof(RectTransform));
        heroObj.transform.SetParent(root, false);
        heroTransform = heroObj.GetComponent<RectTransform>();
        heroTransform.anchoredPosition = new Vector2((heroMinX + heroMaxX) * 0.5f, heroPosY);
        heroTransform.sizeDelta = heroSize;

        heroImage = heroObj.AddComponent<Image>();
        heroImage.preserveAspect = true;
        heroImage.raycastTarget = false;
        heroImage.sprite = heroMoveFrames[0];
    }

    private void BuildLogoBanner(Transform root)
    {
        GameObject logoBox = new GameObject("LogoBanner", typeof(RectTransform));
        logoBox.transform.SetParent(root, false);
        RectTransform lRt = logoBox.GetComponent<RectTransform>();
        lRt.anchoredPosition = new Vector2(-125f, 212f);
        lRt.sizeDelta = new Vector2(440f, 126f);
        ApplyCustomPanel(logoBox.AddComponent<Image>(), true);

        CreateText(logoBox.transform, "MainTitle", mainTitle, 40f, FontStyles.Bold,
            new Color32(255, 218, 88, 255), new Vector2(0f, 20f), new Vector2(400f, 52f), TextAlignmentOptions.Center);

        CreateText(logoBox.transform, "SubTitle", subTitle, 14.5f, FontStyles.Bold,
            new Color32(238, 244, 255, 255), new Vector2(0f, -28f), new Vector2(390f, 28f), TextAlignmentOptions.Center);
    }

    private void BuildRunDurationSelectorPanel(Transform root)
    {
        GameObject panel = new GameObject("RunDuration_Panel", typeof(RectTransform));
        panel.transform.SetParent(root, false);
        RectTransform rt = panel.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(355f, -20f);
        rt.sizeDelta = new Vector2(460f, 365f);
        ApplyCustomPanel(panel.AddComponent<Image>(), true);

        CreateText(panel.transform, "Header", "THỜI GIAN TRẬN ĐẤU", 20f, FontStyles.Bold,
            new Color32(255, 218, 88, 255), new Vector2(0f, 142f), new Vector2(400f, 32f), TextAlignmentOptions.Center);

        durationSummaryText = CreateText(panel.transform, "Summary", "", 13f, FontStyles.Bold,
            new Color32(242, 246, 255, 255), new Vector2(0f, 92f), new Vector2(410f, 54f), TextAlignmentOptions.Center);
        durationSummaryText.enableAutoSizing = true;
        durationSummaryText.fontSizeMin = 10.5f;
        durationSummaryText.fontSizeMax = 13.5f;

        int[] milestones = PlayerProgressStore.RunDurationMilestones;
        Button[] durationBtns = new Button[milestones.Length];

        for (int i = 0; i < milestones.Length; i++)
        {
            int mins = milestones[i];
            float x = -140f + i * 140f;
            float y = 10f;

            bool isSelected = PlayerProgressStore.SelectedRunDurationMinutes == mins;
            durationBtns[i] = CreatePixelButton(panel.transform, $"Dur_{mins}m",
                $"{PlayerProgressStore.RunModeNames[i]}\n{mins}:00",
                isSelected ? PixelButtonStyle.GoldPrimary : PixelButtonStyle.SlateNeutral,
                new Vector2(x, y), new Vector2(128f, 92f), 18f, out _);

            int capturedIndex = i;
            durationBtns[i].onClick.AddListener(() =>
            {
                PlayerProgressStore.SelectedRunDurationMinutes = mins;
                AudioManager.Instance?.PlayButtonClick();
                for (int k = 0; k < durationBtns.Length; k++)
                {
                    ApplyCustomButtonStyle(durationBtns[k],
                        k == capturedIndex ? PixelButtonStyle.GoldPrimary : PixelButtonStyle.SlateNeutral, 18f);
                }
                RefreshMainRightSummary();
            });
        }

        arcanaStatusSummaryText = CreateText(panel.transform, "ArcanaLine", "", 13f, FontStyles.Bold,
            new Color32(110, 248, 165, 255), new Vector2(0f, -124f), new Vector2(410f, 40f), TextAlignmentOptions.Center);
        arcanaStatusSummaryText.enableAutoSizing = true;
        arcanaStatusSummaryText.fontSizeMin = 10.5f;
        arcanaStatusSummaryText.fontSizeMax = 13.5f;

        RefreshMainRightSummary();
    }

    private void RefreshMainRightSummary()
    {
        List<ArcanaCardConfig> deck = GetSanitizedArcanaDeck();
        int unlockedCount = CountValidUnlockedArcanas(deck);
        string eqId = PlayerProgressStore.EquippedArcanaId;
        bool hasArcanaEquipped = !string.IsNullOrEmpty(eqId) && PlayerProgressStore.IsArcanaUnlocked(eqId);

        if (durationSummaryText != null)
        {
            int mins = PlayerProgressStore.SelectedRunDurationMinutes;
            float goldTimeMult = 1f + (mins - 3) * 0.08f;
            float noArcanaBonus = hasArcanaEquipped ? 1.0f : 1.30f;
            float totalGoldMult = goldTimeMult * noArcanaBonus;

            int reqPassiveLv = mins <= 10 ? 1 : Mathf.Clamp(1 + Mathf.CeilToInt(((mins * 60f) - 600f) / 1200f * 4f), 1, 5);
            string expNote = mins <= 5 ? "x1.35 EXP" : (mins <= 15 ? "x1.00 EXP" : "x0.82 EXP");

            int modeIdx = PlayerProgressStore.RunModeIndex;
            durationSummaryText.text =
                $"<color=#FFE05C>{PlayerProgressStore.RunModeNames[modeIdx]} • {mins}:00</color>  -  {PlayerProgressStore.RunModeBlurbs[modeIdx]}\n" +
                $"Boss lúc {mins}:00  |  Hệ số Vàng: <color=#FFE05C>x{totalGoldMult:0.00}</color>";
        }

        if (arcanaStatusSummaryText != null)
        {
            if (!hasArcanaEquipped)
            {
                arcanaStatusSummaryText.text = $"Arcana: Không trang bị ({unlockedCount}/{deck.Count})  •  <color=#FFE05C>+30% Vàng</color>";
            }
            else
            {
                string title = eqId;
                for (int i = 0; i < deck.Count; i++)
                    if (deck[i].arcanaId == eqId) { title = deck[i].title; break; }
                arcanaStatusSummaryText.text = $"Arcana (1/1): <color=#FFE05C>{title}</color>  •  Kho: {unlockedCount}/{deck.Count}";
            }
        }
    }

    private void OnPlayNewRunClicked()
    {
        AudioManager.Instance?.PlayConfirm();
        OpenLoadoutScreen();   // chọn nhân vật / map / arcana rồi mới vào trận
    }

    private void EnterGameplaySceneSafely()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (GamePauseManager.Instance != null)
            GamePauseManager.Instance.ClearAllPauses();

        if (SceneTransitionManager.Instance != null)
            SceneTransitionManager.Instance.LoadGameplayScene();
        else
            SafeSceneLoader.Load(SceneTransitionManager.GameplaySceneName);
    }

    private void OnExitClicked()
    {
        AudioManager.Instance?.PlayBack();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OpenCollectionModal(Transform root)
    {
        if (collectionOverlay == null)
            BuildCollectionModal(root);

        collectionOverlay.transform.SetAsLastSibling();
        collectionOverlay.SetActive(true);
        SelectCollectionTab(0);
        AudioManager.Instance?.PlayMenuTransition();
    }

    private void BuildCollectionModal(Transform root)
    {
        collectionOverlay = new GameObject("Collection_Overlay", typeof(RectTransform));
        collectionOverlay.transform.SetParent(root, false);
        RectTransform rt = collectionOverlay.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        collectionOverlay.AddComponent<Image>().color = new Color(0.02f, 0.03f, 0.06f, 0.90f);

        GameObject win = new GameObject("Collection_Window", typeof(RectTransform));
        win.transform.SetParent(collectionOverlay.transform, false);
        win.GetComponent<RectTransform>().sizeDelta = new Vector2(960f, 580f);
        ApplyCustomPanel(win.AddComponent<Image>(), true);

        CreateText(win.transform, "Header", "COLLECTION & HERO UPGRADES", 26f, FontStyles.Bold,
            new Color32(255, 218, 88, 255), new Vector2(0f, 244f), new Vector2(860f, 38f), TextAlignmentOptions.Center);

        string[] tabs = { "1. Base Upgrades", "2. Characters", "3. Maps (2)", "4. Arcana (1/4)", "5. Công Thức" };
        collectionTabButtons = new Button[tabs.Length];
        for (int i = 0; i < tabs.Length; i++)
        {
            int idx = i;
            collectionTabButtons[i] = CreatePixelButton(win.transform, "ColTab_" + i, tabs[i], PixelButtonStyle.SlateNeutral,
                new Vector2(-344f + i * 172f, 194f), new Vector2(164f, 40f), 13f, out _);
            collectionTabButtons[i].onClick.AddListener(() => SelectCollectionTab(idx));
        }

        // Khung chứa nội dung có nền tối đặc, cách đều viền cửa sổ
        GameObject body = new GameObject("BodyBox", typeof(RectTransform));
        body.transform.SetParent(win.transform, false);
        collectionBody = body.GetComponent<RectTransform>();
        collectionBody.anchoredPosition = new Vector2(0f, -12f);
        collectionBody.sizeDelta = new Vector2(880f, 356f);
        Image bodyImg = body.AddComponent<Image>();
        bodyImg.color = new Color(0.06f, 0.08f, 0.14f, 0.94f);

        Button backBtn = CreatePixelButton(win.transform, "BackColBtn", "BACK", PixelButtonStyle.EmeraldSuccess,
            new Vector2(350f, -236f), new Vector2(180f, 46f), 18f, out _);
        backBtn.onClick.AddListener(() =>
        {
            AudioManager.Instance?.PlayBack();
            RefreshMainRightSummary();
            collectionOverlay.SetActive(false);
        });
    }

    private void SelectCollectionTab(int idx)
    {
        for (int i = collectionBody.childCount - 1; i >= 0; i--)
            Destroy(collectionBody.GetChild(i).gameObject);

        if (collectionTabButtons != null)
        {
            for (int i = 0; i < collectionTabButtons.Length; i++)
                ApplyCustomButtonStyle(collectionTabButtons[i], i == idx ? PixelButtonStyle.GoldPrimary : PixelButtonStyle.SlateNeutral, 13f);
        }

        if (goldHeaderText != null)
            goldHeaderText.text = $"GOLD: {PlayerProgressStore.Gold:N0}";

        switch (idx)
        {
            case 0:
                string dmgLabel = $"Base Damage (+{PlayerProgressStore.DmgPerLevel:0.#} DMG / Lv)";
                string aspdLabel = $"Attack Speed (+{PlayerProgressStore.AspdPerLevel * 100f:0.#}% ASPD / Lv)";
                string spdLabel = $"Move Speed (+{PlayerProgressStore.SpdPerLevel * 100f:0.#}% SPD / Lv)";
                string hpLabel = $"Max Health (+{PlayerProgressStore.HpPerLevel:0.#} HP / Lv)";

                BuildUpgradeRow(dmgLabel, PlayerProgressStore.UpgradeDmgLevel, PlayerProgressStore.DmgBaseCost, 114f, () => PlayerProgressStore.UpgradeDmgLevel++);
                BuildUpgradeRow(aspdLabel, PlayerProgressStore.UpgradeAspdLevel, PlayerProgressStore.AspdBaseCost, 38f, () => PlayerProgressStore.UpgradeAspdLevel++);
                BuildUpgradeRow(spdLabel, PlayerProgressStore.UpgradeSpdLevel, PlayerProgressStore.SpdBaseCost, -38f, () => PlayerProgressStore.UpgradeSpdLevel++);
                BuildUpgradeRow(hpLabel, PlayerProgressStore.UpgradeHpLevel, PlayerProgressStore.HpBaseCost, -114f, () => PlayerProgressStore.UpgradeHpLevel++);
                break;

            case 1:
                int targetLv = PlayerProgressStore.TargetLevelForMilestone;
                int lv15Goal = PlayerProgressStore.Lv15ReachCountGoal;
                int lv15Cur = Mathf.Min(PlayerProgressStore.Lv15ReachCount, lv15Goal);

                int chestGoal = PlayerProgressStore.ChestOpenGoal;
                int chestCur = Mathf.Min(PlayerProgressStore.TotalChestsOpened, chestGoal);

                int bossGoal = PlayerProgressStore.BossDefeatGoal;
                int bossCur = Mathf.Min(PlayerProgressStore.BossesDefeated, bossGoal);

                for (int i = 0; i < CharacterCatalog.Count; i++)
                {
                    int cIdx = i;
                    bool unlocked = PlayerProgressStore.IsCharacterUnlocked(cIdx);
                    bool sel = unlocked && PlayerProgressStore.SelectedCharacterIndex == cIdx;
                    string prefix = !unlocked ? "[LOCKED] " : (sel ? "[SELECTED] " : "");

                    Button b = CreatePixelButton(collectionBody, "Char_" + i, prefix + CharacterCatalog.Get(i).name,
                        sel ? PixelButtonStyle.GoldPrimary : PixelButtonStyle.SlateNeutral,
                        new Vector2(0f, 126f - i * 62f), new Vector2(820f, 54f), 12.5f, out _);
                    b.interactable = unlocked;
                    if (unlocked)
                        b.onClick.AddListener(() => { PlayerProgressStore.SelectedCharacterIndex = cIdx; SelectCollectionTab(1); });
                    // Chỉ số hiện khi rê chuột, không in sẵn trên nút
                    float btnY = 126f - i * 62f;
                    EventTrigger ctrig = b.gameObject.AddComponent<EventTrigger>();
                    var cEnter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                    cEnter.callback.AddListener(_ => ShowCharacterTooltip(cIdx, new Vector2(0f, btnY), collectionBody, btnY - 4f));
                    ctrig.triggers.Add(cEnter);
                    var cExit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
                    cExit.callback.AddListener(_ => HideCharacterTooltip());
                    ctrig.triggers.Add(cExit);
                }
                break;

            case 2:
                string[] maps =
                {
                    "Map 1: Hầm Ngục Cổ  •  Boss: Chúa Tể Địa Ngục",
                    "Map 2: Hang Dung Nham  •  Boss: Cổ Long Nham Thạch (Hỏa)"
                };
                for (int i = 0; i < maps.Length; i++)
                {
                    int mIdx = i;
                    bool sel = PlayerProgressStore.SelectedMapIndex == mIdx;
                    Button b = CreatePixelButton(collectionBody, "Map_" + i, (sel ? "[ACTIVE] " : "") + maps[i],
                        sel ? PixelButtonStyle.EmeraldSuccess : PixelButtonStyle.SlateNeutral,
                        new Vector2(0f, 120f - i * 60f), new Vector2(820f, 50f), 15f, out _);
                    b.onClick.AddListener(() => { PlayerProgressStore.SelectedMapIndex = mIdx; SelectCollectionTab(2); });
                }
                break;

            case 3:
                BuildArcanaDeckTab();
                break;

            case 4:
                BuildFormulaGuideTab();
                break;
        }
    }

    private void BuildFormulaGuideTab()
    {
        const int totalPages = 4;
        formulaSubPageIndex = Mathf.Clamp(formulaSubPageIndex, 0, totalPages - 1);

        string[] pageTitles =
        {
            "1/4: SÚNG & CHỈ SỐ LV.1 -> LV.5",
            "2/4: THẺ LÊN CẤP, NỘI TẠI & ARCANA",
            "3/4: ĐIỀU KIỆN TỪNG MỐC PHÚT (3P-30P)",
            "4/4: CÔNG THỨC VÀNG & MẸO CHIẾN ĐẤU"
        };

        for (int p = 0; p < totalPages; p++)
        {
            int capturedPage = p;
            float x = -312f + p * 208f;
            Button pBtn = CreatePixelButton(collectionBody, "GuidePage_" + p, pageTitles[p],
                p == formulaSubPageIndex ? PixelButtonStyle.GoldPrimary : PixelButtonStyle.SlateNeutral,
                new Vector2(x, 148f), new Vector2(200f, 34f), 10.5f, out TextMeshProUGUI pLbl);
            if (pLbl != null)
            {
                pLbl.enableAutoSizing = true;
                pLbl.fontSizeMin = 9f;
                pLbl.fontSizeMax = 11f;
            }
            pBtn.onClick.AddListener(() =>
            {
                formulaSubPageIndex = capturedPage;
                AudioManager.Instance?.PlayButtonClick();
                SelectCollectionTab(4);
            });
        }

        string content = formulaSubPageIndex switch
        {
            0 =>
                "<color=#FFE05C>CÁC LOẠI SÚNG & SỨC MẠNH LV.1 -> LV.5:</color>\n" +
                "• <color=#6AE4FF>Súng Cơ Bản (ID 1 | Lv.1–5):</color> Gốc <b>36 DMG</b>, hồi chiêu <b>0.55s</b>, <b>1 tia</b>, tỏa <b>15°</b>.\n" +
                "  → Lên cấp (Lv.1→5) tăng sát thương, nhịp bắn và độ dày đạn; lên Lv.5 + <b>Nòng Súng Bạc</b> + mở Rương sẽ tiến hóa thành <b>Súng Liên Thanh</b>.\n" +
                "• <color=#6AE4FF>Súng Liên Thanh (ID 2 | Lv.1–5):</color> Gốc <b>63 DMG</b>, hồi chiêu <b>0.30s</b>, <b>3 tia</b>, tỏa <b>12°</b>.\n" +
                "  → Lên cấp (Lv.1→5) tăng dồn sát thương/tốc độ xả đạn; đủ điều kiện (<b>Nòng Súng Bạc</b> + <b>Song Tia</b> + Rương) tiến hóa thành <b>Đại Pháo Vô Cực</b>.\n" +
                "• <color=#6AE4FF>Đại Pháo Vô Cực (ID 3 | Lv.1–5):</color> Gốc <b>363 DMG</b>, hồi chiêu <b>0.25s</b>, <b>5 tia</b>, tỏa <b>16°</b>.\n" +
                "  → Hỏa lực tối thượng bậc cuối (Lv.1→5); mỗi cấp vũ khí trong trận cộng thêm <b>+12%</b> hệ số độ khó/độ bền quái tương ứng.\n" +
                "• <color=#FFE05C>Tăng chỉ số theo cấp & thời gian:</color> Mỗi lần lên LV cộng <b>+2% tốc chạy</b> (tối đa x2.60); mỗi <b>20s</b> trôi qua quái tăng <b>+28%</b> chỉ số.",

            1 =>
                "<color=#FFE05C>CƠ CHẾ CHỌN THẺ KHI LÊN CẤP & CÁC NHÓM THẺ:</color>\n" +
                "• <color=#6AE4FF>Vũ Khí / Nòng (Bắt buộc đến khi max cấp):</color> Khi còn Vũ khí hoặc Nòng chưa đạt cấp tối đa/chưa tiến hóa, hệ thống luôn giữ slot ưu tiên cho Vũ khí/Nòng kèm các lựa chọn ngẫu nhiên; khi đã max cấp sẽ chuyển sang hoàn toàn ngẫu nhiên.\n" +
                "• <color=#6AE4FF>Nội Tại (Passive):</color> Bổ trợ chỉ số và điều kiện tiến hóa súng theo từng mốc thời gian trận đấu.\n" +
                "• <color=#6AE4FF>4 Thẻ Arcana (Tối đa 5 tầng/thẻ trong trận, mang tối đa 1/4 thẻ vào trận):</color>\n" +
                "  - <b>Song Tia:</b> Tăng số tia/đạn bắn ra, là điều kiện cần để tiến hóa lên <b>Đại Pháo Vô Cực</b>.\n" +
                "  - <b>Huyết Khế:</b> Tăng sát thương/chí mạng kèm cơ chế hút hồi phục theo chiến đấu.\n" +
                "  - <b>Thần Tốc:</b> Tăng tốc độ di chuyển (giới hạn tốc chạy tối đa x2.60).\n" +
                "  - <b>Liên Xạ:</b> Tăng nhịp bắn / tốc độ xả đạn (giới hạn hệ số tốc độ bắn tối đa x3.60).\n" +
                "• <color=#6AE4FF>Thẻ Cơ Bản:</color> <b>+10 Sát thương cơ bản</b>, <b>+18% Tốc độ bắn</b>, hoặc <b>Hồi phục 45 Máu</b> ngay lập tức.",

            2 =>
                "<color=#FFE05C>ĐIỀU KIỆN & BIẾN ĐỘNG THEO TỪNG MỐC PHÚT (3P – 30P):</color>\n" +
                "• <color=#6AE4FF>Mốc kết thúc & Boss:</color> Chọn mốc <b>N phút</b> (3P, 5P, 10P, 15P, 20P, 30P) thì Boss xuất hiện đúng mốc <b>N:00</b> (kèm 15s nhặt chiến lợi phẩm sau khi hạ Boss).\n" +
                "• <color=#6AE4FF>Điều kiện cấp Nội Tại để tiến hóa:</color>\n" +
                "  - Trận <b>≤ 10 phút</b>: yêu cầu Nội tại <b>Lv.1</b>\n" +
                "  - Trận <b>15 phút</b>: yêu cầu Nội tại <b>Lv.2</b>  |  Trận <b>20 phút</b>: yêu cầu Nội tại <b>Lv.3</b>\n" +
                "  - Trận <b>30 phút</b>: yêu cầu Nội tại <b>Lv.5</b>\n" +
                "• <color=#6AE4FF>Nhịp EXP theo độ dài trận:</color> 3P–5P nhận <b>×1.35 EXP</b> | 6P–15P nhận <b>×1.00 EXP</b> | 18P–30P nhận <b>×0.82 EXP</b>.\n" +
                "• <color=#6AE4FF>EXP cần để lên cấp:</color> <b>Round(EXP_Trước × HệSố) + Level × 10</b> (Lv 1–5: ×1.30 | Lv 6–15: ×1.45 | Lv 16+: ×1.60).\n" +
                "• <color=#6AE4FF>Độ khó quái & Boss:</color> Quái tăng <b>+28% mỗi 20s</b>; Boss có giáp chống sốc tối đa <b>5.5% MaxHP/giây</b>.",

            _ =>
                "<color=#FFE05C>CÔNG THỨC VÀNG CUỐI TRẬN & MẸO CHIẾN ĐẤU:</color>\n" +
                "• <color=#6AE4FF>Vàng gốc:</color> <b>(SốPhútSống × 45) + (CấpĐộ × 15) + (SốLoạiRương × 30) + (Thắng: +250 / Thua: +30)</b>.\n" +
                "• <color=#6AE4FF>Hệ số mốc thời gian:</color> <b>×[1 + (SốPhútChọn - 3) × 0.08]</b> (VD: Trận 15P = <b>×1.96</b> | Trận 30P = <b>×3.16</b>).\n" +
                "• <color=#6AE4FF>Thưởng đánh đổi Arcana:</color> Không trang bị thẻ Arcana khi vào trận sẽ được <b>×1.30 tổng Vàng</b> cuối trận (mỗi Arcana đang mang tăng thêm áp lực quái/Boss).\n" +
                "• <color=#6AE4FF>Mẹo chơi hiệu quả:</color>\n" +
                "  1. Ưu tiên nâng sớm <b>Súng Cơ Bản Lv.5</b> + <b>Nòng Súng Bạc</b> để mở khóa <b>Súng Liên Thanh</b> trước giai đoạn bầy quái đông.\n" +
                "  2. Giữ vị trí thoáng, né quét Laser 360° và đòn lướt đón đầu của Boss; tận dụng 15s sau khi hạ Boss để gom hết rương và EXP."
        };

        TextMeshProUGUI guideTxt = CreateText(collectionBody, "FormulaGuideText", content,
            13.5f, FontStyles.Normal, new Color32(242, 246, 255, 255),
            new Vector2(0f, -24f), new Vector2(832f, 292f), TextAlignmentOptions.Left);
        guideTxt.enableAutoSizing = true;
        guideTxt.fontSizeMin = 11f;
        guideTxt.fontSizeMax = 13.8f;
    }

    private void BuildArcanaDeckTab()
    {
        List<ArcanaCardConfig> deck = GetSanitizedArcanaDeck();
        int unlockedCount = CountValidUnlockedArcanas(deck);
        bool isNoneEquipped = string.IsNullOrEmpty(PlayerProgressStore.EquippedArcanaId);

        Button noneBtn = CreatePixelButton(collectionBody, "Arc_None",
            (isNoneEquipped ? "[EQUIPPED] " : "") + $"Không mang Thẻ Arcana  (+30% Vàng thưởng)  •  Kho: {unlockedCount}/{deck.Count}",
            isNoneEquipped ? PixelButtonStyle.GoldPrimary : PixelButtonStyle.SlateNeutral,
            new Vector2(0f, 134f), new Vector2(820f, 46f), 14.5f, out _);
        noneBtn.onClick.AddListener(() =>
        {
            PlayerProgressStore.EquippedArcanaId = "";
            RefreshMainRightSummary();
            SelectCollectionTab(3);
        });

        int displayLimit = Mathf.Min(deck.Count, 4);
        for (int i = 0; i < displayLimit; i++)
        {
            ArcanaCardConfig card = deck[i];
            bool unlocked = PlayerProgressStore.IsArcanaUnlocked(card.arcanaId);
            bool eq = unlocked && PlayerProgressStore.EquippedArcanaId == card.arcanaId;

            int col = i % 2;
            int row = i / 2;
            float x = col == 0 ? -206f : 206f;
            float y = 44f - row * 98f;

            string statusTag = !unlocked ? "<color=#FF6B72>[LOCKED]</color>" : (eq ? "<color=#1A1002>[EQUIPPED]</color>" : "<color=#62F5A2>[UNLOCKED]</color>");
            string label = $"{statusTag} {card.title}\n<size=82%>{card.description}</size>";

            Button b = CreatePixelButton(collectionBody, "ArcCard_" + i, label,
                eq ? PixelButtonStyle.GoldPrimary : PixelButtonStyle.SlateNeutral,
                new Vector2(x, y), new Vector2(400f, 84f), 13.5f, out TextMeshProUGUI lblTmp);
            b.interactable = unlocked;

            if (lblTmp != null)
            {
                lblTmp.alignment = TextAlignmentOptions.MidlineLeft;
                lblTmp.textWrappingMode = TextWrappingModes.Normal;
                lblTmp.enableAutoSizing = true;
                lblTmp.fontSizeMin = 10.5f;
                lblTmp.fontSizeMax = 13.5f;
                RectTransform tRt = lblTmp.rectTransform;
                tRt.anchorMin = Vector2.zero;
                tRt.anchorMax = Vector2.one;
                tRt.offsetMin = new Vector2(74f, 8f);
                tRt.offsetMax = new Vector2(-12f, -8f);
            }

            Sprite cardSp = GetArcanaIconById(card.arcanaId, card.cardIcon);
            GameObject slot = new GameObject("CardIconSlot", typeof(RectTransform));
            slot.transform.SetParent(b.transform, false);
            RectTransform sRt = slot.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 0.5f);
            sRt.anchorMax = new Vector2(0f, 0.5f);
            sRt.pivot = new Vector2(0f, 0.5f);
            sRt.anchoredPosition = new Vector2(14f, 0f);
            sRt.sizeDelta = new Vector2(50f, 50f);
            Image frame = slot.AddComponent<Image>();
            frame.color = new Color(0.08f, 0.10f, 0.16f, 0.95f);

            if (cardSp != null)
            {
                GameObject imgObj = new GameObject("Icon", typeof(RectTransform));
                imgObj.transform.SetParent(slot.transform, false);
                RectTransform iRt = imgObj.GetComponent<RectTransform>();
                iRt.anchorMin = new Vector2(0.10f, 0.10f);
                iRt.anchorMax = new Vector2(0.90f, 0.90f);
                iRt.offsetMin = Vector2.zero;
                iRt.offsetMax = Vector2.zero;
                Image img = imgObj.AddComponent<Image>();
                img.sprite = cardSp;
                img.preserveAspect = true;
                img.color = unlocked ? Color.white : new Color(0.45f, 0.45f, 0.45f, 0.8f);
            }

            if (unlocked)
            {
                string capturedId = card.arcanaId;
                b.onClick.AddListener(() =>
                {
                    PlayerProgressStore.EquippedArcanaId = capturedId;
                    RefreshMainRightSummary();
                    SelectCollectionTab(3);
                });
            }
        }

        CreateText(collectionBody, "ArcanaFootnote",
            "Trang bị tối đa 1/4 Thẻ Arcana khi vào trận (mở Rương trong trận để mở khóa thêm thẻ mới).",
            12.5f, FontStyles.Bold, new Color32(195, 210, 232, 255),
            new Vector2(0f, -152f), new Vector2(820f, 24f), TextAlignmentOptions.Center);
    }

    private void BuildUpgradeRow(string label, int lv, int baseCost, float posY, System.Action onBuy)
    {
        int maxLv = PlayerProgressStore.MaxUpgradeLevel;
        int cost = baseCost * (lv + 1);
        GameObject row = new GameObject("UpgRow", typeof(RectTransform));
        row.transform.SetParent(collectionBody, false);
        RectTransform rt = row.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(0f, posY);
        rt.sizeDelta = new Vector2(820f, 60f);
        row.AddComponent<Image>().color = new Color(0.11f, 0.14f, 0.22f, 0.95f);

        CreateText(row.transform, "Lbl", $"{label}   <color=#FFE05C>[Lv.{lv}/{maxLv}]</color>", 16f, FontStyles.Bold,
            new Color32(242, 246, 255, 255), new Vector2(-120f, 0f), new Vector2(530f, 38f), TextAlignmentOptions.Left);

        bool isMax = lv >= maxLv;
        bool canBuy = !isMax && PlayerProgressStore.Gold >= cost;
        Button btn = CreatePixelButton(row.transform, "BuyBtn", isMax ? "MAXED" : $"BUY ({cost} G)",
            canBuy ? PixelButtonStyle.GoldPrimary : PixelButtonStyle.SlateNeutral,
            new Vector2(288f, 0f), new Vector2(210f, 46f), 15f, out _);
        btn.interactable = canBuy;
        btn.onClick.AddListener(() =>
        {
            if (PlayerProgressStore.Gold < cost || lv >= maxLv) return;
            PlayerProgressStore.Gold -= cost;
            onBuy?.Invoke();
            AudioManager.Instance?.PlayConfirm();
            SelectCollectionTab(0);
        });
    }

    private void ApplyCustomPanel(Image img, bool isHighlight)
    {
        if (UIKit.Available)
        {
            PixelArtUITheme.ApplyPanelFrame(img, isHighlight);
            return;
        }
        if (panelFrameSprite != null)
        {
            img.sprite = panelFrameSprite;
            img.type = useSlicedButtons ? Image.Type.Sliced : Image.Type.Simple;
            img.color = Color.white;
        }
        else
        {
            PixelArtUITheme.ApplyPanelFrame(img, isHighlight);
        }
    }

    private void ApplyCustomButtonStyle(Button btn, PixelButtonStyle style, float fontSize)
    {
        if (PixelArtUITheme.ApplyKitButton(btn, style, fontSize)) return;
        Sprite customSprite = style switch
        {
            PixelButtonStyle.GoldPrimary => goldButtonSprite,
            PixelButtonStyle.CrimsonDanger => dangerButtonSprite,
            PixelButtonStyle.EmeraldSuccess => emeraldButtonSprite,
            _ => slateButtonSprite
        };

        if (customSprite != null && btn.TryGetComponent(out Image img))
        {
            // Khóa cứng ColorTint & xóa SpriteState để khi click/hover KHÔNG BAO GIỜ bị đổi thành ô màu phẳng
            btn.transition = Selectable.Transition.ColorTint;
            btn.spriteState = default;
            btn.targetGraphic = img;

            img.sprite = customSprite;
            img.type = useSlicedButtons ? Image.Type.Sliced : Image.Type.Simple;
            img.color = Color.white;

            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.50f, 0.50f, 0.55f, 0.85f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.06f;
            btn.colors = cb;
            if (btn.GetComponent<PixelButtonJuicyHover>() == null)
                btn.gameObject.AddComponent<PixelButtonJuicyHover>();
            TextMeshProUGUI lbl = btn.GetComponentInChildren<TextMeshProUGUI>(true);
            if (lbl != null)
            {
                if (pixelFont != null) lbl.font = pixelFont;
                lbl.fontSize = fontSize;
                lbl.color = style == PixelButtonStyle.GoldPrimary
                    ? new Color32(28, 16, 4, 255)
                    : new Color32(248, 250, 255, 255);
                ApplyReadableOutline(lbl, style == PixelButtonStyle.GoldPrimary);
            }
        }
        else
        {
            PixelArtUITheme.ApplyPixelButton(btn, style, fontSize);
        }
    }

    private void ApplyReadableOutline(TextMeshProUGUI tmp, bool isDarkText = false)
    {
        if (tmp == null) return;
        tmp.outlineWidth = isDarkText ? 0.08f : 0.13f;   // viền mảnh hơn: viền dày làm chữ nhỏ bị nhòe
        tmp.outlineColor = isDarkText ? new Color32(255, 240, 180, 180) : new Color32(10, 12, 20, 255);
    }

    private TextMeshProUGUI CreateText(Transform parent, string objName, string text, float size, FontStyles style, Color color, Vector2 pos, Vector2 boxSize, TextAlignmentOptions align)
    {
        GameObject obj = new GameObject(objName, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = boxSize;

        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        if (pixelFont != null)
            tmp.font = pixelFont;
        else if (tmp.font == null && TMP_Settings.defaultFontAsset != null)
            tmp.font = TMP_Settings.defaultFontAsset;

        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        ApplyReadableOutline(tmp);
        return tmp;
    }

    private Button CreatePixelButton(Transform parent, string objName, string label, PixelButtonStyle style, Vector2 pos, Vector2 size, float fontSize, out TextMeshProUGUI labelOut)
    {
        GameObject btnObj = new GameObject(objName, typeof(RectTransform));
        btnObj.transform.SetParent(parent, false);
        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        btnObj.AddComponent<Image>();
        Button btn = btnObj.AddComponent<Button>();
        labelOut = CreateText(btnObj.transform, "Label", label, fontSize, FontStyles.Bold, Color.white, Vector2.zero,
            new Vector2(size.x - 16f, size.y - 8f), TextAlignmentOptions.Center);
        ApplyCustomButtonStyle(btn, style, fontSize);
        return btn;
    }

    public class PixelButtonJuicyHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private Vector3 targetScale = Vector3.one;
        private Button btn;

        private void Awake() => btn = GetComponent<Button>();

        private void OnEnable()
        {
            targetScale = Vector3.one;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            if (transform.localScale != targetScale)
                transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * 18f);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (btn != null && !btn.interactable) return;
            targetScale = new Vector3(1.045f, 1.045f, 1f);
            AudioManager.Instance?.PlayButtonHover();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            targetScale = Vector3.one;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (btn != null && !btn.interactable) return;
            targetScale = new Vector3(0.95f, 0.95f, 1f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (btn != null && !btn.interactable) return;
            targetScale = new Vector3(1.03f, 1.03f, 1f);
        }
    }

    public class SettingsThemeAutoSyncer : MonoBehaviour
    {
        private System.Action onSync;
        private int lastButtonCount = -1;

        public void Init(System.Action syncAction)
        {
            onSync = syncAction;
            lastButtonCount = -1;
        }

        private void LateUpdate()
        {
            if (onSync == null) return;
            Button[] btns = GetComponentsInChildren<Button>(false);
            bool needsSync = btns.Length != lastButtonCount;
            if (!needsSync)
            {
                for (int i = 0; i < btns.Length; i++)
                {
                    if (btns[i].transition != Selectable.Transition.ColorTint)
                    {
                        needsSync = true;
                        break;
                    }
                }
            }

            if (needsSync)
            {
                lastButtonCount = btns.Length;
                onSync.Invoke();
            }
        }
    }
}