using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Giao diện lên cấp mới: ĐÚNG 4 thẻ dọc, mỗi thẻ gồm hình, tên và mô tả ngắn (không nêu chỉ số).
/// Dựng bằng code nên không cần sửa prefab. Phím 1-4 cũng chọn được thẻ.
/// Ảnh thẻ: Assets/Resources/Sprites/&lt;Nhóm&gt;/&lt;id&gt;.png, chưa có thì dùng hình khối giữ chỗ (xem ArtLookup / file Excel).
/// </summary>
public partial class LevelSystem
{
    private const float CardWidth = 230f;
    private const float CardHeight = 340f;
    private const float CardSpacing = 18f;

    private RectTransform verticalCardsRow;
    private readonly List<GameObject> spawnedCards = new List<GameObject>();
    private readonly List<System.Action> cardActions = new List<System.Action>();

    private static Color RarityToColor(PixelArtUITheme.ItemRarityTier r)
    {
        switch (r)
        {
            case PixelArtUITheme.ItemRarityTier.LegendaryGold: return new Color(1f, 0.78f, 0.25f);
            case PixelArtUITheme.ItemRarityTier.RareBlue: return new Color(0.35f, 0.7f, 1f);
            default: return new Color(0.82f, 0.82f, 0.86f);
        }
    }

    private GameObject cardsOverlay;     // lớp phủ toàn màn hình (nền đen mờ + 4 thẻ ở giữa)

    private void ShowVerticalCards(List<UpgradeOption> picks)
    {
        if (levelUpPanel == null) return;

        // Panel cũ chỉ còn làm "công tắc" bật/tắt: ẩn hình, ẩn nút, không chặn chuột
        for (int i = 0; i < runtimeButtonPool.Count; i++)
            if (runtimeButtonPool[i] != null) runtimeButtonPool[i].gameObject.SetActive(false);
        Transform oldGrid = levelUpPanel.transform.Find("CardsGridContainer");
        if (oldGrid != null) oldGrid.gameObject.SetActive(false);
        CanvasGroup oldGroup = levelUpPanel.GetComponent<CanvasGroup>();
        if (oldGroup == null) oldGroup = levelUpPanel.AddComponent<CanvasGroup>();
        oldGroup.alpha = 0f;
        oldGroup.blocksRaycasts = false;
        oldGroup.interactable = false;

        // Lớp phủ gắn thẳng vào Canvas gốc nên luôn nằm giữa màn hình, không phụ thuộc vị trí của panel cũ
        Canvas rootCanvas = levelUpPanel.GetComponentInParent<Canvas>();
        if (rootCanvas != null) rootCanvas = rootCanvas.rootCanvas;
        if (rootCanvas == null) return;

        if (cardsOverlay == null)
        {
            cardsOverlay = new GameObject("LevelUpOverlay", typeof(RectTransform));
            cardsOverlay.transform.SetParent(rootCanvas.transform, false);
            RectTransform ort = cardsOverlay.GetComponent<RectTransform>();
            ort.anchorMin = Vector2.zero; ort.anchorMax = Vector2.one;
            ort.offsetMin = Vector2.zero; ort.offsetMax = Vector2.zero;

            // Nền đen mờ che màn chơi cho đỡ rối mắt (và chặn bấm xuyên xuống dưới)
            Image dim = cardsOverlay.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.72f);
            dim.raycastTarget = true;

            // Tiêu đề
            TextMeshProUGUI title = MakeCardText("Title", cardsOverlay.transform, "LÊN CẤP!", 52f, new Color(1f, 0.85f, 0.4f), FontStyles.Bold);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            title.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            title.rectTransform.anchoredPosition = new Vector2(0f, CardHeight * 0.5f + 70f);
            title.rectTransform.sizeDelta = new Vector2(800f, 70f);

            TextMeshProUGUI hint = MakeCardText("Hint", cardsOverlay.transform, "Chọn 1 trong 4  (bấm thẻ hoặc phím 1 - 4)", 22f, new Color(0.85f, 0.85f, 0.85f), FontStyles.Normal);
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            hint.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            hint.rectTransform.anchoredPosition = new Vector2(0f, CardHeight * 0.5f + 22f);
            hint.rectTransform.sizeDelta = new Vector2(800f, 34f);

            // Hàng thẻ: neo đúng giữa màn hình
            GameObject rowGo = new GameObject("VerticalCardsRow", typeof(RectTransform));
            rowGo.transform.SetParent(cardsOverlay.transform, false);
            verticalCardsRow = rowGo.GetComponent<RectTransform>();
            verticalCardsRow.anchorMin = verticalCardsRow.anchorMax = new Vector2(0.5f, 0.5f);
            verticalCardsRow.pivot = new Vector2(0.5f, 0.5f);
            verticalCardsRow.anchoredPosition = Vector2.zero;
            verticalCardsRow.sizeDelta = new Vector2(4f * CardWidth + 3f * CardSpacing, CardHeight);
            HorizontalLayoutGroup hlg = rowGo.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = CardSpacing;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
        }
        cardsOverlay.SetActive(true);
        cardsOverlay.transform.SetAsLastSibling();

        for (int i = 0; i < spawnedCards.Count; i++)
            if (spawnedCards[i] != null) Destroy(spawnedCards[i]);
        spawnedCards.Clear();
        cardActions.Clear();

        for (int i = 0; i < picks.Count; i++)
            spawnedCards.Add(BuildCard(verticalCardsRow, picks[i], i));
    }

    private GameObject BuildCard(RectTransform parent, UpgradeOption opt, int index)
    {
        Color rc = RarityToColor(opt.rarity);

        GameObject card = new GameObject("UpgradeCard_" + (index + 1), typeof(RectTransform));
        card.transform.SetParent(parent, false);
        RectTransform rt = card.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(CardWidth, CardHeight);

        Image border = card.AddComponent<Image>();
        border.color = rc;
        Sprite slotSprite = opt.rarity switch
        {
            PixelArtUITheme.ItemRarityTier.LegendaryGold => UIKit.Get("slot_legendary"),
            PixelArtUITheme.ItemRarityTier.RareBlue => UIKit.Get("slot_rare"),
            _ => UIKit.Get("slot_common")
        };
        bool kitCard = slotSprite != null;
        if (kitCard) UIKit.ApplySliced(border, slotSprite);

        GameObject innerGo = new GameObject("Inner", typeof(RectTransform));
        innerGo.transform.SetParent(card.transform, false);
        RectTransform inner = innerGo.GetComponent<RectTransform>();
        inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one;
        inner.offsetMin = new Vector2(5f, 5f); inner.offsetMax = new Vector2(-5f, -5f);
        Image bg = innerGo.AddComponent<Image>();
        bg.color = Color.Lerp(new Color(0.07f, 0.07f, 0.1f, 0.98f), rc, 0.14f);
        bg.raycastTarget = false;
        if (kitCard)
        {
            // Khung thẻ đã có nền tối: chỉ phủ một lớp màu độ hiếm thật nhẹ từ trên xuống
            inner.offsetMin = new Vector2(12f, 12f); inner.offsetMax = new Vector2(-12f, -12f);
            UIKit.ApplySliced(bg, UIKit.Get("rounded_fill"), new Color(rc.r, rc.g, rc.b, 0.10f));
        }

        // Nhãn loại (trên cùng)
        string tagText = string.IsNullOrEmpty(opt.levelTag) ? opt.categoryTag : opt.categoryTag + "  •  " + opt.levelTag;
        TextMeshProUGUI tag = MakeCardText("Tag", inner, tagText, 15f, rc, FontStyles.Bold);
        PlaceTop(tag.rectTransform, -10f, 24f, 210f);

        // Hình
        GameObject iconGo = new GameObject("Icon", typeof(RectTransform));
        iconGo.transform.SetParent(inner, false);
        RectTransform iconRt = iconGo.GetComponent<RectTransform>();
        PlaceTop(iconRt, -42f, 110f, 110f);
        Sprite glowSp = UIKit.Get("glow");
        if (glowSp != null)
        {
            GameObject glowGo = new GameObject("IconGlow", typeof(RectTransform));
            glowGo.transform.SetParent(inner, false);
            RectTransform gRt = glowGo.GetComponent<RectTransform>();
            PlaceTop(gRt, -22f, 150f, 150f);
            Image gImg = glowGo.AddComponent<Image>();
            gImg.sprite = glowSp;
            gImg.color = new Color(rc.r, rc.g, rc.b, 0.35f);
            gImg.raycastTarget = false;
            glowGo.transform.SetSiblingIndex(iconGo.transform.GetSiblingIndex());
        }
        Image icon = iconGo.AddComponent<Image>();
        icon.raycastTarget = false;
        icon.preserveAspect = true;
        Sprite hand = ArtLookup.Try(opt.group, opt.cardId);
        if (hand != null) { icon.sprite = hand; icon.color = Color.white; }
        else if (opt.useDataIcon && opt.icon != null && !IsSwordFallback(opt.icon)) { icon.sprite = opt.icon; icon.color = Color.white; }
        else { icon.sprite = ArtLookup.Placeholder(opt.shape) ?? SpecialFx.Circle; icon.color = rc; }

        // Tên
        TextMeshProUGUI nameT = MakeCardText("Name", inner, opt.cardName ?? opt.title, 24f, Color.white, FontStyles.Bold);
        nameT.textWrappingMode = TextWrappingModes.Normal;
        PlaceTop(nameT.rectTransform, -166f, 62f, 206f);

        // Mô tả ngắn
        TextMeshProUGUI desc = MakeCardText("Desc", inner, opt.cardDesc ?? "", 19f, new Color(0.88f, 0.88f, 0.9f), FontStyles.Normal);
        desc.textWrappingMode = TextWrappingModes.Normal;
        desc.alignment = TextAlignmentOptions.Top;
        PlaceTop(desc.rectTransform, -232f, 90f, 200f);

        // Số phím
        TextMeshProUGUI key = MakeCardText("Key", inner, (index + 1).ToString(), 18f, new Color(1f, 1f, 1f, 0.45f), FontStyles.Bold);
        key.rectTransform.anchorMin = key.rectTransform.anchorMax = new Vector2(1f, 0f);
        key.rectTransform.pivot = new Vector2(1f, 0f);
        key.rectTransform.anchoredPosition = new Vector2(-8f, 4f);
        key.rectTransform.sizeDelta = new Vector2(30f, 24f);

        Button btn = card.AddComponent<Button>();
        btn.targetGraphic = border;
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
        cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        btn.colors = cb;

        card.AddComponent<CardHoverScale>();

        UpgradeOption captured = opt;
        System.Action choose = () => ChooseCard(captured);
        btn.onClick.AddListener(() => choose());
        cardActions.Add(choose);
        return card;
    }

    private void ChooseCard(UpgradeOption opt)
    {
        AudioManager.Instance?.PlayConfirm();
        opt.action?.Invoke();
        GameLibrary.RecordUpgrade(opt.title, opt.fullLabel);
        if (TryShowPendingLevelUp()) return;
        levelUpPanel.SetActive(false);
        if (cardsOverlay != null) cardsOverlay.SetActive(false);

        if (GamePauseManager.Instance != null)
            GamePauseManager.Instance.ReleasePause(PauseReason.LevelUp);
        else
            Time.timeScale = 1f;
    }

    private void Update()
    {
        // Lớp phủ luôn đi theo trạng thái của panel (các chỗ khác trong game vẫn bật/tắt levelUpPanel)
        if (cardsOverlay != null && levelUpPanel != null && cardsOverlay.activeSelf != levelUpPanel.activeSelf)
            cardsOverlay.SetActive(levelUpPanel.activeSelf);

        if (levelUpPanel == null || !levelUpPanel.activeSelf || cardActions.Count == 0) return;
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (kb.digit1Key.wasPressedThisFrame && cardActions.Count > 0) cardActions[0]();
        else if (kb.digit2Key.wasPressedThisFrame && cardActions.Count > 1) cardActions[1]();
        else if (kb.digit3Key.wasPressedThisFrame && cardActions.Count > 2) cardActions[2]();
        else if (kb.digit4Key.wasPressedThisFrame && cardActions.Count > 3) cardActions[3]();
    }

    private static TextMeshProUGUI MakeCardText(string name, Transform parent, string text, float size, Color color, FontStyles style)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.fontStyle = style;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }

    private static void PlaceTop(RectTransform rt, float y, float h, float w)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, y);
        rt.sizeDelta = new Vector2(w, h);
    }

    /// <summary>Thẻ phóng nhẹ khi rê chuột (dùng thời gian không bị pause).</summary>
    private class CardHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private bool hover;
        private void Update()
        {
            float target = hover ? 1.06f : 1f;
            float s = Mathf.Lerp(transform.localScale.x, target, 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime));
            transform.localScale = Vector3.one * s;
        }
        public void OnPointerEnter(PointerEventData e) { hover = true; }
        public void OnPointerExit(PointerEventData e) { hover = false; }
    }
}
