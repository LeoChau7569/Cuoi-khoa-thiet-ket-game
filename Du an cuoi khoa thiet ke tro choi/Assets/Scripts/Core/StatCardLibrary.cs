using System;
using System.Collections.Generic;
using UnityEngine;

public enum StatCardIcon { Damage, FireRate, Heal }

/// <summary>Một thẻ chỉ số mở rộng hiện khi lên cấp.</summary>
public class StatCard
{
    public string id;
    public string tag;                       // "ĐÁNH ĐỔI" (có cái giá), "CHỈ SỐ", "ĐẶC BIỆT", "NGUYÊN TỐ"...
    public string title;
    public Func<int, string> titleByLevel;   // tiêu đề theo cấp kế tiếp (tuỳ chọn)
    public int maxStacks = 3;
    public StatCardIcon icon = StatCardIcon.Damage;
    public PixelArtUITheme.ItemRarityTier rarity = PixelArtUITheme.ItemRarityTier.CommonWhite;
    public Func<bool> isAvailable;           // điều kiện để thẻ được đưa ra (null = luôn được)
    public Action<PlayerStats> effect;

    public string Title => titleByLevel != null ? titleByLevel(Stacks + 1) : title;

    public int Stacks => PlayerStats.Instance != null ? PlayerStats.Instance.GetCardStacks(id) : 0;

    /// <summary>Áp dụng hiệu ứng và ghi nhận thêm 1 tầng.</summary>
    public void Apply()
    {
        PlayerStats s = PlayerStats.Instance;
        if (s == null || Stacks >= maxStacks) return;
        effect(s);
        s.AddCardStack(id);
    }
}

/// <summary>
/// Danh sách thẻ chỉ số mở rộng. Muốn thêm thẻ mới: thêm 1 dòng Add(new StatCard {...}) trong Build().
/// LevelSystem gọi RollOffers() mỗi lần lên cấp.
/// </summary>
public static class StatCardLibrary
{
    private static List<StatCard> cards;

    public static List<StatCard> All
    {
        get
        {
            if (cards == null) cards = Build();
            return cards;
        }
    }

    /// <summary>Chọn ngẫu nhiên tối đa 'count' thẻ còn dùng được (chưa đủ tầng, thỏa điều kiện).</summary>
    public static List<StatCard> RollOffers(int count)
    {
        List<StatCard> pool = new List<StatCard>();
        List<StatCard> all = All;
        for (int i = 0; i < all.Count; i++)
        {
            StatCard c = all[i];
            if (c.Stacks >= c.maxStacks) continue;
            if (c.isAvailable != null && !c.isAvailable()) continue;
            pool.Add(c);
        }

        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            StatCard tmp = pool[i]; pool[i] = pool[j]; pool[j] = tmp;
        }

        if (pool.Count > count) pool.RemoveRange(count, pool.Count - count);
        return pool;
    }

    private static bool HasSpecials()
    {
        return SpecialWeaponManager.Instance != null && SpecialWeaponManager.Instance.equipped.Count > 0;
    }

    private static bool HasElement(SpecialElement el)
    {
        return SpecialWeaponManager.Instance != null && SpecialWeaponManager.Instance.HasElement(el);
    }

    private static List<StatCard> Build()
    {
        var list = new List<StatCard>();
        var rare = PixelArtUITheme.ItemRarityTier.RareBlue;
        var gold = PixelArtUITheme.ItemRarityTier.LegendaryGold;

        // ───────── ĐÁNH ĐỔI (được cái này, mất cái kia) ─────────
        list.Add(new StatCard
        {
            id = "heavy", tag = "ĐÁNH ĐỔI", title = "Đạn Nặng: +25% ST, -12% Tốc bắn",
            maxStacks = 3, icon = StatCardIcon.Damage, rarity = rare,
            effect = s => { s.damageMultiplier *= 1.25f; s.fireRateMultiplier = Mathf.Max(0.6f, s.fireRateMultiplier - 0.12f); }
        });
        list.Add(new StatCard
        {
            id = "overclock", tag = "ĐÁNH ĐỔI", title = "Siêu Xung: +25% Tốc bắn, -10% ST",
            maxStacks = 3, icon = StatCardIcon.FireRate, rarity = rare,
            isAvailable = () => PlayerStats.Instance != null && PlayerStats.Instance.fireRateMultiplier < 3.3f,
            effect = s => { s.fireRateMultiplier = Mathf.Min(3.6f, s.fireRateMultiplier + 0.25f); s.damageMultiplier *= 0.9f; }
        });
        list.Add(new StatCard
        {
            id = "barrage", tag = "ĐÁNH ĐỔI", title = "Loạt Đạn: +1 Đạn, -12% ST",
            maxStacks = 3, icon = StatCardIcon.Damage, rarity = rare,
            effect = s => { s.extraProjectiles += 1; s.damageMultiplier *= 0.88f; }
        });
        list.Add(new StatCard
        {
            id = "pierce", tag = "ĐÁNH ĐỔI", title = "Đạn Xuyên: +2 Xuyên, +10% ST, -8% Tốc bắn",
            maxStacks = 3, icon = StatCardIcon.Damage, rarity = rare,
            effect = s => { s.pierceBonus += 2; s.damageMultiplier *= 1.10f; s.fireRateMultiplier = Mathf.Max(0.6f, s.fireRateMultiplier - 0.08f); }
        });
        list.Add(new StatCard
        {
            id = "glass", tag = "ĐÁNH ĐỔI", title = "Pháo Thủy Tinh: +35% ST, -20 Máu tối đa",
            maxStacks = 2, icon = StatCardIcon.Damage, rarity = gold,
            isAvailable = () => PlayerHealth.Instance != null && PlayerHealth.Instance.MaxHp > 60f,
            effect = s => { s.damageMultiplier *= 1.35f; if (PlayerHealth.Instance != null) PlayerHealth.Instance.ReduceMaxHp(20f, 40f); }
        });

        // ───────── TẤN CÔNG ─────────
        list.Add(new StatCard
        {
            id = "lucky", tag = "CHỈ SỐ", title = "May Mắn: +8% Tỉ lệ Chí mạng",
            maxStacks = 4, icon = StatCardIcon.Damage,
            effect = s => s.critChance = Mathf.Min(0.6f, s.critChance + 0.08f)
        });
        list.Add(new StatCard
        {
            id = "deadly", tag = "CHỈ SỐ", title = "Đòn Hiểm: +40% ST Chí mạng",
            maxStacks = 3, icon = StatCardIcon.Damage,
            isAvailable = () => PlayerStats.Instance != null && (PlayerStats.Instance.critChance > 0f
                || (WeaponManager.Instance != null && WeaponManager.Instance.GetArcanaStackCount(ArcanaEffectType.VampirismCrit) > 0)),
            effect = s => s.critDamageMultiplier += 0.4f
        });

        // ───────── VŨ KHÍ ĐẶC BIỆT ─────────
        list.Add(new StatCard
        {
            id = "reach", tag = "CHỈ SỐ", title = "Lan Tỏa: +15% Vùng ảnh hưởng",
            maxStacks = 4, icon = StatCardIcon.Damage, isAvailable = HasSpecials,
            effect = s => s.areaMultiplier += 0.15f
        });
        list.Add(new StatCard
        {
            id = "slot", tag = "ĐẶC BIỆT", title = "Mở Rộng: +1 Ô Vũ Khí Đặc Biệt",
            maxStacks = 2, icon = StatCardIcon.Damage, rarity = gold,
            isAvailable = () => SpecialWeaponManager.Instance != null
                && SpecialWeaponManager.Instance.equipped.Count >= SpecialWeaponManager.Instance.MaxSlots
                && SpecialWeaponManager.Instance.MaxSlots < 6,
            effect = s => s.extraSpecialSlots += 1
        });

        // ───────── NGUYÊN TỐ (chỉ hiện khi bạn có vũ khí mang nguyên tố đó) ─────────
        list.Add(new StatCard
        {
            id = "pyro", tag = "NGUYÊN TỐ", title = "Hỏa Thuật: +40% Sát thương Cháy",
            maxStacks = 3, icon = StatCardIcon.Damage, rarity = rare,
            isAvailable = () => HasElement(SpecialElement.Fire),
            effect = s => s.burnPower += 0.4f
        });
        list.Add(new StatCard
        {
            id = "deepfreeze", tag = "NGUYÊN TỐ", title = "Băng Giá Sâu: Làm chậm mạnh & lâu hơn",
            maxStacks = 3, icon = StatCardIcon.Damage, rarity = rare,
            isAvailable = () => HasElement(SpecialElement.Frost),
            effect = s => s.chillPower += 0.3f
        });
        list.Add(new StatCard
        {
            id = "static", tag = "NGUYÊN TỐ", title = "Tĩnh Điện: Quái nhiễm điện +10% ST nhận",
            maxStacks = 3, icon = StatCardIcon.Damage, rarity = rare,
            isAvailable = () => HasElement(SpecialElement.Lightning),
            effect = s => s.shockBonus += 0.1f
        });

        // ───────── SINH TỒN & TIỆN ÍCH ─────────
        list.Add(new StatCard
        {
            id = "vitality", tag = "CHỈ SỐ", title = "Sinh Lực: +25 Máu tối đa",
            maxStacks = 5, icon = StatCardIcon.Heal,
            effect = s => { if (PlayerHealth.Instance != null) PlayerHealth.Instance.AddMaxHp(25f, true); }
        });
        list.Add(new StatCard
        {
            id = "regen", tag = "CHỈ SỐ", title = "Hồi Phục: +0.4 Máu mỗi giây",
            maxStacks = 4, icon = StatCardIcon.Heal,
            effect = s => s.regenPerSecond += 0.4f
        });
        list.Add(new StatCard
        {
            id = "armor", tag = "CHỈ SỐ", title = "Giáp Sắt: -8% Sát thương nhận",
            maxStacks = 4, icon = StatCardIcon.Heal,
            effect = s => s.damageTakenMultiplier = Mathf.Max(0.6f, s.damageTakenMultiplier - 0.08f)
        });
        list.Add(new StatCard
        {
            id = "magnet", tag = "CHỈ SỐ", title = "Nam Châm: +30% Tầm hút EXP",
            maxStacks = 3, icon = StatCardIcon.FireRate,
            effect = s => s.pickupRadiusMultiplier += 0.3f
        });
        list.Add(new StatCard
        {
            id = "wind", tag = "CHỈ SỐ", title = "Gió Cuốn: +12% Tốc độ chạy",
            maxStacks = 4, icon = StatCardIcon.FireRate,
            effect = s => s.moveSpeedMultiplier = Mathf.Min(2f, s.moveSpeedMultiplier + 0.12f)
        });

        SignatureUpgrades.AddCards(list);   // nâng cấp đặc trưng theo nhân vật
        return list;
    }
}
