using System.Collections.Generic;
using UnityEngine;

// ═════════════════════════════════════════════════════════════
//  VŨ KHÍ CHỈ CÓ TRONG RƯƠNG
//  - Không bao giờ xuất hiện khi lên cấp (không nằm trong LevelSystem.availableSpecialWeapons).
//  - Nhận trùng vũ khí đã có = lên cấp (tối đa 5).
//  - 3 độ hiếm: Rare->Epic/Arcana
//  Ảnh: thả PNG vào Assets/Resources/Sprites/ChestWeapons/<id>.png (xem ArtLookup).
// ═════════════════════════════════════════════════════════════

public enum ChestRarity { Rare = 0, VeryRare = 1, Epic = 2 }

public class ChestWeaponDef
{
    public string id;
    public string displayName;
    public string description;      // 1 câu ngắn, không nêu chỉ số
    public string shape;            // tên sprite giữ chỗ (ph_*)
    public ChestRarity rarity;
    public Color color;
    public SpecialWeaponData data;

    public Sprite Icon => ArtLookup.Get("ChestWeapons", id, shape);
}

/// <summary>Kết quả một lần quay vũ khí rương (hoặc Arcana ở bậc Sử Thi).</summary>
public class ChestRoll
{
    public ChestRarity rarity;
    public ChestWeaponDef def;      // null nếu là Arcana
    public bool isArcana;
    public bool isUpgrade;          // đã có sẵn -> lên cấp
    public bool needsSwap;          // đủ ô: người chơi phải chọn vũ khí thường để đổi
    public int level;               // cấp sau khi nhận
    public string title;
    public string desc;
    public Sprite icon;
    public Color color;
}

public static class ChestWeaponLibrary
{
    private static List<ChestWeaponDef> all;
    private static int roundsWithoutEpic;

    public static List<ChestWeaponDef> All
    {
        get
        {
            if (all == null) Build();
            return all;
        }
    }

    public static void ResetRun() { roundsWithoutEpic = 0; }

    public static Color RarityColor(ChestRarity r)
    {
        switch (r)
        {
            case ChestRarity.Rare: return new Color(0.35f, 0.65f, 1f, 1f);
            case ChestRarity.VeryRare: return new Color(0.75f, 0.4f, 1f, 1f);
            default: return new Color(1f, 0.72f, 0.2f, 1f);
        }
    }

    public static string RarityLabel(ChestRarity r)
    {
        switch (r)
        {
            case ChestRarity.Rare: return "HIẾM";
            case ChestRarity.VeryRare: return "RẤT HIẾM";
            default: return "SỬ THI";
        }
    }

    private static void Add(string id, string name, string desc, ChestRarity rarity, Color col, string shape,
                            SpecialWeaponKind kind, float dmg, float cd, float radius, int count, float speed,
                            float dmgPerLv, float radPerLv, int countEvery, float cdRed)
    {
        SpecialWeaponData d = ScriptableObject.CreateInstance<SpecialWeaponData>();
        d.hideFlags = HideFlags.HideAndDontSave;
        d.name = id;
        d.weaponName = name;
        d.description = desc;
        d.kind = kind;
        d.maxLevel = 5;
        d.color = col;
        d.chestOnly = true;
        d.baseDamage = dmg;
        d.baseCooldown = cd;
        d.baseRadius = radius;
        d.baseCount = count;
        d.baseSpeed = speed;
        d.damagePerLevel = dmgPerLv;
        d.radiusPerLevel = radPerLv;
        d.countEveryNLevels = countEvery;
        d.cooldownReductionPerLevel = cdRed;
        d.icon = ArtLookup.Get("ChestWeapons", id, shape);
        d.visualSprite = ArtLookup.Try("ChestWeapons", id);   // chỉ dùng ảnh vẽ tay nếu có; không thì mỗi vũ khí tự chọn hình khối

        all.Add(new ChestWeaponDef
        {
            id = id, displayName = name, description = desc, shape = shape,
            rarity = rarity, color = col, data = d
        });
    }

    private static void Build()
    {
        all = new List<ChestWeaponDef>();

        // ── HIẾM ──
        Add("chest_chrono", "Vực Thời Gian", "Quanh người bạn thời gian trôi chậm lại, quái bò như sên.",
            ChestRarity.Rare, new Color(0.5f, 0.85f, 1f), "ph_ring", SpecialWeaponKind.ChestChronoField,
            7f, 1.1f, 3.4f, 1, 0.55f, 0.30f, 0.10f, 0, 0.05f);

        Add("chest_bats", "Dơi Huyết", "Bầy dơi lao vào cắn quái, hút máu về cho bạn.",
            ChestRarity.Rare, new Color(0.85f, 0.15f, 0.3f), "ph_triangle", SpecialWeaponKind.ChestBloodBats,
            12f, 0.9f, 8f, 2, 14f, 0.28f, 0.05f, 2, 0.05f);

        // ── RẤT HIẾM ──
        Add("chest_dragon", "Hơi Thở Rồng", "Phun lửa thành một chùm rộng, thiêu rụi mọi thứ phía trước.",
            ChestRarity.VeryRare, new Color(1f, 0.45f, 0.1f), "ph_diamond", SpecialWeaponKind.ChestDragonBreath,
            5f, 0.2f, 4.2f, 1, 0f, 0.30f, 0.07f, 0, 0.02f);

        Add("chest_storm", "Triệu Bão", "Sét liên tục bổ xuống đầu quái, chẳng cần ngắm.",
            ChestRarity.VeryRare, new Color(0.75f, 0.85f, 1f), "ph_star", SpecialWeaponKind.ChestStormCaller,
            24f, 0.45f, 1.4f, 2, 0f, 0.25f, 0.06f, 2, 0.05f);

        Add("chest_quake", "Địa Chấn", "Giáng một cú đập xuống chỗ quái đông nhất, hất tung và làm chúng choáng.",
            ChestRarity.VeryRare, new Color(0.75f, 0.5f, 0.25f), "ph_square", SpecialWeaponKind.ChestQuakeSlam,
            65f, 2.6f, 3.0f, 1, 0f, 0.30f, 0.08f, 3, 0.05f);

        // ── SỬ THI (chung bậc với Arcana) ──
        Add("chest_blackhole", "Hố Đen", "Mở ra một lỗ đen hút cả bầy quái vào giữa, rồi nổ tung.",
            ChestRarity.Epic, new Color(0.45f, 0.2f, 0.75f), "ph_circle", SpecialWeaponKind.ChestBlackHole,
            14f, 8f, 3.4f, 1, 3.6f, 0.30f, 0.07f, 3, 0.04f);

        Add("chest_reaper", "Lưỡi Hái Tử Thần", "Một làn sóng tử khí quét qua, quái yếu máu chết ngay tại chỗ.",
            ChestRarity.Epic, new Color(0.6f, 0.9f, 0.55f), "ph_diamond", SpecialWeaponKind.ChestReaper,
            80f, 7f, 7.5f, 1, 0.28f, 0.25f, 0.06f, 0, 0.05f);

        Add("chest_beam", "Tia Hủy Diệt", "Những tia sáng xoay tròn quanh người, cắt đứt mọi thứ chạm vào.",
            ChestRarity.Epic, new Color(1f, 0.3f, 0.6f), "ph_bar", SpecialWeaponKind.ChestRotaryBeam,
            8f, 0.15f, 5f, 2, 75f, 0.30f, 0.05f, 2, 0f);
    }

    public static ChestWeaponDef Find(string id)
    {
        for (int i = 0; i < All.Count; i++)
            if (All[i].id == id) return All[i];
        return null;
    }

    private static readonly Dictionary<string, int> recentOffers = new Dictionary<string, int>();

    private static ChestWeaponDef PickFromTier(SpecialWeaponManager mgr, ChestRarity tier)
    {
        // Chọn có trọng số: vũ khí vừa ra gần đây bị giảm mạnh tỉ lệ (trước đây bậc Hiếm chỉ có 2 món
        // nên người chơi từ chối đổi thì gần như lần nào cũng ra lại Dơi Huyết)
        List<ChestWeaponDef> pool = new List<ChestWeaponDef>();
        List<float> w = new List<float>();
        float total = 0f;
        for (int i = 0; i < All.Count; i++)
        {
            ChestWeaponDef d = All[i];
            if (d.rarity != tier) continue;
            if (!mgr.CanReceiveChestWeapon(d.data)) continue;
            recentOffers.TryGetValue(d.id, out int seen);
            float weight = 1f / (1f + seen * 2.5f);
            if (mgr.GetLevel(d.data) > 0) weight *= 1.6f;   // ưu tiên nâng cấp món đã có
            pool.Add(d); w.Add(weight); total += weight;
        }
        if (pool.Count == 0) return null;
        float r = Random.Range(0f, total);
        for (int i = 0; i < pool.Count; i++)
        {
            r -= w[i];
            if (r <= 0f) return Remember(pool[i]);
        }
        return Remember(pool[pool.Count - 1]);
    }

    private static ChestWeaponDef Remember(ChestWeaponDef d)
    {
        // giảm dần "trí nhớ" của các món khác, tăng của món vừa ra
        List<string> keys = new List<string>(recentOffers.Keys);
        foreach (string k in keys) recentOffers[k] = Mathf.Max(0, recentOffers[k] - 1);
        recentOffers.TryGetValue(d.id, out int n);
        recentOffers[d.id] = n + 2;
        return d;
    }

    /// <summary>
    /// Quay độ hiếm rồi chọn một vũ khí trong bậc đó. Bậc Sử Thi có xác suất tăng dần nếu chưa trúng (chống xui).
    /// Trả null nếu không còn vũ khí nào nhận được (đủ ô và đã max cấp hết).
    /// </summary>
    public static ChestRoll Roll(SpecialWeaponManager mgr)
    {
        if (mgr == null) return null;

        float wRare = 45f, wVery = 38f, wEpic = 17f + roundsWithoutEpic * 5f;
        float roll = Random.Range(0f, wRare + wVery + wEpic);
        ChestRarity first = roll < wRare ? ChestRarity.Rare : (roll < wRare + wVery ? ChestRarity.VeryRare : ChestRarity.Epic);

        ChestRarity[] order = first == ChestRarity.Epic
            ? new[] { ChestRarity.Epic, ChestRarity.VeryRare, ChestRarity.Rare }
            : (first == ChestRarity.VeryRare
                ? new[] { ChestRarity.VeryRare, ChestRarity.Rare, ChestRarity.Epic }
                : new[] { ChestRarity.Rare, ChestRarity.VeryRare, ChestRarity.Epic });

        for (int t = 0; t < order.Length; t++)
        {
            ChestWeaponDef def = PickFromTier(mgr, order[t]);
            if (def == null) continue;

            int cur = mgr.GetLevel(def.data);
            roundsWithoutEpic = def.rarity == ChestRarity.Epic ? 0 : roundsWithoutEpic + 1;
            return new ChestRoll
            {
                rarity = def.rarity,
                def = def,
                isUpgrade = cur > 0,
                level = cur + 1,
                title = def.displayName,
                desc = def.description,
                icon = def.Icon,
                color = RarityColor(def.rarity)
            };
        }
        return null;
    }

    /// <summary>Danh sách thẻ "nhiễu" để hiển thị trên băng chuyền quay (đủ 3 độ hiếm).</summary>
    public static List<ChestRoll> ReelFillers()
    {
        List<ChestRoll> list = new List<ChestRoll>();
        for (int i = 0; i < All.Count; i++)
        {
            ChestWeaponDef d = All[i];
            list.Add(new ChestRoll
            {
                rarity = d.rarity, def = d, level = 1, title = d.displayName, desc = d.description,
                icon = d.Icon, color = RarityColor(d.rarity)
            });
        }
        return list;
    }
}

// ═════════════════════════════════════════════════════════════
//  1. VỰC THỜI GIAN  (Hiếm)  - kiểm soát đám đông
// ═════════════════════════════════════════════════════════════
public class ChronoFieldBehavior : SpecialBehavior
{
    private static readonly List<EnemyController> buf = new List<EnemyController>(128);
    private SpriteRenderer zone;
    private float slowTimer;
    private float pulseTimer = 0.6f;

    protected override void OnInit()
    {
        Color c = data.color; c.a = 0.13f;
        zone = SpecialFx.MakeCircle("ChronoZone", c, 1f, -6);
        zone.sprite = ArtLookup.Get("ChestWeapons", "chest_chrono_fx", "ph_circle");
    }

    public override void Tick(float dt)
    {
        Vector2 p = mgr.PlayerPos;
        float r = mgr.ScaledRadius(data, level);
        zone.transform.position = new Vector3(p.x, p.y, 0f);
        zone.transform.localScale = Vector3.one * (r * 2f);

        slowTimer -= dt;
        if (slowTimer <= 0f)
        {
            slowTimer = 0.2f;
            float slow = Mathf.Clamp(data.baseSpeed + 0.04f * (level - 1), 0.3f, 0.85f);
            int n = EnemySwarmManager.QueryEnemiesInRadius(p, r, buf);
            for (int i = 0; i < n; i++)
            {
                EnemyController e = buf[i];
                if (e == null || e.IsDead || e.IgnoresGroundZones) continue;   // quái bay không dính vùng tồn tại lâu
                e.ApplyChill(slow, 0.45f);
            }
        }

        pulseTimer -= dt;
        if (pulseTimer <= 0f)
        {
            pulseTimer = Cooldown; Sfx();
            float dmg = mgr.ScaledDamage(data, level);
            int n = EnemySwarmManager.QueryEnemiesInRadius(p, r, buf);
            for (int i = 0; i < n; i++) mgr.Hit(buf[i], dmg);
            Color c = data.color; c.a = 0.35f;
            SpecialFxRunner.Flash(p, c, r * 0.3f, r * 2f, 0.45f);
        }
    }

    public override void Dispose()
    {
        if (zone != null) Object.Destroy(zone.gameObject);
    }
}

// ═════════════════════════════════════════════════════════════
//  2. DƠI HUYẾT  (Hiếm)  - tấn công + hồi máu
// ═════════════════════════════════════════════════════════════
public class BloodBatsBehavior : SpecialBehavior
{
    private class Bat
    {
        public Transform tf;
        public int state;            // 0 = lượn quanh, 1 = lao tới, 2 = bay về
        public EnemyController target;
        public float cd;
    }

    private readonly List<Bat> bats = new List<Bat>();
    private float orbitAngle;

    public override void Tick(float dt)
    {
        int want = Mathf.Max(1, mgr.ScaledCount(data, level));
        while (bats.Count < want) bats.Add(MakeBat(bats.Count));
        while (bats.Count > want)
        {
            Bat b = bats[bats.Count - 1];
            if (b.tf != null) Object.Destroy(b.tf.gameObject);
            bats.RemoveAt(bats.Count - 1);
        }

        Vector2 p = mgr.PlayerPos;
        orbitAngle += 220f * dt;
        float speed = data.baseSpeed;
        float seek = mgr.ScaledRadius(data, level);

        for (int i = 0; i < bats.Count; i++)
        {
            Bat b = bats[i];
            if (b.tf == null) continue;

            float a = (orbitAngle + 360f * i / bats.Count) * Mathf.Deg2Rad;
            Vector2 home = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.8f;
            Vector2 pos = b.tf.position;

            if (b.state == 0)
            {
                b.tf.position = Vector2.Lerp(pos, home, 1f - Mathf.Exp(-14f * dt));
                b.cd -= dt;
                if (b.cd <= 0f)
                {
                    Transform t = EnemySwarmManager.FindNearestEnemyFast(p, seek);
                    if (t != null)
                    {
                        b.target = t.GetComponent<EnemyController>();
                        if (b.target != null && !b.target.IsDead) b.state = 1; else b.cd = 0.2f;
                    }
                    else b.cd = 0.25f;
                }
            }
            else if (b.state == 1)
            {
                if (b.target == null || b.target.IsDead) { b.state = 2; continue; }
                Vector2 tp = b.target.transform.position;
                Vector2 to = tp - pos;
                float step = speed * dt;
                if (to.magnitude <= step + 0.4f)
                {
                    mgr.Hit(b.target, mgr.ScaledDamage(data, level));
                    if (PlayerHealth.Instance != null) PlayerHealth.Instance.Heal(0.6f + 0.15f * level);
                    SpecialFxRunner.Flash(tp, new Color(0.9f, 0.1f, 0.25f, 0.8f), 0.3f, 1.1f, 0.18f);
                    b.state = 2;
                    b.cd = Cooldown; Sfx(0.25f);
                }
                else b.tf.position = pos + to.normalized * step;
            }
            else
            {
                Vector2 to = home - pos;
                float step = speed * 1.2f * dt;
                if (to.magnitude <= step + 0.15f) { b.state = 0; b.tf.position = home; }
                else b.tf.position = pos + to.normalized * step;
            }
        }
    }

    private Bat MakeBat(int i)
    {
        GameObject go = SpecialFx.Spawn(data, "BloodBat", 0.55f, 14);
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            Sprite s = ArtLookup.Get("ChestWeapons", "chest_bats", "ph_triangle");
            sr.sprite = s;
            sr.color = data.color;
        }
        go.transform.position = mgr.PlayerPos;
        return new Bat { tf = go.transform, cd = 0.3f + 0.25f * i };
    }

    public override void Dispose()
    {
        for (int i = 0; i < bats.Count; i++)
            if (bats[i].tf != null) Object.Destroy(bats[i].tf.gameObject);
        bats.Clear();
    }
}

// ═════════════════════════════════════════════════════════════
//  3. HƠI THỞ RỒNG  (Rất hiếm)  - phun lửa hình nón
// ═════════════════════════════════════════════════════════════
public class DragonBreathBehavior : SpecialBehavior
{
    private static readonly List<EnemyController> buf = new List<EnemyController>(96);
    private float timer;

    public override void Tick(float dt)
    {
        timer -= dt;
        if (timer > 0f) return;

        Vector2 origin = mgr.PlayerPos;
        float reach = mgr.ScaledRadius(data, level);
        Transform target = EnemySwarmManager.FindNearestEnemyFast(origin, reach + 1f);
        if (target == null) { timer = 0.12f; return; }

        Vector2 dir = (Vector2)target.position - origin;
        dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        float halfArc = 26f + 2f * level;
        float dmg = mgr.ScaledDamage(data, level);

        int n = EnemySwarmManager.QueryEnemiesInRadius(origin, reach, buf);
        for (int i = 0; i < n; i++)
        {
            EnemyController e = buf[i];
            if (e == null || e.IsDead) continue;
            Vector2 to = (Vector2)e.transform.position - origin;
            if (to.sqrMagnitude > 0.0001f && Vector2.Angle(dir, to) > halfArc) continue;
            mgr.Hit(e, dmg, SpecialElement.Fire);
        }

        Color c = new Color(1f, 0.5f, 0.12f, 0.5f);
        SpecialFxRunner.FlashLine(origin + dir * (reach * 0.12f), origin + dir * reach, reach * 0.55f, c, 0.14f);
        c = new Color(1f, 0.85f, 0.3f, 0.5f);
        SpecialFxRunner.FlashLine(origin + dir * (reach * 0.1f), origin + dir * (reach * 0.8f), reach * 0.25f, c, 0.12f);

        timer = Cooldown; Sfx();
    }
}

// ═════════════════════════════════════════════════════════════
//  4. TRIỆU BÃO  (Rất hiếm)  - sét ngẫu nhiên, không cần ngắm
// ═════════════════════════════════════════════════════════════
public class StormCallerBehavior : SpecialBehavior
{
    private static readonly List<EnemyController> pick = new List<EnemyController>(128);
    private static readonly List<EnemyController> blast = new List<EnemyController>(64);
    private float timer = 0.5f;

    public override void Tick(float dt)
    {
        timer -= dt;
        if (timer > 0f) return;

        Vector2 p = mgr.PlayerPos;
        int n = EnemySwarmManager.QueryEnemiesInRadius(p, 11f, pick);
        if (n == 0) { timer = 0.25f; return; }

        int strikes = Mathf.Max(1, mgr.ScaledCount(data, level));
        float radius = mgr.ScaledRadius(data, level);
        float dmg = mgr.ScaledDamage(data, level);

        for (int s = 0; s < strikes; s++)
        {
            EnemyController t = pick[Random.Range(0, n)];
            if (t == null || t.IsDead) continue;
            Vector2 pos = t.transform.position;

            int m = EnemySwarmManager.QueryEnemiesInRadius(pos, radius, blast);
            for (int i = 0; i < m; i++) mgr.Hit(blast[i], dmg, SpecialElement.Lightning);

            SpecialFxRunner.FlashLine(pos + new Vector2(Random.Range(-1f, 1f), 9f), pos, 0.22f, new Color(0.85f, 0.9f, 1f, 0.9f), 0.12f);
            SpecialFxRunner.Flash(pos, new Color(0.8f, 0.75f, 1f, 0.7f), 0.3f, radius * 2f, 0.2f);
        }
        timer = Cooldown; Sfx();
    }
}

// ═════════════════════════════════════════════════════════════
//  5. ĐỊA CHẤN  (Rất hiếm)  - đập vào chỗ đông quái, hất tung + choáng
// ═════════════════════════════════════════════════════════════
public class QuakeSlamBehavior : SpecialBehavior
{
    private class Slam
    {
        public Vector2 pos;
        public float timer;
        public SpriteRenderer marker;
    }

    private const float Telegraph = 0.7f;
    private static readonly List<EnemyController> buf = new List<EnemyController>(128);
    private static readonly List<EnemyController> sample = new List<EnemyController>(128);
    private static readonly List<EnemyController> count = new List<EnemyController>(128);
    private readonly List<Slam> slams = new List<Slam>();
    private float timer = 1f;

    public override void Tick(float dt)
    {
        timer -= dt;
        if (timer <= 0f)
        {
            if (Cast()) { timer = Cooldown; Sfx(); } else timer = 0.3f;
        }

        float r = mgr.ScaledRadius(data, level);
        for (int i = slams.Count - 1; i >= 0; i--)
        {
            Slam s = slams[i];
            s.timer -= dt;
            float t = 1f - Mathf.Clamp01(s.timer / Telegraph);
            Color c = data.color; c.a = 0.1f + 0.3f * t;
            s.marker.color = c;

            if (s.timer > 0f) continue;

            float dmg = mgr.ScaledDamage(data, level);
            int n = EnemySwarmManager.QueryEnemiesInRadius(s.pos, r, buf);
            for (int j = 0; j < n; j++)
            {
                EnemyController e = buf[j];
                if (e == null || e.IsDead) continue;
                Vector2 to = (Vector2)e.transform.position - s.pos;
                mgr.Hit(e, dmg);
                if (!e.IsDead && !e.IsEliteOrBoss)
                {
                    if (to.sqrMagnitude > 0.0001f) e.ApplySeparationOffset(to.normalized * 1.3f);
                    e.ApplyChill(0.9f, 0.9f + 0.1f * level);   // gần như đứng yên = choáng
                }
            }

            Color ring = new Color(1f, 0.85f, 0.55f, 0.7f);
            SpecialFxRunner.Flash(s.pos, ring, 0.5f, r * 2f, 0.3f);
            SpecialFxRunner.Flash(s.pos, ring, 0.3f, r * 1.3f, 0.2f);
            SpecialFxRunner.Flash(s.pos, new Color(0.55f, 0.4f, 0.25f, 0.5f), 0.4f, r * 2.4f, 0.4f);

            Object.Destroy(s.marker.gameObject);
            slams.RemoveAt(i);
        }
    }

    private bool Cast()
    {
        Vector2 p = mgr.PlayerPos;
        int n = EnemySwarmManager.QueryEnemiesInRadius(p, 9f, sample);
        if (n == 0) return false;

        int slamsToMake = Mathf.Max(1, mgr.ScaledCount(data, level));
        float r = mgr.ScaledRadius(data, level);

        for (int k = 0; k < slamsToMake; k++)
        {
            Vector2 best = sample[Random.Range(0, n)].transform.position;
            int bestCount = -1;
            for (int tries = 0; tries < 8; tries++)
            {
                EnemyController cand = sample[Random.Range(0, n)];
                if (cand == null || cand.IsDead) continue;
                Vector2 cp = cand.transform.position;
                int c = EnemySwarmManager.QueryEnemiesInRadius(cp, r, count);
                if (c > bestCount) { bestCount = c; best = cp; }
            }

            SpriteRenderer m = SpecialFx.MakeCircle("QuakeMarker", data.color, r * 2f, -4);
            m.sprite = ArtLookup.Get("ChestWeapons", "chest_quake_fx", "ph_circle");
            m.transform.position = new Vector3(best.x, best.y, 0f);
            m.transform.localScale = Vector3.one * (r * 2f);
            slams.Add(new Slam { pos = best, timer = Telegraph, marker = m });
        }
        return true;
    }

    public override void Dispose()
    {
        for (int i = 0; i < slams.Count; i++)
            if (slams[i].marker != null) Object.Destroy(slams[i].marker.gameObject);
        slams.Clear();
    }
}

// ═════════════════════════════════════════════════════════════
//  6. HỐ ĐEN  (Sử thi)  - hút quái thành cụm rồi nổ
// ═════════════════════════════════════════════════════════════
public class BlackHoleBehavior : SpecialBehavior
{
    private class Hole
    {
        public Vector2 pos;
        public float life;
        public float dmgTimer;
        public SpriteRenderer core;
        public SpriteRenderer aura;
    }

    private static readonly List<EnemyController> buf = new List<EnemyController>(160);
    private static readonly List<EnemyController> sample = new List<EnemyController>(160);
    private static readonly List<EnemyController> count = new List<EnemyController>(160);
    private readonly List<Hole> holes = new List<Hole>();
    private float timer = 1.2f;

    public override void Tick(float dt)
    {
        timer -= dt;
        int allowed = Mathf.Max(1, mgr.ScaledCount(data, level));
        if (timer <= 0f && holes.Count < allowed)
        {
            if (Spawn()) { timer = Cooldown; Sfx(); } else timer = 0.4f;
        }

        float r = mgr.ScaledRadius(data, level);
        float dmg = mgr.ScaledDamage(data, level);

        for (int i = holes.Count - 1; i >= 0; i--)
        {
            Hole h = holes[i];
            h.life -= dt;

            float pulse = 1f + 0.08f * Mathf.Sin(Time.time * 14f);
            h.core.transform.localScale = Vector3.one * (r * 0.9f * pulse);
            h.aura.transform.localScale = Vector3.one * (r * 2.2f);
            h.aura.transform.Rotate(0f, 0f, 220f * dt);

            // Hút quái (quái bay không dính vùng tồn tại lâu; Tinh Anh/Boss bị hút rất yếu)
            int n = EnemySwarmManager.QueryEnemiesInRadius(h.pos, r * 1.9f, buf);
            for (int j = 0; j < n; j++)
            {
                EnemyController e = buf[j];
                if (e == null || e.IsDead || e.IgnoresGroundZones) continue;
                Vector2 to = h.pos - (Vector2)e.transform.position;
                float dist = to.magnitude;
                if (dist < 0.2f) continue;
                float pull = (e.IsEliteOrBoss ? 0.7f : 5f) * dt;
                e.ApplySeparationOffset(to / dist * Mathf.Min(dist, pull));
            }

            h.dmgTimer -= dt;
            if (h.dmgTimer <= 0f)
            {
                h.dmgTimer = 0.4f;
                for (int j = 0; j < n; j++)
                {
                    EnemyController e = buf[j];
                    if (e == null || e.IsDead || e.IgnoresGroundZones) continue;
                    if (((Vector2)e.transform.position - h.pos).sqrMagnitude <= r * r) mgr.Hit(e, dmg * 0.4f);
                }
            }

            if (h.life > 0f) continue;

            // Sụp đổ: nổ lớn, trúng cả quái bay
            int m = EnemySwarmManager.QueryEnemiesInRadius(h.pos, r * 1.4f, buf);
            for (int j = 0; j < m; j++) mgr.Hit(buf[j], dmg * 6f);
            SpecialFxRunner.Flash(h.pos, new Color(0.7f, 0.4f, 1f, 0.8f), 0.6f, r * 3.2f, 0.4f);
            SpecialFxRunner.Flash(h.pos, new Color(1f, 1f, 1f, 0.7f), 0.3f, r * 1.6f, 0.2f);

            Object.Destroy(h.core.gameObject);
            Object.Destroy(h.aura.gameObject);
            holes.RemoveAt(i);
        }
    }

    private bool Spawn()
    {
        Vector2 p = mgr.PlayerPos;
        int n = EnemySwarmManager.QueryEnemiesInRadius(p, 9f, sample);
        if (n == 0) return false;

        float r = mgr.ScaledRadius(data, level);
        Vector2 best = sample[Random.Range(0, n)].transform.position;
        int bestCount = -1;
        for (int tries = 0; tries < 8; tries++)
        {
            EnemyController cand = sample[Random.Range(0, n)];
            if (cand == null || cand.IsDead) continue;
            Vector2 cp = cand.transform.position;
            int c = EnemySwarmManager.QueryEnemiesInRadius(cp, r, count);
            if (c > bestCount) { bestCount = c; best = cp; }
        }

        SpriteRenderer aura = SpecialFx.MakeCircle("BlackHoleAura", new Color(data.color.r, data.color.g, data.color.b, 0.3f), 1f, -3);
        aura.sprite = ArtLookup.Get("ChestWeapons", "chest_blackhole_fx", "ph_ring");
        SpriteRenderer core = SpecialFx.MakeCircle("BlackHoleCore", new Color(0.05f, 0f, 0.1f, 0.95f), 1f, -2);
        core.sprite = ArtLookup.Get("ChestWeapons", "chest_blackhole", "ph_circle");
        aura.transform.position = new Vector3(best.x, best.y, 0f);
        core.transform.position = new Vector3(best.x, best.y, 0f);

        holes.Add(new Hole { pos = best, life = data.baseSpeed + 0.25f * (level - 1), core = core, aura = aura });
        return true;
    }

    public override void Dispose()
    {
        for (int i = 0; i < holes.Count; i++)
        {
            if (holes[i].core != null) Object.Destroy(holes[i].core.gameObject);
            if (holes[i].aura != null) Object.Destroy(holes[i].aura.gameObject);
        }
        holes.Clear();
    }
}

// ═════════════════════════════════════════════════════════════
//  7. LƯỠI HÁI TỬ THẦN  (Sử thi)  - xử tử quái yếu máu
// ═════════════════════════════════════════════════════════════
public class ReaperBehavior : SpecialBehavior
{
    private static readonly List<EnemyController> buf = new List<EnemyController>(160);
    private float timer = 2.5f;

    public override void Tick(float dt)
    {
        timer -= dt;
        if (timer > 0f) return;

        Vector2 p = mgr.PlayerPos;
        float r = mgr.ScaledRadius(data, level);
        int n = EnemySwarmManager.QueryEnemiesInRadius(p, r, buf);
        if (n == 0) { timer = 0.4f; return; }

        float dmg = mgr.ScaledDamage(data, level);
        float threshold = data.baseSpeed + 0.03f * (level - 1);
        int executed = 0;

        for (int i = 0; i < n; i++)
        {
            EnemyController e = buf[i];
            if (e == null || e.IsDead) continue;

            if (!e.IsEliteOrBoss && e.HpRatio <= threshold)
            {
                e.Execute();
                executed++;
                continue;
            }
            mgr.Hit(e, dmg);
        }

        if (executed > 0 && PlayerHealth.Instance != null)
            PlayerHealth.Instance.Heal(Mathf.Min(8f, executed * 0.5f));

        Color c = new Color(data.color.r, data.color.g, data.color.b, 0.55f);
        SpecialFxRunner.Flash(p, c, 0.5f, r * 2f, 0.55f);
        SpecialFxRunner.Flash(p, new Color(0.1f, 0.15f, 0.1f, 0.5f), 0.3f, r * 1.4f, 0.4f);

        timer = Cooldown; Sfx();
    }
}

// ═════════════════════════════════════════════════════════════
//  8. TIA HỦY DIỆT  (Sử thi)  - các tia quét tròn liên tục
// ═════════════════════════════════════════════════════════════
public class RotaryBeamBehavior : SpecialBehavior
{
    // Mỗi tia = 3 lớp: quầng màu (sprite tia), lõi trắng mảnh, đốm sáng ở đầu tia. Gốc tia nằm ở thân người chơi.
    private class Beam { public SpriteRenderer glow, core, tip; }

    private static readonly List<EnemyController> buf = new List<EnemyController>(160);
    private readonly List<Beam> beams = new List<Beam>();
    private SpriteRenderer hub;
    private float angle;
    private float tick;
    private float t;

    private static SpriteRenderer Layer(string name, Sprite sp, Color c, int order)
    {
        GameObject go = new GameObject(name);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp; sr.color = c; sr.sortingOrder = order;
        return sr;
    }

    /// <summary>Đặt sprite có pivot ở giữa thành hình chữ nhật dài 'len', rộng 'w' (theo kích thước thật của sprite).</summary>
    private static void Fit(SpriteRenderer sr, Vector2 mid, float angDeg, float len, float w, float bandFrac)
    {
        Vector2 sz = sr.sprite != null ? (Vector2)sr.sprite.bounds.size : Vector2.one;
        sr.transform.position = new Vector3(mid.x, mid.y, 0f);
        sr.transform.rotation = Quaternion.Euler(0f, 0f, angDeg);
        sr.transform.localScale = new Vector3(len / Mathf.Max(0.01f, sz.x), w / Mathf.Max(0.01f, sz.y * bandFrac), 1f);
    }

    public override void Tick(float dt)
    {
        Ambient(dt, 1.2f, 0.14f);
        t += dt;
        int n = Mathf.Max(1, mgr.ScaledCount(data, level));
        Sprite beamSp = ArtLookup.Try("ChestWeapons", "chest_beam");
        while (beams.Count < n)
        {
            Color c = data.color;
            beams.Add(new Beam
            {
                glow = Layer("Beam_Glow", beamSp != null ? beamSp : WeaponFx.Glow, new Color(c.r, c.g, c.b, 0.8f), 12),
                core = Layer("Beam_Core", WeaponFx.Glow, new Color(1f, 0.95f, 1f, 0.95f), 13),
                tip = Layer("Beam_Tip", WeaponFx.Glow, new Color(1f, 0.85f, 0.95f, 0.9f), 14),
            });
        }
        while (beams.Count > n)
        {
            Beam b = beams[beams.Count - 1];
            Object.Destroy(b.glow.gameObject); Object.Destroy(b.core.gameObject); Object.Destroy(b.tip.gameObject);
            beams.RemoveAt(beams.Count - 1);
        }
        if (hub == null) hub = Layer("Beam_Hub", WeaponFx.Glow, new Color(data.color.r, data.color.g, data.color.b, 0.7f), 14);

        Vector2 p = mgr.PlayerPos;
        float len = mgr.ScaledRadius(data, level);
        float width = 0.45f + 0.04f * level;
        float pulse = 1f + 0.12f * Mathf.Sin(t * 18f);
        angle += data.baseSpeed * (1f + 0.08f * (level - 1)) * dt;
        bool max = level >= data.maxLevel;

        hub.transform.position = new Vector3(p.x, p.y, 0f);
        hub.transform.localScale = Vector3.one * (0.9f + 0.15f * Mathf.Sin(t * 10f)) * (max ? 1.3f : 1f);

        float bandFrac = beamSp != null ? 112f / 256f : 0.5f;   // dải sáng chỉ chiếm ~44% chiều cao ảnh
        for (int i = 0; i < beams.Count; i++)
        {
            float a = angle + 360f * i / beams.Count;
            Vector2 dir = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
            Vector2 start = p + dir * 0.35f;
            Vector2 mid = start + dir * (len * 0.5f);
            Beam b = beams[i];
            Fit(b.glow, mid, a, len, width * pulse, beamSp != null ? bandFrac : 1f);
            Fit(b.core, mid, a, len * 1.05f, width * 0.35f, 1f);
            b.tip.transform.position = new Vector3(start.x + dir.x * len, start.y + dir.y * len, 0f);
            b.tip.transform.localScale = Vector3.one * (0.7f + 0.25f * Mathf.Sin(t * 22f + i)) * (max ? 1.4f : 1f);
            if (max) b.glow.color = Color.Lerp(data.color, new Color(1f, 0.9f, 0.4f), 0.5f + 0.5f * Mathf.Sin(t * 6f + i));
        }

        tick -= dt;
        if (tick > 0f) return;
        tick = Cooldown;

        float dmg = mgr.ScaledDamage(data, level);
        int m = EnemySwarmManager.QueryEnemiesInRadius(p, len + 1f, buf);
        for (int i = 0; i < m && i < buf.Count; i++)
        {
            EnemyController e = buf[i];
            if (e == null || e.IsDead) continue;
            Vector2 to = (Vector2)e.transform.position - p;
            float reach = e.HitRadius + width * 0.5f;

            for (int b = 0; b < beams.Count; b++)
            {
                float a = (angle + 360f * b / beams.Count) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float along = Vector2.Dot(to, dir);
                if (along < 0f || along > len + 0.35f) continue;
                float side = Mathf.Abs(to.x * dir.y - to.y * dir.x);
                if (side > reach) continue;
                mgr.Hit(e, dmg);
                break;
            }
        }
    }

    public override void Dispose()
    {
        for (int i = 0; i < beams.Count; i++)
        {
            if (beams[i].glow != null) Object.Destroy(beams[i].glow.gameObject);
            if (beams[i].core != null) Object.Destroy(beams[i].core.gameObject);
            if (beams[i].tip != null) Object.Destroy(beams[i].tip.gameObject);
        }
        beams.Clear();
        if (hub != null) Object.Destroy(hub.gameObject);
    }
}
