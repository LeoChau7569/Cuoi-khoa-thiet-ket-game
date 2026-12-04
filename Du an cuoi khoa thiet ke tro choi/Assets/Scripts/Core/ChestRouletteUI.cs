using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ChestRouletteUI : MonoBehaviour
{
    public static ChestRouletteUI Instance { get; private set; }

    [Serializable]
    public struct ChestRewardVisual
    {
        public string rewardName;     // Tên hiển thị dưới icon (VD: "Song Tia Tối Thượng")
        public Sprite icon;           // Kéo icon vũ khí / trang bị / vàng vào đây
        public Color rarityColor;     // Màu viền hào quang (Vàng, Tím, Đỏ...)
    }

    [Header("Danh sách Icon & Màu sắc hiển thị khi quay rương")]
    [SerializeField] private List<ChestRewardVisual> visualPool = new List<ChestRewardVisual>();
    [SerializeField] private Sprite fallbackChestIcon; // Icon dự phòng nếu chưa gán đủ ảnh

    [Header("Thời gian quay hiệu ứng (giây)")]
    [SerializeField] private float spinDuration = 2.0f;

    private GameObject panelRoot;
    private Image glowBorder;
    private Image itemIconImage;
    private TextMeshProUGUI itemTitleText;
    private Button claimButton;
    private Action onRewardConfirmed;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildUIIfNeeded();
    }

    // Tự động dựng khung quay rương ngay giữa màn hình
    private void BuildUIIfNeeded()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        panelRoot = new GameObject("ChestRoulette_Panel");
        panelRoot.transform.SetParent(canvas.transform, false);
        RectTransform rootRect = panelRoot.AddComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        // Nền tối mờ toàn màn hình
        Image dimBg = panelRoot.AddComponent<Image>();
        dimBg.color = new Color(0f, 0f, 0f, 0.72f);

        // Khung viền hào quang ở giữa
        GameObject frameObj = new GameObject("GlowFrame");
        frameObj.transform.SetParent(panelRoot.transform, false);
        RectTransform frameRect = frameObj.AddComponent<RectTransform>();
        frameRect.sizeDelta = new Vector2(340f, 400f);
        glowBorder = frameObj.AddComponent<Image>();
        glowBorder.color = new Color(1f, 0.8f, 0.1f, 1f);

        // Hộp nền bên trong
        GameObject innerObj = new GameObject("InnerBox");
        innerObj.transform.SetParent(frameObj.transform, false);
        RectTransform innerRect = innerObj.AddComponent<RectTransform>();
        innerRect.anchorMin = Vector2.zero;
        innerRect.anchorMax = Vector2.one;
        innerRect.offsetMin = new Vector2(10f, 10f);
        innerRect.offsetMax = new Vector2(-10f, -10f);
        Image innerBg = innerObj.AddComponent<Image>();
        innerBg.color = new Color(0.12f, 0.1f, 0.18f, 0.98f);

        // Icon vật phẩm quay random ở trung tâm
        GameObject iconObj = new GameObject("RewardIcon");
        iconObj.transform.SetParent(innerObj.transform, false);
        RectTransform iconRect = iconObj.AddComponent<RectTransform>();
        iconRect.anchoredPosition = new Vector2(0f, 45f);
        iconRect.sizeDelta = new Vector2(150f, 150f);
        itemIconImage = iconObj.AddComponent<Image>();
        itemIconImage.preserveAspect = true;

        // Tên vật phẩm dưới icon
        GameObject textObj = new GameObject("RewardName");
        textObj.transform.SetParent(innerObj.transform, false);
        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchoredPosition = new Vector2(0f, -65f);
        textRect.sizeDelta = new Vector2(300f, 60f);
        itemTitleText = textObj.AddComponent<TextMeshProUGUI>();
        itemTitleText.alignment = TextAlignmentOptions.Center;
        itemTitleText.fontSize = 26f;
        itemTitleText.fontStyle = FontStyles.Bold;

        // Nút Nhận (hiện ra sau khi quay xong)
        GameObject btnObj = new GameObject("ClaimButton");
        btnObj.transform.SetParent(innerObj.transform, false);
        RectTransform btnRect = btnObj.AddComponent<RectTransform>();
        btnRect.anchoredPosition = new Vector2(0f, -135f);
        btnRect.sizeDelta = new Vector2(200f, 52f);
        Image btnBg = btnObj.AddComponent<Image>();
        btnBg.color = new Color(0.18f, 0.78f, 0.32f, 1f);
        claimButton = btnObj.AddComponent<Button>();
        claimButton.onClick.AddListener(CloseChestUI);

        GameObject btnTextObj = new GameObject("Text");
        btnTextObj.transform.SetParent(btnObj.transform, false);
        RectTransform btnTextRect = btnTextObj.AddComponent<RectTransform>();
        btnTextRect.anchorMin = Vector2.zero;
        btnTextRect.anchorMax = Vector2.one;
        btnTextRect.offsetMin = Vector2.zero;
        btnTextRect.offsetMax = Vector2.zero;
        TextMeshProUGUI btnTmp = btnTextObj.AddComponent<TextMeshProUGUI>();
        btnTmp.text = "NHẬN BÁU VẬT";
        btnTmp.alignment = TextAlignmentOptions.Center;
        btnTmp.fontSize = 22f;
        btnTmp.fontStyle = FontStyles.Bold;
        btnTmp.color = Color.white;

        panelRoot.SetActive(false);
    }

    // Gọi hàm này khi nhân vật chạm vào Rương Báu
    public void OpenChestWithReward(string finalRewardName, Sprite finalIcon, Color rarityColor, Action onClaimed = null)
    {
        if (panelRoot == null) BuildUIIfNeeded();
        onRewardConfirmed = onClaimed;

        Time.timeScale = 0f; // Tạm dừng trận đấu để thưởng thức hiệu ứng mở rương
        panelRoot.SetActive(true);
        claimButton.gameObject.SetActive(false);

        StartCoroutine(RouletteSpinRoutine(finalRewardName, finalIcon, rarityColor));
    }

    private IEnumerator RouletteSpinRoutine(string finalName, Sprite finalIcon, Color finalColor)
    {
        float elapsed = 0f;
        float switchInterval = 0.05f;
        float nextSwitch = 0f;

        // 1. Giai đoạn quay nhanh các vật phẩm (dùng unscaledDeltaTime vì game đang pause)
        while (elapsed < spinDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / spinDuration);

            // Giảm dần tốc độ nhảy icon ở 30% thời gian cuối cho hồi hộp
            switchInterval = Mathf.Lerp(0.04f, 0.22f, progress * progress);

            if (elapsed >= nextSwitch)
            {
                nextSwitch = elapsed + switchInterval;

                // Phát tiếng tạch tạch khớp đúng khoảnh khắc đổi ô vật phẩm
                AudioManager.Instance?.PlayRouletteTick(progress);

                if (visualPool.Count > 0)
                {
                    ChestRewardVisual randomItem = visualPool[UnityEngine.Random.Range(0, visualPool.Count)];
                    itemIconImage.sprite = randomItem.icon != null ? randomItem.icon : fallbackChestIcon;
                    itemTitleText.text = randomItem.rewardName;
                    itemTitleText.color = randomItem.rarityColor;
                    glowBorder.color = randomItem.rarityColor;
                }
                else
                {
                    itemIconImage.sprite = fallbackChestIcon;
                    itemTitleText.text = "???";
                    glowBorder.color = UnityEngine.Random.ColorHSV(0f, 1f, 0.8f, 1f, 0.9f, 1f);
                }

                // Hiệu ứng nảy nhẹ mỗi lần đổi món
                itemIconImage.transform.localScale = Vector3.one * 1.18f;
            }

            itemIconImage.transform.localScale = Vector3.Lerp(itemIconImage.transform.localScale, Vector3.one, Time.unscaledDeltaTime * 18f);
            yield return null;
        }

        // 2. Chốt hạ vật phẩm trúng thưởng + Nảy phóng to rực sáng
        itemIconImage.sprite = finalIcon != null ? finalIcon : fallbackChestIcon;
        itemTitleText.text = finalName;
        itemTitleText.color = finalColor;
        glowBorder.color = finalColor;
        itemIconImage.transform.localScale = Vector3.one * 1.45f;

        // Phát âm thanh chốt thưởng (tiếng Nổ Hũ vang rực nếu là đồ hiếm/tiến hóa)
        string lowerName = (finalName ?? string.Empty).ToLowerInvariant();
        bool isJackpot = lowerName.Contains("nổ hũ") || lowerName.Contains("kiếm") || lowerName.Contains("vô cực") ||
                         lowerName.Contains("tiến hóa") || lowerName.Contains("đại bác") || lowerName.Contains("liên thanh") ||
                         (finalColor.r > 0.85f && finalColor.g > 0.65f && finalColor.b < 0.35f);
        AudioManager.Instance?.PlayJackpot(isJackpot);

        // Nổ hạt ánh sáng ngay vị trí nhân vật khi mở trúng
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null && CombatVFX.Instance != null)
            CombatVFX.Instance.PlayDeathBurst(player.transform.position, finalColor);

        float bounceTime = 0f;
        while (bounceTime < 0.25f)
        {
            bounceTime += Time.unscaledDeltaTime;
            itemIconImage.transform.localScale = Vector3.Lerp(Vector3.one * 1.45f, Vector3.one * 1.1f, bounceTime / 0.25f);
            yield return null;
        }

        claimButton.gameObject.SetActive(true);
    }

    private void CloseChestUI()
    {
        AudioManager.Instance?.PlayClaimReward();
        panelRoot.SetActive(false);
        Time.timeScale = 1f;
        onRewardConfirmed?.Invoke();
    }
}