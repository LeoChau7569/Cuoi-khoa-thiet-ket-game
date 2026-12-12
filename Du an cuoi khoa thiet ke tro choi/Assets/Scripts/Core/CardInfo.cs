using System.Collections.Generic;

/// <summary>
/// Tên + mô tả NGẮN (không nêu chỉ số) + hình khối giữ chỗ cho mọi thẻ nâng cấp khi lên cấp.
/// Ảnh vẽ tay: thả vào Assets/Resources/Sprites/Cards/&lt;id&gt;.png (hoặc nhóm khác, xem file Excel đặt tên sprite).
/// </summary>
public static class CardInfo
{
    public struct Info
    {
        public string name;
        public string desc;
        public string shape;
        public Info(string n, string d, string s) { name = n; desc = d; shape = s; }
    }

    // id thẻ chỉ số / đặc trưng / cơ bản  ->  thông tin hiển thị. Nhóm sprite: "Cards" hoặc "Signature".
    private static readonly Dictionary<string, Info> cards = new Dictionary<string, Info>
    {
        // Cơ bản
        { "basic_damage",   new Info("Thêm Sức Mạnh", "Đạn trúng đau hơn hẳn.", "ph_triangle") },
        { "basic_firerate", new Info("Bắn Nhanh", "Bắn nhanh hơn, xả đạn liên tục.", "ph_bar") },
        { "basic_heal",     new Info("Băng Cứu Thương", "Băng bó vết thương, lấy lại ít máu.", "ph_circle") },

        // Đánh đổi
        { "heavy",     new Info("Đạn Nặng", "Mỗi phát đạn nặng tay hơn, nhưng bắn chậm lại.", "ph_square") },
        { "overclock", new Info("Siêu Xung", "Xả đạn như mưa, đổi lại mỗi viên yếu đi.", "ph_bar") },
        { "barrage",   new Info("Loạt Đạn", "Bắn thêm một tia nữa, mỗi tia nhẹ hơn.", "ph_triangle") },
        { "pierce",    new Info("Đạn Xuyên", "Đạn xuyên cả hàng quái, nhưng bắn chậm hơn.", "ph_diamond") },
        { "glass",     new Info("Pháo Thủy Tinh", "Mạnh khủng khiếp, nhưng chỉ cần dính đòn là đau.", "ph_diamond") },

        // Chỉ số
        { "lucky",    new Info("May Mắn", "Dễ tung ra đòn chí mạng hơn.", "ph_star") },
        { "deadly",   new Info("Đòn Hiểm", "Đòn chí mạng đau thấu xương.", "ph_star") },
        { "reach",    new Info("Lan Tỏa", "Vòng lửa, vòng băng, vụ nổ... đều rộng ra.", "ph_ring") },
        { "slot",     new Info("Mở Rộng", "Thêm một chỗ trống cho vũ khí đặc biệt.", "ph_square") },
        { "vitality", new Info("Sinh Lực", "Máu tối đa nhiều hơn, trâu bò hơn.", "ph_circle") },
        { "regen",    new Info("Hồi Phục", "Máu tự hồi dần theo thời gian.", "ph_circle") },
        { "armor",    new Info("Giáp Sắt", "Ăn đòn đỡ đau hơn.", "ph_square") },
        { "magnet",   new Info("Nam Châm", "Kéo ngọc kinh nghiệm từ xa về phía bạn.", "ph_ring") },
        { "wind",     new Info("Gió Cuốn", "Chân nhanh hơn, dễ lách qua bầy quái.", "ph_triangle") },

        // Nguyên tố
        { "pyro",       new Info("Hỏa Thuật", "Lửa cháy lâu và rát hơn.", "ph_triangle") },
        { "deepfreeze", new Info("Băng Giá Sâu", "Quái bị băng chậm hẳn đi, và lâu hơn.", "ph_diamond") },
        { "static",     new Info("Tĩnh Điện", "Quái bị điện giật sẽ chịu thêm sát thương.", "ph_star") },

        // Đặc trưng (nhân vật)
        { "sig_brand",  new Info("Hỏa Ấn", "Đòn của bạn để lại dấu lửa cháy âm ỉ trên quái.", "ph_triangle") },
        { "sig_smite",  new Info("Thánh Quang", "Thỉnh thoảng một tia sét thánh bổ xuống đầu quái.", "ph_star") },
        { "sig_pyre",   new Info("Lửa Thanh Tẩy", "Quái đang cháy mà chết thì nổ ra lửa thánh.", "ph_ring") },
        { "sig_venom",  new Info("Nhát Cắt Độc", "Đạn tẩm độc, trúng càng nhiều độc càng ngấm.", "ph_diamond") },
        { "sig_bleed",  new Info("Xuất Huyết", "Quái bị thương sẽ chảy máu dần cho tới khi gục.", "ph_circle") },
        { "sig_plague", new Info("Dịch Hạch", "Quái chết vì độc hay chảy máu sẽ lây bệnh sang con bên cạnh.", "ph_ring") },
        { "sig_frostbite",  new Info("Hàn Khí", "Đòn nào trúng cũng làm quái chậm lại, kể cả vũ khí không phải băng.", "ph_diamond") },
        { "sig_shatter",    new Info("Vỡ Băng", "Quái đang bị chậm mà chết thì vỡ ra mảnh băng, đau và làm chậm đám xung quanh.", "ph_star") },
        { "sig_blizzard",   new Info("Bão Tuyết", "Thỉnh thoảng một cơn bão nổi quanh người, làm chậm và cắt máu cả đám quái.", "ph_ring") },
        { "sig_static",     new Info("Nhiễm Điện", "Đòn nào trúng cũng làm quái nhiễm điện, nhận thêm sát thương.", "ph_triangle") },
        { "sig_arc",        new Info("Điện Giật", "Đánh trúng quái nhiễm điện thì có dịp phóng một tia sét sang con gần nhất.", "ph_star") },
        { "sig_aftershock", new Info("Dư Chấn", "Quái nhiễm điện mà chết thì sét giật tiếp ra mấy con bên cạnh.", "ph_ring") },
    };

    private static readonly Dictionary<SpecialWeaponKind, Info> specials = new Dictionary<SpecialWeaponKind, Info>
    {
        { SpecialWeaponKind.OrbitShield,    new Info("", "Khiên xoay quanh người, húc văng quái lại gần.", "ph_circle") },
        { SpecialWeaponKind.Boomerang,      new Info("", "Ném lưỡi đi rồi thu về, chém mọi thứ trên đường.", "ph_diamond") },
        { SpecialWeaponKind.ChainLightning, new Info("", "Tia sét nảy từ con này sang con khác.", "ph_star") },
        { SpecialWeaponKind.DamageAura,     new Info("", "Vòng lửa quanh người, quái đứng gần là bị thiêu.", "ph_ring") },
        { SpecialWeaponKind.Meteor,         new Info("", "Thiên thạch rơi thẳng xuống đầu đám quái.", "ph_circle") },
        { SpecialWeaponKind.FrostNova,      new Info("", "Vòng băng nổ ra, làm chậm quái xung quanh.", "ph_ring") },
        { SpecialWeaponKind.Shuriken,       new Info("", "Phi tiêu bật qua bật lại giữa các con quái.", "ph_star") },
        { SpecialWeaponKind.Mine,           new Info("", "Thả mìn dưới chân, quái bước tới là nổ.", "ph_square") },
        { SpecialWeaponKind.Lance,          new Info("", "Phóng cây giáo xuyên một đường dài.", "ph_bar") },
        { SpecialWeaponKind.FireTrail,      new Info("", "Chạy tới đâu, lửa cháy theo tới đó.", "ph_triangle") },
        { SpecialWeaponKind.Slash,          new Info("", "Vung kiếm chém một nhát vào con quái gần nhất.", "ph_diamond") },
    };

    public static bool TryCard(string id, out Info info) => cards.TryGetValue(id ?? "", out info);

    public static Info Special(SpecialWeaponKind kind)
    {
        Info i;
        return specials.TryGetValue(kind, out i) ? i : new Info("", "Một món vũ khí đặc biệt mới.", "ph_circle");
    }

    public static string PassiveDesc(UpgradeType t)
    {
        switch (t)
        {
            case UpgradeType.DamageUp: return "Đạn trúng đau hơn.";
            case UpgradeType.FireRateUp: return "Bắn nhanh hơn.";
            case UpgradeType.MoveSpeedUp: return "Chạy nhanh hơn.";
        }
        return "Một thứ nội tại giúp bạn trụ lâu hơn.";
    }

    // ───── Danh sách đầy đủ dùng để xuất file Excel đặt tên sprite ─────
    public static IEnumerable<KeyValuePair<string, Info>> AllCards() => cards;
    public static IEnumerable<KeyValuePair<SpecialWeaponKind, Info>> AllSpecials() => specials;
}
