using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Quản lý các Vũ Khí Đặc Biệt + hệ thống TƯƠNG TÁC giữa chúng.
/// Đặt 1 component này trong scene (trên Player hoặc GameManager đều được - tự tìm Player theo tag).
///
/// TƯƠNG TÁC có 2 lớp:
///  1) CỘNG HƯỞNG (Infusion): sở hữu 2 vũ khí nhất định cùng lúc -> vũ khí vật lý được "tẩm" nguyên tố
///     (xem bảng Infusions bên dưới).
///  2) PHẢN ỨNG NGUYÊN TỐ (Reaction): khi đòn có nguyên tố trúng quái đang có trạng thái khác
///     (xem hàm Hit).
/// </summary>
public class SpecialWeaponManager : MonoBehaviour
{
    public static SpecialWeaponManager Instance { get; private set; }

    [Header("Cấu hình")]
    [SerializeField] private int maxSlots = 4;
    [Tooltip("Tỷ lệ Sát Thương Cộng Thêm (PlayerStats.bonusDamage) áp lên vũ khí đặc biệt.")]
    [SerializeField] private float bonusDamageShare = 0.5f;
    [Tooltip("Tùy chọn: vũ khí đặc biệt có sẵn ngay từ đầu màn")]
    [SerializeField] private SpecialWeaponData[] startingSpecials;

    [Header("UI (tùy chọn)")]
    [Tooltip("Text hiển thị danh sách Cộng Hưởng đang kích hoạt. Để trống nếu không cần.")]
    [SerializeField] private TMP_Text synergyText;

    public class ActiveSpecial
    {
        public SpecialWeaponData data;
        public int level;
        public SpecialBehavior behavior;
    }

    public readonly List<ActiveSpecial> equipped = new List<ActiveSpecial>();

    // ─── Bảng CỘNG HƯỞNG: (vũ khí được tẩm, vũ khí đối tác, nguyên tố, tên hiển thị) ───
    // Với mỗi vũ khí, dòng khớp ĐẦU TIÊN (từ trên xuống) sẽ được áp dụng.
    private static readonly (SpecialWeaponKind weapon, SpecialWeaponKind partner, SpecialElement element, string label)[] Infusions =
    {
        (SpecialWeaponKind.OrbitShield, SpecialWeaponKind.DamageAura,     SpecialElement.Fire,      "Khiên Lửa"),
        (SpecialWeaponKind.OrbitShield, SpecialWeaponKind.FrostNova,      SpecialElement.Frost,     "Khiên Băng"),
        (SpecialWeaponKind.Boomerang,   SpecialWeaponKind.ChainLightning, SpecialElement.Lightning, "Lưỡi Tích Điện"),
        (SpecialWeaponKind.Boomerang,   SpecialWeaponKind.FireTrail,      SpecialElement.Fire,      "Lưỡi Rực Cháy"),
        (SpecialWeaponKind.Shuriken,    SpecialWeaponKind.FrostNova,      SpecialElement.Frost,     "Phi Tiêu Băng"),
        (SpecialWeaponKind.Shuriken,    SpecialWeaponKind.ChainLightning, SpecialElement.Lightning, "Phi Tiêu Điện"),
        (SpecialWeaponKind.Lance,       SpecialWeaponKind.Meteor,         SpecialElement.Fire,      "Giáo Thiên Thạch"),
        (SpecialWeaponKind.Lance,       SpecialWeaponKind.ChainLightning, SpecialElement.Lightning, "Giáo Sấm"),
        (SpecialWeaponKind.Mine,        SpecialWeaponKind.Meteor,         SpecialElement.Fire,      "Mìn Lửa"),
        (SpecialWeaponKind.Mine,        SpecialWeaponKind.FrostNova,      SpecialElement.Frost,     "Mìn Băng"),
        (SpecialWeaponKind.Slash,       SpecialWeaponKind.Meteor,         SpecialElement.Fire,      "Kiếm Lửa"),
        (SpecialWeaponKind.Slash,       SpecialWeaponKind.FrostNova,      SpecialElement.Frost,     "Kiếm Băng"),
        (SpecialWeaponKind.Slash,       SpecialWeaponKind.ChainLightning, SpecialElement.Lightning, "Kiếm Sét"),
    };

    private readonly SpecialElement[] elementByKind = new SpecialElement[32];
    private readonly List<string> activeSynergies = new List<string>();
    private static readonly List<EnemyController> overloadBuf = new List<EnemyController>(32);

    private Transform playerTf;
    private int findRetryFrame;

    public int MaxSlots => Mathf.Min(6, maxSlots + (PlayerStats.Instance != null ? PlayerStats.Instance.extraSpecialSlots : 0));
    public IReadOnlyList<string> ActiveSynergies => activeSynergies;
    public Vector2 PlayerPos => playerTf != null ? (Vector2)playerTf.position : (Vector2)transform.position;

    /// <summary>Hệ số tốc độ ra đòn lấy từ PlayerStats.fireRateMultiplier (giống súng thường).</summary>
    public float CooldownScale => PlayerStats.Instance != null
        ? Mathf.Clamp(PlayerStats.Instance.fireRateMultiplier, 0.5f, 3.6f)
        : 1f;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        FindPlayer();
        if (startingSpecials != null)
        {
            for (int i = 0; i < startingSpecials.Length; i++)
                AddOrUpgrade(startingSpecials[i]);
        }
        UpdateSynergyText();
    }

    private void OnDestroy()
    {
        for (int i = 0; i < equipped.Count; i++)
            equipped[i].behavior?.Dispose();
        equipped.Clear();
        if (Instance == this) Instance = null;
    }

    private void FindPlayer()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) playerTf = p.transform;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;

        if (playerTf == null && Time.frameCount - findRetryFrame > 60)
        {
            findRetryFrame = Time.frameCount;
            FindPlayer();
        }

        float dt = Time.deltaTime;
        for (int i = 0; i < equipped.Count; i++)
            equipped[i].behavior.Tick(dt);
    }

    // ───────────── API cho LevelSystem ─────────────

    public int GetLevel(SpecialWeaponData data)
    {
        for (int i = 0; i < equipped.Count; i++)
            if (equipped[i].data == data) return equipped[i].level;
        return 0;
    }

    public bool Owns(SpecialWeaponKind kind)
    {
        for (int i = 0; i < equipped.Count; i++)
            if (equipped[i].data.kind == kind) return true;
        return false;
    }

    /// <summary>Có thể đưa vào danh sách thẻ lên cấp không (chưa max cấp, còn ô trống nếu là vũ khí mới).</summary>
    public bool CanOffer(SpecialWeaponData data)
    {
        if (data == null) return false;
        int lv = GetLevel(data);
        if (lv > 0) return lv < data.maxLevel;
        return HasFreeSlotFor(data);
    }

    public const int MaxChestSlots = 3;

    private int CountSlots(bool chest)
    {
        int c = 0;
        for (int i = 0; i < equipped.Count; i++)
            if (equipped[i].data.chestOnly == chest) c++;
        return c;
    }

    /// <summary>Vũ khí thường dùng ô vũ khí đặc biệt; vũ khí Rương có bộ ô riêng (không chiếm ô thường).</summary>
    public bool HasFreeSlotFor(SpecialWeaponData data)
    {
        return data.chestOnly ? CountSlots(true) < MaxChestSlots : CountSlots(false) < MaxSlots;
    }

    /// <summary>Còn nhận được vũ khí này không (chưa max cấp, hoặc còn ô trống nếu là vũ khí mới).</summary>
    public bool CanReceiveChestWeapon(SpecialWeaponData data)
    {
        if (data == null) return false;
        int lv = GetLevel(data);
        return lv > 0 ? lv < data.maxLevel : HasFreeSlotFor(data);
    }

    /// <summary>Nhận vũ khí này có tạo thêm Cộng Hưởng mới không (để thẻ lên cấp hiện nhãn COMBO).</summary>
    public bool WouldCreateSynergy(SpecialWeaponData data)
    {
        if (data == null || GetLevel(data) > 0) return false;
        for (int i = 0; i < Infusions.Length; i++)
        {
            var inf = Infusions[i];
            if (inf.weapon == data.kind && Owns(inf.partner) && elementByKind[(int)inf.weapon] == SpecialElement.None) return true;
            if (inf.partner == data.kind && Owns(inf.weapon) && elementByKind[(int)inf.weapon] == SpecialElement.None) return true;
        }
        return false;
    }

    public void AddOrUpgrade(SpecialWeaponData data)
    {
        if (data == null) return;

        for (int i = 0; i < equipped.Count; i++)
        {
            if (equipped[i].data != data) continue;
            if (equipped[i].level < data.maxLevel)
            {
                equipped[i].level++;
                equipped[i].behavior.SetLevel(equipped[i].level);
            }
            return;
        }

        if (!HasFreeSlotFor(data)) return;

        SpecialBehavior b = CreateBehavior(data.kind);
        if (b == null) return;

        var entry = new ActiveSpecial { data = data, level = 1, behavior = b };
        equipped.Add(entry);
        b.Init(this, data, 1);

        RefreshSynergies();
    }

    private static SpecialBehavior CreateBehavior(SpecialWeaponKind kind)
    {
        switch (kind)
        {
            case SpecialWeaponKind.OrbitShield: return new OrbitShieldBehavior();
            case SpecialWeaponKind.Boomerang: return new BoomerangBehavior();
            case SpecialWeaponKind.ChainLightning: return new ChainLightningBehavior();
            case SpecialWeaponKind.DamageAura: return new DamageAuraBehavior();
            case SpecialWeaponKind.Meteor: return new MeteorBehavior();
            case SpecialWeaponKind.FrostNova: return new FrostNovaBehavior();
            case SpecialWeaponKind.Shuriken: return new ShurikenBehavior();
            case SpecialWeaponKind.Mine: return new MineBehavior();
            case SpecialWeaponKind.Lance: return new LanceBehavior();
            case SpecialWeaponKind.FireTrail: return new FireTrailBehavior();
            case SpecialWeaponKind.Slash: return new SlashBehavior();
            case SpecialWeaponKind.ChestChronoField: return new ChronoFieldBehavior();
            case SpecialWeaponKind.ChestBloodBats: return new BloodBatsBehavior();
            case SpecialWeaponKind.ChestDragonBreath: return new DragonBreathBehavior();
            case SpecialWeaponKind.ChestStormCaller: return new StormCallerBehavior();
            case SpecialWeaponKind.ChestQuakeSlam: return new QuakeSlamBehavior();
            case SpecialWeaponKind.ChestBlackHole: return new BlackHoleBehavior();
            case SpecialWeaponKind.ChestReaper: return new ReaperBehavior();
            case SpecialWeaponKind.ChestRotaryBeam: return new RotaryBeamBehavior();
        }
        return null;
    }

    // ───────────── Nguyên tố & Cộng hưởng ─────────────

    /// <summary>Nguyên tố hiện tại của một loại vũ khí (gốc hoặc do Cộng Hưởng).</summary>
    public SpecialElement ElementFor(SpecialWeaponKind kind) => elementByKind[(int)kind];

    private static SpecialElement NativeElement(SpecialWeaponKind kind)
    {
        switch (kind)
        {
            case SpecialWeaponKind.DamageAura:
            case SpecialWeaponKind.Meteor:
            case SpecialWeaponKind.FireTrail:
            case SpecialWeaponKind.ChestDragonBreath: return SpecialElement.Fire;
            case SpecialWeaponKind.FrostNova: return SpecialElement.Frost;
            case SpecialWeaponKind.ChainLightning:
            case SpecialWeaponKind.ChestStormCaller: return SpecialElement.Lightning;
        }
        return SpecialElement.None;
    }

    private void RefreshSynergies()
    {
        int before = activeSynergies.Count;

        for (int i = 0; i < elementByKind.Length; i++) elementByKind[i] = SpecialElement.None;
        activeSynergies.Clear();

        for (int i = 0; i < equipped.Count; i++)
            elementByKind[(int)equipped[i].data.kind] = NativeElement(equipped[i].data.kind);

        for (int i = 0; i < Infusions.Length; i++)
        {
            var inf = Infusions[i];
            if (!Owns(inf.weapon) || !Owns(inf.partner)) continue;
            if (elementByKind[(int)inf.weapon] != SpecialElement.None) continue; // dòng khớp đầu tiên thắng

            elementByKind[(int)inf.weapon] = inf.element;
            activeSynergies.Add($"{inf.label} ({SpecialFx.ElementName(inf.element)})");
        }

        if (activeSynergies.Count > before)
            Debug.Log("[Cộng hưởng] " + activeSynergies[activeSynergies.Count - 1]);

        UpdateSynergyText();
    }

    private void UpdateSynergyText()
    {
        if (synergyText == null) return;
        synergyText.text = activeSynergies.Count == 0 ? "" : "CỘNG HƯỞNG\n" + string.Join("\n", activeSynergies);
    }

    // ───────────── Gây sát thương + Phản ứng nguyên tố ─────────────

    public float ScaledDamage(SpecialWeaponData d, int lv)
    {
        PlayerStats s = PlayerStats.Instance;
        float bonus = s != null ? s.bonusDamage * bonusDamageShare : 0f;
        float mult = s != null ? s.damageMultiplier : 1f;
        return (d.DamageAtLevel(lv) + bonus) * mult;
    }

    /// <summary>Bán kính/tầm/độ dài đã nhân Vùng Ảnh Hưởng (areaMultiplier).</summary>
    public float ScaledRadius(SpecialWeaponData d, int lv)
    {
        float area = PlayerStats.Instance != null ? PlayerStats.Instance.areaMultiplier : 1f;
        return d.RadiusAtLevel(lv) * area;
    }

    /// <summary>
    /// Số lượng đã cộng thêm từ chỉ số: +Đạn cộng cho Khiên/Boomerang/Giáo/Mìn/Thiên thạch;
    /// Phi tiêu & Sét còn được +1 mỗi 2 điểm Xuyên.
    /// </summary>
    public int ScaledCount(SpecialWeaponData d, int lv)
    {
        int count = d.CountAtLevel(lv);
        PlayerStats s = PlayerStats.Instance;
        if (s == null) return count;

        switch (d.kind)
        {
            case SpecialWeaponKind.OrbitShield:
            case SpecialWeaponKind.Boomerang:
            case SpecialWeaponKind.Lance:
            case SpecialWeaponKind.Mine:
            case SpecialWeaponKind.Meteor:
            case SpecialWeaponKind.Slash:
            case SpecialWeaponKind.ChestBloodBats:
            case SpecialWeaponKind.ChestStormCaller:
            case SpecialWeaponKind.ChestQuakeSlam:
            case SpecialWeaponKind.ChestBlackHole:
            case SpecialWeaponKind.ChestRotaryBeam:
                return count + (s.extraProjectiles > 0 ? Mathf.Max(1, s.extraProjectiles / 2) : 0);
            case SpecialWeaponKind.Shuriken:
            case SpecialWeaponKind.ChainLightning:
                return count + s.extraProjectiles + s.pierceBonus / 2;
        }
        return count;
    }

    /// <summary>Tốc độ chạy càng cao thì Khiên xoay càng nhanh (một nửa mức tăng).</summary>
    public float MomentumScale => PlayerStats.Instance != null
        ? 1f + (PlayerStats.Instance.moveSpeedMultiplier - 1f) * 0.5f
        : 1f;

    /// <summary>Đang sở hữu vũ khí nào mang nguyên tố này (gốc hoặc nhờ Cộng Hưởng)?</summary>
    public bool HasElement(SpecialElement el)
    {
        for (int i = 0; i < equipped.Count; i++)
            if (elementByKind[(int)equipped[i].data.kind] == el) return true;
        return false;
    }

    public void Hit(EnemyController e, float dmg)
    {
        Hit(e, dmg, SpecialElement.None);
    }

    /// <summary>
    /// Gây sát thương kèm nguyên tố. PHẢN ỨNG:
    ///  • MELT        : Lửa trúng quái đang CHẬM        -> x1.5 sát thương, tan băng
    ///  • SUPERCONDUCT: Điện trúng quái đang CHẬM       -> x1.4 sát thương
    ///  • STEAM       : Băng trúng quái đang CHÁY       -> x1.2 sát thương, dập lửa
    ///  • OVERLOAD    : Lửa trúng quái NHIỄM ĐIỆN, hoặc Điện trúng quái đang CHÁY
    ///                  -> nổ lan bán kính 1.6 gây 60% sát thương, xóa cả hai trạng thái
    /// </summary>
    public void Hit(EnemyController e, float dmg, SpecialElement element)
    {
        if (e == null || e.IsDead || !e.gameObject.activeInHierarchy) return;

        PlayerStats stats = PlayerStats.Instance;
        if (stats != null && stats.critChance > 0f && Random.value < stats.critChance)
            dmg *= stats.critDamageMultiplier; // Chí mạng áp dụng cho cả vũ khí đặc biệt
        float burnPower = stats != null ? stats.burnPower : 1f;
        float chillPower = stats != null ? stats.chillPower : 1f;

        float final = dmg;
        bool overload = false;
        Vector2 pos = e.transform.position;

        switch (element)
        {
            case SpecialElement.Fire:
                if (e.IsChilled)
                {
                    final *= 1.5f;
                    e.ClearChill();
                    SpecialFxRunner.Flash(pos, new Color(1f, 0.55f, 0.2f, 0.8f), 0.4f, 1.6f, 0.2f);
                }
                if (e.IsShocked) overload = true;
                e.ApplyBurn(dmg * 0.4f * burnPower, 3f);
                break;

            case SpecialElement.Lightning:
                if (e.IsChilled)
                {
                    final *= 1.4f;
                    SpecialFxRunner.Flash(pos, new Color(0.7f, 0.95f, 1f, 0.8f), 0.4f, 1.4f, 0.2f);
                }
                if (e.IsBurning) overload = true;
                e.ApplyShock(3f);
                break;

            case SpecialElement.Frost:
                if (e.IsBurning)
                {
                    final *= 1.2f;
                    e.ClearBurn();
                    SpecialFxRunner.Flash(pos, new Color(0.9f, 0.95f, 1f, 0.7f), 0.4f, 1.2f, 0.2f);
                }
                e.ApplyChill(Mathf.Min(0.7f, 0.45f * chillPower), 2.5f * chillPower);
                break;
        }

        if (overload)
        {
            e.ClearBurn();
            e.ClearShock();
        }

        e.TakeDamage(final);
        SignatureUpgrades.OnPlayerHit(e, final);

        if (overload) Overload(pos, dmg * 0.6f);
    }

    private void Overload(Vector2 pos, float dmg)
    {
        SpecialFxRunner.Flash(pos, new Color(1f, 0.9f, 0.3f, 0.85f), 0.5f, 3.2f, 0.25f);

        int n = EnemySwarmManager.QueryEnemiesInRadius(pos, 1.6f, overloadBuf);
        for (int i = 0; i < n; i++)
        {
            EnemyController other = overloadBuf[i];
            if (other == null || other.IsDead) continue;
            other.TakeDamage(dmg); // đánh thẳng, không kích phản ứng tiếp (tránh nổ dây chuyền vô hạn)
        }
    }
}
