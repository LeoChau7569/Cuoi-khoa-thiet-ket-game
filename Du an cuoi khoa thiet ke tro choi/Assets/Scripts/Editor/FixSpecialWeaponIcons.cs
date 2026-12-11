using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class FixSpecialWeaponIcons
{
    private const string SpecialDir = "Assets/Resources/Sprites/SpecialWeapons";
    private const string CardsDir = "Assets/Resources/Sprites/Cards";
    private const string SigDir = "Assets/Resources/Sprites/Signature";

    [MenuItem("Tools/Fix Tất Cả Icon Pixel Art (Special + Cơ Bản + Đặc Trưng)")]
    public static void GenerateAll()
    {
        Directory.CreateDirectory(SpecialDir);
        Directory.CreateDirectory(CardsDir);
        Directory.CreateDirectory(SigDir);

        var paths = new List<string>();

        // 1. Vũ khí đặc biệt (cả icon + _world)
        SaveSpecial("OrbitShield", DrawShield(), paths);
        SaveSpecial("FrostNova", DrawFrostNova(), paths);
        SaveSpecial("ChainLightning", DrawLightning(), paths);
        SaveSpecial("Meteor", DrawMeteor(), paths);
        SaveSpecial("FireTrail", DrawFire(), paths);
        SaveSpecial("DamageAura", DrawAura(), paths);

        // 2. 3 thẻ CƠ BẢN (Cards/)
        SaveOne(CardsDir, "basic_damage", DrawBasicDamage(), paths);
        SaveOne(CardsDir, "basic_firerate", DrawBasicFireRate(), paths);
        SaveOne(CardsDir, "basic_heal", DrawBasicHeal(), paths);

        // 3. 12 thẻ ĐẶC TRƯNG (lưu cả Signature/ lẫn Cards/ để chắc chắn ArtLookup bắt được)
        SaveSig("sig_brand", DrawFire(), paths);
        SaveSig("sig_smite", DrawMeteor(), paths);
        SaveSig("sig_pyre", DrawFire(), paths);

        SaveSig("sig_venom", DrawDrop(new Color(0.20f, 0.85f, 0.25f), new Color(0.65f, 1f, 0.55f)), paths);
        SaveSig("sig_bleed", DrawDrop(new Color(0.85f, 0.12f, 0.15f), new Color(1f, 0.50f, 0.50f)), paths);
        SaveSig("sig_plague", DrawDrop(new Color(0.55f, 0.20f, 0.85f), new Color(0.80f, 0.55f, 1f)), paths);

        SaveSig("sig_frostbite", DrawFrostNova(), paths);
        SaveSig("sig_shatter", DrawIceShatter(), paths);
        SaveSig("sig_blizzard", DrawBlizzard(), paths);

        SaveSig("sig_static", DrawLightning(), paths);
        SaveSig("sig_arc", DrawLightning(), paths);
        SaveSig("sig_aftershock", DrawAura(), paths);

        AssetDatabase.Refresh();
        foreach (string p in paths) ConfigureSprite(p);

        Debug.Log($"[FixSpecialWeaponIcons] Hoàn tất! Đã tạo & cấu hình {paths.Count} sprite pixel art.");
    }

    private static void SaveSpecial(string name, Texture2D tex, List<string> paths)
    {
        byte[] png = tex.EncodeToPNG();
        string p1 = $"{SpecialDir}/{name}.png";
        string p2 = $"{SpecialDir}/{name}_world.png";
        File.WriteAllBytes(p1, png);
        File.WriteAllBytes(p2, png);
        paths.Add(p1);
        paths.Add(p2);
        Object.DestroyImmediate(tex);
    }

    private static void SaveSig(string name, Texture2D tex, List<string> paths)
    {
        byte[] png = tex.EncodeToPNG();
        string p1 = $"{SigDir}/{name}.png";
        string p2 = $"{CardsDir}/{name}.png";
        File.WriteAllBytes(p1, png);
        File.WriteAllBytes(p2, png);
        paths.Add(p1);
        paths.Add(p2);
        Object.DestroyImmediate(tex);
    }

    private static void SaveOne(string dir, string name, Texture2D tex, List<string> paths)
    {
        string p = $"{dir}/{name}.png";
        File.WriteAllBytes(p, tex.EncodeToPNG());
        paths.Add(p);
        Object.DestroyImmediate(tex);
    }

    private static void ConfigureSprite(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.spritePixelsPerUnit = 32;
        imp.SaveAndReimport();
    }

    private static Texture2D NewTex()
    {
        var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        tex.SetPixels32(new Color32[32 * 32]);
        return tex;
    }

    private static void Dot(Texture2D t, int x, int y, Color c, int r = 0)
    {
        for (int dx = -r; dx <= r; dx++)
            for (int dy = -r; dy <= r; dy++)
            {
                int px = x + dx, py = y + dy;
                if (px >= 0 && px < 32 && py >= 0 && py < 32 && dx * dx + dy * dy <= r * r + 1)
                    t.SetPixel(px, py, c);
            }
    }

    private static void Line(Texture2D t, int x0, int y0, int x1, int y1, Color c, int r = 0)
    {
        int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
        for (int i = 0; i <= steps; i++)
        {
            float f = steps == 0 ? 0 : (float)i / steps;
            Dot(t, Mathf.RoundToInt(Mathf.Lerp(x0, x1, f)), Mathf.RoundToInt(Mathf.Lerp(y0, y1, f)), c, r);
        }
    }

    // Khiên Xoay: Khiên xanh viền vàng
    private static Texture2D DrawShield()
    {
        var t = NewTex();
        Color gold = new Color(1f, 0.82f, 0.22f);
        Color blue = new Color(0.18f, 0.55f, 0.95f);
        Color light = new Color(0.65f, 0.90f, 1f);

        for (int y = 5; y <= 26; y++)
        {
            int halfW = y >= 14 ? 9 : Mathf.RoundToInt(Mathf.Lerp(1, 9, (y - 5) / 9f));
            for (int x = 16 - halfW; x <= 16 + halfW; x++)
            {
                bool border = (y == 26 || y == 25 || x <= 16 - halfW + 1 || x >= 16 + halfW - 1 || y <= 7);
                t.SetPixel(x, y, border ? gold : blue);
            }
        }
        Line(t, 16, 9, 16, 23, light, 0);
        Line(t, 11, 18, 21, 18, light, 0);
        t.Apply();
        return t;
    }

    // Cơ bản 1: Thêm Sức Mạnh (Mũi tên đỏ đi lên)
    private static Texture2D DrawBasicDamage()
    {
        var t = NewTex();
        Color dark = new Color(0.65f, 0.10f, 0.10f);
        Color red = new Color(1f, 0.28f, 0.20f);
        Color yellow = new Color(1f, 0.85f, 0.30f);

        Line(t, 16, 6, 16, 24, dark, 3);
        Line(t, 7, 17, 16, 26, dark, 2);
        Line(t, 25, 17, 16, 26, dark, 2);

        Line(t, 16, 7, 16, 23, red, 2);
        Line(t, 9, 17, 16, 24, red, 1);
        Line(t, 23, 17, 16, 24, red, 1);
        Line(t, 16, 10, 16, 22, yellow, 0);
        t.Apply();
        return t;
    }

    // Cơ bản 2: Bắn Nhanh (3 tia đạn vàng bay song song)
    private static Texture2D DrawBasicFireRate()
    {
        var t = NewTex();
        Color orange = new Color(1f, 0.55f, 0.10f);
        Color yellow = new Color(1f, 0.92f, 0.35f);

        int[] ys = { 9, 16, 23 };
        int[] xs = { 7, 11, 7 };
        for (int i = 0; i < 3; i++)
        {
            Line(t, xs[i], ys[i], xs[i] + 15, ys[i], orange, 2);
            Line(t, xs[i] + 3, ys[i], xs[i] + 15, ys[i], yellow, 1);
            Dot(t, xs[i] + 16, ys[i], Color.white, 1);
        }
        t.Apply();
        return t;
    }

    // Cơ bản 3: Băng Cứu Thương (Chữ thập đỏ nền trắng)
    private static Texture2D DrawBasicHeal()
    {
        var t = NewTex();
        Color border = new Color(0.85f, 0.88f, 0.92f);
        Color red = new Color(0.95f, 0.18f, 0.22f);

        Dot(t, 16, 16, border, 11);
        Line(t, 16, 8, 16, 24, red, 2);
        Line(t, 8, 16, 24, 16, red, 2);
        t.Apply();
        return t;
    }

    // Vỡ Băng: 3 mảnh băng vỡ sắc cạnh
    private static Texture2D DrawIceShatter()
    {
        var t = NewTex();
        Color blue = new Color(0.20f, 0.65f, 1f);
        Color cyan = new Color(0.70f, 0.95f, 1f);
        Line(t, 7, 10, 14, 24, blue, 2);
        Line(t, 9, 12, 14, 22, cyan, 1);
        Line(t, 16, 7, 25, 19, blue, 2);
        Line(t, 18, 9, 23, 17, cyan, 1);
        Line(t, 18, 22, 26, 27, cyan, 1);
        t.Apply();
        return t;
    }

    // Bão Tuyết: Lốc xoáy xanh trắng
    private static Texture2D DrawBlizzard()
    {
        var t = NewTex();
        Color blue = new Color(0.25f, 0.72f, 1f);
        Color white = Color.white;
        for (int a = 0; a < 360; a += 10)
        {
            float rad = a * Mathf.Deg2Rad;
            float r = 4f + (a / 360f) * 9f;
            int x = Mathf.RoundToInt(16 + Mathf.Cos(rad) * r);
            int y = Mathf.RoundToInt(16 + Mathf.Sin(rad) * r);
            Dot(t, x, y, a % 20 == 0 ? white : blue, 1);
        }
        t.Apply();
        return t;
    }

    // Giọt Độc / Máu / Dịch Hạch
    private static Texture2D DrawDrop(Color main, Color highlight)
    {
        var t = NewTex();
        Dot(t, 16, 12, main, 7);
        Line(t, 16, 12, 16, 26, main, 2);
        Line(t, 11, 14, 16, 26, main, 1);
        Line(t, 21, 14, 16, 26, main, 1);
        Dot(t, 13, 13, highlight, 2);
        t.Apply();
        return t;
    }

    private static Texture2D DrawFrostNova()
    {
        var t = NewTex();
        Color dark = new Color(0.10f, 0.35f, 0.70f), cyan = new Color(0.35f, 0.88f, 1f);
        Line(t, 16, 4, 16, 28, dark, 2); Line(t, 4, 16, 28, 16, dark, 2);
        Line(t, 7, 7, 25, 25, dark, 1); Line(t, 7, 25, 25, 7, dark, 1);
        Line(t, 16, 5, 16, 27, cyan, 1); Line(t, 5, 16, 27, 16, cyan, 1);
        Dot(t, 16, 16, Color.white, 3);
        t.Apply();
        return t;
    }

    private static Texture2D DrawLightning()
    {
        var t = NewTex();
        Color glow = new Color(0.25f, 0.75f, 1f), yellow = new Color(1f, 0.90f, 0.15f);
        Line(t, 20, 28, 11, 16, glow, 2); Line(t, 11, 16, 21, 16, glow, 2); Line(t, 21, 16, 12, 4, glow, 2);
        Line(t, 20, 27, 12, 16, yellow, 1); Line(t, 12, 16, 20, 16, yellow, 1); Line(t, 20, 16, 13, 5, yellow, 1);
        t.Apply();
        return t;
    }

    private static Texture2D DrawMeteor()
    {
        var t = NewTex();
        Color red = new Color(0.95f, 0.22f, 0.10f), orange = new Color(1f, 0.58f, 0.10f), rock = new Color(0.32f, 0.22f, 0.20f);
        Line(t, 27, 27, 13, 13, red, 3); Line(t, 25, 25, 12, 12, orange, 2);
        Dot(t, 11, 11, red, 7); Dot(t, 11, 11, orange, 5); Dot(t, 10, 10, rock, 4);
        t.Apply();
        return t;
    }

    private static Texture2D DrawFire()
    {
        var t = NewTex();
        Color red = new Color(0.90f, 0.18f, 0.08f), orange = new Color(1f, 0.55f, 0.10f), yellow = new Color(1f, 0.92f, 0.30f);
        Dot(t, 16, 11, red, 8); Line(t, 16, 11, 16, 27, red, 3);
        Dot(t, 16, 11, orange, 5); Line(t, 16, 11, 16, 23, orange, 2);
        Dot(t, 16, 10, yellow, 3);
        t.Apply();
        return t;
    }

    private static Texture2D DrawAura()
    {
        var t = NewTex();
        Color outer = new Color(0.65f, 0.25f, 0.95f), inner = new Color(0.95f, 0.75f, 1f);
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f));
                if (d >= 9.5f && d <= 13.5f) t.SetPixel(x, y, outer);
                if (d >= 10.8f && d <= 12.2f) t.SetPixel(x, y, inner);
            }
        Dot(t, 16, 16, inner, 2);
        t.Apply();
        return t;
    }
}
