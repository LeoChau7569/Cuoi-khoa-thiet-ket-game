using UnityEngine;

/// <summary>
/// Tra sprite theo TÊN QUY ƯỚC để bạn chỉ cần thả ảnh vẽ tay vào đúng thư mục, game tự dùng:
///   Assets/Resources/Sprites/&lt;Nhóm&gt;/&lt;id&gt;.png
/// Chưa có ảnh -> dùng hình khối giữ chỗ trong Assets/Resources/Placeholders (ph_circle, ph_star...).
/// Danh sách đầy đủ tên file cần vẽ nằm trong file Excel "Sprite_Naming_Sheet.xlsx".
///
/// Nhóm hiện có: Weapons, Passives, Cards, Signature, SpecialWeapons, ChestWeapons, Arcana, Enemies, Projectiles, Rarity.
/// Lưu ý: ảnh nhập vào Unity phải để Texture Type = Sprite (2D and UI).
/// </summary>
public static class ArtLookup
{
    public static Sprite Try(string group, string id)
    {
        if (string.IsNullOrEmpty(group) || string.IsNullOrEmpty(id)) return null;
        return Resources.Load<Sprite>("Sprites/" + group + "/" + id);
    }

    public static Sprite Placeholder(string shape)
    {
        if (string.IsNullOrEmpty(shape)) return null;
        return Resources.Load<Sprite>("Placeholders/" + shape);
    }

    /// <summary>Ảnh vẽ tay nếu có, không thì hình khối giữ chỗ, cuối cùng là hình tròn tự sinh.</summary>
    public static Sprite Get(string group, string id, string placeholderShape)
    {
        Sprite s = Try(group, id);
        if (s != null) return s;
        s = Placeholder(placeholderShape);
        return s != null ? s : SpecialFx.Circle;
    }
}
