using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum SettingsToggleKind
{
    Fullscreen,
    TargetFps,
    ScreenShake,
    DamageNumbers,
    AutoPauseOnFocusLoss
}

/// <summary>
/// Một hàng nút bật/tắt hoặc đổi giá trị (Fullscreen, FPS, Rung màn hình...).
/// THÊM CÀI ĐẶT MỚI: (1) thêm một giá trị vào enum SettingsToggleKind,
/// (2) thêm case tương ứng trong GetLabel() và OnClick() bên dưới,
/// (3) trong scene Settings nhân đôi một hàng rồi chọn 'kind' mới trong Inspector.
/// </summary>
public class SettingsToggleRow : MonoBehaviour, ISettingsRow
{
    [SerializeField] private SettingsToggleKind kind;
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text valueText;

    private void Awake()
    {
        if (button != null) button.onClick.AddListener(OnClick);
    }

    private void OnEnable()
    {
        Refresh();
    }

    public void Refresh()
    {
        if (valueText != null) valueText.text = GetLabel();
    }

    private string GetLabel()
    {
        switch (kind)
        {
            case SettingsToggleKind.Fullscreen:
                return PlayerProgressStore.IsFullscreen ? "FULLSCREEN" : "WINDOWED";
            case SettingsToggleKind.TargetFps:
                int fps = PlayerProgressStore.TargetFps;
                return fps <= 0 ? "UNLIMITED" : $"{fps} FPS";
            case SettingsToggleKind.ScreenShake:
                return PlayerProgressStore.EnableScreenShake ? "ENABLED" : "DISABLED";
            case SettingsToggleKind.DamageNumbers:
                return PlayerProgressStore.ShowDamageNumbers ? "ON" : "OFF";
            case SettingsToggleKind.AutoPauseOnFocusLoss:
                return PlayerProgressStore.AutoPauseOnFocusLoss ? "ON" : "OFF";
        }
        return "";
    }

    private void OnClick()
    {
        switch (kind)
        {
            case SettingsToggleKind.Fullscreen:
                PlayerProgressStore.IsFullscreen = !PlayerProgressStore.IsFullscreen;
                break;
            case SettingsToggleKind.TargetFps:
                int fps = PlayerProgressStore.TargetFps;
                PlayerProgressStore.TargetFps = fps == 60 ? 120 : (fps == 120 ? 30 : 60);
                break;
            case SettingsToggleKind.ScreenShake:
                PlayerProgressStore.EnableScreenShake = !PlayerProgressStore.EnableScreenShake;
                break;
            case SettingsToggleKind.DamageNumbers:
                PlayerProgressStore.ShowDamageNumbers = !PlayerProgressStore.ShowDamageNumbers;
                break;
            case SettingsToggleKind.AutoPauseOnFocusLoss:
                PlayerProgressStore.AutoPauseOnFocusLoss = !PlayerProgressStore.AutoPauseOnFocusLoss;
                break;
        }
        Refresh();
    }
}
