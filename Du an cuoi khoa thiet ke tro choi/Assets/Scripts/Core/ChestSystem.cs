using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum ItemRarity { Common, Rare, Epic, Legendary }

[System.Serializable]
public class ChestReward
{
    public string itemName;
    public Sprite itemIcon;
    public ItemRarity rarity;
    public UpgradeType upgradeEffect;

    [Tooltip("Giá trị cộng chỉ số riêng cho vật phẩm này (để 0 nếu dùng mức mặc định; nhập 15 cho Thần Kiếm để cộng +15 DMG)")]
    public float statBonusValue = 0f;

    [Tooltip("Trọng số tỷ lệ rớt (càng cao càng dễ trúng, mặc định 10)")]
    public float dropWeight = 10f;
}

public class ChestSystem : MonoBehaviour
{
    public static ChestSystem Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private GameObject chestPanel;
    [SerializeField] private TextMeshProUGUI rouletteText;
    [SerializeField] private TextMeshProUGUI resultSummaryText;
    [SerializeField] private Button closeChestButton;

    [Header("Visual Icon Settings (Kéo ảnh vũ khí tiến hóa vào đây)")]
    [SerializeField] private Sprite defaultItemIcon;
    [SerializeField] private Sprite machineGunEvolvedIcon;
    [SerializeField] private Sprite infinityCannonEvolvedIcon;

    [Header("Arcana Deck Settings (Gán ảnh & chỉ số bộ thẻ Arcana tại đây)")]
    [Tooltip("Tỷ lệ rương mở ra kèm theo Rương Arcana đặc biệt để mở khóa thẻ mới")]
    [Range(0f, 1f)][SerializeField] private float arcanaChestChance = 0.35f;
    [SerializeField] private List<ArcanaCardConfig> arcanaDeck = new List<ArcanaCardConfig>();

    [Header("Tốc độ quay băng chuyền")]
    [SerializeField] private float spinDuration = 3.4f;
    [SerializeField] private float teasePauseTime = 0.75f;

    [Header("Reward Pool")]
    [SerializeField] private List<ChestReward> possibleRewards;
    public List<string> collectedChestItems = new List<string>();
    [System.NonSerialized] public Dictionary<string, int> collectedChestCounts = new Dictionary<string, int>();

    private RectTransform slotWindow;
    private Image windowBorder;
    private RectTransform reelContainer;
    private RectTransform multiItemRow;
    private GameObject sunburstRaysObj;
    private bool visualBuilt = false;
    private bool isChestInProgress = false;

    private const float CARD_SIZE = 110f;
    private const float CARD_SPACING = 16f;
    private const float STEP_WIDTH = CARD_SIZE + CARD_SPACING;

    private void OnValidate()
    {
        EnsureDefaultArcanaDeck();
        PlayerProgressStore.SyncArcanaDeckFromChestSystem(arcanaDeck);
    }

    private void Awake()
    {
        Instance = this;
        EnsureDefaultArcanaDeck();
        PlayerProgressStore.SyncArcanaDeckFromChestSystem(arcanaDeck);
    }

    private void OnEnable()
    {
        isChestInProgress = false;
        if (sunburstRaysObj != null) Destroy(sunburstRaysObj);
        if (chestPanel != null) chestPanel.SetActive(false);
    }

    private void Start()
    {
        if (chestPanel != null)
        {
            chestPanel.SetActive(true); // TMP chỉ khởi tạo đủ khi object đang active
            BuildConveyorSlotUI();
            chestPanel.SetActive(false);
        }
        if (closeChestButton != null)
        {
            closeChestButton.onClick.RemoveAllListeners();
            closeChestButton.onClick.AddListener(CloseChestUI);
            PixelArtUITheme.ApplyPixelButton(closeChestButton, PixelButtonStyle.GoldPrimary, 20f);
        }
    }

    private void EnsureDefaultArcanaDeck()
    {
        if (arcanaDeck == null)
            arcanaDeck = new List<ArcanaCardConfig>();

        if (arcanaDeck.Count == 0)
        {
            arcanaDeck.Add(new ArcanaCardConfig
            {
                arcanaId = "SongTia",
                title = "Song Tia Tối Thượng",
                description = "Nhân đôi số tia đạn bắn ra",
                cardIcon = defaultItemIcon,
                enableDoubleProjectile = true
            });
            arcanaDeck.Add(new ArcanaCardConfig
            {
                arcanaId = "HuyetKhe",
                title = "Huyết Khế Cuồng Nộ",
                description = "+25 Sát thương gốc (+DMG)",
                cardIcon = defaultItemIcon,
                bonusDamage = 25f
            });
            arcanaDeck.Add(new ArcanaCardConfig
            {
                arcanaId = "ThanToc",
                title = "Bước Chân Thần Tốc",
                description = "+25% Tốc độ di chuyển 8 hướng",
                cardIcon = defaultItemIcon,
                bonusMoveSpeedMultiplier = 0.25f
            });
            arcanaDeck.Add(new ArcanaCardConfig
            {
                arcanaId = "LienXa",
                title = "Xung Nhịp Liên Xạ",
                description = "+22% Tốc độ bắn (+ASPD)",
                cardIcon = defaultItemIcon,
                bonusFireRateMultiplier = 0.22f
            });
        }
    }

    public Sprite GetArcanaSpriteById(string arcanaId)
    {
        if (arcanaDeck != null)
        {
            for (int i = 0; i < arcanaDeck.Count; i++)
            {
                if (arcanaDeck[i] != null && arcanaDeck[i].arcanaId == arcanaId && arcanaDeck[i].cardIcon != null)
                    return arcanaDeck[i].cardIcon;
            }
        }
        return PlayerProgressStore.GetCachedArcanaIcon(arcanaId) ?? defaultItemIcon;
    }

    private void BuildConveyorSlotUI()
    {
        if (visualBuilt || chestPanel == null) return;
        visualBuilt = true;

        if (chestPanel.TryGetComponent(out Image panelBg))
            PixelArtUITheme.ApplyPanelFrame(panelBg, true);

        if (chestPanel.GetComponent<PixelPanelAnimator>() == null)
            chestPanel.AddComponent<PixelPanelAnimator>();

        GameObject winObj = new GameObject("SlotWindow_Single");
        winObj.transform.SetParent(chestPanel.transform, false);
        slotWindow = winObj.AddComponent<RectTransform>();
        slotWindow.anchorMin = new Vector2(0.5f, 0.5f);
        slotWindow.anchorMax = new Vector2(0.5f, 0.5f);
        slotWindow.pivot = new Vector2(0.5f, 0.5f);
        slotWindow.anchoredPosition = new Vector2(0f, 105f);
        slotWindow.sizeDelta = new Vector2(138f, 138f);

        windowBorder = winObj.AddComponent<Image>();
        windowBorder.sprite = PixelArtUITheme.SlotFrameSprite;
        windowBorder.type = Image.Type.Sliced;
        windowBorder.color = PixelArtUITheme.GoldHighlight;

        GameObject maskObj = new GameObject("MaskViewport");
        maskObj.transform.SetParent(winObj.transform, false);
        RectTransform maskRect = maskObj.AddComponent<RectTransform>();
        maskRect.anchorMin = Vector2.zero;
        maskRect.anchorMax = Vector2.one;
        maskRect.offsetMin = new Vector2(8f, 8f);
        maskRect.offsetMax = new Vector2(-8f, -8f);
        Image maskBg = maskObj.AddComponent<Image>();
        maskBg.color = new Color32(14, 18, 30, 250);
        maskObj.AddComponent<RectMask2D>();

        GameObject reelObj = new GameObject("ConveyorReel");
        reelObj.transform.SetParent(maskObj.transform, false);
        reelContainer = reelObj.AddComponent<RectTransform>();
        reelContainer.sizeDelta = new Vector2(4000f, CARD_SIZE);
        reelContainer.anchoredPosition = Vector2.zero;

        if (rouletteText != null)
        {
            rouletteText.transform.SetAsLastSibling();
            RectTransform txtRect = rouletteText.rectTransform;
            txtRect.anchorMin = new Vector2(0.5f, 0.5f);
            txtRect.anchorMax = new Vector2(0.5f, 0.5f);
            txtRect.pivot = new Vector2(0.5f, 0.5f);
            txtRect.sizeDelta = new Vector2(760f, 55f);
            txtRect.anchoredPosition = new Vector2(0f, -8f);
            rouletteText.alignment = TextAlignmentOptions.Center;
            rouletteText.fontSize = 24f;
            rouletteText.fontStyle = FontStyles.Bold;
            if (rouletteText.fontSharedMaterial == null && TMP_Settings.defaultFontAsset != null)
                rouletteText.font = TMP_Settings.defaultFontAsset;
            if (rouletteText.gameObject.activeInHierarchy && rouletteText.fontSharedMaterial != null)
            {
                rouletteText.outlineWidth = 0.24f;
                rouletteText.outlineColor = Color.black;
            }
        }

        GameObject rowObj = new GameObject("MultiReward_IconRow");
        rowObj.transform.SetParent(chestPanel.transform, false);
        multiItemRow = rowObj.AddComponent<RectTransform>();
        multiItemRow.anchorMin = new Vector2(0.5f, 0.5f);
        multiItemRow.anchorMax = new Vector2(0.5f, 0.5f);
        multiItemRow.pivot = new Vector2(0.5f, 0.5f);
        multiItemRow.anchoredPosition = new Vector2(0f, -85f);
        multiItemRow.sizeDelta = new Vector2(680f, 72f);

        HorizontalLayoutGroup layout = rowObj.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 12f;
        layout.childControlWidth = false;
        layout.childControlHeight = false;

        if (closeChestButton != null)
        {
            RectTransform btnRect = closeChestButton.GetComponent<RectTransform>();
            btnRect.anchorMin = new Vector2(0.5f, 0.5f);
            btnRect.anchorMax = new Vector2(0.5f, 0.5f);
            btnRect.pivot = new Vector2(0.5f, 0.5f);
            btnRect.anchoredPosition = new Vector2(0f, -165f);
            btnRect.sizeDelta = new Vector2(280f, 54f);
            PixelArtUITheme.ApplyPixelButton(closeChestButton, PixelButtonStyle.GoldPrimary, 20f);
        }

        if (resultSummaryText != null)
            resultSummaryText.gameObject.SetActive(false);
    }

    private int queuedChests;

    public void OpenChest()
    {
        // Nhặt 2 rương cùng lúc (hoặc đang mở dở rương khác): xếp hàng, mở lần lượt — trước đây 2 bảng chồng lên nhau
        if (isChestInProgress) { queuedChests++; return; }
        PlayerProgressStore.RecordChestOpened();

        if (GamePauseManager.Instance != null)
            GamePauseManager.Instance.RequestPause(PauseReason.ChestRoulette);
        else
            Time.timeScale = 0f;

        isChestInProgress = true;
        AudioManager.Instance?.StopAllSfx();

        // BƯỚC 1: quay VŨ KHÍ RƯƠNG (Hiếm / Rất hiếm / Sử thi-Arcana). Xong mới sang băng chuyền chỉ số như cũ.
        ChestRoll weaponRoll = RollChestWeaponOrArcana();
        if (weaponRoll != null)
        {
            Transform canvasRoot = null;
            Canvas cv = chestPanel != null ? chestPanel.GetComponentInParent<Canvas>() : null;
            if (cv != null) canvasRoot = cv.rootCanvas.transform;
            else { Canvas any = FindFirstObjectByType<Canvas>(); if (any != null) canvasRoot = any.rootCanvas.transform; }

            if (canvasRoot != null)
            {
                bool skipArcanaRoll = weaponRoll.isArcana;
                StartCoroutine(ChestWeaponRollUI.Play(canvasRoot, weaponRoll, ChestWeaponLibrary.ReelFillers(),
                    () => AfterWeaponRoll(canvasRoot, weaponRoll, skipArcanaRoll)));
                return;
            }
        }
        ContinueOpenChest(false);
    }

    /// <summary>Quay vũ khí rương; bậc Sử Thi có thể ra Arcana thay vì vũ khí (chung bậc). Áp dụng phần thưởng ngay.</summary>
    private ChestRoll RollChestWeaponOrArcana()
    {
        SpecialWeaponManager mgr = SpecialWeaponManager.Instance;
        ChestRoll roll = ChestWeaponLibrary.Roll(mgr);
        if (roll == null) return null;

        if (roll.rarity == ChestRarity.Epic && arcanaDeck != null && arcanaDeck.Count > 0 && Random.value < 0.4f)
        {
            ArcanaCardConfig card = PickArcanaFromDeck();
            if (card != null)
            {
                bool first = !PlayerProgressStore.IsArcanaUnlocked(card.arcanaId);
                PlayerProgressStore.UnlockArcanaById(card.arcanaId);
                PlayerProgressStore.ApplySingleArcanaEffectToPlayer(card);
                GameLibrary.RecordUpgrade("Arcana: " + card.title, "[Arcana] " + card.title);

                return new ChestRoll
                {
                    rarity = ChestRarity.Epic,
                    isArcana = true,
                    level = 1,
                    title = card.title,
                    desc = string.IsNullOrEmpty(card.description) ? (first ? "Arcana mới mở khóa." : "Arcana được trang bị.") : card.description,
                    icon = ArtLookup.Try("Arcana", card.arcanaId) ?? (card.cardIcon != null ? card.cardIcon : (defaultItemIcon != null ? defaultItemIcon : ArtLookup.Get("Arcana", card.arcanaId, "ph_star"))),
                    color = ChestWeaponLibrary.RarityColor(ChestRarity.Epic)
                };
            }
        }

        // Vũ khí rương MỚI mà đã đủ ô: để người chơi chọn vũ khí thường để đổi (xử lý sau màn quay)
        if (!roll.isUpgrade && !mgr.HasFreeSlot)
        {
            roll.needsSwap = true;
            return roll;
        }

        mgr.AddOrUpgrade(roll.def.data);
        GameLibrary.RecordUpgrade(roll.def.displayName + " (Lv." + roll.level + ")", "[Rương] " + roll.def.displayName);
        return roll;
    }

    private void AfterWeaponRoll(Transform canvasRoot, ChestRoll roll, bool skipArcanaRoll)
    {
        SpecialWeaponManager mgr = SpecialWeaponManager.Instance;
        if (roll != null && roll.needsSwap && mgr != null && roll.def != null)
            StartCoroutine(WeaponSwapUI.Play(canvasRoot, mgr, roll.def, accepted => ContinueOpenChest(skipArcanaRoll)));
        else
            ContinueOpenChest(skipArcanaRoll);
    }

    private void ContinueOpenChest(bool skipArcanaRoll)
    {
        // Băng chuyền chỉ số cũ hay hiện ô trống (thẻ bị che/thiếu icon) => dùng bảng phần thưởng mới, rõ ràng
        if (chestPanel != null) chestPanel.SetActive(false);
        if (closeChestButton != null) closeChestButton.gameObject.SetActive(false);
        if (sunburstRaysObj != null) Destroy(sunburstRaysObj);
        ClearChildren(multiItemRow);

        int itemCount = RollItemCount();
        List<ChestReward> finalRewards = new List<ChestReward>();
        bool didEvolve = false;

        WeaponData evolvedWeapon = WeaponManager.Instance != null ? WeaponManager.Instance.TryEvolveWeapon() : null;
        if (evolvedWeapon != null)
        {
            didEvolve = true;
            Sprite evoIcon = GetEvolvedWeaponSprite(evolvedWeapon.weaponName);

            finalRewards.Add(new ChestReward
            {
                itemName = $"TIẾN HÓA: {evolvedWeapon.weaponName}!",
                itemIcon = evoIcon,
                rarity = ItemRarity.Legendary
            });
        }

        if (!skipArcanaRoll && arcanaDeck != null && arcanaDeck.Count > 0 && Random.value < arcanaChestChance)
        {
            ArcanaCardConfig droppedCard = PickArcanaFromDeck();
            if (droppedCard != null)
            {
                bool firstTimeUnlock = !PlayerProgressStore.IsArcanaUnlocked(droppedCard.arcanaId);
                PlayerProgressStore.UnlockArcanaById(droppedCard.arcanaId);

                // Arcana từ rương LUÔN có hiệu lực ngay trong màn này (cộng dồn tầng)
                PlayerProgressStore.ApplySingleArcanaEffectToPlayer(droppedCard);

                string arcanaLabel = firstTimeUnlock
                    ? $"ARCANA MỞ KHÓA & TRANG BỊ: {droppedCard.title}"
                    : $"ARCANA TRANG BỊ: {droppedCard.title}";

                finalRewards.Add(new ChestReward
                {
                    itemName = arcanaLabel,
                    itemIcon = droppedCard.cardIcon != null ? droppedCard.cardIcon : defaultItemIcon,
                    rarity = ItemRarity.Legendary
                });
            }
        }

        // Kiểu Vampire Survivors: rương nâng cấp ngẫu nhiên đồ đang có (chưa tối đa). Hết đồ để nâng thì mới cộng chỉ số.
        int upgraded = UpgradeOwnedItems(itemCount, finalRewards);
        itemCount -= upgraded;
        if (itemCount > 0 && (possibleRewards == null || possibleRewards.Count == 0))
        {
            UpgradeType[] types = { UpgradeType.DamageUp, UpgradeType.FireRateUp, UpgradeType.MoveSpeedUp };
            string[] labels = { "Sát Thương +", "Tốc Bắn +", "Tốc Chạy +" };
            string[] cardIds = { "dmg", "firerate", "speed" };
            for (int i = 0; i < itemCount; i++)
            {
                int k = Random.Range(0, types.Length);
                PlayerStats.Instance?.ApplyUpgrade(types[k], 0f);
                finalRewards.Add(new ChestReward
                {
                    itemName = labels[k],
                    itemIcon = ArtLookup.Try("Cards", cardIds[k]) ?? defaultItemIcon,
                    rarity = ItemRarity.Rare,
                    upgradeEffect = types[k]
                });
            }
            itemCount = 0;
        }

        if (itemCount > 0 && possibleRewards != null && possibleRewards.Count > 0)
        {
            for (int i = 0; i < itemCount; i++)
            {
                ChestReward chosen = RollWeightedReward();
                finalRewards.Add(chosen);
                string formatted = FormatRewardName(chosen);
                if (collectedChestCounts.ContainsKey(formatted))
                    collectedChestCounts[formatted]++;
                else
                    collectedChestCounts[formatted] = 1;

                if (PlayerStats.Instance != null)
                {
                    float effectiveBonus = chosen.statBonusValue;
                    if (effectiveBonus <= 0f && chosen.upgradeEffect == UpgradeType.DamageUp &&
                        (chosen.rarity == ItemRarity.Legendary || (chosen.itemName != null && chosen.itemName.ToLower().Contains("kiếm"))))
                    {
                        effectiveBonus = 15f;
                    }

                    PlayerStats.Instance.ApplyUpgrade(chosen.upgradeEffect, effectiveBonus);
                }
            }
        }

        if (finalRewards.Count == 0) { CloseChestUI(); return; }
        Transform root = null;
        Canvas cv = chestPanel != null ? chestPanel.GetComponentInParent<Canvas>(true) : null;
        if (cv != null) root = cv.rootCanvas.transform;
        else { Canvas any = FindFirstObjectByType<Canvas>(); if (any != null) root = any.rootCanvas.transform; }
        if (root == null) { CloseChestUI(); return; }

        if (didEvolve) AudioManager.Instance?.PlayEvolution();
        else AudioManager.Instance?.PlayRouletteResult(finalRewards.Count > 1);
        List<string> names = new List<string>();
        List<Color> cols = new List<Color>();
        List<Sprite> icons = new List<Sprite>();
        for (int i = 0; i < finalRewards.Count; i++)
        {
            names.Add(FormatRewardName(finalRewards[i]));
            cols.Add(GetRarityColor(finalRewards[i].rarity));
            icons.Add(finalRewards[i].itemIcon != null ? finalRewards[i].itemIcon : defaultItemIcon);
        }
        StartCoroutine(ChestRewardSummaryUI.Play(root, names, icons, cols, CloseChestUI));
    }

    /// <summary>Nâng cấp ngẫu nhiên tối đa 'count' món đang sở hữu chưa tối đa; trả về số món đã nâng.</summary>
    private int UpgradeOwnedItems(int count, List<ChestReward> outRewards)
    {
        int done = 0;
        // Ưu tiên TIẾN HÓA: vũ khí đặc biệt đã max cấp + có thẻ tương ứng
        SpecialWeaponManager evoMgr = SpecialWeaponManager.Instance;
        if (evoMgr != null && count > 0)
        {
            SpecialWeaponManager.ActiveSpecial evo = evoMgr.EvolveOne();
            if (evo != null)
            {
                outRewards.Add(new ChestReward
                {
                    itemName = "TIẾN HÓA!\n" + evo.data.weaponName,
                    itemIcon = evo.data.icon != null ? evo.data.icon : ArtLookup.Try("SpecialWeapons", evo.data.kind.ToString()),
                    rarity = ItemRarity.Legendary
                });
                done++;
            }
        }
        for (int n = done; n < count; n++)
        {
            List<System.Action> acts = new List<System.Action>();
            List<string> names = new List<string>();
            List<Sprite> icons = new List<Sprite>();
            SpecialWeaponManager sm = SpecialWeaponManager.Instance;
            if (sm != null)
                foreach (var e in sm.equipped)
                    if (e != null && e.data != null && e.level < e.data.maxLevel)
                    {
                        SpecialWeaponData d = e.data; int lv = e.level + 1;
                        acts.Add(() => sm.AddOrUpgrade(d)); names.Add($"{d.weaponName} → Lv.{lv}");
                        icons.Add(d.icon != null ? d.icon : ArtLookup.Try("SpecialWeapons", d.kind.ToString()));
                    }
            WeaponManager wm = WeaponManager.Instance;
            if (wm != null)
            {
                foreach (var w in wm.equippedWeapons)
                    if (w != null && w.data != null && w.currentLevel < w.data.maxLevel)
                    {
                        WeaponData d = w.data; int lv = w.currentLevel + 1;
                        acts.Add(() => wm.AddOrUpgradeWeapon(d)); names.Add($"{d.weaponName} → Lv.{lv}");
                        icons.Add(ArtLookup.Try("Weapons", d.weaponId));
                    }
                foreach (var p in wm.equippedPassives)
                    if (p != null && p.data != null && p.currentLevel < p.data.maxLevel)
                    {
                        PassiveData d = p.data; int lv = p.currentLevel + 1;
                        acts.Add(() => wm.AddOrUpgradePassive(d)); names.Add($"{d.passiveName} → Lv.{lv}");
                        icons.Add(ArtLookup.Try("Passives", d.passiveId));
                    }
            }
            foreach (StatCard c in StatCardLibrary.All)
            {
                int st = c.Stacks;
                if (st <= 0 || st >= c.maxStacks) continue;
                if (c.isAvailable != null && !c.isAvailable()) continue;
                StatCard cc = c;
                acts.Add(() => cc.Apply()); names.Add($"{c.Title} → Lv.{st + 1}");
                icons.Add(ArtLookup.Try(c.tag == SignatureUpgrades.Tag ? "Signature" : "Cards", c.id));
            }
            if (acts.Count == 0) break;
            int k = Random.Range(0, acts.Count);
            try { acts[k](); } catch (System.Exception ex) { Debug.LogWarning("[Chest] nâng cấp lỗi: " + ex.Message); continue; }
            outRewards.Add(new ChestReward
            {
                itemName = names[k],
                itemIcon = icons[k] != null ? icons[k] : defaultItemIcon,
                rarity = n == 0 ? ItemRarity.Epic : ItemRarity.Rare
            });
            done++;
        }
        return done;
    }

    private ArcanaCardConfig PickArcanaFromDeck()
    {
        // Ưu tiên thẻ chưa mở khóa; nếu đã mở hết thì lấy thẻ bất kỳ còn chưa đạt tối đa tầng trong màn này
        List<ArcanaCardConfig> locked = new List<ArcanaCardConfig>();
        List<ArcanaCardConfig> usable = new List<ArcanaCardConfig>();
        for (int i = 0; i < arcanaDeck.Count; i++)
        {
            ArcanaCardConfig card = arcanaDeck[i];
            if (card == null || IsArcanaStackMaxed(card)) continue;
            usable.Add(card);
            if (!PlayerProgressStore.IsArcanaUnlocked(card.arcanaId)) locked.Add(card);
        }

        List<ArcanaCardConfig> pool = locked.Count > 0 ? locked : usable;
        return pool.Count > 0 ? pool[Random.Range(0, pool.Count)] : null;
    }

    private bool IsArcanaStackMaxed(ArcanaCardConfig card)
    {
        if (WeaponManager.Instance == null) return false;

        ArcanaEffectType type;
        if (card.arcanaDataAsset != null)
        {
            type = card.arcanaDataAsset.effectType;
        }
        else
        {
            switch (PlayerProgressStore.NormalizeArcanaId($"{card.arcanaId} {card.title}"))
            {
                case "HuyetKhe": type = ArcanaEffectType.VampirismCrit; break;
                case "ThanToc": type = ArcanaEffectType.SwiftFoot; break;
                case "LienXa": type = ArcanaEffectType.RapidFire; break;
                default: type = ArcanaEffectType.DoubleProjectile; break;
            }
        }
        return WeaponManager.Instance.GetArcanaStackCount(type) >= WeaponManager.Instance.MaxArcanaStacks;
    }

    private ChestReward RollWeightedReward()
    {
        float totalWeight = 0f;
        foreach (var r in possibleRewards)
            totalWeight += Mathf.Max(0.1f, r.dropWeight);

        float roll = Random.Range(0f, totalWeight);
        float cumulative = 0f;
        foreach (var r in possibleRewards)
        {
            cumulative += Mathf.Max(0.1f, r.dropWeight);
            if (roll <= cumulative)
                return r;
        }
        return possibleRewards[Random.Range(0, possibleRewards.Count)];
    }

    private Sprite GetEvolvedWeaponSprite(string weaponName)
    {
        if (string.IsNullOrEmpty(weaponName))
            return machineGunEvolvedIcon ?? infinityCannonEvolvedIcon ?? defaultItemIcon;

        string lower = weaponName.ToLower();
        if ((lower.Contains("vô cực") || lower.Contains("đại pháo") || lower.Contains("đại bác") || lower.Contains("infinity")) && infinityCannonEvolvedIcon != null)
            return infinityCannonEvolvedIcon;

        if ((lower.Contains("liên thanh") || lower.Contains("machine")) && machineGunEvolvedIcon != null)
            return machineGunEvolvedIcon;

        return machineGunEvolvedIcon ?? infinityCannonEvolvedIcon ?? defaultItemIcon;
    }

    private int RollItemCount()
    {
        float roll = Random.Range(0f, 100f);
        float bonusLuck = CharacterCatalog.Selected.chestLuck;
        if (roll < (60f - bonusLuck)) return 1;
        if (roll < 90f) return 3;
        return Random.Range(5, 7);
    }

    private IEnumerator PlayConveyorNearMissRoutine(List<ChestReward> finalRewards, bool didEvolve)
    {
        if (finalRewards.Count == 0)
        {
            if (closeChestButton != null) closeChestButton.gameObject.SetActive(true);
            yield break;
        }

        ChestReward bestReward = finalRewards[0];
        foreach (var item in finalRewards)
            if (item.rarity > bestReward.rarity) bestReward = item;

        bool isHighRarity = bestReward.rarity == ItemRarity.Epic || bestReward.rarity == ItemRarity.Legendary;
        ChestReward fakeTeaseReward = GetRepresentativeByRarity(isHighRarity ? ItemRarity.Common : ItemRarity.Legendary);

        ClearChildren(reelContainer);
        List<ChestReward> stripItems = new List<ChestReward>();
        ItemRarity[] allRarities = { ItemRarity.Common, ItemRarity.Rare, ItemRarity.Epic, ItemRarity.Legendary };

        for (int i = 0; i < 14; i++)
        {
            ItemRarity targetRarity = allRarities[i % 4];
            stripItems.Add(GetRepresentativeByRarity(targetRarity));
        }
        stripItems.Add(fakeTeaseReward);
        stripItems.Add(bestReward);

        for (int i = 0; i < stripItems.Count; i++)
        {
            CreateReelCard(stripItems[i], i * STEP_WIDTH, CARD_SIZE);
        }

        float teaseTargetX = -14f * STEP_WIDTH;
        float elapsed = 0f;
        int lastCenterIndex = -1;

        while (elapsed < spinDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / spinDuration);
            float easeOut = 1f - Mathf.Pow(1f - t, 2.5f);

            float currentX = Mathf.Lerp(0f, teaseTargetX, easeOut);
            reelContainer.anchoredPosition = new Vector2(currentX, 0f);

            int centerIndex = Mathf.Clamp(Mathf.RoundToInt(-currentX / STEP_WIDTH), 0, stripItems.Count - 1);
            if (centerIndex != lastCenterIndex)
            {
                lastCenterIndex = centerIndex;
                AudioManager.Instance?.PlayRouletteTick(t);
            }

            ChestReward currentCenterItem = stripItems[centerIndex];
            windowBorder.color = GetRarityColor(currentCenterItem.rarity);
            if (rouletteText != null) rouletteText.text = FormatRewardName(currentCenterItem);

            yield return null;
        }

        reelContainer.anchoredPosition = new Vector2(teaseTargetX, 0f);
        windowBorder.color = GetRarityColor(fakeTeaseReward.rarity);
        if (rouletteText != null) rouletteText.text = FormatRewardName(fakeTeaseReward);
        yield return new WaitForSecondsRealtime(teasePauseTime);

        AudioManager.Instance?.PlayRouletteTick(1f);

        float finalTargetX = -15f * STEP_WIDTH;
        float snapDuration = 0.22f;
        float snapElapsed = 0f;

        while (snapElapsed < snapDuration)
        {
            snapElapsed += Time.unscaledDeltaTime;
            float st = Mathf.Clamp01(snapElapsed / snapDuration);
            reelContainer.anchoredPosition = new Vector2(Mathf.Lerp(teaseTargetX, finalTargetX, st), 0f);
            yield return null;
        }
        reelContainer.anchoredPosition = new Vector2(finalTargetX, 0f);

        windowBorder.color = GetRarityColor(bestReward.rarity);
        slotWindow.localScale = Vector3.one * 1.25f;

        if (rouletteText != null)
        {
            rouletteText.text = finalRewards.Count > 1
                ? $"<color=#FFD700>NỔ HŨ x{finalRewards.Count}!</color>  {FormatRewardName(bestReward)}"
                : FormatRewardName(bestReward);
        }

        bool isJackpot = finalRewards.Count > 1 || bestReward.rarity >= ItemRarity.Epic;
        if (didEvolve)
            AudioManager.Instance?.PlayEvolution();
        else
            AudioManager.Instance?.PlayRouletteResult(isJackpot);

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null && CombatVFX.Instance != null)
            CombatVFX.Instance.PlayDeathBurst(player.transform.position, GetRarityColor(bestReward.rarity));

        if (finalRewards.Count > 1 || bestReward.rarity == ItemRarity.Legendary)
            StartCoroutine(PlayJackpotCelebrationRoutine());

        float bounceT = 0f;
        while (bounceT < 0.22f)
        {
            bounceT += Time.unscaledDeltaTime;
            slotWindow.localScale = Vector3.Lerp(Vector3.one * 1.25f, Vector3.one, bounceT / 0.22f);
            yield return null;
        }
        slotWindow.localScale = Vector3.one;

        if (finalRewards.Count > 1)
        {
            for (int i = 0; i < finalRewards.Count; i++)
            {
                RectTransform cardRect = SpawnMiniRewardCard(finalRewards[i]);
                if (cardRect != null) StartCoroutine(PopMiniCard(cardRect));
                yield return new WaitForSecondsRealtime(0.12f);
            }
        }

        if (closeChestButton != null) closeChestButton.gameObject.SetActive(true);
    }

    private IEnumerator PlayJackpotCelebrationRoutine()
    {
        if (sunburstRaysObj != null) Destroy(sunburstRaysObj);

        sunburstRaysObj = new GameObject("Jackpot_Sunburst", typeof(RectTransform));
        sunburstRaysObj.transform.SetParent(chestPanel.transform, false);
        sunburstRaysObj.transform.SetSiblingIndex(slotWindow.GetSiblingIndex());

        RectTransform raysRect = sunburstRaysObj.GetComponent<RectTransform>();
        raysRect.anchoredPosition = slotWindow.anchoredPosition;
        raysRect.sizeDelta = new Vector2(360f, 360f);

        Image raysImg = sunburstRaysObj.AddComponent<Image>();
        raysImg.sprite = CreateSunburstSprite();
        raysImg.color = new Color(1f, 0.85f, 0.2f, 0.5f);
        raysImg.raycastTarget = false;

        Camera cam = Camera.main;
        Vector3 origCamPos = cam != null ? cam.transform.position : Vector3.zero;
        float elapsed = 0f;

        while (chestPanel != null && chestPanel.activeSelf && sunburstRaysObj != null)
        {
            elapsed += Time.unscaledDeltaTime;
            raysRect.Rotate(0f, 0f, -50f * Time.unscaledDeltaTime);

            if (rouletteText != null)
            {
                float pulse = 1f + Mathf.Sin(elapsed * 8f) * 0.05f;
                rouletteText.transform.localScale = Vector3.one * pulse;
            }

            if (PlayerProgressStore.EnableScreenShake && cam != null && elapsed < 0.22f)
                cam.transform.position = origCamPos + (Vector3)(Random.insideUnitCircle * 0.16f);
            else if (cam != null)
                cam.transform.position = origCamPos;

            yield return null;
        }

        if (cam != null) cam.transform.position = origCamPos;
        if (rouletteText != null) rouletteText.transform.localScale = Vector3.one;
    }

    private IEnumerator PopMiniCard(RectTransform card)
    {
        float t = 0f;
        while (t < 1f && card != null)
        {
            t += Time.unscaledDeltaTime * 5.5f;
            float s = t < 0.7f ? Mathf.Lerp(0f, 1.2f, t / 0.7f) : Mathf.Lerp(1.2f, 1f, (t - 0.7f) / 0.3f);
            card.localScale = Vector3.one * s;
            yield return null;
        }
        if (card != null) card.localScale = Vector3.one;
    }

    private static Sprite CreateSunburstSprite()
    {
        int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color[] cols = new Color[size * size];
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 dir = new Vector2(x, y) - center;
                float dist = dir.magnitude / (size * 0.5f);
                float angle = Mathf.Atan2(dir.y, dir.x);
                float ray = Mathf.Clamp01(Mathf.Cos(angle * 12f) * 0.5f + 0.5f);
                float fade = Mathf.Clamp01(1f - dist);
                cols[y * size + x] = new Color(1f, 0.9f, 0.3f, ray * fade * fade);
            }
        }
        tex.SetPixels(cols);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    private ChestReward GetRepresentativeByRarity(ItemRarity targetRarity)
    {
        List<ChestReward> matches = new List<ChestReward>();
        if (possibleRewards != null)
        {
            foreach (var r in possibleRewards)
                if (r.rarity == targetRarity) matches.Add(r);
        }
        if (matches.Count > 0)
            return matches[Random.Range(0, matches.Count)];

        return new ChestReward
        {
            itemName = targetRarity == ItemRarity.Legendary ? "Thần Kiếm Vô Cực"
                     : targetRarity == ItemRarity.Epic ? "Băng Đạn Thần Tốc"
                     : targetRarity == ItemRarity.Rare ? "Giày Gió"
                     : "Đá Mài Cũ",
            itemIcon = defaultItemIcon,
            rarity = targetRarity
        };
    }

    private void CreateReelCard(ChestReward reward, float posX, float size)
    {
        GameObject card = new GameObject("ReelCard");
        card.transform.SetParent(reelContainer, false);
        RectTransform rect = card.AddComponent<RectTransform>();
        rect.anchoredPosition = new Vector2(posX, 0f);
        rect.sizeDelta = new Vector2(size, size);

        Image bg = card.AddComponent<Image>();
        bg.color = new Color32(18, 22, 36, 255);

        GameObject icon = new GameObject("Icon");
        icon.transform.SetParent(card.transform, false);
        RectTransform iconRect = icon.AddComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.14f, 0.14f);
        iconRect.anchorMax = new Vector2(0.86f, 0.86f);
        iconRect.offsetMin = Vector2.zero;
        iconRect.offsetMax = Vector2.zero;
        Image img = icon.AddComponent<Image>();
        img.sprite = reward.itemIcon != null ? reward.itemIcon : defaultItemIcon;
        img.preserveAspect = true;
    }

    private RectTransform SpawnMiniRewardCard(ChestReward reward)
    {
        if (multiItemRow == null) return null;
        GameObject card = new GameObject("MiniCard");
        card.transform.SetParent(multiItemRow, false);
        RectTransform rect = card.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(64f, 64f);
        rect.localScale = Vector3.zero;

        Image frame = card.AddComponent<Image>();
        frame.sprite = PixelArtUITheme.SlotFrameSprite;
        frame.type = Image.Type.Sliced;

        Outline outline = card.AddComponent<Outline>();
        outline.effectColor = GetRarityColor(reward.rarity);
        outline.effectDistance = new Vector2(2f, -2f);

        GameObject icon = new GameObject("Icon");
        icon.transform.SetParent(card.transform, false);
        RectTransform iconRect = icon.AddComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.14f, 0.14f);
        iconRect.anchorMax = new Vector2(0.86f, 0.86f);
        iconRect.offsetMin = Vector2.zero;
        iconRect.offsetMax = Vector2.zero;
        Image img = icon.AddComponent<Image>();
        img.sprite = reward.itemIcon != null ? reward.itemIcon : defaultItemIcon;
        img.preserveAspect = true;

        return rect;
    }

    private void ClearChildren(RectTransform target)
    {
        if (target == null) return;
        for (int i = target.childCount - 1; i >= 0; i--)
            Destroy(target.GetChild(i).gameObject);
    }

    private Color GetRarityColor(ItemRarity rarity)
    {
        switch (rarity)
        {
            case ItemRarity.Legendary: return new Color32(252, 208, 46, 255);
            case ItemRarity.Epic: return new Color32(192, 92, 252, 255);
            case ItemRarity.Rare: return new Color32(56, 166, 255, 255);
            default: return new Color32(216, 216, 224, 255);
        }
    }

    private string FormatRewardName(ChestReward reward)
    {
        switch (reward.rarity)
        {
            case ItemRarity.Legendary: return $"<color=#FFD700>{reward.itemName}</color>";
            case ItemRarity.Epic: return $"<color=#C05CFC>{reward.itemName}</color>";
            case ItemRarity.Rare: return $"<color=#38A6FF>{reward.itemName}</color>";
            default: return $"<color=#F6F2E4>{reward.itemName}</color>";
        }
    }

    private void CloseChestUI()
    {
        if (!isChestInProgress) return;
        isChestInProgress = false;

        AudioManager.Instance?.PlayClaimReward();

        if (sunburstRaysObj != null) Destroy(sunburstRaysObj);
        if (chestPanel != null) chestPanel.SetActive(false);

        if (GamePauseManager.Instance != null)
            GamePauseManager.Instance.ReleasePause(PauseReason.ChestRoulette);
        else
            Time.timeScale = 1f;

        if (StatsHUD.Instance != null)
            StatsHUD.Instance.CommitChestSnapshot();

        if (queuedChests > 0)
        {
            queuedChests--;
            StartCoroutine(OpenQueuedChest());
        }
    }

    private System.Collections.IEnumerator OpenQueuedChest()
    {
        yield return new WaitForSecondsRealtime(0.35f);
        OpenChest();
    }
}