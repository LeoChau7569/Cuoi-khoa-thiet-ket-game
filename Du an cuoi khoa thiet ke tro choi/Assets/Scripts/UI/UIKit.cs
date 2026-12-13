using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bộ UI kiểu cartoon (viền đậm, viền vàng, nền tím than) khớp với art nhân vật của game.
/// Sprite nằm ở Assets/Resources/UIKit, font ở Assets/Resources/UIKit/Fonts.
/// </summary>
public static class UIKit
{
    private const string Root = "UIKit/";

    private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
    private static TMP_FontAsset titleFont;
    private static TMP_FontAsset bodyFont;
    private static bool fontsTried;

    // Màu chủ đạo dùng chung
    public static readonly Color32 TextCream = new Color32(255, 246, 225, 255);
    public static readonly Color32 TextGold = new Color32(255, 214, 92, 255);
    public static readonly Color32 TextDarkBrown = new Color32(58, 30, 6, 255);
    public static readonly Color32 Outline = new Color32(27, 22, 48, 255);

    public static Sprite Get(string name)
    {
        if (cache.TryGetValue(name, out Sprite sp) && sp != null) return sp;
        sp = Resources.Load<Sprite>(Root + name);
        cache[name] = sp;
        return sp;
    }

    public static bool IsKitSprite(Sprite sp)
    {
        if (sp == null) return false;
        foreach (Sprite k in cache.Values)
            if (k == sp) return true;
        return false;
    }

    public static bool Available => Get("panel_main") != null;

    public static Sprite Button(PixelButtonStyle style, string state)
    {
        string key = style switch
        {
            PixelButtonStyle.GoldPrimary => "gold",
            PixelButtonStyle.EmeraldSuccess => "green",
            PixelButtonStyle.CrimsonDanger => "red",
            _ => "slate"
        };
        return Get($"btn_{key}_{state}");
    }

    public static TMP_FontAsset TitleFont { get { EnsureFonts(); return titleFont; } }
    public static TMP_FontAsset BodyFont { get { EnsureFonts(); return bodyFont; } }

    /// <summary>Font nội dung VT323 nhỏ hơn font thường ở cùng cỡ chữ: phóng to theo hệ số này.</summary>
    public static float BodySizeScale { get; private set; } = 1f;

    public static bool IsPixelFont(TMP_FontAsset f) => f != null && f.name.StartsWith("Pixel");

    public static bool IsKitFont(TMP_FontAsset f) => f != null && (f == titleFont || f == bodyFont);

    private static void EnsureFonts()
    {
        if (fontsTried) return;
        fontsTried = true;
        // Font asset atlas tĩnh, được tạo sẵn trong Editor (Tools > UIKit > Rebuild Font).
        // Không tạo font động lúc chạy: trên Unity 6.3 cách đó làm chữ hiện thành ký tự rác.
        // Ưu tiên font pixel (Tiny5 cho tiêu đề, VT323 cho nội dung); thiếu thì dùng PaytoneOne
        TMP_FontAsset paytone = Resources.Load<TMP_FontAsset>(Root + "Fonts/PaytoneOne SDF");
        // Font pixel cũ (Tiny5/VT323) vẽ dấu tiếng Việt bị chồng, khó đọc => ưu tiên Baloo 2 (tiêu đề) + Be Vietnam Pro (nội dung)
        titleFont = Resources.Load<TMP_FontAsset>(Root + "Fonts/GameTitle SDF")
                    ?? Resources.Load<TMP_FontAsset>(Root + "Fonts/PixelTitle SDF") ?? paytone;
        bodyFont = Resources.Load<TMP_FontAsset>(Root + "Fonts/GameBody SDF")
                   ?? Resources.Load<TMP_FontAsset>(Root + "Fonts/PixelBody SDF") ?? titleFont;
        if (titleFont == null)
            Debug.LogWarning("[UIKit] Chưa có font asset. Vào Tools > UIKit > Rebuild Font trong Editor.");
        if (bodyFont != null && bodyFont != titleFont && bodyFont.name.StartsWith("PixelBody")) BodySizeScale = 1.3f;
        Link(bodyFont, titleFont, paytone, TMP_Settings.defaultFontAsset);
        Link(titleFont, paytone, TMP_Settings.defaultFontAsset);
    }

    private static void Link(TMP_FontAsset fa, params TMP_FontAsset[] fallbacks)
    {
        if (fa == null) return;
        if (fa.fallbackFontAssetTable == null) fa.fallbackFontAssetTable = new List<TMP_FontAsset>();
        foreach (TMP_FontAsset f in fallbacks)
            if (f != null && f != fa && !fa.fallbackFontAssetTable.Contains(f))
                fa.fallbackFontAssetTable.Add(f);
    }

    /// <summary>Gán sprite 9-slice và tự co viền cho vừa kích thước ô.</summary>
    public static void ApplySliced(Image img, Sprite sp, Color? tint = null)
    {
        if (img == null || sp == null) return;
        img.sprite = sp;
        img.type = Image.Type.Sliced;
        img.fillCenter = true;
        img.color = tint ?? Color.white;
        AutoSliceScale.Attach(img);
    }

    /// <summary>
    /// Đổi font đúng cách: phải gán luôn material của font mới, nếu không text vẫn
    /// dùng texture atlas của font cũ và hiện ra ký tự rác.
    /// </summary>
    public static void SetFont(TMP_Text t, TMP_FontAsset fa)
    {
        if (t == null || fa == null) return;
        t.font = fa;
        if (fa.material != null) t.fontSharedMaterial = fa.material;
        // TMP còn giữ material riêng (instance) của font cũ nếu code trước đó đã đặt viền chữ;
        // lần đặt viền tiếp theo TMP sẽ gán lại instance cũ đó (atlas của font cũ => chữ rác).
        // Đọc fontMaterial ở đây để TMP tạo instance mới từ material của font mới.
        Material inst = t.fontMaterial;
        FixRendererTexture(t, inst);
    }

    /// <summary>
    /// TMP (khi đặt viền chữ) gọi CanvasRenderer.SetMaterial(mat, texture) => CanvasRenderer giữ
    /// "texture cứng" của font cũ, đổi font xong vẫn vẽ bằng atlas cũ. Gán lại cho đúng atlas mới.
    /// </summary>
    public static void FixRendererTexture(TMP_Text t, Material mat = null)
    {
        if (!(t is TextMeshProUGUI) || t.font == null) return;
        Texture atlas = t.font.atlasTexture;
        if (atlas == null) return;
        CanvasRenderer cr = t.canvasRenderer;
        if (cr == null) return;
        Material render = t.materialForRendering;
        if (render == null) render = mat != null ? mat : t.fontSharedMaterial;
        cr.materialCount = 1;
        cr.SetMaterial(render, atlas);
        cr.SetTexture(atlas);
    }

    /// <summary>Viền chữ đậm kiểu cartoon. An toàn khi text chưa active.</summary>
    public static void StyleText(TMP_Text t, float outline = 0.22f, Color32? outlineColor = null)
    {
        if (t == null) return;
        try
        {
            if (t.fontSharedMaterial == null) return;
            // Ghi thẳng vào material instance (không qua outlineWidth: TMP bỏ qua nếu giá trị cache trùng)
            Material m = t.fontMaterial;
            if (m == null || !m.HasProperty(ShaderUtilities.ID_OutlineWidth)) return;
            bool pixel = IsPixelFont(t.font);
            // Font pixel có nét mảnh: viền SDF dày sẽ "ăn" hết mặt chữ (chữ rỗng / tối).
            // Dùng viền mỏng + bóng đổ cứng kiểu game pixel.
            if (pixel) outline = Mathf.Min(outline, 0.08f);
            m.SetFloat(ShaderUtilities.ID_OutlineWidth, outline);
            m.SetColor(ShaderUtilities.ID_OutlineColor, (Color)(outlineColor ?? Outline));
            if (outline > 0f) m.EnableKeyword(ShaderUtilities.Keyword_Outline);
            Color tc = t.color;
            bool lightText = tc.r + tc.g + tc.b >= 1.0f;
            if (pixel && lightText && m.HasProperty(ShaderUtilities.ID_UnderlayColor))
            {
                m.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.07f, 0.05f, 0.13f, 0.9f));
                m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.55f);
                m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.55f);
                m.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.25f);
                m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
                m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            }
            t.UpdateMeshPadding();
            t.SetMaterialDirty();
            FixRendererTexture(t, m);
        }
        catch { }
    }
}

/// <summary>
/// Sprite được vẽ ở độ phân giải gấp đôi. Component này chỉnh pixelsPerUnitMultiplier
/// để viền 9-slice luôn vừa với kích thước thật của ô (nút thấp không bị méo).
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(Image))]
public class AutoSliceScale : MonoBehaviour
{
    public float baseMultiplier = 2f;
    private Image img;

    public static void Attach(Image img)
    {
        if (img == null) return;
        AutoSliceScale a = img.GetComponent<AutoSliceScale>();
        if (a == null) a = img.gameObject.AddComponent<AutoSliceScale>();
        a.img = img;
        a.Refresh();
    }

    private void OnEnable() => Refresh();
    private void OnRectTransformDimensionsChange() => Refresh();

    public void Refresh()
    {
        if (img == null) img = GetComponent<Image>();
        if (img == null || img.sprite == null || img.type != Image.Type.Sliced) return;

        Vector4 b = img.sprite.border; // x=L, y=B, z=R, w=T (pixel)
        Rect r = ((RectTransform)transform).rect;
        float mult = baseMultiplier;
        if (r.height > 1f && (b.y + b.w) > 0f) mult = Mathf.Max(mult, (b.y + b.w) / (r.height * 0.9f));
        if (r.width > 1f && (b.x + b.z) > 0f) mult = Mathf.Max(mult, (b.x + b.z) / (r.width * 0.9f));
        if (!Mathf.Approximately(img.pixelsPerUnitMultiplier, mult))
            img.pixelsPerUnitMultiplier = mult;
    }
}
