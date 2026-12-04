using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public enum PixelButtonStyle
{
    GoldPrimary,    // Nút PLAY, Nút nổi bật nhất
    EmeraldSuccess, // Nút RESUME, CONFIRM, CLAIM
    CrimsonDanger,  // Nút EXIT, QUIT, RESET
    SlateNeutral    // Nút SETTINGS, CONTINUE, COLLECTION, BACK, TAB
}

public static class PixelArtUITheme
{
    public enum ItemRarityTier
    {
        CommonWhite,    // Trắng sáng (Đồ thường / Cơ bản)
        RareBlue,       // Xanh lam rực (Vật phẩm hiếm / Nội tại cao)
        LegendaryGold   // Vàng kim rực rỡ (Huyền thoại / Tiến hóa súng)
    }

    public static readonly Color DeepObsidian = new Color32(18, 22, 34, 250);
    public static readonly Color SlatePanel = new Color32(30, 38, 56, 248);
    public static readonly Color SteelBorder = new Color32(78, 96, 130, 255);
    public static readonly Color GoldHighlight = new Color32(250, 198, 58, 255);
    public static readonly Color GoldShadow = new Color32(146, 94, 22, 255);
    public static readonly Color TextCream = new Color32(246, 242, 228, 255);
    public static readonly Color TextMuted = new Color32(168, 182, 206, 255);

    private static Sprite panelStoneGold;
    private static Sprite subPanelSlate;
    private static Sprite slotFrame;
    private static Sprite slotCommonWhite;
    private static Sprite slotRareBlue;
    private static Sprite slotLegendaryGold;
    private static Sprite radialGlowSprite;
    private static Sprite barFrame;
    private static Sprite barFill;
    private static Sprite sliderTrack;
    private static Sprite sliderFill;
    private static Sprite sliderKnob;
    private static Sprite speakerOnIcon;
    private static Sprite speakerMutedIcon;
    private static Sprite closeCrossIcon;
    private static Sprite starSparkleSprite;

    private static bool IsInvalid(Sprite sp) => sp == null || sp.texture == null;

    private static Sprite ProtectSprite(Texture2D tex, Sprite sp)
    {
        if (tex != null) tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
        if (sp != null) sp.hideFlags = HideFlags.DontUnloadUnusedAsset;
        return sp;
    }

    public static Sprite PanelStoneGoldSprite => IsInvalid(panelStoneGold) ? (panelStoneGold = CreateOrnateFrameSprite()) : panelStoneGold;
    public static Sprite SubPanelSlateSprite => IsInvalid(subPanelSlate) ? (subPanelSlate = CreateBevelBoxSprite(16, 4,
        new Color32(24, 30, 46, 245), new Color32(82, 100, 136, 255), new Color32(48, 60, 86, 255), new Color32(12, 15, 24, 255))) : subPanelSlate;
    public static Sprite SlotFrameSprite => IsInvalid(slotFrame) ? (slotFrame = CreateBevelBoxSprite(16, 4,
        new Color32(20, 24, 38, 255), new Color32(120, 136, 168, 255), new Color32(72, 84, 112, 255), new Color32(10, 12, 20, 255))) : slotFrame;

    public static Sprite SlotCommonWhiteSprite => IsInvalid(slotCommonWhite) ? (slotCommonWhite = CreateBevelBoxSprite(20, 5,
        new Color32(28, 32, 44, 255), new Color32(248, 250, 255, 255), new Color32(198, 206, 222, 255), new Color32(110, 118, 136, 255))) : slotCommonWhite;

    public static Sprite SlotRareBlueSprite => IsInvalid(slotRareBlue) ? (slotRareBlue = CreateBevelBoxSprite(20, 5,
        new Color32(16, 36, 68, 255), new Color32(110, 228, 255, 255), new Color32(42, 162, 248, 255), new Color32(14, 76, 156, 255))) : slotRareBlue;

    public static Sprite SlotLegendaryGoldSprite => IsInvalid(slotLegendaryGold) ? (slotLegendaryGold = CreateBevelBoxSprite(20, 5,
        new Color32(52, 34, 10, 255), new Color32(255, 242, 128, 255), new Color32(248, 186, 36, 255), new Color32(156, 92, 12, 255))) : slotLegendaryGold;

    public static Sprite RadialGlowSprite => IsInvalid(radialGlowSprite) ? (radialGlowSprite = CreateRadialGlowSprite()) : radialGlowSprite;

    public static Sprite BarFrameSprite => IsInvalid(barFrame) ? (barFrame = CreateBevelBoxSprite(12, 3,
        new Color32(14, 17, 26, 255), new Color32(95, 112, 145, 255), new Color32(55, 66, 90, 255), new Color32(8, 10, 16, 255))) : barFrame;
    public static Sprite BarFillSprite => IsInvalid(barFill) ? (barFill = CreateSolidPixelBarSprite()) : barFill;
    public static Sprite SliderTrackSprite => IsInvalid(sliderTrack) ? (sliderTrack = CreateBevelBoxSprite(12, 3,
        new Color32(16, 20, 32, 255), new Color32(66, 82, 114, 255), new Color32(42, 52, 76, 255), new Color32(10, 12, 20, 255))) : sliderTrack;
    public static Sprite SliderFillSprite => IsInvalid(sliderFill) ? (sliderFill = CreateSolidPixelBarSprite()) : sliderFill;
    public static Sprite SliderKnobSprite => IsInvalid(sliderKnob) ? (sliderKnob = CreateSliderKnobSprite()) : sliderKnob;
    public static Sprite SpeakerOnSprite => IsInvalid(speakerOnIcon) ? (speakerOnIcon = CreateSpeakerSprite(false)) : speakerOnIcon;
    public static Sprite SpeakerMutedSprite => IsInvalid(speakerMutedIcon) ? (speakerMutedIcon = CreateSpeakerSprite(true)) : speakerMutedIcon;
    public static Sprite CloseCrossSprite => IsInvalid(closeCrossIcon) ? (closeCrossIcon = CreateCloseCrossSprite()) : closeCrossIcon;
    public static Sprite StarSparkleSprite => IsInvalid(starSparkleSprite) ? (starSparkleSprite = CreateSparkleSprite()) : starSparkleSprite;

    public static void ApplyPanelFrame(Image img, bool isPrimaryGoldFrame = true)
    {
        if (img == null) return;
        Sprite sp = isPrimaryGoldFrame ? PanelStoneGoldSprite : SubPanelSlateSprite;
        if (!IsInvalid(sp))
        {
            img.sprite = sp;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
        }
        else
        {
            img.sprite = null;
            img.color = DeepObsidian;
        }
    }

    public static void ApplyItemRarityFrame(Image frameImg, ItemRarityTier tier)
    {
        if (frameImg == null) return;
        frameImg.sprite = tier switch
        {
            ItemRarityTier.RareBlue => SlotRareBlueSprite,
            ItemRarityTier.LegendaryGold => SlotLegendaryGoldSprite,
            _ => SlotCommonWhiteSprite
        };
        frameImg.type = Image.Type.Sliced;
        frameImg.color = Color.white;
    }

    public static Image AttachRarityGlow(RectTransform slotRt, ItemRarityTier tier)
    {
        if (slotRt == null) return null;

        Transform old = slotRt.Find("RarityGlow");
        if (old != null) Object.Destroy(old.gameObject);

        if (tier == ItemRarityTier.CommonWhite) return null;

        GameObject glowObj = new GameObject("RarityGlow", typeof(RectTransform));
        glowObj.transform.SetParent(slotRt, false);
        glowObj.transform.SetAsFirstSibling();

        RectTransform gRt = glowObj.GetComponent<RectTransform>();
        gRt.anchorMin = new Vector2(0.5f, 0.5f);
        gRt.anchorMax = new Vector2(0.5f, 0.5f);
        gRt.sizeDelta = slotRt.sizeDelta * 1.95f;

        Image gImg = glowObj.AddComponent<Image>();
        gImg.sprite = RadialGlowSprite;
        gImg.raycastTarget = false;
        gImg.color = tier == ItemRarityTier.LegendaryGold
            ? new Color32(255, 210, 48, 225)
            : new Color32(48, 196, 255, 215);

        return gImg;
    }

    public static void ApplyPixelButton(Button btn, PixelButtonStyle style, float fontSize = 18f)
    {
        if (btn == null) return;

        Color32 baseCol, topLight, bottomShadow, hoverCol, pressCol;
        switch (style)
        {
            case PixelButtonStyle.GoldPrimary:
                baseCol = new Color32(224, 154, 28, 255);
                topLight = new Color32(255, 224, 110, 255);
                bottomShadow = new Color32(132, 76, 12, 255);
                hoverCol = new Color32(248, 180, 46, 255);
                pressCol = new Color32(176, 112, 18, 255);
                break;
            case PixelButtonStyle.EmeraldSuccess:
                baseCol = new Color32(38, 158, 82, 255);
                topLight = new Color32(114, 232, 152, 255);
                bottomShadow = new Color32(18, 88, 44, 255);
                hoverCol = new Color32(52, 184, 98, 255);
                pressCol = new Color32(26, 118, 60, 255);
                break;
            case PixelButtonStyle.CrimsonDanger:
                baseCol = new Color32(178, 46, 54, 255);
                topLight = new Color32(244, 118, 124, 255);
                bottomShadow = new Color32(98, 20, 26, 255);
                hoverCol = new Color32(206, 62, 70, 255);
                pressCol = new Color32(134, 30, 36, 255);
                break;
            default:
                baseCol = new Color32(46, 58, 86, 255);
                topLight = new Color32(106, 128, 174, 255);
                bottomShadow = new Color32(22, 28, 44, 255);
                hoverCol = new Color32(64, 80, 116, 255);
                pressCol = new Color32(32, 40, 62, 255);
                break;
        }

        Sprite normalSp = CreateBevelBoxSprite(16, 4, baseCol, topLight, baseCol, bottomShadow);
        Sprite hoverSp = CreateBevelBoxSprite(16, 4, hoverCol, Color.white, hoverCol, bottomShadow);
        Sprite pressSp = CreateBevelBoxSprite(16, 4, pressCol, bottomShadow, pressCol, topLight);
        Sprite disabledSp = CreateBevelBoxSprite(16, 4, new Color32(42, 46, 56, 220), new Color32(68, 74, 88, 220), new Color32(42, 46, 56, 220), new Color32(24, 26, 32, 220));

        Image targetImg = btn.GetComponent<Image>();
        if (targetImg != null)
        {
            targetImg.sprite = normalSp;
            targetImg.type = Image.Type.Sliced;
            targetImg.color = Color.white;
        }

        btn.transition = Selectable.Transition.SpriteSwap;
        btn.spriteState = new SpriteState
        {
            highlightedSprite = hoverSp,
            pressedSprite = pressSp,
            selectedSprite = hoverSp,
            disabledSprite = disabledSp
        };

        TextMeshProUGUI tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null)
        {
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = style == PixelButtonStyle.GoldPrimary ? new Color32(36, 20, 4, 255) : TextCream;
            if (tmp.gameObject.activeInHierarchy && tmp.fontSharedMaterial != null)
            {
                try
                {
                    tmp.outlineWidth = style == PixelButtonStyle.GoldPrimary ? 0f : 0.18f;
                    tmp.outlineColor = new Color32(10, 12, 20, 255);
                }
                catch { }
            }
        }

        if (btn.GetComponent<PixelButtonFeedback>() == null)
            btn.gameObject.AddComponent<PixelButtonFeedback>();
    }

    private static Sprite CreateRadialGlowSprite()
    {
        int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        Color32[] px = new Color32[size * size];
        float center = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - center) / center;
                float dy = (y - center) / center;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(1f - dist);
                alpha = alpha * alpha;
                px[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        return ProtectSprite(tex, sp);
    }

    private static Sprite CreateOrnateFrameSprite()
    {
        int size = 24;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        Color32 outerDark = new Color32(10, 12, 20, 255);
        Color32 goldBright = new Color32(252, 204, 68, 255);
        Color32 goldMid = new Color32(198, 138, 34, 255);
        Color32 goldDark = new Color32(118, 74, 16, 255);
        Color32 innerFill = new Color32(20, 25, 38, 250);

        Color32[] px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int distEdge = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                bool isTopOrLeft = (y >= size - 4 || x <= 3);

                if (distEdge == 0)
                    px[y * size + x] = outerDark;
                else if (distEdge == 1)
                    px[y * size + x] = isTopOrLeft ? goldBright : goldDark;
                else if (distEdge == 2)
                    px[y * size + x] = goldMid;
                else if (distEdge == 3)
                    px[y * size + x] = outerDark;
                else
                    px[y * size + x] = innerFill;

                if ((x == 2 || x == size - 3) && (y == 2 || y == size - 3))
                    px[y * size + x] = new Color32(255, 242, 168, 255);
            }
        }

        tex.SetPixels32(px);
        tex.Apply();
        Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(6, 6, 6, 6));
        return ProtectSprite(tex, sp);
    }

    public static Sprite CreateBevelBoxSprite(int size, int border, Color32 fill, Color32 topLight, Color32 sideMid, Color32 bottomDark)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color32 outerLine = new Color32(10, 12, 18, 255);

        Color32[] px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (x == 0 || y == 0 || x == size - 1 || y == size - 1)
                    px[y * size + x] = outerLine;
                else if (y == size - 2)
                    px[y * size + x] = topLight;
                else if (y <= 2)
                    px[y * size + x] = bottomDark;
                else if (x == 1 || x == size - 2)
                    px[y * size + x] = sideMid;
                else
                    px[y * size + x] = fill;
            }
        }

        tex.SetPixels32(px);
        tex.Apply();
        Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        return ProtectSprite(tex, sp);
    }

    private static Sprite CreateSolidPixelBarSprite()
    {
        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color32[] px = new Color32[16];
        for (int i = 0; i < 16; i++)
            px[i] = (i >= 12) ? new Color32(255, 255, 255, 255) : new Color32(228, 228, 228, 255);
        tex.SetPixels32(px);
        tex.Apply();
        Sprite sp = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
        return ProtectSprite(tex, sp);
    }

    private static Sprite CreateSliderKnobSprite()
    {
        int size = 14;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color32[] px = new Color32[size * size];
        Color32 border = new Color32(12, 16, 26, 255);
        Color32 rim = new Color32(252, 204, 68, 255);
        Color32 core = new Color32(72, 212, 255, 255);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (x == 0 || y == 0 || x == size - 1 || y == size - 1)
                    px[y * size + x] = border;
                else if (x == 1 || y == 1 || x == size - 2 || y == size - 2)
                    px[y * size + x] = rim;
                else
                    px[y * size + x] = core;
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        return ProtectSprite(tex, sp);
    }

    private static Sprite CreateSpeakerSprite(bool muted)
    {
        string[] pattern = muted ? new[]
        {
            "................",
            "......##........",
            ".....###........",
            "..######........",
            "..######..#...#.",
            "..######...#.#..",
            "..######....#...",
            "..######...#.#..",
            "..######..#...#.",
            ".....###........",
            "......##........",
            "................",
            "................",
            "................",
            "................",
            "................"
        } : new[]
        {
            "................",
            "......##....#...",
            ".....###...#.#..",
            "..######..#..#..",
            "..######..#..#..",
            "..######..#..#..",
            "..######..#..#..",
            "..######..#..#..",
            "..######...#.#..",
            ".....###....#...",
            "......##........",
            "................",
            "................",
            "................",
            "................",
            "................"
        };

        Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color32[] px = new Color32[256];
        Color32 fg = muted ? new Color32(244, 92, 98, 255) : new Color32(246, 242, 228, 255);

        for (int y = 0; y < 16; y++)
        {
            string row = pattern[15 - y];
            for (int x = 0; x < 16; x++)
                px[y * 16 + x] = row[x] == '#' ? fg : new Color32(0, 0, 0, 0);
        }
        tex.SetPixels32(px);
        tex.Apply();
        Sprite sp = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f));
        return ProtectSprite(tex, sp);
    }

    private static Sprite CreateCloseCrossSprite()
    {
        int size = 12;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color32[] px = new Color32[size * size];
        Color32 white = new Color32(255, 245, 245, 255);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool diag = Mathf.Abs(x - y) <= 1 || Mathf.Abs((size - 1 - x) - y) <= 1;
                bool inBounds = x >= 2 && x <= size - 3 && y >= 2 && y <= size - 3;
                px[y * size + x] = (diag && inBounds) ? white : new Color32(0, 0, 0, 0);
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        return ProtectSprite(tex, sp);
    }

    private static Sprite CreateSparkleSprite()
    {
        int size = 8;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color32[] px = new Color32[size * size];
        Color32 c = new Color32(255, 240, 170, 255);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int dx = Mathf.Abs(x - 3);
                int dy = Mathf.Abs(y - 3);
                px[y * size + x] = (dx + dy <= 2) ? c : new Color32(0, 0, 0, 0);
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        return ProtectSprite(tex, sp);
    }
}

public class PixelButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public bool playClickSound = true;
    private Vector3 baseScale = Vector3.one;
    private Vector3 targetScale = Vector3.one;
    private Button cachedBtn;

    private void Awake()
    {
        cachedBtn = GetComponent<Button>();
    }

    private void OnEnable()
    {
        targetScale = baseScale;
        transform.localScale = baseScale;
    }

    private void Update()
    {
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * 22f);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (cachedBtn != null && !cachedBtn.interactable) return;
        targetScale = baseScale * 1.04f;
        AudioManager.Instance?.PlayButtonHover();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        targetScale = baseScale;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (cachedBtn != null && !cachedBtn.interactable) return;
        targetScale = baseScale * 0.95f;
        if (playClickSound)
            AudioManager.Instance?.PlayButtonClick();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        targetScale = baseScale * 1.02f;
    }
}

public class PixelPanelAnimator : MonoBehaviour
{
    private CanvasGroup canvasGroup;
    private float animProgress = 0f;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
    }

    private void OnEnable()
    {
        animProgress = 0f;
        transform.localScale = Vector3.one * 0.92f;
        if (canvasGroup != null) canvasGroup.alpha = 0f;
    }

    private void Update()
    {
        if (animProgress >= 1f) return;
        animProgress = Mathf.Clamp01(animProgress + Time.unscaledDeltaTime * 7.5f);
        float ease = 1f - Mathf.Pow(1f - animProgress, 3f);
        transform.localScale = Vector3.Lerp(Vector3.one * 0.92f, Vector3.one, ease);
        if (canvasGroup != null) canvasGroup.alpha = ease;
    }
}