using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Màn QUAY VŨ KHÍ RƯƠNG: băng chuyền thẻ dọc chạy chậm dần rồi dừng đúng thẻ trúng,
/// sau đó phát nổ hào quang theo độ hiếm (Hiếm xanh / Rất hiếm tím / Sử thi-Arcana vàng) và hiện thẻ lớn.
/// Toàn bộ dựng bằng code, chạy bằng thời gian không bị pause (unscaled). Dùng: StartCoroutine(ChestWeaponRollUI.Play(...)).
/// </summary>
public static class ChestWeaponRollUI
{
    private const float CardW = 150f;
    private const float CardH = 200f;
    private const float Gap = 14f;
    private const float Step = CardW + Gap;

    private class Particle
    {
        public RectTransform rt;
        public Image img;
        public Vector2 vel;
        public float life;
        public float maxLife;
    }

    public static IEnumerator Play(Transform canvasRoot, ChestRoll result, List<ChestRoll> fillers, Action onClaimed)
    {
        if (canvasRoot == null || result == null)
        {
            onClaimed?.Invoke();
            yield break;
        }

        // ── Nền + tiêu đề ──
        RectTransform root = NewRect("ChestWeaponRoll", canvasRoot);
        Stretch(root);
        root.SetAsLastSibling();
        Image dim = root.gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.86f);

        TextMeshProUGUI title = NewText("Title", root, "RƯƠNG BÁU", 44f, new Color(1f, 0.85f, 0.4f), FontStyles.Bold);
        SetAnchored(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(900f, 70f));

        TextMeshProUGUI sub = NewText("Sub", root, "Đang quay...", 24f, new Color(0.85f, 0.85f, 0.85f), FontStyles.Normal);
        SetAnchored(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -122f), new Vector2(900f, 40f));

        // ── Cửa sổ băng chuyền ──
        RectTransform window = NewRect("ReelWindow", root);
        SetAnchored(window, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(820f, CardH + 40f));
        Image windowBg = window.gameObject.AddComponent<Image>();
        windowBg.color = new Color(0.07f, 0.07f, 0.1f, 0.95f);
        window.gameObject.AddComponent<RectMask2D>();

        RectTransform reel = NewRect("Reel", window);
        reel.anchorMin = reel.anchorMax = new Vector2(0.5f, 0.5f);
        reel.pivot = new Vector2(0f, 0.5f);
        reel.sizeDelta = new Vector2(10f, CardH);

        // Dải thẻ: nhiễu ngẫu nhiên, thẻ trúng nằm gần cuối
        const int total = 36;
        const int targetIndex = 30;
        List<RectTransform> cards = new List<RectTransform>();
        for (int i = 0; i < total; i++)
        {
            ChestRoll data;
            if (i == targetIndex) data = result;
            else if (fillers != null && fillers.Count > 0) data = fillers[UnityEngine.Random.Range(0, fillers.Count)];
            else data = result;
            cards.Add(BuildReelCard(reel, data, i * Step));
        }

        // Vạch chọn ở giữa
        RectTransform marker = NewRect("Marker", window);
        SetAnchored(marker, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, CardH + 40f));
        Image markerImg = marker.gameObject.AddComponent<Image>();
        markerImg.color = new Color(1f, 0.9f, 0.45f, 0.9f);
        markerImg.raycastTarget = false;

        // ── Quay ──
        float startX = -2f * Step;
        float endX = -targetIndex * Step + UnityEngine.Random.Range(-45f, 45f);
        float duration = 4.2f;
        float t = 0f;
        int lastIdx = -1;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duration);
            float eased = 1f - Mathf.Pow(1f - k, 3.4f);
            float x = Mathf.Lerp(startX, endX, eased);
            reel.anchoredPosition = new Vector2(x, 0f);

            int idx = Mathf.Clamp(Mathf.RoundToInt(-x / Step), 0, total - 1);
            if (idx != lastIdx)
            {
                lastIdx = idx;
                markerImg.color = Color.white;        // nháy mỗi khi lướt qua thẻ mới
            }
            markerImg.color = Color.Lerp(markerImg.color, new Color(1f, 0.9f, 0.45f, 0.9f), Time.unscaledDeltaTime * 12f);
            yield return null;
        }

        // Căn đúng giữa thẻ trúng (trượt nhẹ)
        float settleFrom = reel.anchoredPosition.x;
        float settleTo = -targetIndex * Step;
        for (float s = 0f; s < 0.25f; s += Time.unscaledDeltaTime)
        {
            reel.anchoredPosition = new Vector2(Mathf.Lerp(settleFrom, settleTo, s / 0.25f), 0f);
            yield return null;
        }
        reel.anchoredPosition = new Vector2(settleTo, 0f);

        // Thẻ trúng phóng to một nhịp
        RectTransform winner = cards[targetIndex];
        sub.text = "";
        for (float s = 0f; s < 0.35f; s += Time.unscaledDeltaTime)
        {
            float pop = 1f + 0.35f * Mathf.Sin(s / 0.35f * Mathf.PI * 0.5f);
            winner.localScale = Vector3.one * pop;
            yield return null;
        }

        // ── Bùng nổ độ hiếm ──
        Color rc = result.color;
        Image flash = NewRect("Flash", root).gameObject.AddComponent<Image>();
        Stretch(flash.rectTransform);
        flash.raycastTarget = false;
        flash.color = new Color(rc.r, rc.g, rc.b, 0.9f);

        window.gameObject.SetActive(false);

        // Thẻ lớn
        RectTransform big = NewRect("BigCard", root);
        SetAnchored(big, new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(300f, 400f));
        Image bigBorder = big.gameObject.AddComponent<Image>();
        bigBorder.color = rc;

        RectTransform inner = NewRect("Inner", big);
        Stretch(inner);
        inner.offsetMin = new Vector2(8f, 8f);
        inner.offsetMax = new Vector2(-8f, -8f);
        Image innerBg = inner.gameObject.AddComponent<Image>();
        innerBg.color = Color.Lerp(new Color(0.06f, 0.06f, 0.09f), rc, 0.12f);

        TextMeshProUGUI rarityText = NewText("Rarity", inner,
            result.isArcana ? "ARCANA • SỬ THI" : ChestWeaponLibrary.RarityLabel(result.rarity), 30f, rc, FontStyles.Bold);
        SetAnchored(rarityText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(280f, 44f));

        Image icon = NewRect("Icon", inner).gameObject.AddComponent<Image>();
        SetAnchored(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(130f, 130f));
        icon.sprite = result.icon;
        icon.preserveAspect = true;
        icon.color = rc;
        icon.raycastTarget = false;

        TextMeshProUGUI nameText = NewText("Name", inner, result.title.ToUpperInvariant(), 30f, Color.white, FontStyles.Bold);
        SetAnchored(nameText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -204f), new Vector2(280f, 44f));

        string lvLine = result.isArcana ? "Trang bị ngay" : (result.isUpgrade ? "Nâng lên cấp " + result.level : "Vũ khí mới");
        TextMeshProUGUI lvText = NewText("Level", inner, lvLine, 22f, new Color(1f, 0.9f, 0.5f), FontStyles.Normal);
        SetAnchored(lvText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -250f), new Vector2(280f, 30f));

        TextMeshProUGUI descText = NewText("Desc", inner, result.desc, 22f, new Color(0.9f, 0.9f, 0.9f), FontStyles.Normal);
        descText.textWrappingMode = TextWrappingModes.Normal;
        descText.alignment = TextAlignmentOptions.Top;
        SetAnchored(descText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -286f), new Vector2(264f, 80f));

        // Nút nhận
        RectTransform btnRt = NewRect("ClaimButton", root);
        SetAnchored(btnRt, new Vector2(0.5f, 0.5f), new Vector2(0f, -230f), new Vector2(260f, 64f));
        Image btnImg = btnRt.gameObject.AddComponent<Image>();
        Button btn = btnRt.gameObject.AddComponent<Button>();
        btn.targetGraphic = btnImg;
        TextMeshProUGUI btnText = NewText("Text", btnRt, "NHẬN", 30f, Color.white, FontStyles.Bold);
        Stretch(btnText.rectTransform);
        PixelArtUITheme.ApplyPixelButton(btn, PixelButtonStyle.GoldPrimary, 30f);
        btnRt.gameObject.SetActive(false);

        bool claimed = false;
        btn.onClick.AddListener(() => claimed = true);

        // Hạt bắn tung toé
        List<Particle> particles = new List<Particle>();
        int burst = result.rarity == ChestRarity.Epic ? 70 : (result.rarity == ChestRarity.VeryRare ? 42 : 24);
        for (int i = 0; i < burst; i++)
        {
            RectTransform pr = NewRect("P", root);
            float size = UnityEngine.Random.Range(8f, 18f);
            pr.sizeDelta = new Vector2(size, size);
            pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0.5f);
            pr.anchoredPosition = new Vector2(0f, 30f);
            Image pi = pr.gameObject.AddComponent<Image>();
            pi.raycastTarget = false;
            pi.color = Color.Lerp(rc, Color.white, UnityEngine.Random.value * 0.6f);
            float ang = UnityEngine.Random.value * Mathf.PI * 2f;
            float spd = UnityEngine.Random.Range(260f, 900f);
            float life = UnityEngine.Random.Range(0.7f, 1.4f);
            particles.Add(new Particle { rt = pr, img = pi, vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * spd, life = life, maxLife = life });
        }
        big.SetAsLastSibling();

        // Hoạt cảnh lộ thẻ
        float reveal = 0f;
        while (reveal < 0.55f)
        {
            float dt = Time.unscaledDeltaTime;
            reveal += dt;
            float k = Mathf.Clamp01(reveal / 0.55f);
            float overshoot = 1f + Mathf.Sin(k * Mathf.PI) * 0.18f;
            big.localScale = Vector3.one * Mathf.Lerp(0.2f, 1f, k) * overshoot;
            flash.color = new Color(rc.r, rc.g, rc.b, Mathf.Lerp(0.9f, 0f, k));
            TickParticles(particles, dt);
            yield return null;
        }
        big.localScale = Vector3.one;
        flash.color = new Color(rc.r, rc.g, rc.b, 0f);
        btnRt.gameObject.SetActive(true);

        // Chờ người chơi nhận, nhấp nháy nhãn độ hiếm
        while (!claimed)
        {
            float dt = Time.unscaledDeltaTime;
            TickParticles(particles, dt);
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f);
            rarityText.color = new Color(rc.r, rc.g, rc.b, pulse);
            if (result.rarity == ChestRarity.Epic)
                bigBorder.color = Color.Lerp(rc, Color.white, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f)) ;
            yield return null;
        }

        UnityEngine.Object.Destroy(root.gameObject);
        onClaimed?.Invoke();
    }

    private static void TickParticles(List<Particle> ps, float dt)
    {
        for (int i = 0; i < ps.Count; i++)
        {
            Particle p = ps[i];
            if (p.rt == null || p.life <= 0f) continue;
            p.life -= dt;
            p.vel *= Mathf.Exp(-2.4f * dt);
            p.rt.anchoredPosition += p.vel * dt;
            Color c = p.img.color;
            c.a = Mathf.Clamp01(p.life / p.maxLife);
            p.img.color = c;
            if (p.life <= 0f) p.rt.gameObject.SetActive(false);
        }
    }

    private static RectTransform BuildReelCard(RectTransform reel, ChestRoll data, float x)
    {
        RectTransform card = NewRect("Card", reel);
        card.anchorMin = card.anchorMax = new Vector2(0f, 0.5f);
        card.pivot = new Vector2(0.5f, 0.5f);
        card.sizeDelta = new Vector2(CardW, CardH);
        card.anchoredPosition = new Vector2(x, 0f);

        Color rc = data.color;
        Image border = card.gameObject.AddComponent<Image>();
        border.color = rc;

        RectTransform inner = NewRect("Inner", card);
        Stretch(inner);
        inner.offsetMin = new Vector2(5f, 5f);
        inner.offsetMax = new Vector2(-5f, -5f);
        Image bg = inner.gameObject.AddComponent<Image>();
        bg.color = Color.Lerp(new Color(0.07f, 0.07f, 0.1f), rc, 0.18f);

        Image icon = NewRect("Icon", inner).gameObject.AddComponent<Image>();
        SetAnchored(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(80f, 80f));
        icon.sprite = data.icon;
        icon.preserveAspect = true;
        icon.color = rc;
        icon.raycastTarget = false;

        TextMeshProUGUI name = NewText("Name", inner, data.title, 20f, Color.white, FontStyles.Bold);
        name.textWrappingMode = TextWrappingModes.Normal;
        SetAnchored(name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(136f, 50f));

        TextMeshProUGUI tag = NewText("Rarity", inner,
            data.isArcana ? "ARCANA" : ChestWeaponLibrary.RarityLabel(data.rarity), 16f, rc, FontStyles.Bold);
        SetAnchored(tag.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(136f, 26f));
        return card;
    }

    // ─────────── Helper dựng UI ───────────

    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void SetAnchored(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, anchor.y >= 0.99f ? 1f : (anchor.y <= 0.01f ? 0f : 0.5f));
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static TextMeshProUGUI NewText(string name, Transform parent, string text, float size, Color color, FontStyles style)
    {
        RectTransform rt = NewRect(name, parent);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.fontStyle = style;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }
}
