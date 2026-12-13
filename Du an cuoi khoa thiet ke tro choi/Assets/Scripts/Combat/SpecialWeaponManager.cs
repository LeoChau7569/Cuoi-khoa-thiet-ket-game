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
        SpecialSlotsHUD.EnsureExists();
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

    // ───────────── Vũ khí khởi đầu theo nhân vật ─────────────
    private bool characterStartGranted;
    private float characterStartWait;

    private void TryGrantCharacterStart()
    {
        if (characterStartGranted) return;
        CharacterCatalog.Info ci = CharacterCatalog.Selected;
        if (!ci.hasStartSpecial) { characterStartGranted = true; return; }

        SpecialWeaponData data = null;
        if (LevelSystem.Instance != null)
        {
            var list = LevelSystem.Instance.AvailableSpecialWeapons;
            for (int i = 0; list != null && i < list.Count; i++)
                if (list[i] != null && list[i].kind == ci.startSpecial && !list[i].chestOnly) { data = list[i]; break; }
        }

        characterStartWait += Time.unscaledDeltaTime;
        if (data == null && characterStartWait > 1.5f) data = FallbackSpecialData(ci.startSpecial); // thiếu asset trong LevelSystem
        if (data == null) return;

        characterStartGranted = true;
        AddOrUpgrade(data);

        // Vũ khí khởi đầu thứ hai (nếu nhân vật có)
        if (ci.hasSecondStart)
        {
            SpecialWeaponData second = null;
            var list = LevelSystem.Instance != null ? LevelSystem.Instance.AvailableSpecialWeapons : null;
            for (int i = 0; list != null && i < list.Count; i++)
                if (list[i] != null && list[i].kind == ci.secondStart && !list[i].chestOnly) { second = list[i]; break; }
            AddOrUpgrade(second != null ? second : FallbackSpecialData(ci.secondStart));
        }
    }

    /// <summary>Asset tạo lúc chạy, cùng chỉ số mẫu với menu Create Default Special Weapons (dự phòng).</summary>
    private static SpecialWeaponData FallbackSpecialData(SpecialWeaponKind kind)
    {
        SpecialWeaponData d = ScriptableObject.CreateInstance<SpecialWeaponData>();
        d.kind = kind;
        switch (kind)
        {
            case SpecialWeaponKind.FrostNova:
                d.weaponName = "Băng Nổ"; d.color = new Color(0.5f, 0.85f, 1f);
                d.baseDamage = 8f; d.baseCooldown = 4.5f; d.baseRadius = 3.6f;
                d.radiusPerLevel = 0.08f; d.countEveryNLevels = 0; d.cooldownReductionPerLevel = 0.07f;
                break;
            case SpecialWeaponKind.ChainLightning:
                d.weaponName = "Sét Lan"; d.color = new Color(0.7f, 0.5f, 1f);
                d.baseDamage = 20f; d.baseCooldown = 1.5f; d.baseRadius = 3.5f; d.baseCount = 3; d.countEveryNLevels = 2;
                break;
            case SpecialWeaponKind.OrbitShield:
                d.weaponName = "Khiên Xoay"; d.color = new Color(0.4f, 0.8f, 1f);
                d.baseDamage = 9f; d.baseRadius = 2f; d.baseCount = 2; d.baseSpeed = 200f;
                d.damagePerLevel = 0.3f; d.radiusPerLevel = 0.06f; d.countEveryNLevels = 2;
                break;
            default:
                d.weaponName = "Phi Tiêu Nảy"; d.color = new Color(0.85f, 0.85f, 0.9f);
                d.baseDamage = 14f; d.baseCooldown = 1.3f; d.baseRadius = 6f; d.baseCount = 3; d.baseSpeed = 15f; d.countEveryNLevels = 2;
                break;
        }
        return d;
    }

    private void Update()
    {
        TryGrantCharacterStart();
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
            if (Same(equipped[i].data, data)) return equipped[i].level;
        return 0;
    }

    // ───────────── TIẾN HÓA (kiểu Vampire Survivors) ─────────────
    // Vũ khí đặc biệt CẤP TỐI ĐA + đã có thẻ chỉ số tương ứng => mở rương sẽ tiến hóa thành bản "Tối Thượng":
    // sát thương x1.7, +1 số lượng, +25% vùng, hồi chiêu nhanh hơn 25%, màu vàng ánh kim, tiếng to hơn.
    private static readonly (SpecialWeaponKind kind, string cardId, string cardName, string evoName)[] Evolutions =
    {
        (SpecialWeaponKind.OrbitShield, "armor", "Giáp Sắt", "Pháo Đài Xoay"),
        (SpecialWeaponKind.Boomerang, "wind", "Gió Cuốn", "Lốc Xoáy Hồi Lưu"),
        (SpecialWeaponKind.ChainLightning, "static", "Tĩnh Điện", "Lôi Thần"),
        (SpecialWeaponKind.DamageAura, "regen", "Hồi Phục", "Thánh Địa"),
        (SpecialWeaponKind.Meteor, "reach", "Lan Tỏa", "Tận Thế"),
        (SpecialWeaponKind.FrostNova, "deepfreeze", "Băng Giá Sâu", "Bão Tuyết Vĩnh Cửu"),
        (SpecialWeaponKind.Shuriken, "lucky", "May Mắn", "Ngàn Phi Tiêu"),
        (SpecialWeaponKind.Mine, "heavy", "Đạn Nặng", "Bãi Mìn Hủy Diệt"),
        (SpecialWeaponKind.Lance, "pierce", "Đạn Xuyên", "Thương Thần"),
        (SpecialWeaponKind.FireTrail, "pyro", "Hỏa Thuật", "Hỏa Ngục"),
        (SpecialWeaponKind.Slash, "deadly", "Đòn Hiểm", "Kiếm Thánh"),
        (SpecialWeaponKind.ChestChronoField, "magnet", "Nam Châm", "Thời Không Ngưng Đọng"),
        (SpecialWeaponKind.ChestBloodBats, "vitality", "Sinh Lực", "Chúa Tể Huyết Dơi"),
        (SpecialWeaponKind.ChestDragonBreath, "pyro", "Hỏa Thuật", "Long Hỏa"),
        (SpecialWeaponKind.ChestStormCaller, "static", "Tĩnh Điện", "Thiên Lôi"),
        (SpecialWeaponKind.ChestQuakeSlam, "armor", "Giáp Sắt", "Đại Địa Chấn"),
        (SpecialWeaponKind.ChestBlackHole, "reach", "Lan Tỏa", "Hố Đen Vũ Trụ"),
        (SpecialWeaponKind.ChestReaper, "deadly", "Đòn Hiểm", "Thần Chết"),
        (SpecialWeaponKind.ChestRotaryBeam, "overclock", "Siêu Xung", "Tia Diệt Thế"),
    };

    private readonly Dictionary<SpecialWeaponData, SpecialWeaponData> evolvedFrom = new Dictionary<SpecialWeaponData, SpecialWeaponData>();

    public bool IsEvolved(SpecialWeaponData d) => d != null && evolvedFrom.ContainsKey(d);
    public int EvolvedCount => evolvedFrom.Count;

    /// <summary>a và b là cùng một vũ khí (kể cả khi a là bản tiến hóa của b).</summary>
    private bool Same(SpecialWeaponData a, SpecialWeaponData b)
    {
        if (a == b) return true;
        return a != null && evolvedFrom.TryGetValue(a, out SpecialWeaponData o) && o == b;
    }

    public static bool TryGetRecipe(SpecialWeaponKind kind, out string cardId, out string cardName, out string evoName)
    {
        for (int i = 0; i < Evolutions.Length; i++)
            if (Evolutions[i].kind == kind)
            { cardId = Evolutions[i].cardId; cardName = Evolutions[i].cardName; evoName = Evolutions[i].evoName; return true; }
        cardId = cardName = evoName = null;
        return false;
    }

    public bool CanEvolve(ActiveSpecial a)
    {
        if (a == null || a.data == null || IsEvolved(a.data) || a.level < a.data.maxLevel) return false;
        if (!TryGetRecipe(a.data.kind, out string card, out _, out _)) return false;
        return PlayerStats.Instance != null && PlayerStats.Instance.GetCardStacks(card) > 0;
    }

    /// <summary>Tiến hóa một vũ khí đủ điều kiện (gọi khi mở rương). Trả về bản đã tiến hóa, hoặc null.</summary>
    public ActiveSpecial EvolveOne()
    {
        for (int i = 0; i < equipped.Count; i++)
        {
            ActiveSpecial a = equipped[i];
            if (!CanEvolve(a)) continue;
            TryGetRecipe(a.data.kind, out _, out _, out string evoName);
            SpecialWeaponData clone = Instantiate(a.data);
            clone.name = a.data.name + "_Evo";
            clone.weaponName = evoName;
            clone.color = Color.Lerp(a.data.color, new Color(1f, 0.84f, 0.3f), 0.45f);
            evolvedFrom[clone] = a.data;

            a.behavior?.Dispose();
            a.data = clone;
            a.behavior = CreateBehavior(clone.kind);
            a.behavior.Init(this, clone, a.level);
            RefreshSynergies();

            CombatVFX.Instance?.Ring(PlayerPos, clone.color, 5f, 0.8f);
            CombatVFX.Instance?.SpawnPuff(PlayerPos, clone.color);
            AudioManager.Instance?.PlaySkill("evolve", 0.8f);
            GameFeel.Banner(">> TIẾN HÓA: " + evoName.ToUpper() + " <<", new Color(1f, 0.84f, 0.3f));
            RunStats.Evolutions++;
            return a;
        }
        return null;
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

    /// <summary>Vũ khí thường và vũ khí Rương dùng CHUNG các ô (tối đa MaxSlots).</summary>
    public bool HasFreeSlotFor(SpecialWeaponData data)
    {
        return equipped.Count < MaxSlots;
    }

    public bool HasFreeSlot => equipped.Count < MaxSlots;

    /// <summary>Có vũ khí thường nào đang trang bị để đổi lấy vũ khí Rương không.</summary>
    public bool HasSwappableWeapon()
    {
        for (int i = 0; i < equipped.Count; i++)
            if (!equipped[i].data.chestOnly) return true;
        return false;
    }

    /// <summary>
    /// Còn nhận được vũ khí rương này không: đã có thì cần chưa max cấp; chưa có thì cần còn ô trống
    /// hoặc có một vũ khí thường để đổi.
    /// </summary>
    public bool CanReceiveChestWeapon(SpecialWeaponData data)
    {
        if (data == null) return false;
        int lv = GetLevel(data);
        if (lv > 0) return lv < data.maxLevel;
        return HasFreeSlot || HasSwappableWeapon();
    }

    /// <summary>
    /// Thay một vũ khí thường đang trang bị bằng vũ khí mới (bắt đầu từ cấp 1). Vũ khí cũ mất cấp,
    /// nếu nhận lại sau này sẽ bắt đầu lại từ cấp 1. Trả về true nếu đổi thành công.
    /// </summary>
    public bool ReplaceWeapon(SpecialWeaponData oldData, SpecialWeaponData newData)
    {
        if (oldData == null || newData == null || GetLevel(newData) > 0) return false;
        int idx = -1;
        for (int i = 0; i < equipped.Count; i++)
            if (equipped[i].data == oldData) { idx = i; break; }
        if (idx < 0) return false;

        SpecialBehavior nb = CreateBehavior(newData.kind);
        if (nb == null) return false;

        equipped[idx].behavior?.Dispose();
        equipped.RemoveAt(idx);

        var entry = new ActiveSpecial { data = newData, level = 1, behavior = nb };
        equipped.Insert(idx, entry);
        nb.Init(this, newData, 1);
        RefreshSynergies();
        return true;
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
            if (!Same(equipped[i].data, data)) continue;
            if (equipped[i].level < data.maxLevel)
            {
                equipped[i].level++;
                equipped[i].behavior.SetLevel(equipped[i].level);
                if (equipped[i].level >= data.maxLevel && TryGetRecipe(data.kind, out _, out string cardName, out _))
                {
                    bool hasCard = CanEvolve(equipped[i]);
                    GameFeel.MinorBanner(hasCard
                        ? equipped[i].data.weaponName + " MAX! Mở rương để TIẾN HÓA"
                        : equipped[i].data.weaponName + " MAX! Lấy thẻ " + cardName + " để tiến hóa", new Color(1f, 0.84f, 0.3f));
                }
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
        float maxBonus = lv >= d.maxLevel ? 1.3f : 1f;   // đạt cấp tối đa: mạnh vượt trội (+30%)
        if (IsEvolved(d)) maxBonus *= 1.7f;               // bản tiến hóa
        return (d.DamageAtLevel(lv) + bonus) * mult * maxBonus;
    }

    /// <summary>Bán kính/tầm/độ dài đã nhân Vùng Ảnh Hưởng (areaMultiplier).</summary>
    public float ScaledRadius(SpecialWeaponData d, int lv)
    {
        float area = PlayerStats.Instance != null ? PlayerStats.Instance.areaMultiplier : 1f;
        return d.RadiusAtLevel(lv) * area * (IsEvolved(d) ? 1.25f : 1f);
    }

    /// <summary>
    /// Số lượng đã cộng thêm từ chỉ số: +Đạn cộng cho Khiên/Boomerang/Giáo/Mìn/Thiên thạch;
    /// Phi tiêu & Sét còn được +1 mỗi 2 điểm Xuyên.
    /// </summary>
    public int ScaledCount(SpecialWeaponData d, int lv)
    {
        int count = d.CountAtLevel(lv) + (IsEvolved(d) ? 1 : 0);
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
    /// Gây sát thương kèm nguyên tố. Mỗi đòn gắn trạng thái của nó rồi kiểm tra phản ứng (xem ElementalReactions):
    ///  • HƠI NƯỚC  Băng + Cháy   • QUÁ TẢI  Cháy + Điện   • KHÓI ĐỘC  Cháy + Độc
    ///  • ĐỘC HÓA   Băng + Độc    • PHÓNG XẠ Điện + Độc
    ///  • TỪ TRƯỜNG Băng + Điện: chỉ khi đòn Băng giết quái đang nhiễm điện (hoặc ngược lại)
    /// Chảy máu không có combo.
    /// </summary>
    public void Hit(EnemyController e, float dmg, SpecialElement element)
    {
        if (e == null || e.IsDead || !e.gameObject.activeInHierarchy) return;

        PlayerStats stats = PlayerStats.Instance;
        if (stats != null && stats.critChance > 0f && Random.value < stats.critChance)
            dmg *= stats.critDamageMultiplier; // Chí mạng áp dụng cho cả vũ khí đặc biệt
        float burnPower = stats != null ? stats.burnPower : 1f;
        float chillPower = stats != null ? stats.chillPower : 1f;

        Vector2 pos = e.transform.position;
        bool wasChilled = e.IsChilled, wasShocked = e.IsShocked;

        switch (element)
        {
            case SpecialElement.Fire:
                e.ApplyBurn(dmg * 0.4f * burnPower, 3f);
                break;
            case SpecialElement.Lightning:
                e.ApplyShock(3f);
                break;
            case SpecialElement.Frost:
                e.ApplyChill(Mathf.Min(0.7f, 0.45f * chillPower), 2.5f * chillPower);
                break;
        }

        if (CharacterCatalog.Selected.poisonSpecials)
            e.ApplyPoison(2f + dmg * 0.08f, 4f, 3);   // nội tại Thầy Thuốc Độc: mọi đòn đặc biệt đều tẩm độc

        // TỪ TRƯỜNG chỉ xét khi kết liễu: ghi lại thời gian còn lại của Băng và Điện trước khi đánh
        bool magneticCandidate = (element == SpecialElement.Frost && wasShocked) || (element == SpecialElement.Lightning && wasChilled);
        float chillRem = magneticCandidate ? e.ChillRemaining : 0f;
        float shockRem = magneticCandidate ? e.ShockRemaining : 0f;

        ElementalReactions.Run(e, dmg);

        WeaponFx.Impact(pos, element, new Color(1f, 0.92f, 0.6f));   // tia lửa khi trúng (có giới hạn số lần/giây)
        e.TakeDamage(dmg);
        SignatureUpgrades.OnPlayerHit(e, dmg);

        if (magneticCandidate && e.IsDead)
            ElementalReactions.SpawnMagneticField(e, pos, chillRem, shockRem);
    }
}
