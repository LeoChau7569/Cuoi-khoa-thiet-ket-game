#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menu: Survivor2D > Settings > Export Theme Sprites To Assets
/// Xuất toàn bộ sprite pixel mà PixelArtUITheme đang vẽ bằng code ra file PNG THẬT trong project
/// (kèm viền 9-slice), để bạn gán, thay hoặc vẽ lại bằng ảnh của riêng mình.
/// </summary>
public static class PixelThemeSpriteExporter
{
    public const string Folder = "Assets/_Project/Art/UI/Theme";

    public static Sprite Get(string spriteName)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(Folder + "/" + spriteName + ".png");
    }

    /// <summary>Chỉ xuất nếu chưa có (builder gọi hàm này trước khi dựng scene).</summary>
    public static void EnsureExported()
    {
        if (Get("Panel_Gold") == null || Get("Btn_Gold_Normal") == null)
            ExportAll();
    }

    [MenuItem("Survivor2D/Settings/Export Theme Sprites To Assets")]
    public static void ExportAll()
    {
        EnsureFolder("Assets/_Project");
        EnsureFolder("Assets/_Project/Art");
        EnsureFolder("Assets/_Project/Art/UI");
        EnsureFolder(Folder);

        Save(PixelArtUITheme.PanelStoneGoldSprite, "Panel_Gold");
        Save(PixelArtUITheme.SubPanelSlateSprite, "Panel_Slate");
        Save(PixelArtUITheme.SliderTrackSprite, "Slider_Track");
        Save(PixelArtUITheme.SliderFillSprite, "Slider_Fill");
        Save(PixelArtUITheme.SliderKnobSprite, "Slider_Knob");
        Save(PixelArtUITheme.SpeakerOnSprite, "Icon_SpeakerOn");
        Save(PixelArtUITheme.SpeakerMutedSprite, "Icon_SpeakerMuted");
        Save(PixelArtUITheme.CloseCrossSprite, "Icon_Close");

        // Bộ nút 4 kiểu (màu lấy đúng từ PixelArtUITheme.ApplyPixelButton)
        SaveButtonSet("Gold",
            new Color32(224, 154, 28, 255), new Color32(255, 224, 110, 255), new Color32(132, 76, 12, 255),
            new Color32(248, 180, 46, 255), new Color32(176, 112, 18, 255));
        SaveButtonSet("Emerald",
            new Color32(38, 158, 82, 255), new Color32(114, 232, 152, 255), new Color32(18, 88, 44, 255),
            new Color32(52, 184, 98, 255), new Color32(26, 118, 60, 255));
        SaveButtonSet("Crimson",
            new Color32(178, 46, 54, 255), new Color32(244, 118, 124, 255), new Color32(98, 20, 26, 255),
            new Color32(206, 62, 70, 255), new Color32(134, 30, 36, 255));
        SaveButtonSet("Slate",
            new Color32(46, 58, 86, 255), new Color32(106, 128, 174, 255), new Color32(22, 28, 44, 255),
            new Color32(64, 80, 116, 255), new Color32(32, 40, 62, 255));

        Save(PixelArtUITheme.CreateBevelBoxSprite(16, 4,
            new Color32(42, 46, 56, 220), new Color32(68, 74, 88, 220),
            new Color32(42, 46, 56, 220), new Color32(24, 26, 32, 220)), "Btn_Disabled");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Survivor2D] Đã xuất sprite giao diện ra " + Folder);
    }

    private static void SaveButtonSet(string style, Color32 baseCol, Color32 topLight, Color32 bottomShadow,
        Color32 hoverCol, Color32 pressCol)
    {
        Save(PixelArtUITheme.CreateBevelBoxSprite(16, 4, baseCol, topLight, baseCol, bottomShadow), "Btn_" + style + "_Normal");
        Save(PixelArtUITheme.CreateBevelBoxSprite(16, 4, hoverCol, Color.white, hoverCol, bottomShadow), "Btn_" + style + "_Hover");
        Save(PixelArtUITheme.CreateBevelBoxSprite(16, 4, pressCol, bottomShadow, pressCol, topLight), "Btn_" + style + "_Pressed");
    }

    private static void Save(Sprite sp, string spriteName)
    {
        if (sp == null || sp.texture == null)
        {
            Debug.LogWarning("[Survivor2D] Không lấy được sprite: " + spriteName);
            return;
        }

        string path = Folder + "/" + spriteName + ".png";
        string fullPath = Path.Combine(Directory.GetCurrentDirectory(), path);
        File.WriteAllBytes(fullPath, sp.texture.EncodeToPNG());
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;

        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = sp.pixelsPerUnit;
        imp.spriteBorder = sp.border;
        imp.filterMode = sp.texture.filterMode;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
#endif
