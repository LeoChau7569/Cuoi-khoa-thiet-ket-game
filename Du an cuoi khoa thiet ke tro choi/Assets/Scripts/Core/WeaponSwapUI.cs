using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hiện khi mở rương ra vũ khí rương MỚI nhưng các ô đã đầy: người chơi chọn một vũ khí thường để đổi
/// (vũ khí mới bắt đầu cấp 1, vũ khí bị đổi mất cấp) hoặc giữ nguyên bộ hiện tại.
/// Dựng bằng code, chạy được khi game đang dừng (không phụ thuộc Time.timeScale).
/// </summary>
public static class WeaponSwapUI
{
    private const float CardW = 150f, CardH = 150f, Gap = 14f;

    public static IEnumerator Play(Transform canvasRoot, SpecialWeaponManager mgr, ChestWeaponDef incoming, Action<bool> onDone)
    {
        bool finished = false, accepted = false;
        if (canvasRoot == null || mgr == null || incoming == null) { onDone?.Invoke(false); yield break; }

        RectTransform root = NewRect("WeaponSwap", canvasRoot);
        Stretch(root);
        root.SetAsLastSibling();
        Image dim = root.gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.88f);

        Text(root, "Title", new Vector2(0f, 210f), new Vector2(1100f, 60f), 34f,
             "Hết ô! Đổi vũ khí nào lấy " + incoming.displayName + "?", new Color(1f, 0.85f, 0.35f));
        Text(root, "Sub", new Vector2(0f, 160f), new Vector2(1100f, 40f), 20f,
             "Vũ khí được chọn sẽ bị bỏ và mất cấp. " + incoming.displayName + " bắt đầu từ cấp 1.", new Color(0.85f, 0.88f, 0.95f));

        // Thẻ vũ khí mới (làm nổi)
        Card(root, new Vector2(0f, 60f), incoming.data.color, incoming.Icon, incoming.displayName, "MỚI", true, null);

        // Các vũ khí có thể đổi (chỉ vũ khí thường)
        var list = new System.Collections.Generic.List<SpecialWeaponManager.ActiveSpecial>();
        for (int i = 0; i < mgr.equipped.Count; i++)
            if (!mgr.equipped[i].data.chestOnly) list.Add(mgr.equipped[i]);

        float total = list.Count * CardW + (list.Count - 1) * Gap;
        for (int i = 0; i < list.Count; i++)
        {
            var a = list[i];
            float x = -total * 0.5f + CardW * 0.5f + i * (CardW + Gap);
            Sprite icon = a.data.icon != null ? a.data.icon : ArtLookup.Try("SpecialWeapons", a.data.kind.ToString());
            Card(root, new Vector2(x, -130f), a.data.color, icon,
                 string.IsNullOrEmpty(a.data.weaponName) ? a.data.kind.ToString() : a.data.weaponName,
                 "Lv " + a.level, false, () =>
                 {
                     if (finished) return;
                     if (mgr.ReplaceWeapon(a.data, incoming.data))
                     {
                         GameLibrary.RecordUpgrade(incoming.displayName + " (Lv.1)", "[Rương] " + incoming.displayName);
                         accepted = true;
                     }
                     finished = true;
                 });
        }

        Button skip = MakeButton(root, "Skip", new Vector2(0f, -290f), new Vector2(420f, 52f),
                                 "Giữ bộ hiện tại (bỏ " + incoming.displayName + ")", new Color(0.3f, 0.3f, 0.36f, 0.95f));
        skip.onClick.AddListener(() => finished = true);

        while (!finished) yield return null;

        UnityEngine.Object.Destroy(root.gameObject);
        onDone?.Invoke(accepted);
    }

    private static void Card(RectTransform parent, Vector2 pos, Color col, Sprite iconSprite, string name, string tag, bool highlight, Action onClick)
    {
        Color frame = highlight ? new Color(1f, 0.78f, 0.25f, 1f) : new Color(col.r * 0.6f, col.g * 0.6f, col.b * 0.6f, 0.95f);
        RectTransform rt = NewRect("Card_" + name, parent);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(CardW, CardH);
        rt.anchoredPosition = pos;
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = frame;

        RectTransform inner = NewRect("Inner", rt);
        inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one;
        inner.offsetMin = new Vector2(4f, 4f); inner.offsetMax = new Vector2(-4f, -4f);
        Image bg = inner.gameObject.AddComponent<Image>();
        bg.color = new Color(0.1f, 0.11f, 0.15f, 0.97f);
        bg.raycastTarget = false;

        // quầng sáng màu vũ khí sau icon
        RectTransform halo = NewRect("Halo", rt);
        halo.anchorMin = halo.anchorMax = new Vector2(0.5f, 0.64f);
        halo.sizeDelta = new Vector2(110f, 110f);
        Image hi = halo.gameObject.AddComponent<Image>();
        hi.sprite = WeaponFx.Glow; hi.color = new Color(col.r, col.g, col.b, highlight ? 0.75f : 0.5f); hi.raycastTarget = false;

        RectTransform icon = NewRect("Icon", rt);
        icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 0.64f);
        icon.sizeDelta = new Vector2(72f, 72f);
        Image ic = icon.gameObject.AddComponent<Image>();
        bool hasArt = iconSprite != null;
        ic.sprite = hasArt ? iconSprite : SpecialFx.Circle;
        ic.color = hasArt ? Color.white : col;
        ic.preserveAspect = true;
        ic.raycastTarget = false;

        Text(rt, "Name", new Vector2(0f, -34f), new Vector2(CardW - 10f, 40f), 17f, name, Color.white);
        Text(rt, "Tag", new Vector2(0f, -62f), new Vector2(CardW - 10f, 26f), 16f, tag,
             highlight ? new Color(1f, 0.85f, 0.35f) : new Color(0.75f, 0.85f, 1f));

        if (onClick != null)
        {
            Button b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ColorBlock cb = b.colors;
            cb.highlightedColor = new Color(1f, 1f, 1f, 1f);
            cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            b.colors = cb;
            b.onClick.AddListener(() => onClick());
        }
        else img.raycastTarget = false;
    }

    private static Button MakeButton(RectTransform parent, string name, Vector2 pos, Vector2 size, string label, Color col)
    {
        RectTransform rt = NewRect(name, parent);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size; rt.anchoredPosition = pos;
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = col;
        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        Text(rt, "Label", Vector2.zero, size, 20f, label, Color.white);
        return b;
    }

    private static void Text(RectTransform parent, string name, Vector2 pos, Vector2 size, float fontSize, string text, Color col)
    {
        RectTransform rt = NewRect(name, parent);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, parent.name.StartsWith("Card_") ? 0.5f : 0.5f);
        rt.sizeDelta = size; rt.anchoredPosition = pos;
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text; t.fontSize = fontSize; t.color = col;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        bool title = fontSize >= 30f;
        UIKit.SetFont(t, title ? UIKit.TitleFont : UIKit.BodyFont);
        UIKit.StyleText(t, title ? 0.25f : 0.18f);
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }
}
