using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Hình của nhân vật: thân, đầu, chân dung. Đọc theo TÊN từ Assets/Resources/Sprites/Characters/
///   &lt;artId&gt;_body.png, &lt;artId&gt;_head.png, &lt;artId&gt;_portrait.png   (artId: hero, rogue, frost, lightning, poison)
/// Vẽ lại ảnh bằng cách ghi đè đúng file đó (giữ Pixels Per Unit và kiểu Sprite). Thiếu file thì dùng hình dự phòng.
/// </summary>
public static class CharacterArt
{
    private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    private static Sprite Load(string name)
    {
        if (cache.TryGetValue(name, out Sprite s)) return s;
        Sprite[] all = Resources.LoadAll<Sprite>("Sprites/Characters/" + name);   // ảnh cắt nhiều phần: lấy phần đầu
        s = all != null && all.Length > 0 ? all[0] : null;
        cache[name] = s;
        return s;
    }

    public static Sprite Body(int idx) => Load(CharacterCatalog.Get(idx).artId + "_body");
    public static Sprite Head(int idx) => Load(CharacterCatalog.Get(idx).artId + "_head");
    public static Sprite Portrait(int idx) => Load(CharacterCatalog.Get(idx).artId + "_portrait");

    /// <summary>Hình đạn / đòn của vũ khí khởi đầu, dùng dưới chân dung ở menu.</summary>
    public struct WeaponIcon
    {
        public Sprite sprite;
        public Color color;
        public Vector2 size;
        public float rotation;
    }

    public static WeaponIcon StartWeapon(int idx)
    {
        CharacterCatalog.Info ci = CharacterCatalog.Get(idx);
        WeaponIcon w = new WeaponIcon { color = Color.white, size = new Vector2(30f, 30f) };

        if (ci.basicAttack == BasicAttackStyle.Gun)
        {
            // đạn cơ bản của Súng Cơ Bản
            w.sprite = ArtLookup.Try("Projectiles", "bullet_basic");
            w.size = new Vector2(34f, 34f);
            if (w.sprite == null) { w.sprite = ArtLookup.Placeholder("ph_diamond"); w.color = new Color(1f, 0.85f, 0.35f); }
        }
        else if (ci.basicAttack == BasicAttackStyle.ShortSlash)
        {
            // icon thanh kiếm thật (trước đây tìm "slash_ellipse" không có nên rơi về chấm tròn đỏ)
            w.sprite = ArtLookup.Try("Weapons", "KiemChemNgan");
            w.size = new Vector2(34f, 34f);
            if (w.sprite == null)
            {
                w.sprite = ArtLookup.Try("Projectiles", "slash_ellipse") ?? ArtLookup.Placeholder("ph_circle") ?? SpecialFx.Circle;
                w.size = new Vector2(50f, 20f);
                w.rotation = 25f;
                w.color = new Color(1f, 0.3f, 0.4f, 0.95f);
            }
        }
        else if (ci.hasStartSpecial)
        {
            w.sprite = ArtLookup.Try("SpecialWeapons", ci.startSpecial + "_world")
                       ?? ArtLookup.Try("SpecialWeapons", ci.startSpecial.ToString())
                       ?? ArtLookup.Get("SpecialWeapons", "none", CardInfo.Special(ci.startSpecial).shape);
            switch (ci.startSpecial)
            {
                case SpecialWeaponKind.FrostNova: w.color = new Color(0.5f, 0.85f, 1f); break;
                case SpecialWeaponKind.ChainLightning: w.color = new Color(0.7f, 0.5f, 1f); break;
                default: w.color = new Color(0.85f, 0.85f, 0.9f); break;
            }
        }
        return w;
    }
}
