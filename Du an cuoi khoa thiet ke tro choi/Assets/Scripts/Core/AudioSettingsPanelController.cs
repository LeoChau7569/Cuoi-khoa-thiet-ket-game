using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AudioSettingsPanelController : MonoBehaviour
{
    public static AudioSettingsPanelController Instance { get; private set; }

    private struct ChannelRowUI
    {
        public AudioChannel channel;
        public Slider slider;
        public TextMeshProUGUI percentText;
        public Image muteIcon;
        public Button muteButton;
    }

    private GameObject overlayRoot;
    private GameObject windowCard;
    private readonly ChannelRowUI[] rows = new ChannelRowUI[AudioSettingsStore.ChannelCount];
    private TextMeshProUGUI muteAllBtnText;
    private TextMeshProUGUI quickMusicBtnText;
    private TextMeshProUGUI quickSfxBtnText;
    private Action onClosedCallback;
    private bool isOpen = false;
    private bool suppressCallbacks = false;

    public bool IsOpen => isOpen;

    public static AudioSettingsPanelController EnsureInstance(Transform parentCanvas)
    {
        if (Instance != null) return Instance;
        GameObject go = new GameObject("AudioSettingsPanel_Controller");
        go.transform.SetParent(parentCanvas, false);
        Instance = go.AddComponent<AudioSettingsPanelController>();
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
        AudioSettingsStore.OnSettingsChanged += RefreshAllRows;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            AudioSettingsStore.OnSettingsChanged -= RefreshAllRows;
            Instance = null;
        }
    }

    private void BuildUI(Transform parentCanvas)
    {
        AudioSettingsStore.EnsureLoaded();

        overlayRoot = new GameObject("AudioSettings_Overlay", typeof(RectTransform));
        overlayRoot.transform.SetParent(parentCanvas, false);
        RectTransform rootRt = overlayRoot.GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        Image dimBg = overlayRoot.AddComponent<Image>();
        dimBg.color = new Color(0.02f, 0.03f, 0.06f, 0.78f);

        // Khung chính Dark Fantasy Pixel Art (860 x 520)
        windowCard = new GameObject("AudioSettings_Window", typeof(RectTransform));
        windowCard.transform.SetParent(overlayRoot.transform, false);
        RectTransform winRt = windowCard.GetComponent<RectTransform>();
        winRt.sizeDelta = new Vector2(860f, 520f);
        PixelArtUITheme.ApplyPanelFrame(windowCard.AddComponent<Image>(), true);
        windowCard.AddComponent<PixelPanelAnimator>();

        // Header Icon + Tiêu đề
        GameObject headerIconObj = new GameObject("HeaderIcon", typeof(RectTransform));
        headerIconObj.transform.SetParent(windowCard.transform, false);
        RectTransform hiRt = headerIconObj.GetComponent<RectTransform>();
        hiRt.anchoredPosition = new Vector2(-148f, 224f);
        hiRt.sizeDelta = new Vector2(26f, 26f);
        Image hiImg = headerIconObj.AddComponent<Image>();
        hiImg.sprite = PixelArtUITheme.SpeakerOnSprite;
        hiImg.color = PixelArtUITheme.GoldHighlight;

        CreateText(windowCard.transform, "HeaderTitle", "AUDIO SETTINGS", 26f, FontStyles.Bold,
            PixelArtUITheme.GoldHighlight, new Vector2(12f, 224f), new Vector2(320f, 38f), TextAlignmentOptions.Center);

        // Nút X đóng góc phải trên
        Button closeXBtn = CreatePixelButton(windowCard.transform, "CloseX", "", PixelButtonStyle.CrimsonDanger,
            new Vector2(394f, 224f), new Vector2(36f, 36f), 16f, out _);
        GameObject crossObj = new GameObject("Cross", typeof(RectTransform));
        crossObj.transform.SetParent(closeXBtn.transform, false);
        RectTransform crRt = crossObj.GetComponent<RectTransform>();
        crRt.sizeDelta = new Vector2(18f, 18f);
        crossObj.AddComponent<Image>().sprite = PixelArtUITheme.CloseCrossSprite;
        closeXBtn.onClick.AddListener(Close);

        // Sub-panel chứa 2 cột 10 nhóm âm thanh
        GameObject mixerBox = new GameObject("MixerGridBox", typeof(RectTransform));
        mixerBox.transform.SetParent(windowCard.transform, false);
        RectTransform mbRt = mixerBox.GetComponent<RectTransform>();
        mbRt.anchoredPosition = new Vector2(0f, 8f);
        mbRt.sizeDelta = new Vector2(812f, 360f);
        PixelArtUITheme.ApplyPanelFrame(mixerBox.AddComponent<Image>(), false);

        CreateText(mixerBox.transform, "SectionLabel", "AUDIO MIXER  (ĐIỀU CHỈNH ĐỘC LẬP TỪNG NHÓM)", 14f, FontStyles.Bold,
            PixelArtUITheme.GoldHighlight, new Vector2(-185f, 156f), new Vector2(420f, 24f), TextAlignmentOptions.Left);

        // Định nghĩa 10 nhóm theo bố cục 2 cột (5 trái, 5 phải)
        (AudioChannel ch, string label)[] leftCol =
        {
            (AudioChannel.Master, "Master Volume"),
            (AudioChannel.Music, "Music Volume"),
            (AudioChannel.Weapons, "Weapon Volume"),
            (AudioChannel.Enemies, "Enemy Volume"),
            (AudioChannel.Player, "Player Volume")
        };

        (AudioChannel ch, string label)[] rightCol =
        {
            (AudioChannel.Exp, "EXP Volume"),
            (AudioChannel.ItemsRewards, "Items & Rewards"),
            (AudioChannel.Roulette, "Roulette Volume"),
            (AudioChannel.Boss, "Boss Volume"),
            (AudioChannel.UI, "UI Volume")
        };

        for (int i = 0; i < 5; i++)
        {
            float y = 112f - i * 58f;
            rows[(int)leftCol[i].ch] = CreateChannelRow(mixerBox.transform, leftCol[i].ch, leftCol[i].label, new Vector2(-198f, y));
            rows[(int)rightCol[i].ch] = CreateChannelRow(mixerBox.transform, rightCol[i].ch, rightCol[i].label, new Vector2(198f, y));
        }

        // Hàng nút điều khiển nhanh phía dưới (Music | SFX | Mute All | Default | Back)
        Button quickMusicBtn = CreatePixelButton(windowCard.transform, "QuickMusicMute", "Music", PixelButtonStyle.SlateNeutral,
            new Vector2(-315f, -214f), new Vector2(130f, 42f), 15f, out quickMusicBtnText);
        quickMusicBtn.onClick.AddListener(() =>
        {
            AudioSettingsStore.ToggleMute(AudioChannel.Music);
            AudioManager.Instance?.PlayButtonClick();
        });

        Button quickSfxBtn = CreatePixelButton(windowCard.transform, "QuickSfxMute", "SFX", PixelButtonStyle.SlateNeutral,
            new Vector2(-172f, -214f), new Vector2(130f, 42f), 15f, out quickSfxBtnText);
        quickSfxBtn.onClick.AddListener(ToggleAllGameplayAndUiSfx);

        Button muteAllBtn = CreatePixelButton(windowCard.transform, "MuteAllBtn", "Mute All", PixelButtonStyle.SlateNeutral,
            new Vector2(-22f, -214f), new Vector2(144f, 42f), 15f, out muteAllBtnText);
        muteAllBtn.onClick.AddListener(() =>
        {
            bool nextMute = !AudioSettingsStore.IsMuted(AudioChannel.Master);
            AudioSettingsStore.SetMuted(AudioChannel.Master, nextMute);
            if (!nextMute) AudioManager.Instance?.PlayButtonClick();
        });

        Button defaultBtn = CreatePixelButton(windowCard.transform, "DefaultBtn", "Default", PixelButtonStyle.SlateNeutral,
            new Vector2(158f, -214f), new Vector2(150f, 42f), 16f, out _);
        defaultBtn.onClick.AddListener(() =>
        {
            AudioSettingsStore.ResetToDefaults();
            AudioManager.Instance?.PlayConfirm();
        });

        Button backBtn = CreatePixelButton(windowCard.transform, "BackBtn", "Back", PixelButtonStyle.EmeraldSuccess,
            new Vector2(322f, -214f), new Vector2(150f, 42f), 17f, out _);
        backBtn.onClick.AddListener(Close);

        overlayRoot.SetActive(false);
    }

    private ChannelRowUI CreateChannelRow(Transform parent, AudioChannel channel, string displayName, Vector2 centerPos)
    {
        GameObject rowObj = new GameObject("Row_" + channel, typeof(RectTransform));
        rowObj.transform.SetParent(parent, false);
        RectTransform rt = rowObj.GetComponent<RectTransform>();
        rt.anchoredPosition = centerPos;
        rt.sizeDelta = new Vector2(382f, 46f);

        Image rowBg = rowObj.AddComponent<Image>();
        rowBg.color = new Color(0.11f, 0.14f, 0.22f, 0.9f);

        // Tên nhóm âm thanh
        CreateText(rowObj.transform, "Label", displayName, 14f, FontStyles.Bold,
            PixelArtUITheme.TextCream, new Vector2(-120f, 0f), new Vector2(130f, 34f), TextAlignmentOptions.Left);

        // Thanh trượt Pixel Art (0 -> 100%)
        Slider slider = CreatePixelSlider(rowObj.transform, new Vector2(18f, 0f), new Vector2(132f, 18f));
        slider.onValueChanged.AddListener(val =>
        {
            if (suppressCallbacks) return;
            AudioSettingsStore.SetVolume(channel, val, true);
        });

        // Giá trị phần trăm (%)
        TextMeshProUGUI pctTmp = CreateText(rowObj.transform, "Pct", "100%", 13f, FontStyles.Bold,
            PixelArtUITheme.GoldHighlight, new Vector2(113f, 0f), new Vector2(46f, 30f), TextAlignmentOptions.Right);

        // Nút Mute độc lập cho từng nhóm
        Button muteBtn = CreatePixelButton(rowObj.transform, "MuteBtn", "", PixelButtonStyle.SlateNeutral,
            new Vector2(162f, 0f), new Vector2(34f, 34f), 12f, out _);
        PixelButtonFeedback fb = muteBtn.GetComponent<PixelButtonFeedback>();
        if (fb != null) fb.playClickSound = false;

        GameObject iconObj = new GameObject("SpeakerIcon", typeof(RectTransform));
        iconObj.transform.SetParent(muteBtn.transform, false);
        RectTransform iconRt = iconObj.GetComponent<RectTransform>();
        iconRt.sizeDelta = new Vector2(20f, 20f);
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.sprite = PixelArtUITheme.SpeakerOnSprite;

        muteBtn.onClick.AddListener(() =>
        {
            AudioSettingsStore.ToggleMute(channel);
            if (!AudioSettingsStore.IsMuted(channel))
                AudioManager.Instance?.PlayChannelPreview(channel);
        });

        return new ChannelRowUI
        {
            channel = channel,
            slider = slider,
            percentText = pctTmp,
            muteIcon = iconImg,
            muteButton = muteBtn
        };
    }

    private void ToggleAllGameplayAndUiSfx()
    {
        AudioChannel[] sfxChannels =
        {
            AudioChannel.Weapons, AudioChannel.Enemies, AudioChannel.Player,
            AudioChannel.Exp, AudioChannel.ItemsRewards, AudioChannel.Roulette,
            AudioChannel.Boss, AudioChannel.UI
        };

        bool anyUnmuted = false;
        foreach (var ch in sfxChannels)
        {
            if (!AudioSettingsStore.IsMuted(ch))
            {
                anyUnmuted = true;
                break;
            }
        }

        foreach (var ch in sfxChannels)
            AudioSettingsStore.SetMuted(ch, anyUnmuted, false);

        AudioSettingsStore.SetMuted(AudioChannel.UI, anyUnmuted, true);
        if (!anyUnmuted) AudioManager.Instance?.PlayButtonClick();
    }

    public void Open(Action onClosed = null)
    {
        onClosedCallback = onClosed;
        isOpen = true;
        GamePauseManager.Instance?.RequestPause(PauseReason.Settings);

        if (overlayRoot != null)
        {
            overlayRoot.transform.SetAsLastSibling();
            overlayRoot.SetActive(true);
        }
        RefreshAllRows();
        AudioManager.Instance?.PlayMenuTransition();
    }

    public void Close()
    {
        if (!isOpen) return;
        isOpen = false;
        AudioManager.Instance?.PlayBack();

        if (overlayRoot != null)
            overlayRoot.SetActive(false);

        GamePauseManager.Instance?.ReleasePause(PauseReason.Settings);
        onClosedCallback?.Invoke();
    }

    private void RefreshAllRows()
    {
        if (overlayRoot == null) return;
        suppressCallbacks = true;

        bool masterMuted = AudioSettingsStore.IsMuted(AudioChannel.Master);

        for (int i = 0; i < AudioSettingsStore.ChannelCount; i++)
        {
            ChannelRowUI r = rows[i];
            if (r.slider == null) continue;

            float vol = AudioSettingsStore.GetVolume(r.channel);
            bool chMuted = AudioSettingsStore.IsMuted(r.channel);
            bool effectiveMuted = masterMuted || chMuted;

            r.slider.value = vol;
            r.percentText.text = effectiveMuted ? "MUTE" : $"{Mathf.RoundToInt(vol * 100f)}%";
            r.percentText.color = effectiveMuted ? new Color32(244, 92, 98, 255) : PixelArtUITheme.GoldHighlight;
            r.muteIcon.sprite = chMuted ? PixelArtUITheme.SpeakerMutedSprite : PixelArtUITheme.SpeakerOnSprite;
        }

        if (muteAllBtnText != null)
            muteAllBtnText.text = masterMuted ? "Unmute All" : "Mute All";

        if (quickMusicBtnText != null)
            quickMusicBtnText.text = AudioSettingsStore.IsMuted(AudioChannel.Music) ? "Music: OFF" : "Music: ON";

        if (quickSfxBtnText != null)
            quickSfxBtnText.text = AudioSettingsStore.IsMuted(AudioChannel.Weapons) ? "SFX: OFF" : "SFX: ON";

        suppressCallbacks = false;
    }

    private Slider CreatePixelSlider(Transform parent, Vector2 pos, Vector2 size)
    {
        GameObject sliderObj = new GameObject("PixelSlider", typeof(RectTransform));
        sliderObj.transform.SetParent(parent, false);
        RectTransform rt = sliderObj.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image trackImg = sliderObj.AddComponent<Image>();
        trackImg.sprite = PixelArtUITheme.SliderTrackSprite;
        trackImg.type = Image.Type.Sliced;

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
        Image knobImg = handleObj.AddComponent<Image>();
        knobImg.sprite = PixelArtUITheme.SliderKnobSprite;

        Slider slider = sliderObj.AddComponent<Slider>();
        slider.fillRect = fRt;
        slider.handleRect = hRt;
        slider.targetGraphic = knobImg;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        return slider;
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