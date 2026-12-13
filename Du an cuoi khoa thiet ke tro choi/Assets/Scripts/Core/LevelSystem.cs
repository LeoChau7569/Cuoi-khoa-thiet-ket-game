using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public partial class LevelSystem : MonoBehaviour
{
    public static LevelSystem Instance { get; private set; }

    [Header("Level & EXP")]
    [SerializeField] private int currentLevel = 1;
    [SerializeField] private int currentExp = 0;
    [SerializeField] private int expToNextLevel = 120;

    [Header("UI HUD")]
    [SerializeField] private Image expFillBar;
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private GameObject levelUpPanel;
    [SerializeField] private Button[] upgradeButtons;

    [Header("Hiển thị lựa chọn khi lên cấp")]
    [SerializeField] private int maxDisplayedCards = 4;   // KHÔNG CÒN DÙNG: luôn hiện 4 thẻ dọc
    [SerializeField] private int maxArcanaStacks = 5;

    [Header("Available Pool")]
    [SerializeField] private List<WeaponData> availableWeapons;
    [SerializeField] private List<PassiveData> availablePassives;
    [Tooltip("KHÔNG CÒN DÙNG: Arcana chỉ có từ Rương hoặc thẻ trang bị đầu màn, không xuất hiện khi lên cấp nữa.")]
    [SerializeField] private List<ArcanaData> availableArcanas;

    [Header("Vũ khí đặc biệt (Khiên xoay, Boomerang, Sét lan, Hào quang, Thiên thạch)")]
    [Tooltip("Kéo các asset SpecialWeaponData vào đây. Cần có SpecialWeaponManager trong scene.")]
    [SerializeField] private List<SpecialWeaponData> availableSpecialWeapons = new List<SpecialWeaponData>();
    public IReadOnlyList<SpecialWeaponData> AvailableSpecialWeapons => availableSpecialWeapons;

    [Header("Ảnh cho Thẻ Thưởng Cơ Bản (Kéo thả Sprite vào đây)")]
    [SerializeField] private Sprite bonusDamageIcon;
    [SerializeField] private Sprite bonusFireRateIcon;
    [SerializeField] private Sprite bonusHealIcon;

    public int CurrentLevel => currentLevel;
    public Sprite BonusDamageIcon => bonusDamageIcon;
    public Sprite BonusFireRateIcon => bonusFireRateIcon;
    public Sprite BonusHealIcon => bonusHealIcon;

    private readonly List<Button> runtimeButtonPool = new List<Button>();
    private RectTransform cardsGridContainer;
    private int initialExpToNextLevel = 50;
    private int pendingLevelUps = 0; // số lần lên cấp còn chờ chọn thẻ (nhặt nhiều EXP cùng lúc)

    private struct UpgradeOption
    {
        public string categoryTag;
        public string title;
        public string fullLabel;
        public Sprite icon;
        public PixelArtUITheme.ItemRarityTier rarity;
        public System.Action action;

        // Dữ liệu cho thẻ dọc 4 ô (tên + mô tả ngắn, không nêu chỉ số)
        public string cardId;       // id dùng để tra ảnh vẽ tay
        public string group;        // nhóm sprite: Weapons / Passives / Cards / Signature / SpecialWeapons
        public string shape;        // hình khối giữ chỗ (ph_*)
        public string cardName;
        public string cardDesc;
        public string levelTag;     // "MỚI" hoặc "LV.3"
        public bool useDataIcon;    // true: ưu tiên icon gán trong asset (vũ khí/nội tại/đặc biệt)
    }

    private void Awake()
    {
        Instance = this;
        // Ngưỡng EXP cấp đầu cao hơn chút để 30 giây đầu không bị màn chọn thẻ hiện liên tục
        initialExpToNextLevel = Mathf.Max(60, expToNextLevel);
        expToNextLevel = initialExpToNextLevel;
        SceneManager.sceneLoaded -= OnSceneLoadedResetRun;
        SceneManager.sceneLoaded += OnSceneLoadedResetRun;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoadedResetRun;
        if (Instance == this) Instance = null;
    }

    private void OnSceneLoadedResetRun(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return; // Scene phụ (vd. "Settings" nạp Additive) không được reset trận đấu
        PlayerProgressStore.ResetRunSessionFlags();
        if (scene.name == "MainMenu" || scene.name == "Settings") return; // mọi scene gameplay (SampleScene, GameTest...) đều reset run

        currentLevel = 1;
        currentExp = 0;
        pendingLevelUps = 0;
        expToNextLevel = initialExpToNextLevel;

        if (levelUpPanel != null)
            levelUpPanel.SetActive(false);

        UpdateUI();
    }

    private void Start()
    {
        PlayerProgressStore.ResetRunSessionFlags();
        if (upgradeButtons != null)
        {
            runtimeButtonPool.Clear();
            foreach (var b in upgradeButtons)
            {
                if (b != null) runtimeButtonPool.Add(b);
            }
        }

        if (levelUpPanel != null) levelUpPanel.SetActive(false);
        UpdateUI();
    }

    public void AddExp(int amount)
    {
        int mins = PlayerProgressStore.SelectedRunDurationMinutes;
        float timeExpMult = mins <= 5 ? 1.15f : (mins <= 15 ? 1.0f : 0.9f);
        int scaledExp = Mathf.Max(1, Mathf.RoundToInt(amount * timeExpMult));

        currentExp += scaledExp;
        while (currentExp >= expToNextLevel)
        {
            LevelUp();
        }
        UpdateUI();
    }
    /// <summary>Số ô CHỈ SỐ đang dùng: mỗi nội tại + mỗi loại thẻ chỉ số đã nhận.</summary>
    private int CountStatSlots()
    {
        int n = WeaponManager.Instance != null ? WeaponManager.Instance.equippedPassives.Count : 0;
        List<StatCard> all = StatCardLibrary.All;
        for (int i = 0; i < all.Count; i++) if (all[i].Stacks > 0) n++;
        return n;
    }

    private void LevelUp()
    {
        currentExp -= expToNextLevel;
        currentLevel++;
        PlayerProgressStore.RecordLevelReached(currentLevel);

        // (Bỏ +2% tốc chạy mỗi cấp: giữ nhịp game chậm, ổn định như Vampire Survivors)

        // Đầu trận lên cấp nhanh để sớm có nhiều kỹ năng, càng về sau càng chậm lại (kiểu Vampire Survivors)
        // Tăng TUYẾN TÍNH như Vampire Survivors (trước là nhân lũy thừa => cuối trận gần như không lên cấp được,
        // không đủ để tối đa kỹ năng): +14/cấp đến cấp 20, +20/cấp đến cấp 40, sau đó +28/cấp
        int step = currentLevel <= 20 ? 14 : (currentLevel <= 40 ? 26 : 38);
        expToNextLevel += step;

        if (GamePauseManager.Instance != null)
            GamePauseManager.Instance.RequestPause(PauseReason.LevelUp);
        else
            Time.timeScale = 0f;

        AudioManager.Instance?.PlayLevelUp();
        if (PlayerHealth.Instance != null) GameFeel.OnLevelUp(PlayerHealth.Instance.transform.position);
        if (levelUpPanel != null && levelUpPanel.activeSelf)
        {
            // Đang chọn thẻ: xếp hàng, chọn xong thẻ này sẽ hiện tiếp (trước đây lần lên cấp này bị mất)
            pendingLevelUps++;
            return;
        }
        if (levelUpPanel != null)
        {
            levelUpPanel.transform.SetAsLastSibling();
            levelUpPanel.SetActive(true);
            PopulateUpgradeChoices();
        }
    }

    private bool IsMoveSpeedMaxed()
    {
        return PlayerStats.Instance != null && PlayerStats.Instance.moveSpeedMultiplier >= 1.49f;
    }

    private bool IsFireRateMaxed()
    {
        return PlayerStats.Instance != null && PlayerStats.Instance.fireRateMultiplier >= 3.59f;
    }

    private bool IsSpeedRelatedPassive(PassiveData p)
    {
        if (p == null) return false;
        string raw = $"{p.name} {p.passiveName}".ToLowerInvariant();
        return raw.Contains("giày") || raw.Contains("gió") || raw.Contains("wind") || raw.Contains("speed") || raw.Contains("tốc chạy");
    }

    private bool IsArcanaMaxedOut(ArcanaData arcana)
    {
        if (arcana == null || WeaponManager.Instance == null) return true;

        int currentStack = WeaponManager.Instance.GetArcanaStackCount(arcana.effectType);
        if (currentStack >= maxArcanaStacks) return true;

        if (arcana.effectType == ArcanaEffectType.SwiftFoot && IsMoveSpeedMaxed())
            return true;

        if (arcana.effectType == ArcanaEffectType.RapidFire && IsFireRateMaxed())
            return true;

        if (arcana.effectType == ArcanaEffectType.DoubleProjectile && currentStack >= 5)
            return true;

        return false;
    }

    private void PopulateUpgradeChoices()
    {
        if (WeaponManager.Instance == null) return;

        List<UpgradeOption> allChoices = new List<UpgradeOption>();

        HashSet<WeaponData> evolutionOnlyWeapons = new HashSet<WeaponData>();
        foreach (var w in availableWeapons)
        {
            if (w != null && w.evolvedWeaponResult != null)
                evolutionOnlyWeapons.Add(w.evolvedWeaponResult);
        }

        bool IsAlreadyEvolved(WeaponData baseW)
        {
            WeaponData next = baseW.evolvedWeaponResult;
            while (next != null)
            {
                if (WeaponManager.Instance.equippedWeapons.Exists(x => x.data == next))
                    return true;
                next = next.evolvedWeaponResult;
            }
            return false;
        }

        // Chỉ Pháp Sư Áo Xanh dùng chuỗi thẻ vũ khí súng/kiếm; nhân vật khác chỉ nâng cấp vũ khí cơ bản đang có (nếu có)
        List<WeaponData> weaponPool = new List<WeaponData>();
        if (CharacterCatalog.UsesStandardWeaponCards) weaponPool.AddRange(availableWeapons);
        for (int e = 0; e < WeaponManager.Instance.equippedWeapons.Count; e++)
        {
            WeaponData ew = WeaponManager.Instance.equippedWeapons[e].data;
            if (ew != null && !weaponPool.Contains(ew)) weaponPool.Add(ew);
        }

        foreach (var w in weaponPool)
        {
            if (w == null || IsAlreadyEvolved(w)) continue;

            var equipped = WeaponManager.Instance.equippedWeapons.Find(x => x.data == w);
            Sprite wIcon = ExtractSpriteFromData(w);

            if (equipped != null && equipped.currentLevel < w.maxLevel)
            {
                int nextLv = equipped.currentLevel + 1;
                bool isEvo = evolutionOnlyWeapons.Contains(w);
                allChoices.Add(new UpgradeOption
                {
                    categoryTag = "VŨ KHÍ",
                    cardId = w.weaponId, group = "Weapons", shape = "ph_bar", useDataIcon = true,
                    cardName = w.weaponName, levelTag = "LV." + nextLv,
                    cardDesc = isEvo ? "Bản nâng cấp cuối cùng, mạnh hơn hẳn." : (w.useShortSlash ? "Nhát chém sắc và nặng tay hơn." : "Khẩu súng mạnh lên thấy rõ."),
                    title = $"{w.weaponName} (Lv.{nextLv}/{w.maxLevel})",
                    fullLabel = $"[Vũ Khí] {w.weaponName} (Lv.{nextLv})",
                    icon = wIcon,
                    rarity = isEvo ? PixelArtUITheme.ItemRarityTier.LegendaryGold : PixelArtUITheme.ItemRarityTier.RareBlue,
                    action = () => WeaponManager.Instance.AddOrUpgradeWeapon(w)
                });
            }
            else if (!evolutionOnlyWeapons.Contains(w) && equipped == null && WeaponManager.Instance.equippedWeapons.Count < LoadoutHUD.MaxGuns)
            {
                allChoices.Add(new UpgradeOption
                {
                    categoryTag = "VŨ KHÍ MỚI",
                    cardId = w.weaponId, group = "Weapons", shape = "ph_bar", useDataIcon = true,
                    cardName = w.weaponName, levelTag = "MỚI", cardDesc = "Thêm một khẩu súng mới vào túi đồ.",
                    title = $"{w.weaponName} (Lv.1/{w.maxLevel})",
                    fullLabel = $"[Vũ Khí] {w.weaponName} (Lv.1)",
                    icon = wIcon,
                    rarity = PixelArtUITheme.ItemRarityTier.RareBlue,
                    action = () => WeaponManager.Instance.AddOrUpgradeWeapon(w)
                });
            }
        }

        bool moveSpeedMaxed = IsMoveSpeedMaxed();
        bool statSlotsFull = CountStatSlots() >= LoadoutHUD.StatSlotCap;   // đầy ô CHỈ SỐ => chỉ nâng cấp thứ đã có
        foreach (var p in availablePassives)
        {
            if (p == null) continue;
            if (moveSpeedMaxed && IsSpeedRelatedPassive(p)) continue;

            var equipped = WeaponManager.Instance.equippedPassives.Find(x => x.data == p);
            if (equipped == null && statSlotsFull) continue;
            if (equipped == null || equipped.currentLevel < p.maxLevel)
            {
                int nextLv = equipped == null ? 1 : equipped.currentLevel + 1;
                allChoices.Add(new UpgradeOption
                {
                    categoryTag = "NỘI TẠI",
                    cardId = p.passiveId, group = "Passives", shape = "ph_ring", useDataIcon = true,
                    cardName = p.passiveName, levelTag = nextLv == 1 ? "MỚI" : "LV." + nextLv,
                    cardDesc = CardInfo.PassiveDesc(p.statEffect),
                    title = $"{p.passiveName} (Lv.{nextLv}/{p.maxLevel})",
                    fullLabel = $"[Nội Tại] {p.passiveName} (Lv.{nextLv})",
                    icon = ExtractSpriteFromData(p),
                    rarity = nextLv >= 3 ? PixelArtUITheme.ItemRarityTier.RareBlue : PixelArtUITheme.ItemRarityTier.CommonWhite,
                    action = () => WeaponManager.Instance.AddOrUpgradePassive(p)
                });
            }
        }

        // Arcana KHÔNG xuất hiện ở đây nữa (chỉ từ Rương / trang bị đầu màn).
        // Thay vào đó: Vũ khí đặc biệt (khiên xoay, boomerang, sét...)
        int specialStart = allChoices.Count;
        List<int> comboIndices = new List<int>();
        SpecialWeaponManager specialMgr = SpecialWeaponManager.Instance;
        if (specialMgr != null && availableSpecialWeapons != null)
        {
            for (int i = 0; i < availableSpecialWeapons.Count; i++)
            {
                SpecialWeaponData sw = availableSpecialWeapons[i];
                if (sw == null || !specialMgr.CanOffer(sw)) continue;

                int curLv = specialMgr.GetLevel(sw);
                int nextLv = curLv + 1;
                bool isNew = curLv == 0;
                bool combo = isNew && specialMgr.WouldCreateSynergy(sw);
                SpecialWeaponData captured = sw;

                allChoices.Add(new UpgradeOption
                {
                    categoryTag = isNew ? (combo ? "VŨ KHÍ ĐẶC BIỆT • COMBO!" : "VŨ KHÍ ĐẶC BIỆT") : "NÂNG CẤP ĐẶC BIỆT",
                    cardId = sw.kind.ToString(), group = "SpecialWeapons", shape = CardInfo.Special(sw.kind).shape, useDataIcon = true,
                    cardName = sw.weaponName, levelTag = isNew ? (combo ? "COMBO!" : "MỚI") : "LV." + nextLv,
                    cardDesc = CardInfo.Special(sw.kind).desc,
                    title = $"{sw.weaponName} (Lv.{nextLv}/{sw.maxLevel})",
                    fullLabel = $"[Đặc Biệt] {sw.weaponName} (Lv.{nextLv})",
                    icon = sw.icon,
                    rarity = isNew ? PixelArtUITheme.ItemRarityTier.LegendaryGold : PixelArtUITheme.ItemRarityTier.RareBlue,
                    action = () => specialMgr.AddOrUpgrade(captured)
                });
                if (combo) comboIndices.Add(allChoices.Count - 1);
            }
        }
        int specialCount = allChoices.Count - specialStart;

        allChoices.Add(new UpgradeOption
        {
            categoryTag = "CƠ BẢN",
            cardId = "basic_damage", group = "Cards", shape = "ph_triangle",
            cardName = "Thêm Sức Mạnh", cardDesc = "Đạn trúng đau hơn hẳn.", levelTag = "",
            title = "+10 Sát thương cơ bản",
            fullLabel = "[Cơ Bản] +10 Sát thương cơ bản",
            icon = bonusDamageIcon,
            rarity = PixelArtUITheme.ItemRarityTier.CommonWhite,
            action = () => { if (PlayerStats.Instance != null) PlayerStats.Instance.bonusDamage += 10f; }
        });

        if (!IsFireRateMaxed())
        {
            allChoices.Add(new UpgradeOption
            {
                categoryTag = "CƠ BẢN",
                cardId = "basic_firerate", group = "Cards", shape = "ph_bar",
                cardName = "Bắn Nhanh", cardDesc = "Bắn nhanh hơn, xả đạn liên tục.", levelTag = "",
                title = "+18% Tốc độ bắn",
                fullLabel = "[Cơ Bản] +18% Tốc độ bắn",
                icon = bonusFireRateIcon,
                rarity = PixelArtUITheme.ItemRarityTier.CommonWhite,
                action = () =>
                {
                    if (PlayerStats.Instance != null && PlayerStats.Instance.fireRateMultiplier < 3.6f)
                        PlayerStats.Instance.fireRateMultiplier = Mathf.Min(3.6f, PlayerStats.Instance.fireRateMultiplier + 0.18f);
                }
            });
        }

        allChoices.Add(new UpgradeOption
        {
            categoryTag = "CƠ BẢN",
            cardId = "basic_heal", group = "Cards", shape = "ph_circle",
            cardName = "Băng Cứu Thương", cardDesc = "Băng bó vết thương, lấy lại ít máu.", levelTag = "",
            title = "Hồi phục 45 Máu",
            fullLabel = "[Cơ Bản] Hồi phục 45 Máu",
            icon = bonusHealIcon,
            rarity = PixelArtUITheme.ItemRarityTier.CommonWhite,
            action = () => { if (PlayerHealth.Instance != null) PlayerHealth.Instance.Heal(45f); }
        });

        // ── THẺ CHỈ SỐ MỞ RỘNG (đánh đổi / nguyên tố / sinh tồn...) - xem StatCardLibrary ──
        int statStart = allChoices.Count;
        List<StatCard> statOffers = StatCardLibrary.RollOffers(statSlotsFull ? 40 : 5);
        if (statSlotsFull) statOffers.RemoveAll(c => c.Stacks <= 0);
        if (statOffers.Count > 5) statOffers.RemoveRange(5, statOffers.Count - 5);
        for (int i = 0; i < statOffers.Count; i++)
        {
            StatCard card = statOffers[i];
            Sprite statIcon = card.icon == StatCardIcon.Damage ? bonusDamageIcon
                            : (card.icon == StatCardIcon.FireRate ? bonusFireRateIcon : bonusHealIcon);
            CardInfo.Info ci;
            bool hasInfo = CardInfo.TryCard(card.id, out ci);
            allChoices.Add(new UpgradeOption
            {
                categoryTag = card.tag,
                cardId = card.id,
                group = card.tag == SignatureUpgrades.Tag ? "Signature" : "Cards",
                shape = hasInfo ? ci.shape : "ph_square",
                cardName = hasInfo ? ci.name : card.Title,
                cardDesc = hasInfo ? ci.desc : "",
                levelTag = card.Stacks > 0 ? "LV." + (card.Stacks + 1) : "",
                title = card.Title,
                fullLabel = $"[{card.tag}] {card.Title}",
                icon = statIcon,
                rarity = card.rarity,
                action = card.Apply
            });
        }
        int statCount = allChoices.Count - statStart;

        // Luôn giữ 1 thẻ chỉ số mở rộng trong danh sách để người chơi thấy chúng
        UpgradeOption guaranteedStat = default;
        bool hasGuaranteedStat = false;
        if (statCount > 0)
        {
            int sp = statStart + Random.Range(0, statCount);
            for (int si = statStart; si < allChoices.Count; si++)
                if (allChoices[si].categoryTag == SignatureUpgrades.Tag) { sp = si; break; }   // luôn ưu tiên thẻ đặc trưng
            guaranteedStat = allChoices[sp];
            allChoices.RemoveAt(sp);
            hasGuaranteedStat = true;
        }

        // Trộn ngẫu nhiên các thẻ, nhưng luôn giữ 1 thẻ Vũ Khí Đặc Biệt (nếu có) ở đầu danh sách
        UpgradeOption guaranteedSpecial = default;
        bool hasGuaranteedSpecial = false;
        if (specialCount > 0)
        {
            int pick = (comboIndices.Count > 0 && Random.value < 0.6f)
                ? comboIndices[Random.Range(0, comboIndices.Count)]
                : specialStart + Random.Range(0, specialCount);
            guaranteedSpecial = allChoices[pick];
            allChoices.RemoveAt(pick);
            hasGuaranteedSpecial = true;
        }
        for (int i = allChoices.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            UpgradeOption tmp = allChoices[i];
            allChoices[i] = allChoices[j];
            allChoices[j] = tmp;
        }
        if (hasGuaranteedStat) allChoices.Insert(0, guaranteedStat);
        if (hasGuaranteedSpecial) allChoices.Insert(0, guaranteedSpecial);

        // Luôn đúng 4 lựa chọn (hoặc ít hơn nếu hết thẻ), mỗi lựa chọn là 1 thẻ dọc
        int displayCount = Mathf.Min(allChoices.Count, 4);
        ShowVerticalCards(allChoices.GetRange(0, displayCount));
    }

    private void EnsureGridContainerAndButtons(int needed)
    {
        runtimeButtonPool.RemoveAll(b => b == null);
        if (runtimeButtonPool.Count == 0 || levelUpPanel == null) return;

        if (levelUpPanel.TryGetComponent(out RectTransform panelRt))
            panelRt.sizeDelta = new Vector2(960f, 450f);

        var wrongGrid = levelUpPanel.GetComponent<GridLayoutGroup>();
        if (wrongGrid != null) Destroy(wrongGrid);
        var wrongHlg = levelUpPanel.GetComponent<HorizontalLayoutGroup>();
        if (wrongHlg != null) Destroy(wrongHlg);
        var wrongVlg = levelUpPanel.GetComponent<VerticalLayoutGroup>();
        if (wrongVlg != null) Destroy(wrongVlg);

        if (cardsGridContainer == null)
        {
            Transform existing = levelUpPanel.transform.Find("CardsGridContainer");
            if (existing != null)
            {
                cardsGridContainer = existing as RectTransform;
            }
            else
            {
                GameObject gridObj = new GameObject("CardsGridContainer", typeof(RectTransform));
                gridObj.transform.SetParent(levelUpPanel.transform, false);
                cardsGridContainer = gridObj.GetComponent<RectTransform>();
                cardsGridContainer.anchorMin = new Vector2(0.04f, 0.06f);
                cardsGridContainer.anchorMax = new Vector2(0.96f, 0.80f);
                cardsGridContainer.offsetMin = Vector2.zero;
                cardsGridContainer.offsetMax = Vector2.zero;

                GridLayoutGroup grid = gridObj.AddComponent<GridLayoutGroup>();
                grid.spacing = new Vector2(18f, 14f);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 2;
                grid.childAlignment = TextAnchor.MiddleCenter;
            }
        }

        Canvas.ForceUpdateCanvases();
        GridLayoutGroup glg = cardsGridContainer.GetComponent<GridLayoutGroup>();
        if (glg != null)
        {
            float availW = cardsGridContainer.rect.width > 100f ? cardsGridContainer.rect.width : 880f;
            float availH = cardsGridContainer.rect.height > 100f ? cardsGridContainer.rect.height : 330f;
            float cellW = (availW - glg.spacing.x - 12f) * 0.5f;
            float cellH = Mathf.Clamp((availH - glg.spacing.y * 2f - 8f) / 3f, 76f, 98f);
            glg.cellSize = new Vector2(cellW, cellH);
        }

        for (int i = 0; i < runtimeButtonPool.Count; i++)
        {
            if (runtimeButtonPool[i] != null && runtimeButtonPool[i].transform.parent != cardsGridContainer)
                runtimeButtonPool[i].transform.SetParent(cardsGridContainer, false);
        }

        Button template = runtimeButtonPool[0];
        if (template == null) return;

        while (runtimeButtonPool.Count < needed)
        {
            Button clone = Instantiate(template, cardsGridContainer);
            clone.name = $"UpgradeCard_{runtimeButtonPool.Count + 1}";
            runtimeButtonPool.Add(clone);
        }
    }

    private Sprite ResolveArcanaSprite(ArcanaData arcana)
    {
        if (arcana == null) return null;
        Sprite art = ArtLookup.Try("Arcana", arcana.arcanaId);
        if (art != null) return art;
        if (arcana.icon != null && !IsSwordFallback(arcana.icon)) return arcana.icon;

        if (StatsHUD.Instance != null)
        {
            Sprite hudSp = StatsHUD.Instance.ResolveArcanaIcon(arcana);
            if (hudSp != null && !IsSwordFallback(hudSp)) return hudSp;
        }

        string[] candidateKeys = new[]
        {
            arcana.arcanaId,
            arcana.arcanaName,
            arcana.name,
            arcana.effectType == ArcanaEffectType.DoubleProjectile ? "A1" :
            arcana.effectType == ArcanaEffectType.VampirismCrit ? "A2" :
            arcana.effectType == ArcanaEffectType.SwiftFoot ? "A3" :
            arcana.effectType == ArcanaEffectType.RapidFire ? "A4" : ""
        };
        foreach (string k in candidateKeys)
        {
            if (string.IsNullOrEmpty(k)) continue;
            Sprite cached = PlayerProgressStore.GetCachedArcanaIcon(k);
            if (cached != null && !IsSwordFallback(cached)) return cached;
        }

        if (ChestSystem.Instance != null)
        {
            var fields = typeof(ChestSystem).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            foreach (var f in fields)
            {
                if (f.GetValue(ChestSystem.Instance) is System.Collections.IList list)
                {
                    foreach (var item in list)
                    {
                        if (item == null) continue;
                        Sprite foundSp = ExtractSpriteFromData(item);
                        if (foundSp == null || IsSwordFallback(foundSp)) continue;

                        string dump = "";
                        foreach (var subF in item.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                        {
                            if (subF.FieldType == typeof(string))
                                dump += " " + (subF.GetValue(item) as string);
                        }
                        dump = dump.ToLowerInvariant();

                        if (arcana.effectType == ArcanaEffectType.VampirismCrit && (dump.Contains("huyết") || dump.Contains("huyet") || dump.Contains("a2")))
                            return foundSp;
                        if (arcana.effectType == ArcanaEffectType.RapidFire && (dump.Contains("liên xạ") || dump.Contains("liên xa") || dump.Contains("lien xa") || dump.Contains("rapid") || dump.Contains("a4")))
                            return foundSp;
                        if (arcana.effectType == ArcanaEffectType.SwiftFoot && (dump.Contains("thần tốc") || dump.Contains("than toc") || dump.Contains("a3")))
                            return foundSp;
                        if (arcana.effectType == ArcanaEffectType.DoubleProjectile && (dump.Contains("song tia") || dump.Contains("a1")))
                            return foundSp;
                    }
                }
            }
        }

        return null;
    }

    private static bool IsSwordFallback(Sprite sp)
    {
        if (sp == null) return true;
        string n = sp.name.ToLowerInvariant();
        return n.Contains("sword") || n.Contains("pngtree") || n.Contains("kiem") || n.Contains("fallback") || n.Contains("default");
    }

    private static Sprite ExtractSpriteFromData(object dataObj)
    {
        if (dataObj == null) return null;
        var fields = dataObj.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        for (int i = 0; i < fields.Length; i++)
        {
            if (fields[i].FieldType == typeof(Sprite))
            {
                Sprite sp = fields[i].GetValue(dataObj) as Sprite;
                if (sp != null) return sp;
            }
        }
        return null;
    }

    private void SetupButton(Button btn, UpgradeOption opt)
    {
        TextMeshProUGUI[] texts = btn.GetComponentsInChildren<TextMeshProUGUI>(true);
        if (texts.Length >= 2)
        {
            // Sắp xếp toàn bộ Text trên nút từ trên xuống dưới theo tọa độ Y
            System.Array.Sort(texts, (a, b) => b.rectTransform.position.y.CompareTo(a.rectTransform.position.y));

            TextMeshProUGUI topTag = texts[0];
            TextMeshProUGUI mainTitle = texts[texts.Length - 1];

            Color tagColor = opt.rarity switch
            {
                PixelArtUITheme.ItemRarityTier.LegendaryGold => PixelArtUITheme.GoldHighlight,
                PixelArtUITheme.ItemRarityTier.RareBlue => new Color32(84, 214, 255, 255),
                _ => PixelArtUITheme.TextCream
            };

            topTag.text = opt.categoryTag;
            topTag.color = tagColor;

            // Nếu nút có từ 3 Text trở lên, ép sạch mọi Text nằm giữa thành cùng nhãn categoryTag (tránh sót chữ THẺ ARCANA cũ)
            for (int k = 1; k < texts.Length - 1; k++)
            {
                texts[k].text = opt.categoryTag;
                texts[k].color = tagColor;
            }

            mainTitle.text = opt.title;
            mainTitle.color = Color.white;
            mainTitle.fontSize = 20f;
        }
        else if (texts.Length == 1)
        {
            texts[0].text = opt.fullLabel;
            texts[0].color = Color.white;
            texts[0].fontSize = 20f;
        }

        Image[] images = btn.GetComponentsInChildren<Image>(true);
        foreach (var img in images)
        {
            if (img.gameObject == btn.gameObject) continue;
            string n = img.gameObject.name.ToLowerInvariant();

            if (n.Contains("frame") || n.Contains("slot") || n.Contains("border"))
            {
                PixelArtUITheme.ApplyItemRarityFrame(img, opt.rarity);
            }
            else
            {
                bool hasValidIcon = opt.icon != null && !IsSwordFallback(opt.icon);
                if (hasValidIcon)
                {
                    img.enabled = true;
                    img.sprite = opt.icon;
                    img.preserveAspect = true;
                    img.color = Color.white;
                }
                else
                {
                    img.enabled = false;
                }
            }
        }

        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() =>
        {
            AudioManager.Instance?.PlayConfirm();
            opt.action?.Invoke();
            GameLibrary.RecordUpgrade(opt.title, opt.fullLabel);
            if (TryShowPendingLevelUp()) return;
            levelUpPanel.SetActive(false);

            if (GamePauseManager.Instance != null)
                GamePauseManager.Instance.ReleasePause(PauseReason.LevelUp);
            else
                Time.timeScale = 1f;
        });
    }

    /// <summary>Nếu còn lần lên cấp đang chờ thì đổi sang bộ thẻ mới, giữ trạng thái tạm dừng.</summary>
    private bool TryShowPendingLevelUp()
    {
        if (pendingLevelUps <= 0 || levelUpPanel == null) return false;
        pendingLevelUps--;
        PopulateUpgradeChoices();
        return true;
    }

    private void UpdateUI()
    {
        if (expFillBar != null)
            expFillBar.fillAmount = (float)currentExp / expToNextLevel;
        if (levelText != null)
            levelText.text = $"LV {currentLevel}";
    }

    private void LateUpdate()
    {
        if (levelUpPanel == null || !levelUpPanel.activeSelf) return;

        for (int i = 0; i < runtimeButtonPool.Count; i++)
        {
            Button btn = runtimeButtonPool[i];
            if (btn == null || !btn.gameObject.activeInHierarchy) continue;

            TextMeshProUGUI[] texts = btn.GetComponentsInChildren<TextMeshProUGUI>(true);
            if (texts.Length == 0) continue;

            bool isBasicCard = false;
            for (int t = 0; t < texts.Length; t++)
            {
                string s = (texts[t].text ?? "").ToLowerInvariant();
                if (s.Contains("cơ bản") || s.Contains("co ban") || s.Contains("sát thương") || s.Contains("tốc độ bắn") || s.Contains("hồi phục") || s.Contains("+10") || s.Contains("+18%"))
                {
                    isBasicCard = true;
                    break;
                }
            }

            if (isBasicCard)
            {
                for (int t = 0; t < texts.Length; t++)
                {
                    string upper = (texts[t].text ?? "").ToUpperInvariant();
                    if (upper.Contains("ARCANA") || upper == "CƠ BẢN")
                    {
                        texts[t].text = "CƠ BẢN";
                        texts[t].color = PixelArtUITheme.TextCream;
                    }
                }
            }
        }
    }
}
