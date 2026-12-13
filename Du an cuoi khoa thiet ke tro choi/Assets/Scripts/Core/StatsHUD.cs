using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class StatsHUD : MonoBehaviour
{
    public static StatsHUD Instance { get; private set; }

    [SerializeField] private TextMeshProUGUI hudText;

    [Header("1. Icon Vũ Khí theo cấp tiến hóa")]
    [SerializeField] private Sprite basicGunIcon;          // Súng Cơ Bản
    [SerializeField] private Sprite machineGunIcon;        // Súng Liên Thanh
    [SerializeField] private Sprite infinityCannonIcon;    // Đại Pháo Vô Cực

    [Header("2. Icon Nội Tại & Thẻ Arcana")]
    [SerializeField] private Sprite windShoesPassiveIcon;  // Nội tại: Giày Gió
    [SerializeField] private Sprite silverBarrelIcon;      // Nội tại: Nòng Súng Bạc
    [SerializeField] private Sprite twinBeamArcanaIcon;    // Thẻ Arcana: Song Tia Tối Thượng
    [SerializeField] private Sprite vampirismArcanaIcon;   // Thẻ Arcana: Huyết Khế
    [SerializeField] private Sprite swiftFootArcanaIcon;   // Thẻ Arcana: Thần Tốc
    [SerializeField] private Sprite rapidFireArcanaIcon;   // Thẻ Arcana: Liên Xạ
    [SerializeField] private Sprite fallbackItemIcon;      // Icon dự phòng chung

    private RectTransform hudRoot;
    private RectTransform topGearRow;
    private RectTransform bottomMainRow;
    private RectTransform chestSection;
    private RectTransform chestGrid;

    private TextMeshProUGUI dmgLabel;
    private TextMeshProUGUI aspdLabel;
    private TextMeshProUGUI spdLabel;

    private Image hudHpFill;
    private TextMeshProUGUI hudHpText;
    private TextMeshProUGUI hudGoldText;

    private string lastInventorySignature = "";
    private bool uiInitialized = false;
    private bool loadoutApplied = false;
    private static Sprite generatedFallbackBadge;

    private readonly Dictionary<string, int> committedChestCounts = new Dictionary<string, int>();

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (!loadoutApplied)
        {
            loadoutApplied = true;
            PlayerProgressStore.ApplyLoadoutToActivePlayer();
        }

        InitModularHUD();
    }

    public void CommitChestSnapshot()
    {
        committedChestCounts.Clear();
        if (ChestSystem.Instance != null && ChestSystem.Instance.collectedChestCounts != null)
        {
            foreach (var kv in ChestSystem.Instance.collectedChestCounts)
                committedChestCounts[kv.Key] = kv.Value;
        }
        lastInventorySignature = "";
    }

    private static Sprite GetGeneratedFallbackSprite()
    {
        if (generatedFallbackBadge != null) return generatedFallbackBadge;

        int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color[] pixels = new Color[size * size];
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Abs(x - center.x) + Mathf.Abs(y - center.y);
                pixels[y * size + x] = d <= 10f ? Color.white : Color.clear;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        generatedFallbackBadge = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        return generatedFallbackBadge;
    }

    private void InitModularHUD()
    {
        if (uiInitialized || hudText == null) return;
        uiInitialized = true;

        hudText.enabled = false;
        Transform parentCanvas = hudText.transform.parent;

        for (int i = parentCanvas.childCount - 1; i >= 0; i--)
        {
            Transform c = parentCanvas.GetChild(i);
            if (c.name == "ModularStatsHUD_Root" || c.name == "Bottom_StatBadges" ||
                c.name == "Bottom_IconInventory" || c.name == "StatsHud_Backdrop" ||
                c.name == "TopLeft_LevelFrame" || c.name == "TopLeft_HpFrame" ||
                c.name == "TopRight_TimeFrame" || c.name == "TopRight_PauseBtn" ||
                c.name == "TopRight_GoldFrame")
            {
                Destroy(c.gameObject);
            }
        }

        // ── CỤM HUD CẠNH DƯỚI (TRANG BỊ + CHỈ SỐ + VẬT PHẨM RƯƠNG) ──
        GameObject rootObj = new GameObject("ModularStatsHUD_Root", typeof(RectTransform));
        rootObj.transform.SetParent(parentCanvas, false);
        rootObj.transform.SetSiblingIndex(hudText.transform.GetSiblingIndex());

        hudRoot = rootObj.GetComponent<RectTransform>();
        hudRoot.anchorMin = new Vector2(0.5f, 0f);
        hudRoot.anchorMax = new Vector2(0.5f, 0f);
        hudRoot.pivot = new Vector2(0.5f, 0f);
        hudRoot.anchoredPosition = new Vector2(0f, 8f);
        hudRoot.sizeDelta = new Vector2(780f, 98f);

        // 1. HÀNG TRÊN (Y = 48): Vũ khí + Nội tại + Arcana (đã gộp theo số lượng x1..x4)
        GameObject topRowObj = new GameObject("Top_WeaponsAndPassives_Row", typeof(RectTransform));
        topRowObj.transform.SetParent(hudRoot, false);
        topGearRow = topRowObj.GetComponent<RectTransform>();
        topGearRow.anchorMin = new Vector2(0.5f, 0f);
        topGearRow.anchorMax = new Vector2(0.5f, 0f);
        topGearRow.pivot = new Vector2(0.5f, 0f);
        topGearRow.anchoredPosition = new Vector2(0f, 48f);
        topGearRow.sizeDelta = new Vector2(760f, 40f);

        HorizontalLayoutGroup topLayout = topRowObj.AddComponent<HorizontalLayoutGroup>();
        topLayout.childAlignment = TextAnchor.MiddleCenter;
        topLayout.spacing = 6f;
        topLayout.childControlWidth = false;
        topLayout.childControlHeight = false;
        topLayout.childForceExpandWidth = false;
        topLayout.childForceExpandHeight = false;

        // 2. HÀNG DƯỚI (Y = 4): [DMG | ASPD | SPD] + [Vật phẩm rương]
        GameObject bottomRowObj = new GameObject("Bottom_StatsAndChest_Row", typeof(RectTransform));
        bottomRowObj.transform.SetParent(hudRoot, false);
        bottomMainRow = bottomRowObj.GetComponent<RectTransform>();
        bottomMainRow.anchorMin = new Vector2(0.5f, 0f);
        bottomMainRow.anchorMax = new Vector2(0.5f, 0f);
        bottomMainRow.pivot = new Vector2(0.5f, 0f);
        bottomMainRow.anchoredPosition = new Vector2(0f, 4f);
        bottomMainRow.sizeDelta = new Vector2(760f, 40f);

        HorizontalLayoutGroup bottomLayout = bottomRowObj.AddComponent<HorizontalLayoutGroup>();
        bottomLayout.childAlignment = TextAnchor.LowerCenter;
        bottomLayout.spacing = 10f;
        bottomLayout.childControlWidth = false;
        bottomLayout.childControlHeight = false;
        bottomLayout.childForceExpandWidth = false;
        bottomLayout.childForceExpandHeight = false;

        GameObject statClusterObj = new GameObject("StatBadges_Cluster", typeof(RectTransform));
        statClusterObj.transform.SetParent(bottomMainRow, false);
        RectTransform statClusterRect = statClusterObj.GetComponent<RectTransform>();
        statClusterRect.sizeDelta = new Vector2(324f, 30f);

        HorizontalLayoutGroup statClusterLayout = statClusterObj.AddComponent<HorizontalLayoutGroup>();
        statClusterLayout.childAlignment = TextAnchor.MiddleCenter;
        statClusterLayout.spacing = 6f;
        statClusterLayout.childControlWidth = false;
        statClusterLayout.childControlHeight = false;

        dmgLabel = CreatePixelStatBadge(statClusterRect, "DMG:+0", 96f, new Color32(142, 32, 38, 250), new Color32(236, 98, 102, 255));
        aspdLabel = CreatePixelStatBadge(statClusterRect, "ASPD:x1.00", 114f, new Color32(146, 86, 16, 250), new Color32(250, 198, 58, 255));
        spdLabel = CreatePixelStatBadge(statClusterRect, "SPD:x1.00", 104f, new Color32(22, 104, 62, 250), new Color32(82, 224, 146, 255));

        GameObject chestSecObj = new GameObject("ChestItems_Cluster", typeof(RectTransform));
        chestSecObj.transform.SetParent(bottomMainRow, false);
        chestSection = chestSecObj.GetComponent<RectTransform>();
        chestSection.sizeDelta = new Vector2(260f, 36f);

        chestGrid = chestSection;
        GridLayoutGroup grid = chestSecObj.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(34f, 34f);
        grid.spacing = new Vector2(5f, 5f);
        grid.startCorner = GridLayoutGroup.Corner.LowerLeft;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.childAlignment = TextAnchor.LowerLeft;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 6;

        SetupTopCornersHUD(parentCanvas);
    }

    private void SetupTopCornersHUD(Transform parentCanvas)
    {
        Transform levelTf = parentCanvas.Find("LevelText");
        Transform timerTf = parentCanvas.Find("TimerText");
        Transform expBgTf = parentCanvas.Find("ExpBar_BG");
        if (expBgTf == null) expBgTf = parentCanvas.Find("ExpBar_Back");   // tên thật trong prefab GameRoot

        float leftWidth = 190f;
        float topMargin = -24f;   // chừa chỗ cho thanh kinh nghiệm chạy ngang mép trên (kiểu Vampire Survivors)

        // Thanh kinh nghiệm: dải ngang suốt mép trên màn hình, không bị khung máu đè lên
        if (expBgTf != null && expBgTf.TryGetComponent(out RectTransform topExp))
        {
            topExp.SetParent(parentCanvas, false);
            topExp.SetAsLastSibling();
            topExp.anchorMin = new Vector2(0f, 1f);
            topExp.anchorMax = new Vector2(1f, 1f);
            topExp.pivot = new Vector2(0.5f, 1f);
            topExp.anchoredPosition = new Vector2(0f, -4f);
            topExp.sizeDelta = new Vector2(-24f, 14f);
            if (topExp.TryGetComponent(out Image tBg))
            {
                tBg.sprite = PixelArtUITheme.BarFrameSprite;
                tBg.type = Image.Type.Sliced;
                tBg.color = Color.white;
            }
            Outline o = topExp.GetComponent<Outline>();
            if (o != null) Destroy(o);
            Transform tFill = topExp.Find("ExpBar_Fill");
            if (tFill != null && tFill.TryGetComponent(out Image tFillImg))
            {
                // ảnh trơn: sprite bar_fill có viền tối ở mép, khi kéo dài cả màn hình thành một mảng tối lớn ở đầu thanh
                tFillImg.sprite = null;
                tFillImg.color = new Color32(52, 208, 255, 255);
                tFillImg.type = Image.Type.Filled;
                tFillImg.fillMethod = Image.FillMethod.Horizontal;
                if (tFill.TryGetComponent(out RectTransform fr))
                {
                    fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one;
                    fr.offsetMin = new Vector2(3f, 3f); fr.offsetMax = new Vector2(-3f, -3f);
                }
            }
            expBgTf = null;   // đã xử lý, không dời xuống dưới khung cấp nữa
        }
        float sideMargin = 16f;

        GameObject hpFrame = CreatePixelFrame(parentCanvas, "TopLeft_HpFrame",
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(sideMargin, topMargin), new Vector2(leftWidth, 24f), false);

        GameObject hpFillObj = new GameObject("HudHpFill", typeof(RectTransform));
        hpFillObj.transform.SetParent(hpFrame.transform, false);
        RectTransform hfRt = hpFillObj.GetComponent<RectTransform>();
        hfRt.anchorMin = Vector2.zero;
        hfRt.anchorMax = Vector2.one;
        hfRt.offsetMin = new Vector2(3f, 3f);
        hfRt.offsetMax = new Vector2(-3f, -3f);
        hudHpFill = hpFillObj.AddComponent<Image>();
        hudHpFill.sprite = PixelArtUITheme.BarFillSprite;
        hudHpFill.type = Image.Type.Filled;
        hudHpFill.fillMethod = Image.FillMethod.Horizontal;
        hudHpFill.color = new Color32(214, 44, 52, 255);

        GameObject hpTxtObj = new GameObject("HudHpText", typeof(RectTransform));
        hpTxtObj.transform.SetParent(hpFrame.transform, false);
        RectTransform htRt = hpTxtObj.GetComponent<RectTransform>();
        htRt.anchorMin = Vector2.zero;
        htRt.anchorMax = Vector2.one;
        htRt.offsetMin = Vector2.zero;
        htRt.offsetMax = Vector2.zero;
        hudHpText = hpTxtObj.AddComponent<TextMeshProUGUI>();
        hudHpText.text = "HP 100/100";
        if (PlayerHealth.Instance != null) PlayerHealth.Instance.HideLegacyHealthBar();
        hudHpText.fontSize = 13f;
        hudHpText.fontStyle = FontStyles.Bold;
        hudHpText.color = PixelArtUITheme.TextCream;
        hudHpText.alignment = TextAlignmentOptions.Center;
        hudHpText.outlineWidth = 0.25f;
        hudHpText.outlineColor = Color.black;

        if (levelTf != null && levelTf.TryGetComponent(out TextMeshProUGUI lvTmp))
        {
            GameObject lvFrame = CreatePixelFrame(parentCanvas, "TopLeft_LevelFrame",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(sideMargin, topMargin - 28f), new Vector2(leftWidth, 34f), true);

            lvTmp.transform.SetParent(lvFrame.transform, false);
            RectTransform lvRect = lvTmp.rectTransform;
            lvRect.anchorMin = Vector2.zero;
            lvRect.anchorMax = Vector2.one;
            lvRect.offsetMin = new Vector2(6f, 2f);
            lvRect.offsetMax = new Vector2(-6f, -2f);
            lvTmp.alignment = TextAlignmentOptions.Center;
            lvTmp.fontSize = 19f;
            lvTmp.fontStyle = FontStyles.Bold;
            lvTmp.color = PixelArtUITheme.GoldHighlight;
            lvTmp.outlineWidth = 0.24f;
            lvTmp.outlineColor = Color.black;

            if (expBgTf != null && expBgTf.TryGetComponent(out RectTransform expRect))
            {
                expRect.SetParent(parentCanvas, false);
                expRect.SetSiblingIndex(lvFrame.transform.GetSiblingIndex() + 1);
                expRect.anchorMin = new Vector2(0f, 1f);
                expRect.anchorMax = new Vector2(0f, 1f);
                expRect.pivot = new Vector2(0f, 1f);
                expRect.anchoredPosition = new Vector2(sideMargin, topMargin - 65f);
                expRect.sizeDelta = new Vector2(leftWidth, 12f);

                if (expRect.TryGetComponent(out Image bgImg))
                {
                    bgImg.sprite = PixelArtUITheme.BarFrameSprite;
                    bgImg.type = Image.Type.Sliced;
                    bgImg.color = Color.white;
                }

                Outline oldOut = expRect.GetComponent<Outline>();
                if (oldOut != null) Destroy(oldOut);

                Transform fillTf = expRect.Find("ExpBar_Fill");
                if (fillTf != null && fillTf.TryGetComponent(out Image fillImg))
                {
                    fillImg.sprite = PixelArtUITheme.BarFillSprite;
                    fillImg.color = new Color32(52, 208, 255, 255);
                }
            }
        }

        GameObject pauseBtnObj = new GameObject("TopRight_PauseBtn", typeof(RectTransform));
        pauseBtnObj.transform.SetParent(parentCanvas, false);
        pauseBtnObj.transform.SetSiblingIndex(hudRoot.GetSiblingIndex());
        RectTransform pRt = pauseBtnObj.GetComponent<RectTransform>();
        pRt.anchorMin = new Vector2(1f, 1f);
        pRt.anchorMax = new Vector2(1f, 1f);
        pRt.pivot = new Vector2(1f, 1f);
        pRt.anchoredPosition = new Vector2(-sideMargin, topMargin);
        pRt.sizeDelta = new Vector2(44f, 44f);

        pauseBtnObj.AddComponent<Image>();
        Button pauseBtn = pauseBtnObj.AddComponent<Button>();
        GameObject pauseLblObj = new GameObject("Glyph", typeof(RectTransform));
        pauseLblObj.transform.SetParent(pauseBtnObj.transform, false);
        pauseLblObj.GetComponent<RectTransform>().sizeDelta = new Vector2(44f, 44f);
        TextMeshProUGUI pTmp = pauseLblObj.AddComponent<TextMeshProUGUI>();
        pTmp.text = "II";
        pTmp.alignment = TextAlignmentOptions.Center;
        PixelArtUITheme.ApplyPixelButton(pauseBtn, PixelButtonStyle.SlateNeutral, 20f);
        pauseBtn.onClick.AddListener(() =>
        {
            if (PauseMenuController.Instance != null)
                PauseMenuController.Instance.OpenPauseMenu();
        });

        if (timerTf != null && timerTf.TryGetComponent(out TextMeshProUGUI timerTmp))
        {
            GameObject timeFrame = CreatePixelFrame(parentCanvas, "TopRight_TimeFrame",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-sideMargin - 50f, topMargin), new Vector2(132f, 44f), false);

            timerTmp.transform.SetParent(timeFrame.transform, false);
            RectTransform tRect = timerTmp.rectTransform;
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = new Vector2(6f, 2f);
            tRect.offsetMax = new Vector2(-6f, -2f);
            timerTmp.alignment = TextAlignmentOptions.Center;
            timerTmp.fontSize = 21f;
            timerTmp.fontStyle = FontStyles.Bold;
            timerTmp.color = PixelArtUITheme.TextCream;
            timerTmp.outlineWidth = 0.24f;
            timerTmp.outlineColor = Color.black;
        }

        GameObject goldFrame = CreatePixelFrame(parentCanvas, "TopRight_GoldFrame",
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-sideMargin, topMargin - 48f), new Vector2(182f, 26f), false);

        GameObject gTxtObj = new GameObject("HudGoldText", typeof(RectTransform));
        gTxtObj.transform.SetParent(goldFrame.transform, false);
        RectTransform gRt = gTxtObj.GetComponent<RectTransform>();
        gRt.anchorMin = Vector2.zero;
        gRt.anchorMax = Vector2.one;
        gRt.offsetMin = new Vector2(6f, 0f);
        gRt.offsetMax = new Vector2(-6f, 0f);
        hudGoldText = gTxtObj.AddComponent<TextMeshProUGUI>();
        hudGoldText.text = $"GOLD: {PlayerProgressStore.Gold:N0}";
        hudGoldText.fontSize = 13.5f;
        hudGoldText.fontStyle = FontStyles.Bold;
        hudGoldText.color = PixelArtUITheme.GoldHighlight;
        hudGoldText.alignment = TextAlignmentOptions.Center;
        hudGoldText.outlineWidth = 0.22f;
        hudGoldText.outlineColor = Color.black;
    }

    private GameObject CreatePixelFrame(Transform parent, string objName, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size, bool isGoldFrame)
    {
        GameObject frame = new GameObject(objName, typeof(RectTransform));
        frame.transform.SetParent(parent, false);
        frame.transform.SetSiblingIndex(hudRoot.GetSiblingIndex());

        RectTransform rt = frame.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        Image img = frame.AddComponent<Image>();
        PixelArtUITheme.ApplyPanelFrame(img, isGoldFrame);
        return frame;
    }

    private TextMeshProUGUI CreatePixelStatBadge(RectTransform parent, string initialText, float width, Color32 fillCol, Color32 borderCol)
    {
        GameObject pill = new GameObject("Badge", typeof(RectTransform));
        pill.transform.SetParent(parent, false);
        pill.GetComponent<RectTransform>().sizeDelta = new Vector2(width, 28f);

        Image bg = pill.AddComponent<Image>();
        bg.sprite = PixelArtUITheme.CreateBevelBoxSprite(12, 3, fillCol, borderCol, borderCol, new Color32(12, 14, 22, 255));
        bg.type = Image.Type.Sliced;

        GameObject txtObj = new GameObject("Text", typeof(RectTransform));
        txtObj.transform.SetParent(pill.transform, false);
        RectTransform txtRect = txtObj.GetComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = new Vector2(4f, 1f);
        txtRect.offsetMax = new Vector2(-4f, -1f);

        TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
        tmp.text = initialText;
        tmp.fontSize = 13.5f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = PixelArtUITheme.TextCream;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.outlineWidth = 0.24f;
        tmp.outlineColor = Color.black;
        return tmp;
    }

    private int lastHpShown = -1, lastMaxHpShown = -1;
    private int lastGoldShown = int.MinValue;
    private float lastDmg = float.NaN, lastAspd = float.NaN, lastSpd = float.NaN;
    private float statTextTimer, sigTimer;

    private void Update()
    {
        if (!uiInitialized) InitModularHUD();
        if (hudRoot == null) return;

        if (PlayerHealth.Instance != null && hudHpFill != null && hudHpText != null)
        {
            float cur = Mathf.Max(0f, PlayerHealth.Instance.CurrentHp);
            float max = Mathf.Max(1f, PlayerHealth.Instance.MaxHp);
            hudHpFill.fillAmount = Mathf.Clamp01(cur / max);
            // chỉ dựng lại chuỗi khi số thay đổi (trước đây tạo chuỗi mới + dựng lại chữ mỗi khung hình)
            int ci = Mathf.CeilToInt(cur), mi = Mathf.CeilToInt(max);
            if (ci != lastHpShown || mi != lastMaxHpShown)
            {
                lastHpShown = ci; lastMaxHpShown = mi;
                hudHpText.text = $"HP {ci}/{mi}";
            }
        }

        if (hudGoldText != null && PlayerProgressStore.Gold != lastGoldShown)
        {
            lastGoldShown = PlayerProgressStore.Gold;
            hudGoldText.text = $"GOLD: {lastGoldShown:N0}";
        }

        statTextTimer -= Time.unscaledDeltaTime;
        if (PlayerStats.Instance != null && statTextTimer <= 0f)
        {
            statTextTimer = 0.25f;
            PlayerStats ps = PlayerStats.Instance;
            if (ps.bonusDamage != lastDmg || ps.fireRateMultiplier != lastAspd || ps.moveSpeedMultiplier != lastSpd)
            {
                lastDmg = ps.bonusDamage; lastAspd = ps.fireRateMultiplier; lastSpd = ps.moveSpeedMultiplier;
                if (dmgLabel != null) dmgLabel.text = $"DMG:+{lastDmg:F0}";
                if (aspdLabel != null) aspdLabel.text = $"ASPD:x{lastAspd:F2}";
                if (spdLabel != null) spdLabel.text = $"SPD:x{lastSpd:F2}";
            }
        }

        // so chữ ký túi đồ 4 lần/giây thay vì mỗi khung hình
        sigTimer -= Time.unscaledDeltaTime;
        if (sigTimer > 0f) return;
        sigTimer = 0.25f;
        string sig = BuildInventorySignature();
        if (sig != lastInventorySignature)
        {
            lastInventorySignature = sig;
            RebuildAllIcons();
        }
    }

    private string BuildInventorySignature()
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        if (WeaponManager.Instance != null)
        {
            if (WeaponManager.Instance.equippedWeapons != null)
            {
                for (int i = 0; i < WeaponManager.Instance.equippedWeapons.Count; i++)
                {
                    var w = WeaponManager.Instance.equippedWeapons[i];
                    if (w == null || w.data == null) continue;
                    string wName = w.data.weaponName ?? w.data.name ?? "";
                    sb.Append("W:").Append(wName).Append(':').Append(w.currentLevel).Append(';');
                }
            }

            if (WeaponManager.Instance.equippedPassives != null)
            {
                for (int i = 0; i < WeaponManager.Instance.equippedPassives.Count; i++)
                {
                    var p = WeaponManager.Instance.equippedPassives[i];
                    if (p == null || p.data == null) continue;
                    string pName = p.data.passiveName ?? p.data.name ?? "";
                    sb.Append("P:").Append(pName).Append(':').Append(p.currentLevel).Append(';');
                }
            }

            if (WeaponManager.Instance.activeArcanas != null)
            {
                for (int i = 0; i < WeaponManager.Instance.activeArcanas.Count; i++)
                {
                    var a = WeaponManager.Instance.activeArcanas[i];
                    if (a == null) continue;
                    string aName = a.arcanaName ?? a.name ?? "";
                    sb.Append("A:").Append(aName).Append(';');
                }
            }
        }

        foreach (var kv in committedChestCounts)
            sb.Append("C:").Append(kv.Key).Append('=').Append(kv.Value).Append(';');

        return sb.ToString();
    }

    private void RebuildAllIcons()
    {
        if (topGearRow != null)
        {
            for (int i = topGearRow.childCount - 1; i >= 0; i--)
                Destroy(topGearRow.GetChild(i).gameObject);

            if (WeaponManager.Instance != null)
            {
                if (WeaponManager.Instance.equippedWeapons != null)
                {
                    foreach (var w in WeaponManager.Instance.equippedWeapons)
                    {
                        if (w == null || w.data == null) continue;
                        string wName = (w.data.weaponName ?? w.data.name ?? "").ToLower();
                        // Icon pixel art theo weaponId (Resources/Sprites/Weapons/<weaponId>.png)
                        Sprite icon = ArtLookup.Try("Weapons", w.data.weaponId);

                        if (icon != null) { }
                        else if ((wName.Contains("vô cực") || wName.Contains("đại pháo") || wName.Contains("đại bác") || wName.Contains("infinity")) && infinityCannonIcon != null)
                            icon = infinityCannonIcon;
                        else if ((wName.Contains("liên thanh") || wName.Contains("machine")) && machineGunIcon != null)
                            icon = machineGunIcon;
                        else
                            icon = ExtractSprite(w.data) ?? basicGunIcon ?? GetGeneratedFallbackSprite();

                        Color frameCol = (wName.Contains("vô cực") || wName.Contains("đại pháo") || wName.Contains("đại bác"))
                            ? new Color32(255, 76, 76, 255)
                            : wName.Contains("liên thanh")
                                ? new Color32(204, 96, 255, 255)
                                : PixelArtUITheme.GoldHighlight;

                        CreateIconSlot(topGearRow, icon, frameCol, $"Lv.{w.currentLevel}", 38f, "");
                    }
                }

                if (WeaponManager.Instance.equippedPassives != null)
                {
                    foreach (var p in WeaponManager.Instance.equippedPassives)
                    {
                        if (p == null || p.data == null) continue;
                        string pName = p.data.passiveName ?? p.data.name ?? "Nội Tại";
                        string lowerP = pName.ToLower();
                        Sprite icon = null;

                        if ((lowerP.Contains("giày") || lowerP.Contains("gió") || lowerP.Contains("wind")) && windShoesPassiveIcon != null)
                            icon = windShoesPassiveIcon;
                        else if ((lowerP.Contains("nòng") || lowerP.Contains("bạc") || lowerP.Contains("barrel")) && silverBarrelIcon != null)
                            icon = silverBarrelIcon;
                        else
                            icon = ExtractSprite(p.data) ?? FindItemIconByName(pName) ?? fallbackItemIcon;

                        if (icon != null)
                        {
                            CreateIconSlot(topGearRow, icon, new Color32(58, 208, 252, 255), $"Lv.{p.currentLevel}", 38f, "");
                        }
                        else
                        {
                            string abbr = GetInitials(pName);
                            CreateIconSlot(topGearRow, GetGeneratedFallbackSprite(), new Color32(58, 208, 252, 255), $"Lv.{p.currentLevel}", 38f, abbr, new Color(0.22f, 0.82f, 0.98f, 0.35f));
                        }
                    }
                }

                // Gộp các thẻ Arcana trùng loại thành 1 ô duy nhất kèm số lượng (x1, x2, x3, x4)
                if (WeaponManager.Instance.activeArcanas != null && WeaponManager.Instance.activeArcanas.Count > 0)
                {
                    Dictionary<string, (ArcanaData data, int count)> groupedArcanas = new Dictionary<string, (ArcanaData, int)>();
                    foreach (var a in WeaponManager.Instance.activeArcanas)
                    {
                        if (a == null) continue;
                        string key = !string.IsNullOrEmpty(a.arcanaName) ? a.arcanaName : a.effectType.ToString();
                        if (groupedArcanas.TryGetValue(key, out var existing))
                            groupedArcanas[key] = (existing.data, existing.count + 1);
                        else
                            groupedArcanas[key] = (a, 1);
                    }

                    foreach (var kv in groupedArcanas)
                    {
                        ArcanaData a = kv.Value.data;
                        int stackCount = kv.Value.count;
                        string aName = a.arcanaName != null ? a.arcanaName : "Arcana";
                        Sprite icon = ResolveArcanaIcon(a);
                        string abbr = GetInitials(aName);

                        CreateIconSlot(topGearRow, icon ?? GetGeneratedFallbackSprite(), new Color32(198, 96, 252, 255),
                            $"x{stackCount}", 38f,
                            icon == null ? abbr : "",
                            icon == null ? new Color(0.78f, 0.38f, 0.98f, 0.4f) : (Color?)null);
                    }
                }
            }
        }

        // 2. HÀNG DƯỚI (BÊN PHẢI): Vật phẩm kho báu
        if (chestSection != null && chestGrid != null)
        {
            for (int i = chestGrid.childCount - 1; i >= 0; i--)
                Destroy(chestGrid.GetChild(i).gameObject);

            int itemCount = committedChestCounts.Count;
            chestSection.gameObject.SetActive(itemCount > 0);

            if (itemCount > 0)
            {
                int cols = Mathf.Min(itemCount, 6);
                int rows = Mathf.CeilToInt(itemCount / 6f);
                float gridW = cols * 34f + Mathf.Max(0, cols - 1) * 5f;
                float gridH = rows * 34f + Mathf.Max(0, rows - 1) * 5f;
                chestSection.sizeDelta = new Vector2(gridW, gridH);

                FieldInfo rewardsField = typeof(ChestSystem).GetField("possibleRewards", BindingFlags.NonPublic | BindingFlags.Instance);
                List<ChestReward> rewardDefs = (rewardsField != null && ChestSystem.Instance != null)
                    ? rewardsField.GetValue(ChestSystem.Instance) as List<ChestReward>
                    : null;

                foreach (var kv in committedChestCounts)
                {
                    if (string.IsNullOrEmpty(kv.Key)) continue;
                    string cleanName = Regex.Replace(kv.Key, "<.*?>", string.Empty).Trim();
                    Sprite matchedIcon = fallbackItemIcon ?? basicGunIcon ?? GetGeneratedFallbackSprite();
                    Color rarityColor = PixelArtUITheme.GoldHighlight;

                    if (rewardDefs != null)
                    {
                        foreach (var def in rewardDefs)
                        {
                            if (def == null || string.IsNullOrEmpty(def.itemName)) continue;
                            if (cleanName.Contains(def.itemName))
                            {
                                if (def.itemIcon != null) matchedIcon = def.itemIcon;
                                rarityColor = def.rarity == ItemRarity.Legendary ? new Color32(252, 208, 46, 255)
                                            : def.rarity == ItemRarity.Epic ? new Color32(192, 92, 252, 255)
                                            : def.rarity == ItemRarity.Rare ? new Color32(56, 166, 255, 255)
                                            : new Color32(216, 216, 224, 255);
                                break;
                            }
                        }
                    }

                    CreateIconSlot(chestGrid, matchedIcon, rarityColor, $"x{kv.Value}", 34f, "");
                }
            }
        }

        if (bottomMainRow != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(bottomMainRow);
    }

    public Sprite ResolveArcanaIcon(ArcanaData a)
    {
        if (a == null) return fallbackItemIcon;
        // Ưu tiên icon pixel art riêng của Arcana (Resources/Sprites/Arcana/<arcanaId>.png)
        Sprite art = ArtLookup.Try("Arcana", a.arcanaId);
        if (art != null) return art;
        if (a.icon != null) return a.icon;

        string lowerA = (a.arcanaName ?? "").ToLowerInvariant();
        if ((lowerA.Contains("song tia") || a.effectType == ArcanaEffectType.DoubleProjectile) && twinBeamArcanaIcon != null)
            return twinBeamArcanaIcon;
        if ((lowerA.Contains("huyết") || lowerA.Contains("huyet") || a.effectType == ArcanaEffectType.VampirismCrit) && vampirismArcanaIcon != null)
            return vampirismArcanaIcon;
        if ((lowerA.Contains("thần tốc") || lowerA.Contains("than toc") || a.effectType == ArcanaEffectType.SwiftFoot) && swiftFootArcanaIcon != null)
            return swiftFootArcanaIcon;
        if ((lowerA.Contains("liên xạ") || lowerA.Contains("lien xa") || a.effectType == ArcanaEffectType.RapidFire) && rapidFireArcanaIcon != null)
            return rapidFireArcanaIcon;

        Sprite cached = PlayerProgressStore.GetCachedArcanaIcon(a.arcanaId);
        if (cached != null) return cached;

        string code = a.effectType == ArcanaEffectType.DoubleProjectile ? "A1" :
                      a.effectType == ArcanaEffectType.VampirismCrit ? "A2" :
                      a.effectType == ArcanaEffectType.SwiftFoot ? "A3" :
                      a.effectType == ArcanaEffectType.RapidFire ? "A4" : "";
        if (!string.IsNullOrEmpty(code))
        {
            cached = PlayerProgressStore.GetCachedArcanaIcon(code);
            if (cached != null) return cached;
        }

        return ExtractSprite(a) ?? fallbackItemIcon;
    }

    private string GetInitials(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "NT";
        string[] words = name.Trim().Split(' ');
        if (words.Length >= 2)
            return $"{char.ToUpper(words[0][0])}{char.ToUpper(words[1][0])}";
        return name.Substring(0, Mathf.Min(2, name.Length)).ToUpper();
    }

    private Sprite FindItemIconByName(string itemName)
    {
        if (ChestSystem.Instance == null || string.IsNullOrEmpty(itemName)) return null;
        FieldInfo rewardsField = typeof(ChestSystem).GetField("possibleRewards", BindingFlags.NonPublic | BindingFlags.Instance);
        if (rewardsField?.GetValue(ChestSystem.Instance) is List<ChestReward> rewardDefs)
        {
            foreach (var def in rewardDefs)
            {
                if (def == null || string.IsNullOrEmpty(def.itemName)) continue;
                if (def.itemIcon != null && (def.itemName.Contains(itemName) || itemName.Contains(def.itemName)))
                    return def.itemIcon;
            }
        }
        return null;
    }

    private void CreateIconSlot(RectTransform parent, Sprite sprite, Color borderColor, string badgeText, float size, string centerAbbr, Color? tintColor = null)
    {
        GameObject slot = new GameObject("Slot", typeof(RectTransform));
        slot.transform.SetParent(parent, false);
        slot.GetComponent<RectTransform>().sizeDelta = new Vector2(size, size);

        Image slotImg = slot.AddComponent<Image>();
        slotImg.sprite = PixelArtUITheme.SlotFrameSprite;
        slotImg.type = Image.Type.Sliced;

        Outline outline = slot.AddComponent<Outline>();
        outline.effectColor = borderColor;
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        if (sprite != null)
        {
            GameObject imgObj = new GameObject("Icon", typeof(RectTransform));
            imgObj.transform.SetParent(slot.transform, false);
            RectTransform imgRect = imgObj.GetComponent<RectTransform>();
            imgRect.anchorMin = new Vector2(0.14f, 0.14f);
            imgRect.anchorMax = new Vector2(0.86f, 0.86f);
            imgRect.offsetMin = Vector2.zero;
            imgRect.offsetMax = Vector2.zero;

            Image img = imgObj.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            if (tintColor.HasValue) img.color = tintColor.Value;
        }

        if (!string.IsNullOrEmpty(centerAbbr))
        {
            GameObject abbrObj = new GameObject("CenterAbbr", typeof(RectTransform));
            abbrObj.transform.SetParent(slot.transform, false);
            RectTransform aRect = abbrObj.GetComponent<RectTransform>();
            aRect.anchorMin = Vector2.zero;
            aRect.anchorMax = Vector2.one;
            aRect.offsetMin = new Vector2(2f, 4f);
            aRect.offsetMax = new Vector2(-2f, -2f);

            TextMeshProUGUI aTmp = abbrObj.AddComponent<TextMeshProUGUI>();
            aTmp.text = centerAbbr;
            aTmp.fontSize = 13f;
            aTmp.fontStyle = FontStyles.Bold;
            aTmp.color = PixelArtUITheme.TextCream;
            aTmp.alignment = TextAlignmentOptions.Center;
            UIKit.SetFont(aTmp, UIKit.TitleFont);
            if (aTmp.font != null && aTmp.fontSharedMaterial != null) aTmp.outlineWidth = 0.22f;
            aTmp.outlineColor = Color.black;
        }

        if (!string.IsNullOrEmpty(badgeText))
        {
            GameObject txtObj = new GameObject("BadgeText", typeof(RectTransform));
            txtObj.transform.SetParent(slot.transform, false);
            RectTransform tRect = txtObj.GetComponent<RectTransform>();
            tRect.anchorMin = new Vector2(0.05f, 0f);
            tRect.anchorMax = new Vector2(1f, 0.48f);
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            tmp.text = badgeText;
            tmp.fontSize = 11f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = PixelArtUITheme.GoldHighlight;
            tmp.alignment = TextAlignmentOptions.BottomRight;
            UIKit.SetFont(tmp, UIKit.TitleFont);
            if (tmp.font != null && tmp.fontSharedMaterial != null) tmp.outlineWidth = 0.26f;
            tmp.outlineColor = Color.black;
        }
    }

    private Sprite ExtractSprite(object dataObj)
    {
        if (dataObj == null) return null;
        foreach (FieldInfo f in dataObj.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
        {
            if (f.FieldType == typeof(Sprite))
            {
                Sprite sp = f.GetValue(dataObj) as Sprite;
                if (sp != null) return sp;
            }
        }
        return null;
    }

    public Sprite ResolveItemIcon(string rawName)
    {
        string lower = (rawName ?? "").ToLowerInvariant();
        if (LevelSystem.Instance != null)
        {
            if ((lower.Contains("sát thương") || lower.Contains("sat thuong") || lower.Contains("damage")) && LevelSystem.Instance.BonusDamageIcon != null)
                return LevelSystem.Instance.BonusDamageIcon;
            if ((lower.Contains("tốc độ bắn") || lower.Contains("toc do ban") || lower.Contains("fire rate")) && LevelSystem.Instance.BonusFireRateIcon != null)
                return LevelSystem.Instance.BonusFireRateIcon;
            if ((lower.Contains("hồi phục") || lower.Contains("hoi phuc") || lower.Contains("máu") || lower.Contains("heal")) && LevelSystem.Instance.BonusHealIcon != null)
                return LevelSystem.Instance.BonusHealIcon;
        }
        if ((lower.Contains("nòng") || lower.Contains("bạc") || lower.Contains("barrel")) && silverBarrelIcon != null)
            return silverBarrelIcon;
        if ((lower.Contains("giày") || lower.Contains("gió") || lower.Contains("wind")) && windShoesPassiveIcon != null)
            return windShoesPassiveIcon;

        if (lower.Contains("song tia") || lower.Contains("twin"))
            return twinBeamArcanaIcon ?? PlayerProgressStore.GetCachedArcanaIcon("A1") ?? fallbackItemIcon;
        if (lower.Contains("huyết") || lower.Contains("huyet"))
            return vampirismArcanaIcon ?? PlayerProgressStore.GetCachedArcanaIcon("A2") ?? fallbackItemIcon;
        if (lower.Contains("thần tốc") || lower.Contains("than toc"))
            return swiftFootArcanaIcon ?? PlayerProgressStore.GetCachedArcanaIcon("A3") ?? fallbackItemIcon;
        if (lower.Contains("liên xa") || lower.Contains("lien xa"))
            return rapidFireArcanaIcon ?? PlayerProgressStore.GetCachedArcanaIcon("A4") ?? fallbackItemIcon;

        if ((lower.Contains("vô cực") || lower.Contains("đại pháo") || lower.Contains("đại bác") || lower.Contains("infinity")) && infinityCannonIcon != null)
            return infinityCannonIcon;
        if ((lower.Contains("liên thanh") || lower.Contains("machine")) && machineGunIcon != null)
            return machineGunIcon;
        if ((lower.Contains("súng") || lower.Contains("sungcoban") || lower.Contains("gun")) && basicGunIcon != null)
            return basicGunIcon;

        return FindItemIconByName(rawName) ?? fallbackItemIcon ?? basicGunIcon ?? GetGeneratedFallbackSprite();
    }
}