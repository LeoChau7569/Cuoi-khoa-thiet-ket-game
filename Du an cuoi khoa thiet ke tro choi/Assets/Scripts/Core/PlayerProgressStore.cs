using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ArcanaCardConfig
{
    public string arcanaId = "SongTia";
    public string title = "Song Tia Tối Thượng";
    [TextArea(1, 2)] public string description = "Nhân đôi số tia đạn bắn ra (x2/tầng). Nguyên liệu tiến hóa Đại Pháo Vô Cực.";
    public Sprite cardIcon;

    [Header("ScriptableObject gốc (Tùy chọn)")]
    public ArcanaData arcanaDataAsset;

    [Header("Chỉ số cộng thêm khi trang bị thẻ này")]
    public bool enableDoubleProjectile = false;
    public float bonusDamage = 0f;
    public float bonusFireRateMultiplier = 0f;
    public float bonusMoveSpeedMultiplier = 0f;
    public float bonusMaxHp = 0f;
}

public static class PlayerProgressStore
{
    // ── Bộ nhớ đệm PlayerPrefs (số nguyên) ──
    // PlayerPrefs trên Windows đọc từ Registry: rất chậm nếu gọi mỗi khung hình (HUD đọc Gold, WaveDirector đọc chế độ chơi...).
    private static readonly System.Collections.Generic.Dictionary<string, int> intCache = new System.Collections.Generic.Dictionary<string, int>();
    private static bool quitHooked;

    private static int GetIntC(string key, int def)
    {
        if (intCache.TryGetValue(key, out int v)) return v;
        v = PlayerPrefs.GetInt(key, def);
        intCache[key] = v;
        return v;
    }

    private static void SetIntC(string key, int value)
    {
        intCache[key] = value;
        PlayerPrefs.SetInt(key, value);
        if (!quitHooked) { quitHooked = true; Application.quitting += PlayerPrefs.Save; }
    }

    /// <summary>3 chế độ: Dễ 5 phút / Thường 10 phút (mặc định) / Khó 15 phút.</summary>
    public static readonly int[] RunDurationMilestones = { 5, 10, 15 };
    public static readonly string[] RunModeNames = { "DỄ", "THƯỜNG", "KHÓ" };
    public static readonly string[] RunModeBlurbs =
    {
        "Ván ngắn, quái thưa. Hợp để làm quen tay.",
        "Vừa sức, không quá gấp. Cứ vào là chơi được.",
        "Ván dài, quái đông và hung hăng hơn."
    };

    /// <summary>Chỉ số chế độ hiện tại: 0 = Dễ, 1 = Thường, 2 = Khó.</summary>
    public static int RunModeIndex
    {
        get
        {
            int m = SelectedRunDurationMinutes;
            return m <= 5 ? 0 : (m <= 10 ? 1 : 2);
        }
    }

    /// <summary>Nhân khoảng cách giữa các đợt quái (lớn = quái ra thưa hơn).</summary>
    public static float SpawnIntervalMultiplier => RunModeIndex == 0 ? 1.25f : (RunModeIndex == 2 ? 0.85f : 1f);
    /// <summary>Nhân giới hạn số quái cùng lúc.</summary>
    public static float EnemyCapMultiplier => RunModeIndex == 0 ? 0.85f : (RunModeIndex == 2 ? 1.12f : 1f);

    private const string GoldKey = "S2D_Gold";
    private const string HasSaveKey = "S2D_HasSave";
    private const string DurationMinKey = "S2D_RunDurationMin";
    private const string HasDurationKey = "S2D_HasRunDuration";
    private const string MapKey = "S2D_MapIdx";
    private const string CharKey = "S2D_CharIdx";
    private const string EquippedArcanaKey = "S2D_EquippedArcanaId";
    private const string UnlockedArcanasKey = "S2D_UnlockedArcanas";
    private const string DeckCatalogCacheKey = "S2D_ArcanaDeckCache";

    private const string UpgDmgKey = "S2D_UpgDmg";
    private const string UpgAspdKey = "S2D_UpgAspd";
    private const string UpgSpdKey = "S2D_UpgSpd";
    private const string UpgHpKey = "S2D_UpgHp";

    private const string MaxLevelKey = "S2D_Stat_MaxLv";
    private const string Lv15ReachCountKey = "S2D_Stat_Lv15Count";
    private const string ChestsOpenedKey = "S2D_Stat_Chests";
    private const string BossDefeatedKey = "S2D_Stat_Bosses";

    private const string FullscreenKey = "S2D_Gfx_Fullscreen";
    private const string TargetFpsKey = "S2D_Gfx_Fps";
    private const string ScreenShakeKey = "S2D_Gfx_Shake";
    private const string DamageNumbersKey = "S2D_Gfx_DmgNum";
    private const string AutoPauseFocusKey = "S2D_Gp_AutoPause";

    private static readonly Dictionary<string, Sprite> cachedArcanaSprites = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
    private static List<ArcanaCardConfig> runtimeDeckCache;
    private static bool recordedTargetLevelInCurrentRun = false;

    public static event Action OnProgressChanged;

    // ── ĐỌC CẤU HÌNH TỪ INSPECTOR (CÓ DỰ PHÒNG NẾU CHƯA GẮN CONFIG) ──
    public static int MaxUpgradeLevel => GameBalanceConfig.Instance != null ? GameBalanceConfig.Instance.MaxUpgradeLevel : 10;
    public static int DmgBaseCost => GameBalanceConfig.Instance != null ? GameBalanceConfig.Instance.DmgBaseCost : 100;
    public static int AspdBaseCost => GameBalanceConfig.Instance != null ? GameBalanceConfig.Instance.AspdBaseCost : 120;
    public static int SpdBaseCost => GameBalanceConfig.Instance != null ? GameBalanceConfig.Instance.SpdBaseCost : 100;
    public static int HpBaseCost => GameBalanceConfig.Instance != null ? GameBalanceConfig.Instance.HpBaseCost : 100;

    public static float DmgPerLevel => GameBalanceConfig.Instance != null ? GameBalanceConfig.Instance.DmgPerLevel : 1f;
    public static float AspdPerLevel => GameBalanceConfig.Instance != null ? GameBalanceConfig.Instance.AspdPerLevel : 0.01f;
    public static float SpdPerLevel => GameBalanceConfig.Instance != null ? GameBalanceConfig.Instance.SpdPerLevel : 0.01f;
    public static float HpPerLevel => GameBalanceConfig.Instance != null ? GameBalanceConfig.Instance.HpPerLevel : 5f;

    public static int TargetLevelForMilestone => GameBalanceConfig.Instance != null ? GameBalanceConfig.Instance.TargetLevelForMilestone : 15;
    public static int Lv15ReachCountGoal => GameBalanceConfig.Instance != null ? GameBalanceConfig.Instance.Lv15ReachCountGoal : 15;
    public static int ChestOpenGoal => GameBalanceConfig.Instance != null ? GameBalanceConfig.Instance.ChestOpenGoal : 60;
    public static int BossDefeatGoal => GameBalanceConfig.Instance != null ? GameBalanceConfig.Instance.BossDefeatGoal : 15;

    public static float Char1BonusAspd => GameBalanceConfig.Instance != null ? GameBalanceConfig.Instance.Char1BonusAspd : 0.15f;
    public static float Char3BonusDmg => GameBalanceConfig.Instance != null ? GameBalanceConfig.Instance.Char3BonusDmg : 15f;

    public static bool HasSavedProgress => GetIntC(HasSaveKey, 0) == 1;
    public static bool HasSelectedDuration => GetIntC(HasDurationKey, 0) == 1;

    public static int Gold
    {
        get => GetIntC(GoldKey, 500);
        set { SetIntC(GoldKey, Mathf.Max(0, value)); MarkSaved(); }
    }

    public static int SelectedRunDurationMinutes
    {
        get
        {
            int stored = GetIntC(DurationMinKey, 10);
            return stored <= 7 ? 5 : (stored <= 12 ? 10 : 15);   // dữ liệu cũ (3..30 phút) tự quy về 3 chế độ
        }
        set
        {
            SetIntC(DurationMinKey, value <= 7 ? 5 : (value <= 12 ? 10 : 15));
            SetIntC(HasDurationKey, 1);
            MarkSaved();
        }
    }

    public static float SelectedRunDurationSeconds => SelectedRunDurationMinutes * 60f;

    public static int SelectedMapIndex
    {
        get => Mathf.Clamp(GetIntC(MapKey, 0), 0, 1);
        set { SetIntC(MapKey, Mathf.Clamp(value, 0, 1)); MarkSaved(); }
    }

    public static int SelectedCharacterIndex
    {
        get => Mathf.Clamp(GetIntC(CharKey, 0), 0, CharacterCatalog.Count - 1);
        set { SetIntC(CharKey, Mathf.Clamp(value, 0, CharacterCatalog.Count - 1)); MarkSaved(); }
    }

    public static string EquippedArcanaId
    {
        get => NormalizeArcanaId(PlayerPrefs.GetString(EquippedArcanaKey, ""));
        set { PlayerPrefs.SetString(EquippedArcanaKey, NormalizeArcanaId(value)); MarkSaved(); }
    }

    public static int EquippedArcanaIndex => string.IsNullOrEmpty(EquippedArcanaId) ? -1 : 0;

    public static void ResetRunSessionFlags()
    {
        recordedTargetLevelInCurrentRun = false;
    }

    /// <summary>
    /// Gom mọi mã/tên cũ (A1..A4, tên tiếng Việt, ID cũ) về đúng 4 mã chuẩn duy nhất,
    /// loại bỏ hoàn toàn thẻ rác để không bao giờ bị trùng thẻ hay sai tổng số 4/4.
    /// </summary>
    public static string NormalizeArcanaId(string rawIdOrName)
    {
        if (string.IsNullOrWhiteSpace(rawIdOrName)) return "";
        string lower = rawIdOrName.Trim().ToLowerInvariant();

        if (lower.Contains("cơ bản") || lower.Contains("co ban") || lower.Contains("basic") || lower.Contains("+10") || lower.Contains("hồi"))
            return "";

        if (lower == "a1" || lower.Contains("songtia") || lower.Contains("song tia") || lower.Contains("double"))
            return "SongTia";
        if (lower == "a2" || lower.Contains("huyetkhe") || lower.Contains("huyết khế") || lower.Contains("huyet khe") || lower.Contains("vampir"))
            return "HuyetKhe";
        if (lower == "a3" || lower.Contains("thantoc") || lower.Contains("thần tốc") || lower.Contains("than toc") || lower.Contains("swift"))
            return "ThanToc";
        if (lower == "a4" || lower.Contains("lienxa") || lower.Contains("liên xạ") || lower.Contains("lien xa") || lower.Contains("rapid"))
            return "LienXa";

        return "";
    }

    // ── ĐỒNG BỘ BỘ 4 THẺ ARCANA CHUẨN CHỈ SỐ ───────────────────
    public static void SyncArcanaDeckFromChestSystem(List<ArcanaCardConfig> deck)
    {
        List<ArcanaCardConfig> sanitized = BuildCanonicalFourArcanaDeck(deck);
        runtimeDeckCache = sanitized;

        List<string> serializedEntries = new List<string>(4);
        for (int i = 0; i < sanitized.Count; i++)
        {
            ArcanaCardConfig c = sanitized[i];
            if (c.cardIcon != null)
                cachedArcanaSprites[c.arcanaId] = c.cardIcon;

            string safeTitle = (c.title ?? c.arcanaId).Replace("|", " ").Replace(";", " ");
            string safeDesc = (c.description ?? "").Replace("|", " ").Replace(";", " ");
            serializedEntries.Add($"{c.arcanaId};{safeTitle};{safeDesc}");
        }

        PlayerPrefs.SetString(DeckCatalogCacheKey, string.Join("|", serializedEntries));
        PlayerPrefs.Save();
    }

    public static List<ArcanaCardConfig> GetAvailableArcanaDeck()
    {
        if (runtimeDeckCache != null && runtimeDeckCache.Count == 4)
            return runtimeDeckCache;

        List<ArcanaCardConfig> loaded = new List<ArcanaCardConfig>();
        string raw = PlayerPrefs.GetString(DeckCatalogCacheKey, "");

        if (!string.IsNullOrWhiteSpace(raw))
        {
            string[] items = raw.Split('|');
            for (int i = 0; i < items.Length; i++)
            {
                string[] parts = items[i].Split(';');
                if (parts.Length >= 2 && !string.IsNullOrWhiteSpace(parts[0]))
                {
                    string normId = NormalizeArcanaId($"{parts[0]} {parts[1]}");
                    if (string.IsNullOrEmpty(normId)) continue;

                    cachedArcanaSprites.TryGetValue(normId, out Sprite sp);
                    loaded.Add(new ArcanaCardConfig
                    {
                        arcanaId = normId,
                        title = parts[1].Trim(),
                        cardIcon = sp
                    });
                }
            }
        }

        runtimeDeckCache = BuildCanonicalFourArcanaDeck(loaded);
        return runtimeDeckCache;
    }

    /// <summary>
    /// Bộ 4 Thẻ Arcana chuẩn đồng bộ 100% thông số thực tế trong WeaponManager.cs
    /// </summary>
    private static List<ArcanaCardConfig> BuildCanonicalFourArcanaDeck(List<ArcanaCardConfig> source)
    {
        if (source != null)
        {
            for (int i = 0; i < source.Count; i++)
            {
                ArcanaCardConfig c = source[i];
                if (c == null) continue;
                string normId = NormalizeArcanaId($"{c.arcanaId} {c.title}");
                if (!string.IsNullOrEmpty(normId) && c.cardIcon != null)
                    cachedArcanaSprites[normId] = c.cardIcon;
            }
        }

        cachedArcanaSprites.TryGetValue("SongTia", out Sprite spSongTia);
        cachedArcanaSprites.TryGetValue("HuyetKhe", out Sprite spHuyetKhe);
        cachedArcanaSprites.TryGetValue("ThanToc", out Sprite spThanToc);
        cachedArcanaSprites.TryGetValue("LienXa", out Sprite spLienXa);

        return new List<ArcanaCardConfig>(4)
        {
            new ArcanaCardConfig
            {
                arcanaId = "SongTia",
                title = "Song Tia Tối Thượng",
                description = "Nhân đôi số tia đạn bắn ra (x2/tầng). Nguyên liệu tiến hóa Đại Pháo Vô Cực.",
                cardIcon = spSongTia,
                enableDoubleProjectile = true
            },
            new ArcanaCardConfig
            {
                arcanaId = "HuyetKhe",
                title = "Huyết Khế Cuồng Nộ",
                description = "+10% Chí mạng (1.65x DMG) & Hồi 2 HP mỗi 40 mạng hạ gục.",
                cardIcon = spHuyetKhe
            },
            new ArcanaCardConfig
            {
                arcanaId = "ThanToc",
                title = "Bước Chân Thần Tốc",
                description = "+22% Tốc độ di chuyển (+SPD) linh hoạt né đòn Boss.",
                cardIcon = spThanToc
            },
            new ArcanaCardConfig
            {
                arcanaId = "LienXa",
                title = "Xung Nhịp Liên Xạ",
                description = "+30% Tốc độ bắn (+ASPD) dồn sát thương cực nhanh.",
                cardIcon = spLienXa
            }
        };
    }

    public static Sprite GetCachedArcanaIcon(string arcanaId)
    {
        string norm = NormalizeArcanaId(arcanaId);
        if (string.IsNullOrEmpty(norm)) return null;
        cachedArcanaSprites.TryGetValue(norm, out Sprite sp);
        return sp;
    }

    public static List<string> GetUnlockedArcanaIds()
    {
        string raw = PlayerPrefs.GetString(UnlockedArcanasKey, "");
        List<string> list = new List<string>(4);
        if (string.IsNullOrWhiteSpace(raw)) return list;

        string[] parts = raw.Split('|');
        bool dirty = false;
        for (int i = 0; i < parts.Length; i++)
        {
            string norm = NormalizeArcanaId(parts[i]);
            if (!string.IsNullOrEmpty(norm))
            {
                if (!list.Contains(norm))
                    list.Add(norm);
                else
                    dirty = true;
            }
            else if (!string.IsNullOrWhiteSpace(parts[i]))
            {
                dirty = true;
            }
        }

        if (dirty)
        {
            PlayerPrefs.SetString(UnlockedArcanasKey, string.Join("|", list));
            PlayerPrefs.Save();
        }

        return list;
    }

    public static bool IsArcanaUnlocked(string arcanaId)
    {
        string norm = NormalizeArcanaId(arcanaId);
        if (string.IsNullOrEmpty(norm)) return false;
        if (GameLibrary.DevUnlockAll) return true;
        List<string> unlocked = GetUnlockedArcanaIds();
        return unlocked.Contains(norm);
    }

    public static void UnlockArcanaById(string arcanaId)
    {
        string norm = NormalizeArcanaId(arcanaId);
        if (string.IsNullOrEmpty(norm)) return;

        List<string> list = GetUnlockedArcanaIds();
        if (!list.Contains(norm))
        {
            list.Add(norm);
            PlayerPrefs.SetString(UnlockedArcanasKey, string.Join("|", list));
            MarkSaved();
        }
    }

    public static string TryUnlockRandomLockedArcana()
    {
        List<ArcanaCardConfig> deck = GetAvailableArcanaDeck();
        List<string> lockedPool = new List<string>();
        for (int i = 0; i < deck.Count; i++)
        {
            if (deck[i] != null && !IsArcanaUnlocked(deck[i].arcanaId))
                lockedPool.Add(deck[i].arcanaId);
        }
        if (lockedPool.Count == 0) return null;

        string chosenId = lockedPool[UnityEngine.Random.Range(0, lockedPool.Count)];
        UnlockArcanaById(chosenId);
        return chosenId;
    }

    public static void HandleArcanaInRun(ArcanaData arcana)
    {
        if (arcana == null) return;

        string normId = arcana.effectType switch
        {
            ArcanaEffectType.DoubleProjectile => "SongTia",
            ArcanaEffectType.VampirismCrit => "HuyetKhe",
            ArcanaEffectType.SwiftFoot => "ThanToc",
            ArcanaEffectType.RapidFire => "LienXa",
            _ => NormalizeArcanaId($"{arcana.arcanaId} {arcana.arcanaName}")
        };

        if (!string.IsNullOrEmpty(normId))
        {
            Sprite artIcon = ArtLookup.Try("Arcana", normId);
            if (artIcon != null || arcana.icon != null)
                cachedArcanaSprites[normId] = artIcon != null ? artIcon : arcana.icon;
            UnlockArcanaById(normId);
        }

        if (WeaponManager.Instance != null)
        {
            bool alreadyEquipped = WeaponManager.Instance.activeArcanas != null && WeaponManager.Instance.activeArcanas.Count > 0;
            if (!alreadyEquipped)
            {
                WeaponManager.Instance.AddArcana(arcana);
            }
        }
        GameLibrary.SnapshotRunArcana();
    }

    public static void ApplySingleArcanaEffectToPlayer(ArcanaCardConfig card)
    {
        if (card == null || WeaponManager.Instance == null) return;
        string normId = NormalizeArcanaId($"{card.arcanaId} {card.title}");
        if (string.IsNullOrEmpty(normId)) return;

        // Giao toàn bộ cho WeaponManager.AddArcana() xử lý 1 lần duy nhất để không bị cộng đúp chỉ số
        if (card.arcanaDataAsset != null)
        {
            WeaponManager.Instance.AddArcana(card.arcanaDataAsset);
            return;
        }

        ArcanaData runtimeArcana = ScriptableObject.CreateInstance<ArcanaData>();
        runtimeArcana.arcanaId = normId;
        runtimeArcana.arcanaName = card.title;
        runtimeArcana.effectType = normId switch
        {
            "SongTia" => ArcanaEffectType.DoubleProjectile,
            "HuyetKhe" => ArcanaEffectType.VampirismCrit,
            "ThanToc" => ArcanaEffectType.SwiftFoot,
            "LienXa" => ArcanaEffectType.RapidFire,
            _ => ArcanaEffectType.DoubleProjectile
        };

        WeaponManager.Instance.AddArcana(runtimeArcana);
    }

    // ── NÂNG CẤP BASE STAT & THỬ THÁCH NHÂN VẬT ─────────────────
    public static int UpgradeDmgLevel
    {
        get => Mathf.Clamp(GetIntC(UpgDmgKey, 0), 0, MaxUpgradeLevel);
        set { SetIntC(UpgDmgKey, Mathf.Clamp(value, 0, MaxUpgradeLevel)); MarkSaved(); }
    }

    public static int UpgradeAspdLevel
    {
        get => Mathf.Clamp(GetIntC(UpgAspdKey, 0), 0, MaxUpgradeLevel);
        set { SetIntC(UpgAspdKey, Mathf.Clamp(value, 0, MaxUpgradeLevel)); MarkSaved(); }
    }

    public static int UpgradeSpdLevel
    {
        get => Mathf.Clamp(GetIntC(UpgSpdKey, 0), 0, MaxUpgradeLevel);
        set { SetIntC(UpgSpdKey, Mathf.Clamp(value, 0, MaxUpgradeLevel)); MarkSaved(); }
    }

    public static int UpgradeHpLevel
    {
        get => Mathf.Clamp(GetIntC(UpgHpKey, 0), 0, MaxUpgradeLevel);
        set { SetIntC(UpgHpKey, Mathf.Clamp(value, 0, MaxUpgradeLevel)); MarkSaved(); }
    }

    public static int MaxLevelReached => GetIntC(MaxLevelKey, 1);
    public static int Lv15ReachCount => GetIntC(Lv15ReachCountKey, 0);
    public static int TotalChestsOpened => GetIntC(ChestsOpenedKey, 0);
    public static int BossesDefeated => GetIntC(BossDefeatedKey, 0);

    public static bool IsCharacterUnlocked(int charIndex)
    {
        // 5 nhân vật đều mở sẵn để dễ thử. Muốn khóa lại: trả về điều kiện (ví dụ TotalChestsOpened >= ChestOpenGoal) cho chỉ số tương ứng.
        return charIndex >= 0 && charIndex < CharacterCatalog.Count;
    }

    public static void RecordLevelReached(int level)
    {
        bool changed = false;
        if (level > MaxLevelReached)
        {
            SetIntC(MaxLevelKey, level);
            changed = true;
        }

        if (!recordedTargetLevelInCurrentRun && level >= TargetLevelForMilestone)
        {
            recordedTargetLevelInCurrentRun = true;
            SetIntC(Lv15ReachCountKey, Lv15ReachCount + 1);
            changed = true;
        }

        // không ghi đĩa ngay mỗi lần lên cấp (gây khựng); lưu khi hết trận / thoát game
    }

    public static void RecordChestOpened()
    {
        SetIntC(ChestsOpenedKey, TotalChestsOpened + 1);   // ghi đĩa khi hết trận / thoát game (tránh khựng khi mở rương)
    }

    public static void RecordBossDefeated()
    {
        SetIntC(BossDefeatedKey, BossesDefeated + 1);
        PlayerPrefs.Save();
    }

    // ── GRAPHICS & GAMEPLAY SETTINGS ────────────────────────────
    public static bool IsFullscreen
    {
        get => GetIntC(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        set
        {
            SetIntC(FullscreenKey, value ? 1 : 0);
            if (value)
            {
                Resolution native = Screen.currentResolution;
                Screen.SetResolution(native.width, native.height, FullScreenMode.FullScreenWindow);
            }
            else
            {
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            }
            PlayerPrefs.Save();
        }
    }

    public static int TargetFps
    {
        get => GetIntC(TargetFpsKey, 60);
        set { SetIntC(TargetFpsKey, value); Application.targetFrameRate = value; PlayerPrefs.Save(); }
    }

    public static bool EnableScreenShake
    {
        get => GetIntC(ScreenShakeKey, 1) == 1;
        set { SetIntC(ScreenShakeKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static bool ShowDamageNumbers
    {
        get => GetIntC(DamageNumbersKey, 1) == 1;
        set { SetIntC(DamageNumbersKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static bool AutoPauseOnFocusLoss
    {
        get => GetIntC(AutoPauseFocusKey, 1) == 1;
        set { SetIntC(AutoPauseFocusKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static void ApplySystemSettingsOnBoot()
    {
        Application.targetFrameRate = TargetFps;
    }

    public static void ResetSystemSettingsToDefault()
    {
        IsFullscreen = false;
        TargetFps = 60;
        EnableScreenShake = true;
        ShowDamageNumbers = true;
        AutoPauseOnFocusLoss = true;
    }

    public static void ApplyLoadoutToActivePlayer()
    {
        ResetRunSessionFlags();

        if (PlayerStats.Instance != null)
        {
            PlayerStats.Instance.bonusDamage += UpgradeDmgLevel * DmgPerLevel;
            PlayerStats.Instance.fireRateMultiplier += UpgradeAspdLevel * AspdPerLevel;
            PlayerStats.Instance.moveSpeedMultiplier += UpgradeSpdLevel * SpdPerLevel;

            if (IsCharacterUnlocked(SelectedCharacterIndex))
            {
                if (SelectedCharacterIndex == 1) PlayerStats.Instance.fireRateMultiplier += Char1BonusAspd;
                CharacterCatalog.Info ci = CharacterCatalog.Selected;
                PlayerStats.Instance.fireRateMultiplier += ci.bonusAspd;
                PlayerStats.Instance.bonusDamage += ci.bonusDamage;
                PlayerStats.Instance.areaMultiplier += ci.bonusArea;
            }
        }

        string eqArcana = EquippedArcanaId;
        if (string.IsNullOrEmpty(eqArcana) || !IsArcanaUnlocked(eqArcana)) return;

        List<ArcanaCardConfig> deck = GetAvailableArcanaDeck();
        for (int i = 0; i < deck.Count; i++)
        {
            if (string.Equals(deck[i].arcanaId, eqArcana, StringComparison.OrdinalIgnoreCase))
            {
                ApplySingleArcanaEffectToPlayer(deck[i]);
                break;
            }
        }
    }

    private static void MarkSaved()
    {
        SetIntC(HasSaveKey, 1);
        PlayerPrefs.Save();
        OnProgressChanged?.Invoke();
    }
}