using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameButtonStyler : MonoBehaviour
{
    [Header("Tự động đồng bộ Pixel Art cho các thẻ & nút trong trận")]
    [SerializeField] private bool autoStyleAllUI = true;

    private void Start()
    {
        if (autoStyleAllUI)
        {
            StyleAllUI();
        }
    }

    public void StyleAllUI()
    {
        StyleButtonsAndLevelUpCards();
        StyleTextsAndBanners();
    }

    private void SafeApplyOutline(TextMeshProUGUI tmp, float width, Color color)
    {
        if (tmp == null) return;
        if (tmp.font == null && TMP_Settings.defaultFontAsset != null)
            tmp.font = TMP_Settings.defaultFontAsset;

        if (!tmp.gameObject.activeInHierarchy || tmp.fontSharedMaterial == null)
            return;

        try
        {
            tmp.outlineWidth = width;
            tmp.outlineColor = color;
        }
        catch { }
    }

    private void StyleButtonsAndLevelUpCards()
    {
        Button[] allButtons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        List<Button> levelUpButtons = new List<Button>();
        Transform levelUpParent = null;

        foreach (Button btn in allButtons)
        {
            TextMeshProUGUI tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
            string label = tmp != null ? tmp.text.ToLower() : btn.name.ToLower();

            if (btn.name.Contains("CloseChest") || label.Contains("nhận"))
            {
                btn.GetComponent<RectTransform>().sizeDelta = new Vector2(280f, 56f);
                if (tmp != null)
                {
                    tmp.text = "NHẬN & TIẾP TỤC";
                    tmp.alignment = TextAlignmentOptions.Center;
                }
                PixelArtUITheme.ApplyPixelButton(btn, PixelButtonStyle.GoldPrimary, 20f);
            }
            else if (label.Contains("chơi lại") || label.Contains("restart") || btn.name.ToLower().Contains("restart"))
            {
                btn.GetComponent<RectTransform>().sizeDelta = new Vector2(240f, 54f);
                if (tmp != null)
                {
                    tmp.text = "CHƠI LẠI";
                    tmp.alignment = TextAlignmentOptions.Center;
                }
                PixelArtUITheme.ApplyPixelButton(btn, PixelButtonStyle.EmeraldSuccess, 20f);
            }
            else if (btn.transform.parent != null && btn.transform.parent.name.ToLower().Contains("levelup"))
            {
                levelUpParent = btn.transform.parent;

                if (levelUpParent.TryGetComponent(out Image panelImg))
                {
                    panelImg.enabled = true;
                    PixelArtUITheme.ApplyPanelFrame(panelImg, true);
                }

                if (levelUpParent.TryGetComponent(out VerticalLayoutGroup vlg))
                {
                    vlg.spacing = 14f;
                    vlg.childControlHeight = false;
                    vlg.childForceExpandHeight = false;
                }

                StyleLevelUpCard(btn, tmp);
                levelUpButtons.Add(btn);
            }
        }

        if (levelUpParent != null)
        {
            levelUpParent.SetAsLastSibling();
            RectTransform lvRect = levelUpParent.GetComponent<RectTransform>();
            if (lvRect != null)
            {
                lvRect.anchoredPosition = new Vector2(0f, 20f);
                if (lvRect.sizeDelta.x < 500f)
                    lvRect.sizeDelta = new Vector2(520f, 340f);
            }

            if (levelUpParent.GetComponent<PixelPanelAnimator>() == null)
                levelUpParent.gameObject.AddComponent<PixelPanelAnimator>();

            if (levelUpParent.Find("PixelLevelUpBanner") == null)
            {
                GameObject banner = new GameObject("PixelLevelUpBanner", typeof(RectTransform));
                banner.transform.SetParent(levelUpParent, false);
                RectTransform bRt = banner.GetComponent<RectTransform>();
                bRt.anchorMin = new Vector2(0.5f, 1f);
                bRt.anchorMax = new Vector2(0.5f, 1f);
                bRt.pivot = new Vector2(0.5f, 0.5f);
                bRt.anchoredPosition = new Vector2(0f, 12f);
                bRt.sizeDelta = new Vector2(340f, 42f);
                PixelArtUITheme.ApplyPanelFrame(banner.AddComponent<Image>(), true);

                GameObject txtObj = new GameObject("Text", typeof(RectTransform));
                txtObj.transform.SetParent(banner.transform, false);
                txtObj.GetComponent<RectTransform>().sizeDelta = new Vector2(320f, 36f);
                TextMeshProUGUI bTmp = txtObj.AddComponent<TextMeshProUGUI>();
                bTmp.text = "LEVEL UP! - CHỌN NÂNG CẤP";
                bTmp.fontSize = 18f;
                bTmp.fontStyle = FontStyles.Bold;
                bTmp.color = PixelArtUITheme.GoldHighlight;
                bTmp.alignment = TextAlignmentOptions.Center;
                SafeApplyOutline(bTmp, 0.22f, Color.black);
            }

            if (levelUpButtons.Count == 3 && levelUpParent.GetComponent<VerticalLayoutGroup>() == null)
            {
                float[] yPositions = { 82f, -6f, -94f };
                for (int i = 0; i < 3; i++)
                    levelUpButtons[i].GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, yPositions[i]);
            }
        }
    }

    private void StyleLevelUpCard(Button btn, TextMeshProUGUI tmp)
    {
        btn.GetComponent<RectTransform>().sizeDelta = new Vector2(468f, 76f);

        Outline oldOutline = btn.GetComponent<Outline>();
        if (oldOutline != null) Destroy(oldOutline);

        Image bg = btn.GetComponent<Image>();
        if (bg != null)
            PixelArtUITheme.ApplyPanelFrame(bg, false);

        Transform oldAccent = btn.transform.Find("CategoryAccent");
        if (oldAccent != null) Destroy(oldAccent.gameObject);

        Transform slotTrans = btn.transform.Find("ItemIconSlot");
        Image slotBorderImg;
        Image iconImg;

        if (slotTrans == null)
        {
            GameObject slotObj = new GameObject("ItemIconSlot", typeof(RectTransform));
            slotObj.transform.SetParent(btn.transform, false);
            RectTransform sRect = slotObj.GetComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0f, 0.5f);
            sRect.anchorMax = new Vector2(0f, 0.5f);
            sRect.pivot = new Vector2(0f, 0.5f);
            sRect.anchoredPosition = new Vector2(14f, 0f);
            sRect.sizeDelta = new Vector2(54f, 54f);

            slotBorderImg = slotObj.AddComponent<Image>();
            slotBorderImg.sprite = PixelArtUITheme.SlotFrameSprite;
            slotBorderImg.type = Image.Type.Sliced;

            Outline slotOutline = slotObj.AddComponent<Outline>();
            slotOutline.effectColor = PixelArtUITheme.GoldHighlight;
            slotOutline.effectDistance = new Vector2(1.5f, -1.5f);

            GameObject iconObj = new GameObject("IconImage", typeof(RectTransform));
            iconObj.transform.SetParent(slotObj.transform, false);
            RectTransform iRect = iconObj.GetComponent<RectTransform>();
            iRect.anchorMin = new Vector2(0.14f, 0.14f);
            iRect.anchorMax = new Vector2(0.86f, 0.86f);
            iRect.offsetMin = Vector2.zero;
            iRect.offsetMax = Vector2.zero;

            iconImg = iconObj.AddComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.color = Color.white;
        }
        else
        {
            slotBorderImg = slotTrans.GetComponent<Image>();
            slotBorderImg.sprite = PixelArtUITheme.SlotFrameSprite;
            slotBorderImg.type = Image.Type.Sliced;
            iconImg = slotTrans.Find("IconImage")?.GetComponent<Image>();
        }

        if (tmp != null)
        {
            tmp.color = PixelArtUITheme.TextCream;
            tmp.fontSize = 18.5f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.characterSpacing = 1f;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            SafeApplyOutline(tmp, 0.22f, Color.black);

            RectTransform txtRect = tmp.rectTransform;
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = new Vector2(82f, 6f);
            txtRect.offsetMax = new Vector2(-18f, -6f);
        }

        LevelUpCardHighlighter highlighter = btn.GetComponent<LevelUpCardHighlighter>() ?? btn.gameObject.AddComponent<LevelUpCardHighlighter>();
        highlighter.BindIconSlot(slotBorderImg, iconImg);

        PixelButtonFeedback fb = btn.GetComponent<PixelButtonFeedback>() ?? btn.gameObject.AddComponent<PixelButtonFeedback>();
        fb.playClickSound = false;
    }

    private void StyleTextsAndBanners()
    {
        TextMeshProUGUI[] allTexts = FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var t in allTexts)
        {
            string lowerName = t.name.ToLower();
            if (lowerName.Contains("timer") || lowerName.Contains("leveltext"))
            {
                t.color = lowerName.Contains("leveltext") ? PixelArtUITheme.GoldHighlight : PixelArtUITheme.TextCream;
                t.fontStyle = FontStyles.Bold;
                SafeApplyOutline(t, 0.22f, Color.black);
            }
        }
    }
}

public class LevelUpCardHighlighter : MonoBehaviour
{
    private Image slotBg;
    private Image iconImage;
    private TextMeshProUGUI label;
    private string lastFormattedText = "";

    public void BindIconSlot(Image slotBackground, Image icon)
    {
        slotBg = slotBackground;
        iconImage = icon;
    }

    private void Awake()
    {
        label = GetComponentInChildren<TextMeshProUGUI>(true);
    }

    private void Update()
    {
        if (label == null || label.text == lastFormattedText) return;

        string raw = label.text;
        Color accentColor = new Color32(198, 96, 252, 255);
        string categoryTag = "THẺ ARCANA";

        if (raw.Contains("[Vũ Khí]"))
        {
            accentColor = PixelArtUITheme.GoldHighlight;
            categoryTag = "VŨ KHÍ";
        }
        else if (raw.Contains("[Nội Tại]"))
        {
            accentColor = new Color32(58, 208, 252, 255);
            categoryTag = "NỘI TẠI";
        }

        string cleanName = raw
            .Replace("[Thẻ Arcana]", "")
            .Replace("[Vũ Khí]", "")
            .Replace("[Nội Tại]", "")
            .Replace("Weapon_", "")
            .Replace("Passive_", "")
            .Replace("Arcana_", "")
            .Replace("SungCoBan", "Súng Cơ Bản")
            .Replace("SungLienThanh", "Súng Liên Thanh")
            .Replace("DaiBacVoDich", "Đại Bác Vô Địch")
            .Trim();

        if (iconImage == null)
        {
            Transform slot = transform.Find("ItemIconSlot");
            if (slot != null)
            {
                slotBg = slot.GetComponent<Image>();
                iconImage = slot.Find("IconImage")?.GetComponent<Image>();
            }
        }

        if (iconImage != null && StatsHUD.Instance != null)
        {
            Sprite resolved = StatsHUD.Instance.ResolveItemIcon(cleanName);
            if (resolved != null)
            {
                iconImage.sprite = resolved;
                iconImage.enabled = true;
            }
        }

        if (slotBg != null)
        {
            Outline outline = slotBg.GetComponent<Outline>();
            if (outline != null) outline.effectColor = accentColor;
        }

        string hex = ColorUtility.ToHtmlStringRGB(accentColor);
        label.text = $"<color=#{hex}><size=72%>{categoryTag}</size></color>\n{cleanName}";
        lastFormattedText = label.text;
    }
}