#if UNITY_EDITOR
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// Tạo font asset TextMeshPro (atlas tĩnh, đủ chữ tiếng Việt) cho bộ UIKit.
/// Tự chạy khi mở project nếu file chưa có; chạy lại bằng menu Tools > UIKit > Rebuild Font.
/// </summary>
[InitializeOnLoad]
public static class UIKitFontBuilder
{
    private const string Dir = "Assets/Resources/UIKit/Fonts/";
    // (file font nguồn, tên font asset). PixelTitle/PixelBody: font pixel có đủ dấu tiếng Việt.
    private static readonly string[,] Fonts =
    {
        { "PaytoneOne-Regular.ttf", "PaytoneOne SDF" },
        { "Tiny5-Regular.ttf", "PixelTitle SDF" },
        { "VT323-Regular.ttf", "PixelBody SDF" },
        // Font chính hiện tại: dấu tiếng Việt rõ ràng, dễ đọc ở mọi cỡ chữ
        { "Baloo2-ExtraBold.ttf", "GameTitle SDF" },
        { "BeVietnamPro-Bold.ttf", "GameBody SDF" },
    };
    public const string AssetPath = Dir + "PaytoneOne SDF.asset";

    static UIKitFontBuilder()
    {
        EditorApplication.delayCall += () =>
        {
            for (int i = 0; i < Fonts.GetLength(0); i++)
                if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Dir + Fonts[i, 1] + ".asset") == null)
                    Build(Fonts[i, 0], Fonts[i, 1]);
        };
    }

    [MenuItem("Tools/UIKit/Rebuild Font")]
    public static void Build()
    {
        for (int i = 0; i < Fonts.GetLength(0); i++)
            Build(Fonts[i, 0], Fonts[i, 1]);
    }

    private static void Build(string sourceFile, string assetName)
    {
        string SourcePath = Dir + sourceFile;
        string AssetPath = Dir + assetName + ".asset";
        Font src = AssetDatabase.LoadAssetAtPath<Font>(SourcePath);
        if (src == null)
        {
            Debug.LogWarning("[UIKit] Chưa có font nguồn: " + SourcePath);
            return;
        }

        TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(src, 64, 8, GlyphRenderMode.SDFAA, 2048, 2048,
            AtlasPopulationMode.Dynamic, false);
        if (fa == null)
        {
            Debug.LogWarning("[UIKit] Không tạo được font asset.");
            return;
        }

        fa.TryAddCharacters(CharacterSet(), out string missing);
        if (!string.IsNullOrEmpty(missing))
            Debug.Log("[UIKit] Font thiếu các ký tự: " + missing);
        fa.atlasPopulationMode = AtlasPopulationMode.Static;
        fa.name = assetName;

        AssetDatabase.DeleteAsset(AssetPath);
        AssetDatabase.CreateAsset(fa, AssetPath);

        Texture2D atlas = fa.atlasTexture;
        if (atlas != null)
        {
            atlas.name = assetName + " Atlas";
            AssetDatabase.AddObjectToAsset(atlas, fa);
        }
        if (fa.material != null)
        {
            fa.material.name = assetName + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
        }

        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(AssetPath);
        Debug.Log("[UIKit] Đã tạo font asset: " + AssetPath);
    }

    private static string CharacterSet()
    {
        StringBuilder sb = new StringBuilder();
        for (char c = (char)32; c < 127; c++) sb.Append(c);
        const string vn = "àáảãạăằắẳẵặâầấẩẫậèéẻẽẹêềếểễệìíỉĩịòóỏõọôồốổỗộơờớởỡợùúủũụưừứửữựỳýỷỹỵđ";
        sb.Append(vn);
        sb.Append(vn.ToUpperInvariant());
        sb.Append("•–—…×÷±°%‰€£¥©®™←→↑↓★☆♥✓✔✕✖·«»“”‘’");
        return sb.ToString();
    }
}
#endif
