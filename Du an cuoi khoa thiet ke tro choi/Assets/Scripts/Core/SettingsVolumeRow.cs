using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Một hàng chỉnh âm lượng: Slider + chữ phần trăm + nút tắt tiếng.
/// Muốn thêm hàng mới: nhân đôi một hàng có sẵn trong scene Settings rồi đổi 'channel' trong Inspector.
/// </summary>
public class SettingsVolumeRow : MonoBehaviour, ISettingsRow
{
    [SerializeField] private AudioChannel channel = AudioChannel.Master;
    [SerializeField] private Slider slider;
    [SerializeField] private TMP_Text percentText;
    [SerializeField] private Button muteButton;
    [SerializeField] private Image muteIcon;

    [Header("Biểu tượng loa (kéo sprite vào đây để đổi)")]
    [SerializeField] private Sprite speakerOnSprite;
    [SerializeField] private Sprite speakerMutedSprite;

    private void Awake()
    {
        if (slider != null) slider.onValueChanged.AddListener(OnSliderChanged);
        if (muteButton != null) muteButton.onClick.AddListener(OnMuteClicked);
    }

    private void OnEnable()
    {
        Refresh();
    }

        private void FixSliderFillBounds()
    {
        if (slider == null || slider.fillRect == null) return;
        RectTransform fillRt = slider.fillRect;
        RectTransform fillArea = fillRt.parent as RectTransform;
        RectTransform bgRt = slider.transform.Find("Background") as RectTransform;
        if (fillArea != null && bgRt != null && fillArea.parent == bgRt.parent)
        {
            fillArea.anchorMin = bgRt.anchorMin;
            fillArea.anchorMax = bgRt.anchorMax;
            fillArea.offsetMin = bgRt.offsetMin;
            fillArea.offsetMax = bgRt.offsetMax;
        }
        fillRt.anchorMin = new Vector2(0f, 0f);
        fillRt.anchorMax = new Vector2(slider.normalizedValue, 1f);
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;
    }

    public void Refresh()
    {
        FixSliderFillBounds();
        if (slider != null) slider.SetValueWithoutNotify(AudioSettingsStore.GetVolume(channel));
        UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        bool muted = AudioSettingsStore.IsMuted(channel);
        float v = slider != null ? slider.value : AudioSettingsStore.GetVolume(channel);

        if (percentText != null)
            percentText.text = muted ? "MUTE" : $"{Mathf.RoundToInt(v * 100f)}%";

        if (muteIcon != null)
        {
            Sprite s = muted ? speakerMutedSprite : speakerOnSprite;
            if (s != null) muteIcon.sprite = s;
        }
    }

    private void OnSliderChanged(float v)
    {
        AudioSettingsStore.SetVolume(channel, v, true);
        UpdateVisuals();
    }

    private void OnMuteClicked()
    {
        AudioSettingsStore.ToggleMute(channel);
        UpdateVisuals();
        if (!AudioSettingsStore.IsMuted(channel))
            AudioManager.Instance?.PlayChannelPreview(channel);
    }
}
