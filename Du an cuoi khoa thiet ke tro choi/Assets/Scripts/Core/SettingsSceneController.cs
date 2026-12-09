using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Mọi hàng cài đặt (thanh âm lượng, nút bật/tắt...) cài interface này để được cập nhật khi đổi tab / Reset.</summary>
public interface ISettingsRow
{
    void Refresh();
}

/// <summary>
/// Bộ điều khiển của scene "Settings". Đặt trên Canvas gốc của scene.
/// Toàn bộ giao diện là object + sprite thật trong scene: sửa vị trí, chữ, màu, ảnh, thêm hàng mới ngay trong Editor.
/// Bố cục dùng Layout Group + ScrollRect nên tự co giãn theo mọi độ phân giải / tỉ lệ màn hình.
/// </summary>
public class SettingsSceneController : MonoBehaviour
{
    public static SettingsSceneController Instance { get; private set; }

    [Header("Khung chính")]
    [Tooltip("Object chứa toàn bộ bảng (gồm cả lớp tối nền). Bị ẩn nếu scene này không được mở bởi SettingsSceneLauncher.")]
    [SerializeField] private GameObject windowRoot;
    [Tooltip("Khung cửa sổ sẽ phóng to + hiện dần khi mở (để trống nếu không muốn hiệu ứng)")]
    [SerializeField] private Transform animatedWindow;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button backButton;
    [SerializeField] private Button resetButton;

    [Header("Tab (nút và trang theo cùng thứ tự)")]
    [SerializeField] private Button[] tabButtons;
    [SerializeField] private GameObject[] tabPages;
    [Tooltip("Hình nền nút tab đang chọn / không chọn")]
    [SerializeField] private Sprite tabActiveSprite;
    [SerializeField] private Sprite tabInactiveSprite;
    [SerializeField] private Color tabActiveTextColor = new Color32(36, 20, 4, 255);
    [SerializeField] private Color tabInactiveTextColor = new Color32(246, 242, 228, 255);
    [Tooltip("Tab nào là tab Âm thanh (nút Reset sẽ reset âm lượng thay vì cài đặt hệ thống)")]
    [SerializeField] private int audioTabIndex = 0;

    [Header("Mixer âm thanh đầy đủ (tùy chọn)")]
    [SerializeField] private Button openFullMixerButton;

    [Header("Tùy chọn")]
    [Tooltip("Gán font pixel của game để áp cho mọi chữ trong scene Settings (để trống = giữ font đang có)")]
    [SerializeField] private TMP_FontAsset fontOverride;
    [SerializeField] private int canvasSortingOrder = 500;

    private int activeTab;

    private void Awake()
    {
        Instance = this;
        EnsureEventSystem();

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas != null) canvas.sortingOrder = canvasSortingOrder;

        ApplyFont();
        WireButtons();
        AddButtonFeedback();

        // Hiệu ứng mở cửa sổ (chỉ là hành vi, không vẽ hình)
        if (animatedWindow != null && animatedWindow.GetComponent<PixelPanelAnimator>() == null)
            animatedWindow.gameObject.AddComponent<PixelPanelAnimator>();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        bool launched = SettingsSceneLauncher.IsOpen;
        bool standalone = SceneManager.sceneCount == 1; // mở scene Settings một mình để test

        if (!launched && !standalone)
        {
            // Scene đang mở kèm trong Editor nhưng không do game gọi -> ẩn đi để không che màn hình
            if (windowRoot != null) windowRoot.SetActive(false);
            return;
        }

        SelectTab(launched ? SettingsSceneLauncher.PendingTab : 0);
        AudioManager.Instance?.PlayMenuTransition();
    }

    private void WireButtons()
    {
        if (closeButton != null) closeButton.onClick.AddListener(Close);
        if (backButton != null) backButton.onClick.AddListener(Close);
        if (resetButton != null) resetButton.onClick.AddListener(ResetCurrentTab);
        if (openFullMixerButton != null) openFullMixerButton.onClick.AddListener(OpenFullMixer);

        if (tabButtons == null) return;
        for (int i = 0; i < tabButtons.Length; i++)
        {
            int idx = i;
            if (tabButtons[i] != null) tabButtons[i].onClick.AddListener(() => SelectTab(idx));
        }
    }

    /// <summary>Thêm hiệu ứng phóng nhẹ + âm click/hover cho mọi nút (chỉ là hành vi, không đổi hình).</summary>
    private void AddButtonFeedback()
    {
        Button[] all = GetComponentsInChildren<Button>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].GetComponent<PixelButtonFeedback>() == null)
                all[i].gameObject.AddComponent<PixelButtonFeedback>();
        }
    }

    public void SelectTab(int index)
    {
        if (tabPages == null || tabPages.Length == 0) return;
        activeTab = Mathf.Clamp(index, 0, tabPages.Length - 1);

        for (int i = 0; i < tabPages.Length; i++)
        {
            if (tabPages[i] != null) tabPages[i].SetActive(i == activeTab);
        }

        if (tabButtons != null)
        {
            for (int i = 0; i < tabButtons.Length; i++)
            {
                Button b = tabButtons[i];
                if (b == null) continue;

                bool active = i == activeTab;
                Sprite s = active ? tabActiveSprite : tabInactiveSprite;
                if (s != null && b.targetGraphic is Image img) img.sprite = s;

                TMP_Text label = b.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.color = active ? tabActiveTextColor : tabInactiveTextColor;
            }
        }

        RefreshAllRows();
    }

    public void RefreshAllRows()
    {
        ISettingsRow[] rows = GetComponentsInChildren<ISettingsRow>(true);
        for (int i = 0; i < rows.Length; i++)
            rows[i].Refresh();
    }

    private void ResetCurrentTab()
    {
        if (activeTab == audioTabIndex) AudioSettingsStore.ResetToDefaults();
        else PlayerProgressStore.ResetSystemSettingsToDefault();

        AudioManager.Instance?.PlayConfirm();
        RefreshAllRows();
    }

    private void OpenFullMixer()
    {
        Canvas root = GetComponentInParent<Canvas>();
        if (root == null) return;
        AudioSettingsPanelController.EnsureInstance(root.transform).Open(RefreshAllRows);
    }

    public void Close()
    {
        AudioManager.Instance?.PlayBack();

        if (SettingsSceneLauncher.IsOpen)
            SettingsSceneLauncher.Close();
        else
            Debug.Log("[Settings] Scene đang chạy độc lập để test nên không có gì để đóng.");
    }

    private void ApplyFont()
    {
        if (fontOverride == null) return;
        TMP_Text[] texts = GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
            texts[i].font = fontOverride;
    }

    private static void EnsureEventSystem()
    {
        EventSystem[] systems = FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (systems != null && systems.Length > 0) return;

        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }
}
