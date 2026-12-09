#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tạo sprite HÌNH KHỐI giữ chỗ (tròn, vuông, thoi, tam giác, sao, vòng, thanh, viên nang) trong Assets/Resources/Placeholders.
/// Game dùng chúng cho đạn của vũ khí đặc biệt, đạn Trùm, quái đặc biệt... Muốn thay bằng ảnh vẽ tay: ghi đè file PNG cùng tên
/// (giữ Pixels Per Unit = 64) hoặc kéo sprite mới vào ô 'Visual Sprite' của từng SpecialWeaponData.
/// Menu: Survivor2D > Sprite > Tạo sprite hình khối giữ chỗ.  Chạy lại không ghi đè file đã có.
/// </summary>
[InitializeOnLoad]
public static class PlaceholderSpriteBuilder
{
    public const string Dir = "Assets/Resources/Placeholders";

    static PlaceholderSpriteBuilder()
    {
        // Tự tạo lần đầu nếu thiếu, để game luôn có sprite giữ chỗ
        EditorApplication.delayCall += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && !File.Exists(Dir + "/ph_circle.png"))
                Generate();
        };
    }

    [MenuItem("Survivor2D/Sprite/Tạo sprite hình khối giữ chỗ")]
    public static void GenerateFromMenu()
    {
        int n = Generate();
        EditorUtility.DisplayDialog("Survivor2D", "Đã có " + n + " sprite giữ chỗ trong:\n" + Dir + "\n\nGhi đè PNG cùng tên bằng ảnh vẽ tay để thay (giữ Pixels Per Unit = 64).", "OK");
    }

    private delegate float Shape(float x, float y);   // x,y trong [-1,1]; trả về độ che phủ (>0 = bên trong)

    public static int Generate()
    {
        Directory.CreateDirectory(Dir);
        int count = 0;
        count += Make("ph_circle", 64, 64, (x, y) => 1f - Mathf.Sqrt(x * x + y * y));
        count += Make("ph_ring", 64, 64, (x, y) => { float d = Mathf.Sqrt(x * x + y * y); return Mathf.Min(1f - d, d - 0.78f); });
        count += Make("ph_square", 64, 64, (x, y) => 0.97f - Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)));
        count += Make("ph_diamond", 64, 64, (x, y) => 0.98f - (Mathf.Abs(x) + Mathf.Abs(y)));
        count += Make("ph_star", 64, 64, (x, y) => 1f - (Mathf.Pow(Mathf.Abs(x), 0.6667f) + Mathf.Pow(Mathf.Abs(y), 0.6667f)));
        // Tam giác chỉ về bên phải (hướng bay mặc định của đạn)
        count += Make("ph_triangle", 64, 64, (x, y) => Mathf.Min(x + 0.95f, 0.9f * (0.95f - x) / 1.9f - Mathf.Abs(y)));
        count += Make("ph_bar", 64, 16, (x, y) => Mathf.Min(0.97f - Mathf.Abs(x), 0.9f - Mathf.Abs(y)));
        count += Make("ph_capsule", 32, 64, (x, y) =>
        {
            float ay = Mathf.Abs(y) * 2f;           // 0..2 theo chiều cao
            float cy = Mathf.Max(0f, ay - 1f);      // phần nửa tròn ở 2 đầu (chiều cao = 2 * chiều rộng)
            return 1f - Mathf.Sqrt(x * x + cy * cy);
        });
        AssetDatabase.Refresh();
        return count;
    }

    private static int Make(string name, int w, int h, Shape shape)
    {
        string path = Dir + "/" + name + ".png";
        if (File.Exists(path)) return 1;

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color32[w * h];
        float soft = 2.5f / Mathf.Min(w, h);   // viền mềm ~1 pixel
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float nx = ((x + 0.5f) / w) * 2f - 1f;
                float ny = ((y + 0.5f) / h) * 2f - 1f;
                float a = Mathf.Clamp01(shape(nx, ny) / soft);
                px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(px);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsToUnits = 64f;
            imp.filterMode = FilterMode.Bilinear;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            imp.SetTextureSettings(settings);
            imp.SaveAndReimport();
        }
        return 1;
    }
}
#endif
