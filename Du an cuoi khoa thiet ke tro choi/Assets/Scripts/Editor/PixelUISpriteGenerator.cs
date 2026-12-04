using System.IO;
using UnityEngine;
using UnityEditor;

public static class PixelUISpriteGenerator
{
    private const string OutputFolder = "Assets/_Project/Art/UI";

    [MenuItem("Tools/Survivor2D/Generate 5 Pixel UI Sprites")]
    public static void GenerateAll5Sprites()
    {
        if (!AssetDatabase.IsValidFolder("Assets/_Project"))
            AssetDatabase.CreateFolder("Assets", "_Project");
        if (!AssetDatabase.IsValidFolder("Assets/_Project/Art"))
            AssetDatabase.CreateFolder("Assets/_Project", "Art");
        if (!AssetDatabase.IsValidFolder(OutputFolder))
            AssetDatabase.CreateFolder("Assets/_Project/Art", "UI");

        // 1. Panel Frame Sprite (Khung bảng tối viền vàng đồng cổ điển)
        CreateAndSave9SlicePng(
            "PanelFrame_Pixel.png",
            48, 48, 8,
            outline: new Color32(10, 12, 20, 255),
            outerHighlight: new Color32(236, 186, 62, 255),
            innerBevelLight: new Color32(82, 96, 134, 255),
            innerBevelDark: new Color32(22, 26, 44, 255),
            fillTop: new Color32(30, 36, 58, 248),
            fillBottom: new Color32(18, 22, 38, 248),
            hasCornerRivets: true
        );

        // 2. Gold Button Sprite (Nút chính PLAY / MUA / TRANG BỊ)
        CreateAndSave9SlicePng(
            "Btn_Gold_Pixel.png",
            48, 32, 6,
            outline: new Color32(24, 14, 4, 255),
            outerHighlight: new Color32(255, 232, 118, 255),
            innerBevelLight: new Color32(250, 198, 58, 255),
            innerBevelDark: new Color32(166, 102, 16, 255),
            fillTop: new Color32(238, 168, 36, 255),
            fillBottom: new Color32(204, 132, 20, 255),
            hasCornerRivets: false
        );

        // 3. Slate Button Sprite (Nút phụ SETTINGS / COLLECTION / TABS)
        CreateAndSave9SlicePng(
            "Btn_Slate_Pixel.png",
            48, 32, 6,
            outline: new Color32(12, 15, 24, 255),
            outerHighlight: new Color32(126, 144, 184, 255),
            innerBevelLight: new Color32(84, 98, 132, 255),
            innerBevelDark: new Color32(32, 38, 56, 255),
            fillTop: new Color32(58, 68, 96, 255),
            fillBottom: new Color32(42, 50, 74, 255),
            hasCornerRivets: false
        );

        // 4. Danger Button Sprite (Nút EXIT / RESET / HỦY)
        CreateAndSave9SlicePng(
            "Btn_Danger_Pixel.png",
            48, 32, 6,
            outline: new Color32(26, 8, 10, 255),
            outerHighlight: new Color32(255, 134, 138, 255),
            innerBevelLight: new Color32(232, 74, 82, 255),
            innerBevelDark: new Color32(132, 24, 32, 255),
            fillTop: new Color32(198, 44, 52, 255),
            fillBottom: new Color32(162, 30, 38, 255),
            hasCornerRivets: false
        );

        // 5. Emerald Button Sprite (Nút BACK / XÁC NHẬN / CHƠI LẠI)
        CreateAndSave9SlicePng(
            "Btn_Emerald_Pixel.png",
            48, 32, 6,
            outline: new Color32(8, 24, 16, 255),
            outerHighlight: new Color32(138, 246, 184, 255),
            innerBevelLight: new Color32(66, 208, 132, 255),
            innerBevelDark: new Color32(22, 114, 68, 255),
            fillTop: new Color32(42, 168, 102, 255),
            fillBottom: new Color32(30, 136, 80, 255),
            hasCornerRivets: false
        );

        AssetDatabase.Refresh();
        Debug.Log($"Đã tạo xong 5 ảnh Sprite Pixel Art tại thư mục: {OutputFolder}");
    }

    private static void CreateAndSave9SlicePng(
        string fileName,
        int w,
        int h,
        int border,
        Color32 outline,
        Color32 outerHighlight,
        Color32 innerBevelLight,
        Color32 innerBevelDark,
        Color32 fillTop,
        Color32 fillBottom,
        bool hasCornerRivets)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color32[] px = new Color32[w * h];
        Color32 clear = new Color32(0, 0, 0, 0);

        for (int y = 0; y < h; y++)
        {
            float vRatio = (float)y / (h - 1);
            Color32 bodyFill = Color32.Lerp(fillBottom, fillTop, vRatio);

            for (int x = 0; x < w; x++)
            {
                // Bo vát 2px ở 4 góc để tạo đúng dáng khung/nút Pixel Art
                int distLeft = x;
                int distRight = w - 1 - x;
                int distBottom = y;
                int distTop = h - 1 - y;
                int cornerDist = Mathf.Min(distLeft, distRight) + Mathf.Min(distBottom, distTop);

                if (cornerDist < 2)
                {
                    px[y * w + x] = clear;
                    continue;
                }

                if (cornerDist == 2 || distLeft == 0 || distRight == 0 || distTop == 0 || distBottom == 0)
                {
                    px[y * w + x] = outline;
                    continue;
                }

                // Viền sáng trên & trái, viền tối dưới & phải (hiệu ứng nút nổi 3D 16-bit)
                if (distTop == 1 || distLeft == 1)
                {
                    px[y * w + x] = outerHighlight;
                }
                else if (distBottom == 1 || distRight == 1 || distBottom == 2)
                {
                    px[y * w + x] = innerBevelDark;
                }
                else if (distTop == 2 || distLeft == 2)
                {
                    px[y * w + x] = innerBevelLight;
                }
                else
                {
                    // Hiệu ứng dải pixel xen kẽ nhẹ ở nửa trên cho nút thêm sắc nét
                    if (y == h / 2 && x % 2 == 0)
                        px[y * w + x] = Color32.Lerp(bodyFill, innerBevelLight, 0.22f);
                    else
                        px[y * w + x] = bodyFill;
                }
            }
        }

        // Thêm 4 đinh tán góc cho Panel Frame
        if (hasCornerRivets)
        {
            SetPixelSafe(px, w, h, 4, 4, outerHighlight);
            SetPixelSafe(px, w, h, w - 5, 4, outerHighlight);
            SetPixelSafe(px, w, h, 4, h - 5, outerHighlight);
            SetPixelSafe(px, w, h, w - 5, h - 5, outerHighlight);
        }

        tex.SetPixels32(px);
        tex.Apply();

        string assetPath = $"{OutputFolder}/{fileName}";
        File.WriteAllBytes(assetPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spritePixelsPerUnit = 16f;
            importer.spriteBorder = new Vector4(border, border, border, border);
            importer.SaveAndReimport();
        }
    }

    private static void SetPixelSafe(Color32[] px, int w, int h, int x, int y, Color32 col)
    {
        if (x >= 0 && x < w && y >= 0 && y < h)
            px[y * w + x] = col;
    }
}