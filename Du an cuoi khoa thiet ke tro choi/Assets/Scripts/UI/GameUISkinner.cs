using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Tự áp bộ UI mới cho MỌI giao diện trong game (kể cả UI dựng bằng code lúc chạy):
///  - Đổi font mặc định sang font tiêu đề / font nội dung có hỗ trợ tiếng Việt.
///  - Bo góc các ô màu phẳng (Image không có sprite) cho đồng bộ phong cách cartoon.
/// Không cần gắn vào scene: tự khởi tạo khi game chạy.
/// </summary>
public class GameUISkinner : MonoBehaviour
{
    private const float SweepInterval = 0.25f;
    private const float TitleSizeThreshold = 19f;

    private static GameUISkinner instance;
    private readonly HashSet<int> done = new HashSet<int>();
    private float timer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (instance != null || !UIKit.Available) return;
        GameObject go = new GameObject("[GameUISkinner]");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GameUISkinner>();
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        done.RemoveWhere(_ => true);
        timer = 0f;
    }

    private void Start() => Sweep();

    private void LateUpdate()
    {
        timer -= Time.unscaledDeltaTime;
        if (timer > 0f) return;
        timer = SweepInterval;
        Sweep();
    }

    private void Sweep()
    {
        TMP_FontAsset title = UIKit.TitleFont;
        TMP_FontAsset body = UIKit.BodyFont;
        if (title != null || body != null)
        {
            foreach (TMP_Text t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t == null) continue;
                if (!done.Add(t.GetInstanceID()))
                {
                    // Code cũ có thể đặt lại viền chữ sau khi đã đổi font => kiểm tra texture còn đúng không
                    if (UIKit.IsKitFont(t.font) && t.canvasRenderer != null)
                    {
                        Material crm = t.canvasRenderer.materialCount > 0 ? t.canvasRenderer.GetMaterial() : null;
                        Texture want = t.font.atlasTexture;
                        if (crm != null && crm.HasProperty(ShaderUtilities.ID_MainTex) && crm.GetTexture(ShaderUtilities.ID_MainTex) != want)
                            UIKit.FixRendererTexture(t);
                    }
                    continue;
                }
                SkinText(t, title, body);
            }
        }

        Sprite rounded = UIKit.Get("rounded_fill");
        if (rounded == null) return;
        foreach (Image img in FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (img == null) continue;
            if (img.sprite != null)
            {
                // Sprite của bộ kit được code cũ gán trực tiếp: bật 9-slice + co viền cho vừa
                if ((UIKit.IsKitSprite(img.sprite) || IsThemeSprite(img.sprite)) && img.GetComponent<AutoSliceScale>() == null && img.sprite.border != Vector4.zero)
                {
                    if (img.type == Image.Type.Simple) img.type = Image.Type.Sliced;
                    if (img.type == Image.Type.Sliced) AutoSliceScale.Attach(img);
                }
                continue;
            }
            if (!done.Add(img.GetInstanceID())) continue;
            if (img.type == Image.Type.Filled) { SkinFlatBar(img); continue; }
            RoundFlatImage(img, rounded);
        }
    }

    private static void SkinText(TMP_Text t, TMP_FontAsset title, TMP_FontAsset body)
    {
        if (UIKit.IsKitFont(t.font)) return;

        bool isTitle = t.fontSize >= TitleSizeThreshold || IsShortCaps(t.text);
        TMP_FontAsset target = isTitle ? (title ?? body) : (body ?? title);
        if (target == null) return;

        // Giữ lại viền chữ cũ (đổi font sẽ đổi material)
        float oldOutline = 0f;
        Color32 oldOutlineColor = UIKit.Outline;
        try
        {
            if (t.fontSharedMaterial != null && t.fontSharedMaterial.HasProperty(ShaderUtilities.ID_OutlineWidth))
            {
                oldOutline = t.fontSharedMaterial.GetFloat(ShaderUtilities.ID_OutlineWidth);
                oldOutlineColor = t.fontSharedMaterial.GetColor(ShaderUtilities.ID_OutlineColor);
            }
        }
        catch { }

        UIKit.SetFont(t, target);
        if (target == body && body != title && UIKit.BodySizeScale != 1f)
        {
            if (t.enableAutoSizing) { t.fontSizeMax *= UIKit.BodySizeScale; t.fontSizeMin *= UIKit.BodySizeScale; }
            else t.fontSize *= UIKit.BodySizeScale;
        }
        t.fontStyle &= ~FontStyles.Bold; // font đã đậm sẵn, bỏ in đậm giả cho nét gọn

        // Chữ UI: cho phép tự co để không tràn khung (font mới rộng hơn font cũ)
        if (t is TextMeshProUGUI && !t.enableAutoSizing)
        {
            float size = t.fontSize;
            t.fontSizeMax = size;
            t.fontSizeMin = Mathf.Max(8f, size * 0.62f);
            t.enableAutoSizing = true;
        }

        // Viền chữ: chữ sáng trên nền tối luôn có viền đậm kiểu cartoon
        float outline = Mathf.Clamp(oldOutline, 0f, 0.35f);
        bool darkText = t.color.r + t.color.g + t.color.b < 1.0f;
        if (!darkText) outline = Mathf.Max(outline, isTitle ? 0.24f : 0.18f);
        if (outline > 0f) UIKit.StyleText(t, outline, darkText ? oldOutlineColor : UIKit.Outline);
    }

    private static bool IsShortCaps(string s)
    {
        if (string.IsNullOrEmpty(s) || s.Length > 28) return false;
        bool hasLetter = false;
        foreach (char c in s)
        {
            if (char.IsLetter(c))
            {
                hasLetter = true;
                if (char.IsLower(c)) return false;
            }
        }
        return hasLetter;
    }

    /// <summary>Sprite xuất sẵn trong _Project/Art/UI/Theme (scene Settings dùng) — nay đã là ảnh của bộ kit.</summary>
    private static bool IsThemeSprite(Sprite sp)
    {
        string n = sp.name;
        return n.StartsWith("Btn_") || n.StartsWith("Panel_") || n == "Slider_Track" || n == "Slider_Fill";
    }

    /// <summary>Thanh máu / kinh nghiệm dựng bằng ô màu phẳng: đổi sang khung + thanh bo tròn của bộ kit.</summary>
    private void SkinFlatBar(Image fill)
    {
        Sprite fillSp = UIKit.Get("bar_fill");
        if (fillSp == null) return;
        fill.sprite = fillSp;   // Filled vẫn giữ nguyên, chỉ thêm hình

        Image back = fill.transform.parent != null ? fill.transform.parent.GetComponent<Image>() : null;
        if (back == null || (back.sprite != null && back.sprite != UIKit.Get("rounded_fill"))) return;
        Sprite frame = UIKit.Get("bar_frame");
        if (frame == null) return;
        done.Add(back.GetInstanceID());
        UIKit.ApplySliced(back, frame);

        // Thụt thanh màu vào trong khung
        RectTransform frt = fill.rectTransform;
        if (frt.anchorMin == Vector2.zero && frt.anchorMax == Vector2.one)
        {
            float pad = Mathf.Clamp(back.rectTransform.rect.height * 0.16f, 3f, 6f);
            frt.offsetMin = new Vector2(pad, pad);
            frt.offsetMax = new Vector2(-pad, -pad);
        }
    }

    private static void RoundFlatImage(Image img, Sprite rounded)
    {
        if (img.type != Image.Type.Simple) return;
        if (img.color.a < 0.35f) return;
        if (img.GetComponent<Mask>() != null || img.GetComponent<RectMask2D>() != null) return;
        if (img.canvas == null) return;

        RectTransform rt = img.rectTransform;
        Rect r = rt.rect;
        if (r.width < 20f || r.height < 20f) return;      // vạch kẻ, chấm nhỏ: giữ nguyên

        // Bỏ qua lớp phủ toàn màn hình (màn tối mờ, nền)
        RectTransform canvasRt = img.canvas.rootCanvas.transform as RectTransform;
        if (canvasRt != null)
        {
            Rect cr = canvasRt.rect;
            if (r.width >= cr.width * 0.9f && r.height >= cr.height * 0.9f) return;
        }
        if (rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one && rt.parent == canvasRt) return;

        img.sprite = rounded;
        img.type = Image.Type.Sliced;
        AutoSliceScale a = img.gameObject.AddComponent<AutoSliceScale>();
        a.baseMultiplier = 2.5f;
        a.Refresh();
    }
}
