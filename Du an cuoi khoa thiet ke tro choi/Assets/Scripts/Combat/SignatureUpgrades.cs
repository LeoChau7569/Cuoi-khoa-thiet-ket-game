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
///  Nhân vật 2 - Pháp Sư Băng Giá (Băng / làm chậm):
///    1. Hàn Khí      : mọi đòn trúng đều làm quái chậm (kể cả vũ khí không phải băng).
///    2. Vỡ Băng      : quái đang chậm chết sẽ vỡ thành mảnh băng, gây sát thương và làm chậm quái xung quanh.
///    3. Bão Tuyết    : định kỳ nổi bão tuyết quanh người, làm chậm và cắt máu mọi quái trong vùng.
///
///  Nhân vật 3 - Thuật Sĩ Sấm Sét (Điện / nhiễm điện):
///    1. Nhiễm Điện   : mọi đòn trúng đều làm quái nhiễm điện (nhận thêm sát thương).
///    2. Điện Giật    : đòn trúng quái đang nhiễm điện có thể phóng tia sét sang quái gần đó.
///    3. Dư Chấn      : quái đang nhiễm điện chết sẽ phóng sét ra các quái xung quanh.
///
/// Mỗi nâng cấp có tối đa 3 cấp. Hook gọi từ Bullet, SpecialWeaponManager và EnemyController.Die.
/// </summary>
public static class SignatureUpgrades
{
    public const string Tag = "ĐẶC TRƯNG";
    public const int HeroIndex = 0;
    public const int RogueIndex = 1;
    public const int FrostIndex = 2;
    public const int LightningIndex = 3;

    public const string IdBrand = "sig_brand";
    public const string IdSmite = "sig_smite";
    public const string IdPyre = "sig_pyre";
    public const string IdVenom = "sig_venom";
    public const string IdBleed = "sig_bleed";
    public const string IdPlague = "sig_plague";
    public const string IdFrostbite = "sig_frostbite";
    public const string IdShatter = "sig_shatter";
    public const string IdBlizzard = "sig_blizzard";
    public const string IdStatic = "sig_static";
    public const string IdArc = "sig_arc";
    public const string IdAftershock = "sig_aftershock";

    private static readonly List<EnemyController> buf = new List<EnemyController>(48);

    private static EnemyController[] Snapshot(int n)
    {
        n = Mathf.Min(n, buf.Count);
        EnemyController[] arr = new EnemyController[Mathf.Max(0, n)];
        for (int i = 0; i < arr.Length; i++) arr[i] = buf[i];
        return arr;
    }
    private static int chainDepth;
    /// <summary>Ngoài chuỗi phản ứng thì độ sâu luôn = 0. Nếu một lần TakeDamage ném lỗi giữa chừng, bộ đếm có thể kẹt
    /// ở số dương và vô hiệu hóa vĩnh viễn hiệu ứng lan; runner gọi hàm này mỗi khung hình để tự phục hồi.</summary>
    public static void ResetChainDepth() { chainDepth = 0; }

    public static int Stacks(string id)
    {
        return PlayerStats.Instance != null ? PlayerStats.Instance.GetCardStacks(id) : 0;
    }

    private static bool IsHero() { return PlayerProgressStore.SelectedCharacterIndex == HeroIndex; }
    private static bool IsRogue() { return PlayerProgressStore.SelectedCharacterIndex == RogueIndex; }
    private static bool IsFrost() { return PlayerProgressStore.SelectedCharacterIndex == FrostIndex; }
    private static bool IsLightning() { return PlayerProgressStore.SelectedCharacterIndex == LightningIndex; }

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

        // ───────── PHÁP SƯ BĂNG GIÁ ─────────
        list.Add(new StatCard
        {
            id = IdFrostbite, tag = Tag, maxStacks = 3, icon = StatCardIcon.Damage, rarity = gold,
            isAvailable = IsFrost,
            titleByLevel = lv => "Hàn Khí (Lv." + lv + "): mọi đòn trúng làm quái chậm " + (20 + 10 * lv) + "% trong " + (1f + 0.5f * lv).ToString("0.0") + "s",
            effect = s => EnsureRunner()
        });
        list.Add(new StatCard
        {
            id = IdShatter, tag = Tag, maxStacks = 3, icon = StatCardIcon.Damage, rarity = gold,
            isAvailable = IsFrost,
            titleByLevel = lv => "Vỡ Băng (Lv." + lv + "): quái đang chậm chết sẽ vỡ ra mảnh băng, bán kính " + (1.4f + 0.4f * lv).ToString("0.0"),
            effect = s => EnsureRunner()
        });
        list.Add(new StatCard
        {
            id = IdBlizzard, tag = Tag, maxStacks = 3, icon = StatCardIcon.Damage, rarity = gold,
            isAvailable = IsFrost,
            titleByLevel = lv => "Bão Tuyết (Lv." + lv + "): mỗi " + (9 - lv) + "s nổi bão quanh người, làm chậm và cắt máu quái bán kính " + (4f + 0.7f * lv).ToString("0.0"),
            effect = s => EnsureRunner()
        });

        // ───────── THUẬT SĨ SẤM SÉT ─────────
        list.Add(new StatCard
        {
            id = IdStatic, tag = Tag, maxStacks = 3, icon = StatCardIcon.Damage, rarity = gold,
            isAvailable = IsLightning,
            titleByLevel = lv => "Nhiễm Điện (Lv." + lv + "): mọi đòn trúng làm quái nhiễm điện " + (1f + 0.5f * lv).ToString("0.0") + "s",
            effect = s => EnsureRunner()
        });
        list.Add(new StatCard
        {
            id = IdArc, tag = Tag, maxStacks = 3, icon = StatCardIcon.Damage, rarity = gold,
            isAvailable = IsLightning,
            titleByLevel = lv => "Điện Giật (Lv." + lv + "): đòn trúng quái nhiễm điện có " + (20 + 10 * lv) + "% phóng sét sang quái gần",
            effect = s => EnsureRunner()
        });
        list.Add(new StatCard
        {
            id = IdAftershock, tag = Tag, maxStacks = 3, icon = StatCardIcon.Damage, rarity = gold,
            isAvailable = IsLightning,
            titleByLevel = lv => "Dư Chấn (Lv." + lv + "): quái nhiễm điện chết sẽ phóng sét ra " + (1 + lv) + " quái xung quanh",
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

        int frostbite = Stacks(IdFrostbite);
        if (frostbite > 0)
            e.ApplyChill(0.2f + 0.1f * frostbite, 1f + 0.5f * frostbite);

        int stat = Stacks(IdStatic);
        if (stat > 0)
            e.ApplyShock(1f + 0.5f * stat);

        int arc = Stacks(IdArc);
        if (arc > 0 && e.IsShocked && chainDepth < 3 && Random.value < 0.2f + 0.1f * arc)
            ArcTo(e, damage * (0.35f + 0.1f * arc), 4.5f);

        ElementalReactions.Run(e, damage);   // trạng thái do nâng cấp đặc trưng cũng kích phản ứng nguyên tố
    }

    /// <summary>Phóng một tia sét từ quái 'from' sang quái gần nhất khác trong tầm, làm nó nhiễm điện.</summary>
    private static void ArcTo(EnemyController from, float dmg, float range)
    {
        Vector2 a = from.transform.position;
        int n = EnemySwarmManager.QueryEnemiesInRadius(a, range, buf);
        EnemyController best = null; float bestD = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            EnemyController o = buf[i];
            if (o == null || o == from || o.IsDead) continue;
            float d = ((Vector2)o.transform.position - a).sqrMagnitude;
            if (d < bestD) { bestD = d; best = o; }
        }
        if (best == null) return;

        chainDepth++;
        SpecialFxRunner.FlashLine(a, best.transform.position, 0.12f, new Color(0.8f, 0.65f, 1f, 0.95f), 0.18f);
        best.ApplyShock(2f);
        best.TakeDamage(dmg);
        chainDepth--;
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
            EnemyController[] near = Snapshot(n);   // TakeDamage có thể giết quái -> hook lồng nhau dùng lại buf
            for (int i = 0; i < near.Length; i++)
            {
                EnemyController o = near[i];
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
            EnemyController[] near = Snapshot(n);
            for (int i = 0; i < near.Length; i++)
            {
                EnemyController o = near[i];
                if (o == null || o == e || o.IsDead) continue;
                o.ApplyPoison(2f + 2f * venom, 4f, 2 + venom);
                o.ApplyBleed(4f + 2f * plague, 3f);
            }
            chainDepth--;
        }

        // Vỡ Băng: quái đang chậm chết -> mảnh băng bắn ra làm chậm và gây sát thương
        int shatter = Stacks(IdShatter);
        if (shatter > 0 && e != null && e.IsChilled)
        {
            chainDepth++;
            float radius = 1.4f + 0.4f * shatter;
            float dmg = 10f + 8f * shatter + PlayerStats.Instance.bonusDamage * 0.4f;
            SpecialFxRunner.Flash(pos, new Color(0.7f, 0.92f, 1f, 0.85f), 0.4f, radius * 2f, 0.3f);
            int n = EnemySwarmManager.QueryEnemiesInRadius(pos, radius, buf);
            var near = new List<EnemyController>(n);   // sao chép trước: TakeDamage có thể giết quái và dùng lại buf
            for (int i = 0; i < n; i++) near.Add(buf[i]);
            for (int i = 0; i < near.Count; i++)
            {
                EnemyController o = near[i];
                if (o == null || o == e || o.IsDead) continue;
                o.ApplyChill(0.4f + 0.05f * shatter, 2f + 0.5f * shatter);
                o.TakeDamage(dmg);
            }
            chainDepth--;
        }

        // Dư Chấn: quái nhiễm điện chết -> phóng sét ra các quái gần nhất
        int after = Stacks(IdAftershock);
        if (after > 0 && e != null && e.IsShocked)
        {
            chainDepth++;
            int want = 1 + after;
            float dmg = 18f + 12f * after + PlayerStats.Instance.bonusDamage * 0.4f;
            int n = EnemySwarmManager.QueryEnemiesInRadius(pos, 5f, buf);
            // lấy tối đa 'want' quái gần nhất
            var picked = new List<EnemyController>(want);
            for (int k = 0; k < want; k++)
            {
                EnemyController best = null; float bestD = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    EnemyController o = buf[i];
                    if (o == null || o == e || o.IsDead || picked.Contains(o)) continue;
                    float d = ((Vector2)o.transform.position - pos).sqrMagnitude;
                    if (d < bestD) { bestD = d; best = o; }
                }
                if (best == null) break;
                picked.Add(best);
            }
            for (int i = 0; i < picked.Count; i++)
            {
                SpecialFxRunner.FlashLine(pos, picked[i].transform.position, 0.14f, new Color(0.8f, 0.65f, 1f, 0.95f), 0.2f);
                picked[i].ApplyShock(2f);
                picked[i].TakeDamage(dmg);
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

    /// <summary>Bão Tuyết: làm chậm và cắt máu mọi quái quanh người. Gọi từ SignatureRunner.</summary>
    public static void CastBlizzard(Vector2 center, int level)
    {
        float radius = 4f + 0.7f * level;
        float dmg = 6f + 5f * level + (PlayerStats.Instance != null ? PlayerStats.Instance.bonusDamage * 0.3f : 0f);
        SpecialFxRunner.Flash(center, new Color(0.75f, 0.93f, 1f, 0.55f), 0.8f, radius * 2f, 0.6f);
        int n = EnemySwarmManager.QueryEnemiesInRadius(center, radius, buf);
        var near = new List<EnemyController>(n);   // sao chép trước: TakeDamage có thể giết quái và dùng lại buf
        for (int i = 0; i < n; i++) near.Add(buf[i]);
        for (int i = 0; i < near.Count; i++)
        {
            EnemyController o = near[i];
            if (o == null || o.IsDead) continue;
            o.ApplyChill(0.5f, 2.5f);
            o.TakeDamage(dmg);
        }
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
    private float smiteTimer, blizzardTimer;

    private void Update()
    {
        SignatureUpgrades.ResetChainDepth();
        if (Time.timeScale <= 0f) return;

        int lv = SignatureUpgrades.Stacks(SignatureUpgrades.IdSmite);
        if (lv > 0)
        {
            smiteTimer -= Time.deltaTime;
            if (smiteTimer <= 0f)
            {
                smiteTimer = 7f - lv;
                GameObject p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) SignatureUpgrades.CastSmite(p.transform.position, lv);
            }
        }

        int bl = SignatureUpgrades.Stacks(SignatureUpgrades.IdBlizzard);
        if (bl > 0)
        {
            blizzardTimer -= Time.deltaTime;
            if (blizzardTimer <= 0f)
            {
                blizzardTimer = 9f - bl;
                GameObject p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) SignatureUpgrades.CastBlizzard(p.transform.position, bl);
            }
        }
    }
}
