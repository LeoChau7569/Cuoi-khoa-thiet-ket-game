using UnityEngine;

/// <summary>Kiểu đòn đánh cơ bản của nhân vật.</summary>
public enum BasicAttackStyle
{
    Gun,         // bắn đạn tự động (Súng Cơ Bản -> Liên Thanh -> Đại Bác), nâng cấp bằng thẻ vũ khí như cũ
    ShortSlash,  // chém tầm ngắn, vẽ bằng hình elip
    None         // không có đòn đánh cơ bản, bắt đầu bằng một vũ khí đặc biệt
}

/// <summary>
/// Danh mục nhân vật (một chỗ duy nhất). Chỉ cần thêm một dòng trong Build() để thêm nhân vật mới
/// rồi tăng Count. Menu chọn nhân vật, CharacterSkin, WeaponManager, LevelSystem đều đọc từ đây.
/// </summary>
public static class CharacterCatalog
{
    public class Info
    {
        public string artId;                   // tên file trong Assets/Resources/Sprites/Characters: <artId>_body / _head / _portrait
        public string name;
        public string hint;                    // 2 chữ khóa ngắn (chỉ hiện trong tooltip khi rê chuột)
        public string startWeaponName;         // tên vũ khí khởi đầu, hiện dưới chân dung
        public string basicAttackText;         // mô tả đòn đánh cơ bản (tooltip)
        // Căn chỉnh riêng cho hình nhân vật (chỉ nhân vật 3+ dùng bộ hình trong Resources)
        public Vector2 spriteOffset = Vector2.zero;
        public float spriteScale = 1f;
        public Vector2 headOffset = Vector2.zero;
        public Color tint = Color.white;       // màu phủ lên hình (nhân vật 3+ đang dùng chung hình Pháp Sư)
        public BasicAttackStyle basicAttack = BasicAttackStyle.Gun;

        public bool hasStartSpecial;
        public SpecialWeaponKind startSpecial;
        public bool hasSecondStart;            // vũ khí đặc biệt khởi đầu thứ hai
        public SpecialWeaponKind secondStart;
        public float bonusHp;                  // cộng vào máu tối đa

        public float bonusAspd;                // cộng vào fireRateMultiplier
        public float bonusDamage;              // cộng vào bonusDamage
        public float bonusArea;                // cộng vào areaMultiplier
        public float chestLuck;                // cộng vào tỉ lệ rương ra nhiều món
        public bool poisonSpecials;            // mọi đòn vũ khí đặc biệt đều tẩm độc
        public string passiveNote;             // mô tả nội tại, hiện trong menu / thư viện
    }

    private static Info[] all;

    public const int Count = 5;

    public static Info Get(int idx)
    {
        if (all == null) all = Build();
        return all[Mathf.Clamp(idx, 0, all.Length - 1)];
    }

    public static Info Selected => Get(PlayerProgressStore.SelectedCharacterIndex);

    /// <summary>Chỉ Pháp Sư Áo Xanh dùng chuỗi thẻ vũ khí súng/kiếm của LevelSystem.</summary>
    public static bool UsesStandardWeaponCards => Selected.basicAttack == BasicAttackStyle.Gun;

    private static Info[] Build()
    {
        return new[]
        {
            new Info
            {
                artId = "hero", name = "Pháp Sư Áo Xanh", hint = "Lửa • Thánh",
                basicAttack = BasicAttackStyle.Gun,
                startWeaponName = "Súng Cơ Bản", basicAttackText = "Bắn đạn tự động vào quái gần nhất",
                passiveNote = "Đặc trưng: Hỏa Ấn, Thánh Quang, Lửa Thanh Tẩy."
            },
            new Info
            {
                artId = "rogue", name = "Sát Thủ Bóng Đêm", hint = "Độc • Chảy máu",
                basicAttack = BasicAttackStyle.ShortSlash,
                startWeaponName = "Kiếm Chém", basicAttackText = "Chém tầm ngắn quanh người, thêm Đạn = thêm nhát chém",
                passiveNote = "Đặc trưng: Nhát Cắt Độc, Xuất Huyết, Dịch Hạch."
            },
            new Info
            {
                artId = "frost", name = "Pháp Sư Băng Giá", hint = "Băng • Làm chậm",
                basicAttack = BasicAttackStyle.None,
                hasStartSpecial = true, startSpecial = SpecialWeaponKind.FrostNova,
                hasSecondStart = true, secondStart = SpecialWeaponKind.OrbitShield,
                startWeaponName = "Băng Nổ + Khiên Xoay", basicAttackText = "Không có, chỉ dùng vũ khí đặc biệt",
                bonusArea = 0.10f, bonusHp = 60f,
                passiveNote = "+60 máu, +10% vùng ảnh hưởng. Đặc trưng: Hàn Khí, Vỡ Băng, Bão Tuyết."
            },
            new Info
            {
                artId = "lightning", name = "Thuật Sĩ Sấm Sét", hint = "Sét • Nhiễm điện",
                basicAttack = BasicAttackStyle.None,
                hasStartSpecial = true, startSpecial = SpecialWeaponKind.ChainLightning,
                startWeaponName = "Sét Lan", basicAttackText = "Không có, chỉ dùng vũ khí đặc biệt",
                bonusAspd = 0.10f,
                passiveNote = "+10% tốc độ ra đòn. Đặc trưng: Nhiễm Điện, Điện Giật, Dư Chấn."
            },
            new Info
            {
                artId = "poison", name = "Thầy Thuốc Độc", hint = "Độc • Lan bệnh",
                basicAttack = BasicAttackStyle.None,
                hasStartSpecial = true, startSpecial = SpecialWeaponKind.Shuriken,
                startWeaponName = "Phi Tiêu Nảy", basicAttackText = "Không có, chỉ dùng vũ khí đặc biệt",
                poisonSpecials = true,
                passiveNote = "Mọi vũ khí đặc biệt đều tẩm độc."
            }
        };
    }
}
