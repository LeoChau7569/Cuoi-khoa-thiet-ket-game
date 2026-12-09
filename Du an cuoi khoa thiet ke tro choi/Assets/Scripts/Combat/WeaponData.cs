using TopDownCharacter2D.Attacks.Melee;
using TopDownCharacter2D.Attacks.Range;
using UnityEngine;

[CreateAssetMenu(fileName = "NewWeapon", menuName = "SurvivalGame/Weapon Data")]
public class WeaponData : ScriptableObject
{
    public string weaponId;
    public string weaponName;
    public string bulletPoolTag; // Tag trong ObjectPooler (vd: "Bullet_Basic", "Bullet_Evolved1", "Bullet_Evolved2")

    [Header("Base Stats")]
    public float baseDamage = 10f;
    public float baseCooldown = 0.8f;
    public int baseProjectileCount = 1;
    public float spreadAngle = 15f; // Góc tỏa nếu bắn nhiều tia
    public int maxLevel = 5;

    [Header("Evolution 2-Stage Config")]
    public PassiveData requiredPassive;      // Nội tại bắt buộc để tiến hóa
    public ArcanaData requiredArcana;        // Thẻ Arcana (nếu cần cho tiến hóa cấp 2)
    public WeaponData evolvedWeaponResult;   // Vũ khí sau khi tiến hóa

    [Header("TopDown Config Bridge (tùy chọn)")]
    [Tooltip("Có giá trị = chỉ số bắn lấy từ RangedAttackConfig (delay, power, numberOfProjectilesPerShot, multipleProjectilesAngle, spread...). Cấp vũ khí vẫn cộng thêm bên trên.")]
    public RangedAttackConfig rangedConfig;
    [Tooltip("Có giá trị = đây là vũ khí CẬN CHIẾN: dùng MeleeAttackConfig và TopDownMelee (trên Player) để vung. Không cần bulletPoolTag.")]
    public MeleeAttackConfig meleeConfig;
    [Tooltip("Đạn lấy thêm speed / duration / size / projectileColor từ rangedConfig")]
    public bool applyConfigProjectileStats = true;

    [Header("Chém tầm ngắn (hình elip, không cần prefab hay TopDown config)")]
    [Tooltip("Bật = vũ khí này chém tầm ngắn quanh người, tự vẽ một hình elip làm hình chém.")]
    public bool useShortSlash;
    [Tooltip("Tầm chém (đơn vị Unity). Chỉ số Vùng ảnh hưởng của người chơi nhân thêm vào.")]
    public float slashReach = 2.1f;
    [Tooltip("Góc quét của mỗi nhát (độ).")]
    public float slashArc = 110f;
    public Color slashColor = new Color(1f, 0.3f, 0.4f, 0.85f);

    [Header("Auto Fire (giống TopDownShooting / TopDownMelee)")]
    [Tooltip("Tầm tự động tấn công. 0 = bắn: dùng detectRadius của WeaponManager, cận chiến: 2.6")]
    public float autoFireRange = 0f;
    [Tooltip("true = chỉ bắn khi có quái trong tầm. false = vẫn bắn theo hướng ngắm hiện tại (chỉ vũ khí bắn đạn thường, không áp dụng cho bắn loạt / cận chiến)")]
    public bool onlyFireWhenEnemyInRange = true;
    [Tooltip("Mỗi lần bắn đẩy lùi Player (giống recoil của TopDownShooting)")]
    public bool recoilOnAutoFire = false;
    [Range(0f, 2f)] public float recoilStrength = 1f;
    [Tooltip("Lực giật nhân theo size của rangedConfig")]
    public bool recoilScalesWithSize = true;

    // ─── Giá trị thực dùng khi chơi: lấy từ TopDown config nếu có, không thì dùng trường cũ ───
    public bool IsMelee => meleeConfig != null;
    public float BaseDamage => (meleeConfig != null && meleeConfig.power > 0f) ? meleeConfig.power : ((rangedConfig != null && rangedConfig.power > 0f) ? rangedConfig.power : baseDamage);
    public float BaseCooldown => (meleeConfig != null && meleeConfig.delay > 0.05f) ? meleeConfig.delay : ((rangedConfig != null && rangedConfig.delay > 0.05f) ? rangedConfig.delay : Mathf.Max(0.05f, baseCooldown));
    public int BaseProjectileCount => rangedConfig != null ? Mathf.Max(1, rangedConfig.numberOfProjectilesPerShot) : baseProjectileCount;
    public float SpreadAngle => (rangedConfig != null && rangedConfig.multipleProjectilesAngle > 0f) ? rangedConfig.multipleProjectilesAngle : spreadAngle;
    public float RandomSpread => rangedConfig != null ? rangedConfig.spread : 0f;
}