using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Nâng cấp ĐẶC TRƯNG của từng nhân vật (chỉ hiện trong thẻ lên cấp của nhân vật đó).
///
///  Nhân vật 0 - Pháp Sư Áo Xanh (Lửa / Thánh):
///    1. Hỏa Ấn        : mọi đòn trúng đều thiêu đốt quái.
///    2. Thánh Quang   : định kỳ giáng chùm sáng thánh xuống các quái gần nhất.
///    3. Ngọn Lửa Thanh Tẩy: quái chết khi đang cháy sẽ nổ lửa thánh, lan lửa sang quái kế bên.
///
///  Nhân vật 1 - Sát Thủ Bóng Đêm (Sát thương theo thời gian):
///    1. Nhát Cắt Độc  : mọi đòn trúng đều tẩm độc (cộng dồn).
///    2. Xuất Huyết    : mọi đòn trúng đều gây chảy máu (tỉ lệ theo sát thương đòn đánh).
///    3. Dịch Hạch     : quái chết khi đang trúng độc / chảy máu sẽ lây bệnh sang quái xung quanh.
///
/// Mỗi nâng cấp có tối đa 3 cấp. Hook gọi từ Bullet, SpecialWeaponManager và EnemyController.Die.
/// </summary>
public static class SignatureUpgrades
{
    public const string Tag = "ĐẶC TRƯNG";
    public const int HeroIndex = 0;
    public const int RogueIndex = 1;

    public const string IdBrand = "sig_brand";
    public const string IdSmite = "sig_smite";
    public const string IdPyre = "sig_pyre";
    public const string IdVenom = "sig_venom";
    public const string IdBleed = "sig_bleed";
    public const string IdPlague = "sig_plague";

    private static readonly List<EnemyController> buf = new List<EnemyController>(48);
    private static int chainDepth;

    public static int Stacks(string id)
    {
        return PlayerStats.Instance != null ? PlayerStats.Instance.GetCardStacks(id) : 0;
    }

    private static bool IsHero() { return PlayerProgressStore.SelectedCharacterIndex == HeroIndex; }
    private static bool IsRogue() { return PlayerProgressStore.SelectedCharacterIndex == RogueIndex; }

    /// <summary>Thêm 6 thẻ đặc trưng vào danh sách thẻ chỉ số.</summary>
    public static void AddCards(List<StatCard> list)
    {
        var gold = PixelArtUITheme.ItemRarityTier.LegendaryGold;

        // ───────── PHÁP SƯ: LỬA / THÁNH ─────────
        list.Add(new StatCard
        {
            id = IdBrand, tag = Tag, maxStacks = 3, icon = StatCardIcon.Damage, rarity = gold,
            isAvailable = IsHero,
            titleByLevel = lv => "Hỏa Ấn (Lv." + lv + "): đòn đánh thiêu đốt " + (4 + 3 * lv) + " ST/giây trong " + (3 + lv) + "s",
            effect = s => EnsureRunner()
        });
        list.Add(new StatCard
        {
            id = IdSmite, tag = Tag, maxStacks = 3, icon = StatCardIcon.Damage, rarity = gold,
            isAvailable = IsHero,
            titleByLevel = lv => "Thánh Quang (Lv." + lv + "): mỗi " + (7 - lv) + "s giáng sét thánh xuống " + (2 + lv) + " quái",
            effect = s => EnsureRunner()
        });
        list.Add(new StatCard
        {
            id = IdPyre, tag = Tag, maxStacks = 3, icon = StatCardIcon.Damage, rarity = gold,
            isAvailable = IsHero,
            titleByLevel = lv => "Lửa Thanh Tẩy (Lv." + lv + "): quái đang cháy chết sẽ nổ lửa thánh" + (lv >= 2 ? ", lan lửa" : ""),
            effect = s => EnsureRunner()
        });

        // ───────── SÁT THỦ: ĐỘC / CHẢY MÁU ─────────
        list.Add(new StatCard
        {
            id = IdVenom, tag = Tag, maxStacks = 3, icon = StatCardIcon.Damage, rarity = gold,
            isAvailable = IsRogue,
            titleByLevel = lv => "Nhát Cắt Độc (Lv." + lv + "): tẩm độc " + (2 + 2 * lv) + " ST/giây, cộng dồn tối đa " + (2 + lv) + " lớp",
            effect = s => EnsureRunner()
        });
        list.Add(new StatCard
        {
            id = IdBleed, tag = Tag, maxStacks = 3, icon = StatCardIcon.Damage, rarity = gold,
            isAvailable = IsRogue,
            titleByLevel = lv => "Xuất Huyết (Lv." + lv + "): chảy máu " + Mathf.RoundToInt((0.25f + 0.15f * lv) * 100f) + "% ST đòn đánh mỗi giây" + (lv >= 2 ? ", hút máu" : ""),
            effect = s => EnsureRunner()
        });
        list.Add(new StatCard
        {
            id = IdPlague, tag = Tag, maxStacks = 3, icon = StatCardIcon.Damage, rarity = gold,
            isAvailable = IsRogue,
            titleByLevel = lv => "Dịch Hạch (Lv." + lv + "): quái chết vì độc/máu lây bệnh trong bán kính " + (1.6f + 0.5f * lv).ToString("0.0"),
            effect = s => EnsureRunner()
        });
    }

    // ═════════ HOOK: người chơi đánh trúng quái ═════════
    public static void OnPlayerHit(EnemyController e, float damage)
    {
        if (e == null || e.IsDead || PlayerStats.Instance == null) return;

        int brand = Stacks(IdBrand);
        if (brand > 0)
            e.ApplyBurn(4f + 3f * brand + damage * 0.1f, 3f + brand);

        int venom = Stacks(IdVenom);
        if (venom > 0)
            e.ApplyPoison(2f + 2f * venom, 4f, 2 + venom);

        int bleed = Stacks(IdBleed);
        if (bleed > 0)
            e.ApplyBleed(Mathf.Max(3f, damage * (0.25f + 0.15f * bleed)), 3f + bleed);
    }

    // ═════════ HOOK: quái chết ═════════
    public static void OnEnemyKilled(EnemyController e, Vector2 pos, bool wasBurning, bool wasPoisoned, bool wasBleeding)
    {
        if (PlayerStats.Instance == null || chainDepth >= 3) return;

        int pyre = Stacks(IdPyre);
        if (pyre > 0 && wasBurning)
        {
            chainDepth++;
            float radius = 1.4f + 0.5f * pyre;
            float dmg = 12f + 10f * pyre + PlayerStats.Instance.bonusDamage * 0.5f;
            SpecialFxRunner.Flash(pos, new Color(1f, 0.78f, 0.25f, 0.85f), 0.4f, radius * 2f, 0.3f);
            int n = EnemySwarmManager.QueryEnemiesInRadius(pos, radius, buf);
            for (int i = 0; i < n; i++)
            {
                EnemyController o = buf[i];
                if (o == null || o == e || o.IsDead) continue;
                if (pyre >= 2) o.ApplyBurn(6f + 3f * pyre, 3f);
                o.TakeDamage(dmg);
            }
            chainDepth--;
        }

        int plague = Stacks(IdPlague);
        if (plague > 0 && (wasPoisoned || wasBleeding))
        {
            chainDepth++;
            float radius = 1.6f + 0.5f * plague;
            SpecialFxRunner.Flash(pos, new Color(0.45f, 0.95f, 0.35f, 0.7f), 0.4f, radius * 2f, 0.35f);
            int n = EnemySwarmManager.QueryEnemiesInRadius(pos, radius, buf);
            int venom = Mathf.Max(1, Stacks(IdVenom));
            for (int i = 0; i < n; i++)
            {
                EnemyController o = buf[i];
                if (o == null || o == e || o.IsDead) continue;
                o.ApplyPoison(2f + 2f * venom, 4f, 2 + venom);
                o.ApplyBleed(4f + 2f * plague, 3f);
            }
            chainDepth--;
        }

        // Xuất Huyết cấp 2+: quái đang chảy máu chết sẽ hồi máu nhẹ cho người chơi
        if (wasBleeding && Stacks(IdBleed) >= 2 && PlayerHealth.Instance != null)
            PlayerHealth.Instance.HealSilent(0.6f * Stacks(IdBleed));
    }

    // ═════════ THÁNH QUANG: chạy nền ═════════
    private static SignatureRunner runner;

    public static void EnsureRunner()
    {
        if (runner != null) return;
        GameObject go = new GameObject("SignatureRunner");
        runner = go.AddComponent<SignatureRunner>();
    }

    /// <summary>Giáng 1 đợt Thánh Quang. Gọi từ SignatureRunner.</summary>
    public static void CastSmite(Vector2 center, int level)
    {
        int n = EnemySwarmManager.QueryEnemiesInRadius(center, 9f, buf);
        if (n == 0) return;

        // Lấy ngẫu nhiên tối đa (2 + level) mục tiêu
        int targets = Mathf.Min(n, 2 + level);
        float dmg = 30f + 20f * level + (PlayerStats.Instance != null ? PlayerStats.Instance.bonusDamage : 0f);
        List<Vector2> hits = new List<Vector2>(targets);
        for (int t = 0; t < targets; t++)
        {
            int pick = Random.Range(t, n);
            EnemyController tmp = buf[t]; buf[t] = buf[pick]; buf[pick] = tmp;
            if (buf[t] != null) hits.Add(buf[t].transform.position);
        }

        for (int i = 0; i < hits.Count; i++)
        {
            Vector2 p = hits[i];
            SpecialFxRunner.FlashLine(p + Vector2.up * 5f, p, 0.35f, new Color(1f, 0.95f, 0.6f, 0.9f), 0.25f);
            SpecialFxRunner.Flash(p, new Color(1f, 0.9f, 0.45f, 0.85f), 0.3f, 2.2f, 0.3f);
        }

        // Gây sát thương diện hẹp quanh mỗi điểm đánh (đọc lại lưới sau khi xếp xong danh sách điểm)
        List<EnemyController> victims = new List<EnemyController>(16);
        for (int i = 0; i < hits.Count; i++)
        {
            int c = EnemySwarmManager.QueryEnemiesInRadius(hits[i], 1.1f, buf);
            for (int k = 0; k < c; k++)
                if (buf[k] != null && !victims.Contains(buf[k])) victims.Add(buf[k]);
        }
        for (int i = 0; i < victims.Count; i++)
        {
            if (victims[i] != null && !victims[i].IsDead)
                victims[i].TakeDamage(dmg);
        }
    }
}

/// <summary>Bộ đếm giờ Thánh Quang. Tự tạo khi chọn thẻ đặc trưng đầu tiên.</summary>
public class SignatureRunner : MonoBehaviour
{
    private float smiteTimer;

    private void Update()
    {
        if (Time.timeScale <= 0f) return;
        int lv = SignatureUpgrades.Stacks(SignatureUpgrades.IdSmite);
        if (lv <= 0) return;

        smiteTimer -= Time.deltaTime;
        if (smiteTimer > 0f) return;
        smiteTimer = 7f - lv;

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) SignatureUpgrades.CastSmite(p.transform.position, lv);
    }
}
