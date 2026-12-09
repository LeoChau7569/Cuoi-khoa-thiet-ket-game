using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SettingsPanelController : MonoBehaviour
{
    public static SettingsPanelController Instance { get; private set; }

    private GameObject overlayRoot;
    private GameObject windowCard;
    private RectTransform contentContainer;
    private Button[] sidebarBtns = new Button[4];
    private int activeTab = 0;
    private Action onClosedCallback;
    private bool isOpen = false;

    private Transform fallbackCanvas;

    // Đang mở dưới dạng scene "Settings" hoặc dưới dạng overlay dự phòng
    public bool IsOpen => isOpen || SettingsSceneLauncher.IsOpen;

    public static SettingsPanelController EnsureInstance(Transform parentCanvas)
    {
        if (Instance != null) return Instance;
        GameObject go = new GameObject("SettingsPanel_Controller");
        go.transform.SetParent(parentCanvas, false);
        Instance = go.AddComponent<SettingsPanelController>();
        Instance.fallbackCanvas = parentCanvas;

        // Có scene "Settings" trong Build Settings thì không cần dựng bảng overlay trong Canvas này nữa
        if (!SettingsSceneLauncher.IsAvailable)
            Instance.BuildUI(parentCanvas);

        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void BuildUI(Transform parentCanvas)
    {
        overlayRoot = new GameObject("Settings_Overlay", typeof(RectTransform));
        overlayRoot.transform.SetParent(parentCanvas, false);
        RectTransform rootRt = overlayRoot.GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        Image dimBg = overlayRoot.AddComponent<Image>();
        dimBg.color = new Color(0.02f, 0.03f, 0.06f, 0.78f);

        // Khung chính (840 x 510)
        windowCard = new GameObject("Settings_Window", typeof(RectTransform));
        windowCard.transform.SetParent(overlayRoot.transform, false);
        RectTransform winRt = windowCard.GetComponent<RectTransform>();
        winRt.sizeDelta = new Vector2(840f, 510f);
        PixelArtUITheme.ApplyPanelFrame(windowCard.AddComponent<Image>(), true);
        windowCard.AddComponent<PixelPanelAnimator>();

        CreateText(windowCard.transform, "Title", "SETTINGS", 28f, FontStyles.Bold,
            PixelArtUITheme.GoldHighlight, new Vector2(0f, 218f), new Vector2(360f, 40f), TextAlignmentOptions.Center);

        // Nút X đóng góc phải trên
        Button closeXBtn = CreatePixelButton(windowCard.transform, "CloseX", "", PixelButtonStyle.CrimsonDanger,
            new Vector2(384f, 218f), new Vector2(36f, 36f), 16f, out _);
        GameObject crossObj = new GameObject("Cross", typeof(RectTransform));
        crossObj.transform.SetParent(closeXBtn.transform, false);
        crossObj.GetComponent<RectTransform>().sizeDelta = new Vector2(18f, 18f);
        crossObj.AddComponent<Image>().sprite = PixelArtUITheme.CloseCrossSprite;
        closeXBtn.onClick.AddListener(Close);

        // Sidebar bên trái (Audio / Graphics / Gameplay / Controls)
        GameObject sideBox = new GameObject("SidebarBox", typeof(RectTransform));
        sideBox.transform.SetParent(windowCard.transform, false);
        RectTransform sbRt = sideBox.GetComponent<RectTransform>();
        sbRt.anchoredPosition = new Vector2(-296f, 12f);
        sbRt.sizeDelta = new Vector2(196f, 344f);
        PixelArtUITheme.ApplyPanelFrame(sideBox.AddComponent<Image>(), false);

        string[] tabNames = { "Audio", "Graphics", "Gameplay", "Controls" };
        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            sidebarBtns[i] = CreatePixelButton(sideBox.transform, "Tab_" + tabNames[i], tabNames[i], PixelButtonStyle.SlateNeutral,
                new Vector2(0f, 118f - i * 68f), new Vector2(168f, 52f), 17f, out _);
            sidebarBtns[i].onClick.AddListener(() => SelectTab(idx));
        }

        // Khung nội dung bên phải
        GameObject contentBox = new GameObject("ContentBox", typeof(RectTransform));
        contentBox.transform.SetParent(windowCard.transform, false);
        contentContainer = contentBox.GetComponent<RectTransform>();
        contentContainer.anchoredPosition = new Vector2(104f, 12f);
        contentContainer.sizeDelta = new Vector2(580f, 344f);
        PixelArtUITheme.ApplyPanelFrame(contentBox.AddComponent<Image>(), false);

        // Footer: Reset & Back
        Button resetBtn = CreatePixelButton(windowCard.transform, "ResetBtn", "Reset", PixelButtonStyle.SlateNeutral,
            new Vector2(-10f, -206f), new Vector2(170f, 44f), 17f, out _);
        resetBtn.onClick.AddListener(() =>
        {
            if (activeTab == 0) AudioSettingsStore.ResetToDefaults();
            else PlayerProgressStore.ResetSystemSettingsToDefault();
            AudioManager.Instance?.PlayConfirm();
            SelectTab(activeTab);
        });

        Button backBtn = CreatePixelButton(windowCard.transform, "BackBtn", "Back", PixelButtonStyle.GoldPrimary,
            new Vector2(210f, -206f), new Vector2(180f, 44f), 18f, out _);
        backBtn.onClick.AddListener(Close);

        overlayRoot.SetActive(false);
    }

    public void Open(int initialTab = 0, Action onClosed = null)
    {
        // Ưu tiên mở scene "Settings" (dễ chỉnh sửa giao diện trong Editor)
        if (SettingsSceneLauncher.TryOpen(initialTab, onClosed)) return;

        // Dự phòng: chưa tạo scene Settings -> dùng bảng overlay cũ dựng bằng code
        if (overlayRoot == null && fallbackCanvas != null) BuildUI(fallbackCanvas);

        onClosedCallback = onClosed;
        isOpen = true;
        GamePauseManager.Instance?.RequestPause(PauseReason.Settings);

        if (overlayRoot != null)
        {
            overlayRoot.transform.SetAsLastSibling();
            overlayRoot.SetActive(true);
        }
        SelectTab(initialTab);
        AudioManager.Instance?.PlayMenuTransition();
    }

    public void Close()
    {
        if (SettingsSceneLauncher.IsOpen)
        {
            SettingsSceneLauncher.Close();
            return;
        }

        if (!isOpen) return;
        isOpen = false;
        AudioManager.Instance?.PlayBack();

        if (overlayRoot != null)
            overlayRoot.SetActive(false);

        GamePauseManager.Instance?.ReleasePause(PauseReason.Settings);
        onClosedCallback?.Invoke();
    }

    private void SelectTab(int index)
    {
        activeTab = index;
        for (int i = 0; i < sidebarBtns.Length; i++)
        {
            PixelArtUITheme.ApplyPixelButton(sidebarBtns[i],
                i == index ? PixelButtonStyle.GoldPrimary : PixelButtonStyle.SlateNeutral, 17f);
        }

        for (int i = contentContainer.childCount - 1; i >= 0; i--)
            Destroy(contentContainer.GetChild(i).gameObject);

        switch (index)
        {
            case 0: BuildAudioQuickTab(); break;
            case 1: BuildGraphicsTab(); break;
            case 2: BuildGameplayTab(); break;
            case 3: BuildControlsTab(); break;
        }
    }

    private void BuildAudioQuickTab()
    {
        CreateQuickAudioSliderRow("Master Volume", AudioChannel.Master, 132f);
        CreateText(contentContainer, "SubHeader", "GAMEPLAY AUDIO (NHÓM ĐỘC LẬP)", 14f, FontStyles.Bold,
            PixelArtUITheme.GoldHighlight, new Vector2(-115f, 84f), new Vector2(310f, 24f), TextAlignmentOptions.Left);

        CreateQuickAudioSliderRow("Weapon Sounds", AudioChannel.Weapons, 46f);
        CreateQuickAudioSliderRow("Enemy Sounds", AudioChannel.Enemies, -2f);
        CreateQuickAudioSliderRow("EXP & Level Up", AudioChannel.Exp, -50f);
        CreateQuickAudioSliderRow("Chest & Rewards", AudioChannel.ItemsRewards, -98f);

        Button fullMixerBtn = CreatePixelButton(contentContainer, "OpenFullMixerBtn",
            "OPEN FULL 10-CHANNEL AUDIO MIXER", PixelButtonStyle.EmeraldSuccess,
            new Vector2(0f, -144f), new Vector2(440f, 38f), 14f, out _);
        fullMixerBtn.onClick.AddListener(() =>
        {
            Transform canvas = overlayRoot.transform.parent;
            AudioSettingsPanelController.EnsureInstance(canvas).Open(() => SelectTab(0));
        });
    }

    private void CreateQuickAudioSliderRow(string label, AudioChannel ch, float posY)
    {
        GameObject row = new GameObject("QuickRow_" + ch, typeof(RectTransform));
        row.transform.SetParent(contentContainer, false);
        RectTransform rt = row.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(0f, posY);
        rt.sizeDelta = new Vector2(540f, 38f);
        row.AddComponent<Image>().color = new Color(0.11f, 0.14f, 0.22f, 0.85f);

        CreateText(row.transform, "Label", label, 15f, FontStyles.Bold,
            PixelArtUITheme.TextCream, new Vector2(-175f, 0f), new Vector2(165f, 30f), TextAlignmentOptions.Left);

        // Thanh trượt
        GameObject sliderObj = new GameObject("Slider", typeof(RectTransform));
        sliderObj.transform.SetParent(row.transform, false);
        RectTransform sRt = sliderObj.GetComponent<RectTransform>();
        sRt.anchoredPosition = new Vector2(22f, 0f);
        sRt.sizeDelta = new Vector2(195f, 18f);
        Image track = sliderObj.AddComponent<Image>();
        track.sprite = PixelArtUITheme.SliderTrackSprite;
        track.type = Image.Type.Sliced;

        GameObject fillArea = new GameObject("FillArea", typeof(RectTransform));
        fillArea.transform.SetParent(sliderObj.transform, false);
        RectTransform faRt = fillArea.GetComponent<RectTransform>();
        faRt.anchorMin = Vector2.zero;
        faRt.anchorMax = Vector2.one;
        faRt.offsetMin = new Vector2(3f, 3f);
        faRt.offsetMax = new Vector2(-3f, -3f);

        GameObject fillObj = new GameObject("Fill", typeof(RectTransform));
        fillObj.transform.SetParent(fillArea.transform, false);
        RectTransform fRt = fillObj.GetComponent<RectTransform>();
        fRt.sizeDelta = Vector2.zero;
        Image fillImg = fillObj.AddComponent<Image>();
        fillImg.sprite = PixelArtUITheme.SliderFillSprite;
        fillImg.color = new Color32(56, 182, 255, 255);

        GameObject handleArea = new GameObject("HandleArea", typeof(RectTransform));
        handleArea.transform.SetParent(sliderObj.transform, false);
        RectTransform haRt = handleArea.GetComponent<RectTransform>();
        haRt.anchorMin = Vector2.zero;
        haRt.anchorMax = Vector2.one;
        haRt.offsetMin = new Vector2(6f, 0f);
        haRt.offsetMax = new Vector2(-6f, 0f);

        GameObject handleObj = new GameObject("Handle", typeof(RectTransform));
        handleObj.transform.SetParent(handleArea.transform, false);
        RectTransform hRt = handleObj.GetComponent<RectTransform>();
        hRt.sizeDelta = new Vector2(14f, 22f);
        Image knob = handleObj.AddComponent<Image>();
        knob.sprite = PixelArtUITheme.SliderKnobSprite;

        Slider slider = sliderObj.AddComponent<Slider>();
        slider.fillRect = fRt;
        slider.handleRect = hRt;
        slider.targetGraphic = knob;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = AudioSettingsStore.GetVolume(ch);

        TextMeshProUGUI pctText = CreateText(row.transform, "Pct",
            AudioSettingsStore.IsMuted(ch) ? "MUTE" : $"{Mathf.RoundToInt(slider.value * 100f)}%",
            14f, FontStyles.Bold, PixelArtUITheme.GoldHighlight, new Vector2(158f, 0f), new Vector2(54f, 30f), TextAlignmentOptions.Right);

        Button muteBtn = CreatePixelButton(row.transform, "Mute", "", PixelButtonStyle.SlateNeutral,
            new Vector2(228f, 0f), new Vector2(34f, 32f), 12f, out _);
        GameObject iconObj = new GameObject("Icon", typeof(RectTransform));
        iconObj.transform.SetParent(muteBtn.transform, false);
        iconObj.GetComponent<RectTransform>().sizeDelta = new Vector2(18f, 18f);
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.sprite = AudioSettingsStore.IsMuted(ch) ? PixelArtUITheme.SpeakerMutedSprite : PixelArtUITheme.SpeakerOnSprite;

        slider.onValueChanged.AddListener(v =>
        {
            AudioSettingsStore.SetVolume(ch, v, true);
            pctText.text = AudioSettingsStore.IsMuted(ch) ? "MUTE" : $"{Mathf.RoundToInt(v * 100f)}%";
        });

        muteBtn.onClick.AddListener(() =>
        {
            AudioSettingsStore.ToggleMute(ch);
            bool m = AudioSettingsStore.IsMuted(ch);
            iconImg.sprite = m ? PixelArtUITheme.SpeakerMutedSprite : PixelArtUITheme.SpeakerOnSprite;
            pctText.text = m ? "MUTE" : $"{Mathf.RoundToInt(slider.value * 100f)}%";
            if (!m) AudioManager.Instance?.PlayChannelPreview(ch);
        });
    }

    private void BuildGraphicsTab()
    {
        CreateText(contentContainer, "Header", "GRAPHICS & PIXEL RENDERING", 16f, FontStyles.Bold,
            PixelArtUITheme.GoldHighlight, new Vector2(-110f, 134f), new Vector2(320f, 28f), TextAlignmentOptions.Left);

        CreateToggleOptionRow("Display Mode", PlayerProgressStore.IsFullscreen ? "FULLSCREEN" : "WINDOWED", 76f, () =>
        {
            PlayerProgressStore.IsFullscreen = !PlayerProgressStore.IsFullscreen;
            SelectTab(1);
        });

        int fps = PlayerProgressStore.TargetFps;
        CreateToggleOptionRow("Target Frame Rate", fps <= 0 ? "UNLIMITED" : $"{fps} FPS", 14f, () =>
        {
            int nextFps = fps == 60 ? 120 : (fps == 120 ? 30 : 60);
            PlayerProgressStore.TargetFps = nextFps;
            SelectTab(1);
        });

        CreateToggleOptionRow("Camera Screen Shake", PlayerProgressStore.EnableScreenShake ? "ENABLED" : "DISABLED", -48f, () =>
        {
            PlayerProgressStore.EnableScreenShake = !PlayerProgressStore.EnableScreenShake;
            SelectTab(1);
        });

        CreateToggleOptionRow("Pixel Filter Mode", "POINT (PIXEL-PERFECT)", -110f, null);
    }

    private void BuildGameplayTab()
    {
        CreateText(contentContainer, "Header", "GAMEPLAY & COMBAT OPTIONS", 16f, FontStyles.Bold,
            PixelArtUITheme.GoldHighlight, new Vector2(-110f, 134f), new Vector2(320f, 28f), TextAlignmentOptions.Left);

        CreateToggleOptionRow("Auto-Aim & Auto-Fire", "ACTIVE (8-DIRECTIONAL)", 76f, null);

        CreateToggleOptionRow("Damage Numbers Popup", PlayerProgressStore.ShowDamageNumbers ? "ON" : "OFF", 14f, () =>
        {
            PlayerProgressStore.ShowDamageNumbers = !PlayerProgressStore.ShowDamageNumbers;
            SelectTab(2);
        });

        CreateToggleOptionRow("Auto-Pause On Focus Loss", PlayerProgressStore.AutoPauseOnFocusLoss ? "ON" : "OFF", -48f, () =>
        {
            PlayerProgressStore.AutoPauseOnFocusLoss = !PlayerProgressStore.AutoPauseOnFocusLoss;
            SelectTab(2);
        });

        CreateToggleOptionRow("Run Duration & Boss", "30:00 MIN  |  BOSS AT 30:00", -110f, null);
    }

    private void BuildControlsTab()
    {
        CreateText(contentContainer, "Header", "CONTROLS & KEYBINDINGS", 16f, FontStyles.Bold,
            PixelArtUITheme.GoldHighlight, new Vector2(-110f, 134f), new Vector2(320f, 28f), TextAlignmentOptions.Left);

        CreateToggleOptionRow("Move Character (8-Dir)", "W A S D  /  ARROW KEYS", 76f, null);
        CreateToggleOptionRow("Weapon Fire & Aim", "AUTOMATIC NEAREST TARGET", 14f, null);
        CreateToggleOptionRow("Pause / Audio Settings", "ESC  /  HUD PAUSE BUTTON", -48f, null);
        CreateToggleOptionRow("Chest & Card Selection", "LEFT MOUSE CLICK", -110f, null);
    }

    private void CreateToggleOptionRow(string title, string valueLabel, float posY, Action onClick)
    {
        GameObject row = new GameObject("OptRow", typeof(RectTransform));
        row.transform.SetParent(contentContainer, false);
        RectTransform rt = row.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(0f, posY);
        rt.sizeDelta = new Vector2(540f, 48f);
        row.AddComponent<Image>().color = new Color(0.11f, 0.14f, 0.22f, 0.9f);

        CreateText(row.transform, "Title", title, 15f, FontStyles.Bold,
            PixelArtUITheme.TextCream, new Vector2(-130f, 0f), new Vector2(240f, 34f), TextAlignmentOptions.Left);

        PixelButtonStyle style = onClick != null ? PixelButtonStyle.EmeraldSuccess : PixelButtonStyle.SlateNeutral;
        Button btn = CreatePixelButton(row.transform, "ValBtn", valueLabel, style,
            new Vector2(145f, 0f), new Vector2(220f, 36f), 13f, out _);
        btn.interactable = onClick != null;
        if (onClick != null)
            btn.onClick.AddListener(() => onClick.Invoke());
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

    private Button CreatePixelButton(Transform parent, string objName, string label, PixelButtonStyle style, Vector2 pos, Vector2 size, float fontSize, out TextMeshProUGUI labelOut)
    {
        GameObject btnObj = new GameObject(objName, typeof(RectTransform));
        btnObj.transform.SetParent(parent, false);
        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        btnObj.AddComponent<Image>();
        Button btn = btnObj.AddComponent<Button>();
        labelOut = CreateText(btnObj.transform, "Label", label, fontSize, FontStyles.Bold, Color.white, Vector2.zero, size, TextAlignmentOptions.Center);
        PixelArtUITheme.ApplyPixelButton(btn, style, fontSize);
        return btn;
    }
}