using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bảng phần thưởng chỉ số sau khi mở rương: các thẻ bật ra lần lượt (icon + tên + màu độ hiếm) rồi nút NHẬN.
/// Thay cho băng chuyền cũ (hay hiện ô trống). Chạy theo thời gian thực nên dùng được khi game đang dừng.
/// </summary>
public static class ChestRewardSummaryUI
{
    public static IEnumerator Play(Transform canvasRoot, List<string> names, List<Sprite> icons, List<Color> colors, Action onClose)
    {
        RectTransform root = NewRect("ChestRewards", canvasRoot);
        root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
        root.SetAsLastSibling();
        Image dim = root.gameObject.AddComponent<Image>();
        dim.color = new Color(0.03f, 0.02f, 0.06f, 0.86f);

        Text(root, "Title", new Vector2(0f, 230f), new Vector2(1000f, 70f), 46f,
             names.Count > 1 ? "NỔ HŨ x" + names.Count + "!" : "PHẦN THƯỞNG", new Color(1f, 0.85f, 0.35f), true);

        const float W = 190f, H = 230f, Gap = 20f;
        int n = names.Count;
        float total = n * W + (n - 1) * Gap;
        float scale = total > 1500f ? 1500f / total : 1f;
        for (int i = 0; i < n; i++)
        {
            float x = (-total * 0.5f + W * 0.5f + i * (W + Gap)) * scale;
            RectTransform card = Card(root, new Vector2(x, 10f), W, H, icons[i], names[i], colors[i]);
            card.localScale = Vector3.one * 0.01f;
            float t = 0f;
            while (t < 0.18f)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / 0.18f);
                float s = k < 0.7f ? Mathf.Lerp(0.01f, 1.15f, k / 0.7f) : Mathf.Lerp(1.15f, 1f, (k - 0.7f) / 0.3f);
                card.localScale = Vector3.one * s * scale;
                yield return null;
            }
            card.localScale = Vector3.one * scale;
            AudioManager.Instance?.PlayRouletteTick(0.6f + 0.4f * i / Mathf.Max(1, n));
        }

        bool done = false;
        RectTransform btnRt = NewRect("Claim", root);
        btnRt.anchorMin = btnRt.anchorMax = new Vector2(0.5f, 0.5f);
        btnRt.sizeDelta = new Vector2(320f, 64f);
        btnRt.anchoredPosition = new Vector2(0f, -200f);
        Image bimg = btnRt.gameObject.AddComponent<Image>();
        bimg.color = new Color(0.95f, 0.65f, 0.15f, 1f);
        Button b = btnRt.gameObject.AddComponent<Button>();
        b.targetGraphic = bimg;
        b.onClick.AddListener(() => done = true);
        Text(btnRt, "Lbl", Vector2.zero, btnRt.sizeDelta, 30f, "NHẬN", new Color(0.2f, 0.1f, 0.02f), true);
        PixelArtUITheme.ApplyPixelButton(b, PixelButtonStyle.GoldPrimary, 26f);

        while (!done) yield return null;
        UnityEngine.Object.Destroy(root.gameObject);
        onClose?.Invoke();
    }

    private static RectTransform Card(RectTransform parent, Vector2 pos, float w, float h, Sprite icon, string name, Color col)
    {
        RectTransform rt = NewRect("Card", parent);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = pos;
        Image frame = rt.gameObject.AddComponent<Image>();
        frame.color = col;
        RectTransform inner = NewRect("Inner", rt);
        inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one;
        inner.offsetMin = new Vector2(5f, 5f); inner.offsetMax = new Vector2(-5f, -5f);
        inner.gameObject.AddComponent<Image>().color = new Color(0.1f, 0.09f, 0.16f, 0.98f);

        RectTransform halo = NewRect("Halo", rt);
        halo.anchorMin = halo.anchorMax = new Vector2(0.5f, 0.66f);
        halo.sizeDelta = new Vector2(150f, 150f);
        Image hi = halo.gameObject.AddComponent<Image>();
        hi.sprite = WeaponFx.Glow; hi.color = new Color(col.r, col.g, col.b, 0.55f); hi.raycastTarget = false;

        RectTransform ic = NewRect("Icon", rt);
        ic.anchorMin = ic.anchorMax = new Vector2(0.5f, 0.66f);
        ic.sizeDelta = new Vector2(84f, 84f);
        Image ii = ic.gameObject.AddComponent<Image>();
        ii.sprite = icon != null ? icon : WeaponFx.Glow;
        ii.color = icon != null ? Color.white : col;
        ii.preserveAspect = true; ii.raycastTarget = false;

        Text(rt, "Name", new Vector2(0f, -62f), new Vector2(w - 16f, 90f), 22f, name, Color.white, false);
        return rt;
    }

    private static void Text(RectTransform parent, string n, Vector2 pos, Vector2 size, float fs, string txt, Color c, bool title)
    {
        RectTransform rt = NewRect(n, parent);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size; rt.anchoredPosition = pos;
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = txt; t.fontSize = fs; t.color = c;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        UIKit.SetFont(t, title ? UIKit.TitleFont : UIKit.BodyFont);
        UIKit.StyleText(t, title ? 0.25f : 0.18f);
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }
}
