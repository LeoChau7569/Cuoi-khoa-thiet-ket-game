using UnityEngine;

public enum SpecialWeaponKind
{
    OrbitShield,     // Khiên xoay quanh người, chạm quái là gây sát thương + đẩy lùi
    Boomerang,       // Lưỡi bay ra xa xuyên quái rồi quay về người
    ChainLightning,  // Sét đánh quái gần nhất rồi nhảy sang quái kế bên
    DamageAura,      // Vòng hào quang quanh người, gây sát thương đều đặn mọi quái trong vùng
    Meteor,          // Đánh dấu vị trí quái, 0.8s sau thiên thạch rơi nổ diện rộng
    FrostNova,       // Vòng băng nổ quanh người: gây sát thương nhẹ + LÀM CHẬM (nguyên tố Băng)
    Shuriken,        // Phi tiêu nảy từ quái này sang quái khác
    Mine,            // Rải mìn tại chỗ đứng, nổ khi quái đến gần
    Lance,           // Giáo xuyên thẳng một đường dài, trúng mọi quái trên đường
    FireTrail,       // Để lại vệt lửa cháy phía sau lưng khi di chuyển (nguyên tố Lửa)
    Slash,           // Chém cận chiến theo hình quạt về phía quái gần nhất (thay cho TopDownMelee)

    // ── Vũ khí CHỈ CÓ TRONG RƯƠNG (xem ChestWeapons.cs) ──
    ChestChronoField,    // Vùng thời gian: làm chậm mạnh mọi quái quanh người + xung sát thương
    ChestBloodBats,      // Dơi huyết: lao vào quái, hút máu cho người chơi
    ChestDragonBreath,   // Hơi thở rồng: phun lửa hình nón về phía quái gần nhất
    ChestStormCaller,    // Triệu sét: liên tục đánh sét xuống các quái ngẫu nhiên
    ChestQuakeSlam,      // Địa chấn: đập xuống đám đông, hất tung và làm choáng
    ChestBlackHole,      // Hố đen: hút quái vào tâm rồi sụp đổ nổ cực mạnh
    ChestReaper,         // Tử thần: sóng chết chóc, xử tử quái yếu máu
    ChestRotaryBeam      // Tia quay: các tia năng lượng quét tròn quanh người
}

public enum SpecialElement
{
    None,
    Fire,       // Gây CHÁY (sát thương theo thời gian)
    Frost,      // Gây CHẬM
    Lightning   // Gây NHIỄM ĐIỆN (nhận thêm 20% sát thương)
}

[CreateAssetMenu(fileName = "NewSpecialWeapon", menuName = "Survivor2D/Special Weapon Data")]
public class SpecialWeaponData : ScriptableObject
{
    [Header("Thông tin hiển thị")]
    public string weaponName = "Vũ Khí Đặc Biệt";
    [TextArea] public string description;
    public Sprite icon;
    public SpecialWeaponKind kind;
    public int maxLevel = 5;
    public Color color = Color.white;

    [Tooltip("Vũ khí CHỈ rơi từ Rương (không xuất hiện khi lên cấp, có bộ ô riêng).")]
    public bool chestOnly;

    [Tooltip("Tùy chọn: Prefab hiển thị (chỉ cần SpriteRenderer). Để trống = tự vẽ hình tròn màu.")]
    public GameObject visualPrefab;

    [Tooltip("Sprite hiển thị của vũ khí này (khiên, lưỡi, phi tiêu, mìn...). Để trống = dùng hình khối giữ chỗ (tròn / thoi / sao / vuông). Kéo sprite vẽ tay vào đây để thay.")]
    public Sprite visualSprite;

    [Header("Chỉ số ở Level 1")]
    public float baseDamage = 10f;

    [Tooltip("Giây giữa 2 lần ra đòn (mọi loại trừ Khiên xoay & Hào quang). Vệt lửa: giây giữa 2 vệt.")]
    public float baseCooldown = 1.5f;

    [Tooltip("Orbit: bán kính quỹ đạo | Boomerang: tầm bay | Sét: tầm nhảy | Aura: bán kính vùng | Thiên thạch/Mìn: bán kính nổ | Băng: bán kính vòng | Phi tiêu: tầm tìm mục tiêu kế | Giáo: độ dài | Vệt lửa: bán kính mỗi vệt | Chém: tầm chém")]
    public float baseRadius = 2f;

    [Tooltip("Orbit: số khiên | Boomerang: số lưỡi | Sét: số quái bị đánh | Thiên thạch: số thiên thạch | Phi tiêu: số lần nảy | Mìn: số mìn tối đa cùng lúc | Giáo: số mũi giáo | Chém: số nhát (chia đều 360 độ) | Aura/Băng/Vệt lửa: không dùng")]
    public int baseCount = 1;

    [Tooltip("Orbit: tốc độ xoay (độ/giây) | Boomerang & Phi tiêu: tốc độ bay (đơn vị/giây). Loại khác không dùng.")]
    public float baseSpeed = 180f;

    [Header("Tăng theo cấp")]
    [Tooltip("+% sát thương gốc mỗi cấp (0.25 = +25%)")]
    public float damagePerLevel = 0.25f;
    public float radiusPerLevel = 0.08f;
    [Tooltip("Cứ mỗi N cấp thì +1 số lượng (0 = không tăng số lượng)")]
    public int countEveryNLevels = 2;
    public float cooldownReductionPerLevel = 0.06f;

    public float DamageAtLevel(int lv) => baseDamage * (1f + damagePerLevel * (Mathf.Max(1, lv) - 1));
    public float RadiusAtLevel(int lv) => baseRadius * (1f + radiusPerLevel * (Mathf.Max(1, lv) - 1));
    public int CountAtLevel(int lv) => baseCount + (countEveryNLevels > 0 ? (Mathf.Max(1, lv) - 1) / countEveryNLevels : 0);
    public float CooldownAtLevel(int lv) => Mathf.Max(0.15f, baseCooldown * (1f - cooldownReductionPerLevel * (Mathf.Max(1, lv) - 1)));
}
