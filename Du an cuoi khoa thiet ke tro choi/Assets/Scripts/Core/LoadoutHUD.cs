using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// HUD kiểu Vampire Survivors:
///  • Góc trái trên: 2 hàng ô — VŨ KHÍ (súng + vũ khí đặc biệt) và CHỈ SỐ (nội tại + thẻ chỉ số), có ô trống
///    để thấy còn bao nhiêu chỗ; số cấp ở góc ô, viền vàng khi đạt cấp tối đa.
///  • Góc phải trên: bản đồ nhỏ — người chơi (trắng), rương (vàng), bình máu (đỏ hồng), tinh anh/trùm (đỏ).
/// Tự bật khi vào màn chơi (có LevelSystem), ẩn bảng "Vũ khí đặc biệt" cũ và hàng trang bị cũ ở cạnh dưới cho gọn.
/// </summary>
public class LoadoutHUD : MonoBehaviour
{
    public const int StatSlotCap = 6;   // số ô CHỈ SỐ tối đa; đầy rồi thì lên cấp chỉ ra thẻ đã có
    public const int MaxGuns = 2;        // tối đa 2 khẩu súng chính

    private const float Slot = 42f, Gap = 4f;
    private RectTransform weaponRow, statRow;
    private readonly List<SlotView> weaponSlots = new List<SlotView>();
    private readonly List<SlotView> statSlots = new List<SlotView>();
    private float refreshTimer, mapTimer;
    private int hideTries;

    private RectTransform mapRoot, mapArea;
    private RectTransform playerDot, viewFrame;
    private readonly List<Image> markers = new List<Image>();
    private const float MapSize = 150f;

    private class SlotView
    {
        public Image frame, icon;
        public TextMeshProUGUI lv;
        public Image badge;
    }

    private struct Entry { public Sprite icon; public int lv, max; public Color col; public bool evo, ready; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        SceneManager.sceneLoaded -= OnScene;
        SceneManager.sceneLoaded += OnScene;
        OnScene(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void OnScene(Scene s, LoadSceneMode m)
    {
        if (FindFirstObjectByType<LoadoutHUD>() != null) return;
        if (FindFirstObjectByType<LevelSystem>() == null) return;   // chỉ trong màn chơi
        new GameObject("LoadoutHUD").AddComponent<LoadoutHUD>();
    }

    private void Start()
    {
        Canvas c = gameObject.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 41;
        CanvasScaler sc = gameObject.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1280f, 720f);
        sc.matchWidthOrHeight = 0.5f;

        weaponRow = Row("Weapons", new Vector2(16f, -98f));
        statRow = Row("Stats", new Vector2(16f, -98f - Slot - 8f));
        RunStats.Reset();
        if (GetComponent<HazardDirector>() == null) gameObject.AddComponent<HazardDirector>();
        BuildMap();
        BuildMidBossBar();
        BuildArrows();
        HideOldPanels();
    }

    private RectTransform Row(string n, Vector2 pos)
    {
        RectTransform rt = NewRect(n, transform);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(10 * (Slot + Gap), Slot);
        return rt;
    }

    private void HideOldPanels()
    {
        SpecialSlotsHUD old = FindFirstObjectByType<SpecialSlotsHUD>();
        if (old != null) old.gameObject.SetActive(false);
        GameObject gear = GameObject.Find("Top_WeaponsAndPassives_Row");
        if (gear != null) gear.SetActive(false);
    }

    private void Update()
    {
        refreshTimer -= Time.unscaledDeltaTime;
        if (refreshTimer <= 0f)
        {
            refreshTimer = 0.15f;
            RefreshSlots();
            if (hideTries < 20) { hideTries++; HideOldPanels(); }   // chỉ vài giây đầu (HUD cũ có thể dựng trễ)
        }
        mapTimer -= Time.unscaledDeltaTime;
        if (mapTimer <= 0f) { mapTimer = 0.25f; RefreshMarkers(); }
        UpdatePlayerDot();
        UpdateMidBossBar();
        UpdateArrows();
    }

    // ───────────── Ô vũ khí / chỉ số ─────────────
    private void RefreshSlots()
    {
        List<Entry> w = new List<Entry>();
        int wCap = 0;
        WeaponManager wm = WeaponManager.Instance;
        if (wm != null)
        {
            for (int i = 0; i < wm.equippedWeapons.Count; i++)
            {
                var a = wm.equippedWeapons[i];
                if (a == null || a.data == null) continue;
                w.Add(new Entry { icon = ArtLookup.Try("Weapons", a.data.weaponId), lv = a.currentLevel, max = a.data.maxLevel, col = new Color(1f, 0.85f, 0.4f) });
            }
            wCap += CharacterCatalog.UsesStandardWeaponCards ? Mathf.Max(MaxGuns, wm.equippedWeapons.Count) : wm.equippedWeapons.Count;
        }
        SpecialWeaponManager sm = SpecialWeaponManager.Instance;
        if (sm != null)
        {
            for (int i = 0; i < sm.equipped.Count; i++)
            {
                var a = sm.equipped[i];
                if (a == null || a.data == null) continue;
                Sprite ic = a.data.icon != null ? a.data.icon : ArtLookup.Try("SpecialWeapons", a.data.kind.ToString());
                w.Add(new Entry { icon = ic, lv = a.level, max = a.data.maxLevel, col = a.data.color, evo = sm.IsEvolved(a.data), ready = sm.CanEvolve(a) });
            }
            wCap += sm.MaxSlots;
        }

        List<Entry> s = new List<Entry>();
        if (wm != null)
            for (int i = 0; i < wm.equippedPassives.Count; i++)
            {
                var p = wm.equippedPassives[i];
                if (p == null || p.data == null) continue;
                s.Add(new Entry { icon = ArtLookup.Try("Passives", p.data.passiveId), lv = p.currentLevel, max = p.data.maxLevel, col = new Color(0.6f, 0.9f, 1f) });
            }
        List<StatCard> cards = StatCardLibrary.All;
        for (int i = 0; i < cards.Count; i++)
        {
            StatCard c = cards[i];
            int st = c.Stacks;
            if (st <= 0) continue;
            Sprite ic = ArtLookup.Try(c.tag == SignatureUpgrades.Tag ? "Signature" : "Cards", c.id);
            if (ic == null && CardInfo.TryCard(c.id, out CardInfo.Info ci)) ic = ArtLookup.Get("Cards", c.id, ci.shape);
            s.Add(new Entry { icon = ic, lv = st, max = c.maxStacks, col = new Color(0.8f, 0.7f, 1f) });
        }

        Fill(weaponRow, weaponSlots, w, Mathf.Max(wCap, w.Count));
        Fill(statRow, statSlots, s, Mathf.Max(StatSlotCap, s.Count));
    }

    private void Fill(RectTransform row, List<SlotView> views, List<Entry> items, int cap)
    {
        while (views.Count < cap) views.Add(MakeSlot(row, views.Count));
        for (int i = 0; i < views.Count; i++)
        {
            SlotView v = views[i];
            bool active = i < cap;
            v.frame.gameObject.SetActive(active);
            if (!active) continue;
            if (i < items.Count)
            {
                Entry e = items[i];
                bool max = e.lv >= e.max;
                v.icon.enabled = true;
                v.icon.sprite = e.icon != null ? e.icon : WeaponFx.Glow;
                v.icon.color = e.icon != null ? Color.white : e.col;
                v.frame.color = max ? new Color(1f, 0.8f, 0.2f, 1f) : new Color(0.55f, 0.5f, 0.75f, 1f);
                v.lv.text = max ? "MAX" : e.lv.ToString();
                v.lv.color = max ? new Color(1f, 0.9f, 0.4f) : Color.white;
                if (e.evo)
                {   // bản tiến hóa: viền cầu vồng ánh vàng
                    v.frame.color = Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * 0.35f + i * 0.13f, 1f), 0.55f, 1f);
                    v.lv.text = "EVO"; v.lv.color = new Color(1f, 0.95f, 0.6f);
                }
                else if (e.ready)
                {   // sẵn sàng tiến hóa: nhấp nháy trắng - vàng, mở rương là tiến hóa
                    v.frame.color = Color.Lerp(new Color(1f, 0.8f, 0.2f), Color.white, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f));
                    v.lv.text = "EVO?"; v.lv.color = Color.white;
                }
                v.badge.enabled = true;
            }
            else
            {
                v.icon.enabled = false;
                v.frame.color = new Color(0.42f, 0.38f, 0.55f, 0.85f);
                v.lv.text = "";
                v.badge.enabled = false;
            }
        }
    }

    private SlotView MakeSlot(RectTransform row, int idx)
    {
        RectTransform rt = NewRect("Slot" + idx, row);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
        rt.sizeDelta = new Vector2(Slot, Slot);
        rt.anchoredPosition = new Vector2(idx * (Slot + Gap), 0f);
        Image frame = rt.gameObject.AddComponent<Image>();
        frame.raycastTarget = false;
        RectTransform inner = NewRect("Bg", rt);
        inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one;
        inner.offsetMin = new Vector2(2f, 2f); inner.offsetMax = new Vector2(-2f, -2f);
        Image bg = inner.gameObject.AddComponent<Image>();
        bg.color = new Color(0.08f, 0.07f, 0.13f, 0.88f); bg.raycastTarget = false;
        RectTransform ir = NewRect("Icon", rt);
        ir.anchorMin = Vector2.zero; ir.anchorMax = Vector2.one;
        ir.offsetMin = new Vector2(4f, 4f); ir.offsetMax = new Vector2(-4f, -4f);
        Image icon = ir.gameObject.AddComponent<Image>();
        icon.preserveAspect = true; icon.raycastTarget = false;
        RectTransform badge = NewRect("LvBadge", rt);
        badge.anchorMin = badge.anchorMax = badge.pivot = new Vector2(1f, 0f);
        badge.anchoredPosition = new Vector2(3f, -3f);
        badge.sizeDelta = new Vector2(24f, 15f);
        Image bimg = badge.gameObject.AddComponent<Image>();
        bimg.color = new Color(0f, 0f, 0f, 0.82f); bimg.raycastTarget = false;
        RectTransform lr = NewRect("Lv", badge);
        lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one;
        lr.offsetMin = lr.offsetMax = Vector2.zero;
        TextMeshProUGUI t = lr.gameObject.AddComponent<TextMeshProUGUI>();
        t.alignment = TextAlignmentOptions.Center;
        t.fontSize = 12f; t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        UIKit.SetFont(t, UIKit.TitleFont);
        UIKit.StyleText(t, 0.3f);
        return new SlotView { frame = frame, icon = icon, lv = t, badge = bimg };
    }

    // ───────────── Bản đồ nhỏ ─────────────
    private void BuildMap()
    {
        mapRoot = NewRect("Minimap", transform);
        mapRoot.anchorMin = mapRoot.anchorMax = mapRoot.pivot = new Vector2(1f, 1f);
        mapRoot.anchoredPosition = new Vector2(-16f, -108f);
        mapRoot.sizeDelta = new Vector2(MapSize + 8f, MapSize + 8f);
        Image frame = mapRoot.gameObject.AddComponent<Image>();
        frame.color = new Color(0.85f, 0.65f, 0.25f, 0.95f); frame.raycastTarget = false;

        mapArea = NewRect("Area", mapRoot);
        mapArea.anchorMin = Vector2.zero; mapArea.anchorMax = Vector2.one;
        mapArea.offsetMin = new Vector2(4f, 4f); mapArea.offsetMax = new Vector2(-4f, -4f);
        Image bg = mapArea.gameObject.AddComponent<Image>();
        bg.color = new Color(0.07f, 0.06f, 0.12f, 0.78f); bg.raycastTarget = false;
        mapArea.gameObject.AddComponent<RectMask2D>();

        viewFrame = NewRect("View", mapArea);
        viewFrame.anchorMin = viewFrame.anchorMax = new Vector2(0f, 0f);
        Image vf = viewFrame.gameObject.AddComponent<Image>();
        vf.color = new Color(1f, 1f, 1f, 0.1f); vf.raycastTarget = false;

        playerDot = NewRect("Player", mapArea);
        playerDot.anchorMin = playerDot.anchorMax = new Vector2(0f, 0f);
        playerDot.sizeDelta = new Vector2(7f, 7f);
        Image pd = playerDot.gameObject.AddComponent<Image>();
        pd.color = Color.white; pd.raycastTarget = false;
    }

    private bool MapBounds(out Vector2 min, out Vector2 size)
    {
        min = Vector2.zero; size = Vector2.one;
        FixedMapManager f = FixedMapManager.Instance;
        if (f == null) return false;
        min = f.MinBounds;
        size = f.MaxBounds - f.MinBounds;
        return size.x > 1f && size.y > 1f;
    }

    private Vector2 ToMap(Vector2 world, Vector2 min, Vector2 size)
    {
        float s = MapSize;
        return new Vector2(Mathf.Clamp01((world.x - min.x) / size.x) * s, Mathf.Clamp01((world.y - min.y) / size.y) * s);
    }

    private Transform player;
    private Camera cam;

    private void UpdatePlayerDot()
    {
        if (playerDot == null || !MapBounds(out Vector2 min, out Vector2 size)) return;
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            player = p.transform;
        }
        playerDot.anchoredPosition = ToMap(player.position, min, size);
        float blink = 0.7f + 0.3f * Mathf.Sin(Time.unscaledTime * 8f);
        playerDot.localScale = Vector3.one * blink * 1.2f;
        if (cam == null) cam = Camera.main;
        if (cam != null && cam.orthographic)
        {
            float h = cam.orthographicSize * 2f, w = h * cam.aspect;
            viewFrame.sizeDelta = new Vector2(w / size.x * MapSize, h / size.y * MapSize);
            viewFrame.anchoredPosition = ToMap(cam.transform.position, min, size);
        }
    }

    private void RefreshMarkers()
    {
        if (!MapBounds(out Vector2 min, out Vector2 size)) return;
        int used = 0;
        arrowTargets.Clear();
        var chests = TreasureChest.Active;
        for (int ci = 0; ci < chests.Count; ci++)
        {
            TreasureChest c = chests[ci];
            if (c == null || !c.isActiveAndEnabled) continue;
            SpriteRenderer sr = c.GetComponent<SpriteRenderer>();
            if (sr != null && !sr.enabled) continue;
            arrowTargets.Add((c.transform, new Color(1f, 0.82f, 0.2f)));
            Mark(ref used, ToMap(c.transform.position, min, size), new Color(1f, 0.82f, 0.2f), 9f, true);
        }
        var potions = HealthPickup.Active;
        for (int hi = 0; hi < potions.Count; hi++)
        {
            HealthPickup h = potions[hi];
            if (h == null || !h.isActiveAndEnabled) continue;
            Mark(ref used, ToMap(h.transform.position, min, size), new Color(1f, 0.45f, 0.6f), 6f, false);
        }
        EnemyController firstMid = null; int midCount = 0;
        var enemies = EnemySwarmManager.ActiveEnemies;   // danh sách quái đã có sẵn, không cần FindObjectsByType
        for (int ei = 0; ei < enemies.Count; ei++)
        {
            EnemyController e = enemies[ei];
            if (e == null || e.IsDead || !e.IsEliteOrBoss) continue;
            if (e.IsMidBoss) { midCount++; if (firstMid == null || e.HpRatio < firstMid.HpRatio) firstMid = e; }
            if (e.IsMidBoss || e.IsBossKind) arrowTargets.Add((e.transform, new Color(1f, 0.25f, 0.3f)));
            Mark(ref used, ToMap(e.transform.position, min, size), new Color(1f, 0.2f, 0.25f), e.IsMidBoss ? 11f : 8f, true);
        }
        for (int i = used; i < markers.Count; i++) markers[i].enabled = false;
        trackedMid = firstMid; trackedMidCount = midCount;
    }

    // ───────────── Thanh máu trùm giữa trận (giữa mép trên, dưới thanh kinh nghiệm) ─────────────
    private RectTransform midBar;
    private Image midFill, midFillLag;
    private TextMeshProUGUI midTitle;
    private EnemyController trackedMid;
    private int trackedMidCount;

    private void BuildMidBossBar()
    {
        midBar = NewRect("MidBossBar", transform);
        midBar.anchorMin = midBar.anchorMax = midBar.pivot = new Vector2(0.5f, 1f);
        midBar.anchoredPosition = new Vector2(0f, -24f);
        midBar.sizeDelta = new Vector2(420f, 40f);

        RectTransform tr = NewRect("Title", midBar);
        tr.anchorMin = new Vector2(0f, 0.5f); tr.anchorMax = Vector2.one;
        tr.offsetMin = tr.offsetMax = Vector2.zero;
        midTitle = tr.gameObject.AddComponent<TextMeshProUGUI>();
        midTitle.alignment = TextAlignmentOptions.Center;
        midTitle.fontSize = 15f; midTitle.raycastTarget = false;
        midTitle.color = new Color(1f, 0.75f, 0.3f);
        UIKit.SetFont(midTitle, UIKit.TitleFont);
        UIKit.StyleText(midTitle, 0.3f);

        RectTransform br = NewRect("Bar", midBar);
        br.anchorMin = Vector2.zero; br.anchorMax = new Vector2(1f, 0.48f);
        br.offsetMin = br.offsetMax = Vector2.zero;
        Image bg = br.gameObject.AddComponent<Image>();
        bg.sprite = PixelArtUITheme.BarFrameSprite; bg.type = Image.Type.Sliced; bg.raycastTarget = false;

        midFillLag = MakeFill(br, new Color(1f, 0.95f, 0.8f, 0.85f));
        midFill = MakeFill(br, new Color(0.9f, 0.3f, 0.95f));
        midBar.gameObject.SetActive(false);
    }

    private static Image MakeFill(RectTransform parent, Color c)
    {
        RectTransform fr = NewRect("Fill", parent);
        fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one;
        fr.offsetMin = new Vector2(3f, 3f); fr.offsetMax = new Vector2(-3f, -3f);
        Image f = fr.gameObject.AddComponent<Image>();
        f.sprite = PixelArtUITheme.BarFillSprite;
        f.type = Image.Type.Filled; f.fillMethod = Image.FillMethod.Horizontal;
        f.color = c; f.raycastTarget = false;
        return f;
    }

    private void UpdateMidBossBar()
    {
        if (midBar == null) return;
        bool finalBossShown = EnemyController.BossBarVisible;
        bool show = trackedMid != null && !trackedMid.IsDead && trackedMid.isActiveAndEnabled && !finalBossShown;
        if (midBar.gameObject.activeSelf != show)
        {
            midBar.gameObject.SetActive(show);
            // nhạc trùm khi trùm giữa trận xuất hiện, trở lại nhạc trận đấu khi hạ xong (trùm cuối tự lo nhạc riêng)
            if (!finalBossShown)
                AudioManager.Instance?.SetBossMusicIntensify(show);
        }
        if (!show) return;
        midTitle.text = trackedMid.MidBossName + (trackedMidCount > 1 ? $"  <size=12>(+{trackedMidCount - 1} trùm)</size>" : "");
        float r = trackedMid.HpRatio;
        midFill.fillAmount = r;
        midFillLag.fillAmount = Mathf.Max(r, Mathf.MoveTowards(midFillLag.fillAmount, r, Time.unscaledDeltaTime * 0.6f));
    }

    private void Mark(ref int used, Vector2 p, Color c, float size, bool pulse)
    {
        if (used >= 40) return;
        Image m;
        if (used < markers.Count) m = markers[used];
        else
        {
            RectTransform r = NewRect("M", mapArea);
            r.anchorMin = r.anchorMax = new Vector2(0f, 0f);
            m = r.gameObject.AddComponent<Image>();
            m.raycastTarget = false;
            markers.Add(m);
        }
        used++;
        m.enabled = true;
        m.sprite = WeaponFx.Glow;
        m.color = c;
        float k = pulse ? 1f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f) : 1f;
        m.rectTransform.sizeDelta = Vector2.one * size * 1.6f * k;
        m.rectTransform.anchoredPosition = p;
        playerDot.SetAsLastSibling();
    }

    private static RectTransform NewRect(string n, Transform parent)
    {
        GameObject go = new GameObject(n, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    // ───────────── Mũi tên ở mép màn hình chỉ tới rương / trùm ngoài tầm nhìn ─────────────
    private readonly List<(Transform t, Color c)> arrowTargets = new List<(Transform, Color)>();
    private readonly List<Image> arrows = new List<Image>();
    private RectTransform arrowLayer;
    private static Sprite arrowSprite;

    private void BuildArrows()
    {
        arrowLayer = NewRect("EdgeArrows", transform);
        arrowLayer.anchorMin = Vector2.zero; arrowLayer.anchorMax = Vector2.one;
        arrowLayer.offsetMin = arrowLayer.offsetMax = Vector2.zero;
        arrowLayer.SetAsFirstSibling();
        if (arrowSprite == null)
        {
            const int N = 32;
            Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color32[] px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    // tam giác chĩa sang phải, viền đen
                    float fx = x / (float)(N - 1), fy = Mathf.Abs(y / (float)(N - 1) - 0.5f) * 2f;
                    bool inside = fy <= 1f - fx;
                    bool core = fy <= 1f - fx - 0.18f && fx > 0.08f;
                    px[y * N + x] = !inside ? new Color32(0, 0, 0, 0) : (core ? new Color32(255, 255, 255, 255) : new Color32(20, 12, 24, 255));
                }
            tex.SetPixels32(px); tex.Apply();
            arrowSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
        }
    }

    private void UpdateArrows()
    {
        if (arrowLayer == null) return;
        if (cam == null) cam = Camera.main;
        int used = 0;
        Vector2 size = arrowLayer.rect.size;
        if (cam != null)
            for (int k = 0; k < arrowTargets.Count && used < 10; k++)
            {
                Transform t = arrowTargets[k].t;
                if (t == null || !t.gameObject.activeInHierarchy) continue;
                Vector3 vp = cam.WorldToViewportPoint(t.position);
                if (vp.x > 0.02f && vp.x < 0.98f && vp.y > 0.02f && vp.y < 0.98f) continue;   // đang thấy rồi
                Vector2 d = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
                if (d.sqrMagnitude < 0.0001f) continue;
                float m = 1f / Mathf.Max(Mathf.Abs(d.x) / 0.46f, Mathf.Abs(d.y) / 0.40f);   // kéo ra sát mép khung
                Vector2 p = new Vector2(Mathf.Clamp(0.5f + d.x * m, 0.04f, 0.96f), Mathf.Clamp(0.5f + d.y * m, 0.08f, 0.88f));
                Image a;
                if (used < arrows.Count) a = arrows[used];
                else
                {
                    RectTransform rt = NewRect("Arrow", arrowLayer);
                    rt.anchorMin = rt.anchorMax = Vector2.zero;
                    rt.sizeDelta = new Vector2(26f, 26f);
                    a = rt.gameObject.AddComponent<Image>();
                    a.sprite = arrowSprite; a.raycastTarget = false;
                    arrows.Add(a);
                }
                used++;
                a.enabled = true;
                a.color = arrowTargets[k].c;
                a.rectTransform.anchoredPosition = new Vector2(p.x * size.x, p.y * size.y);
                a.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                a.rectTransform.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(Time.unscaledTime * 7f + k));
            }
        for (int i = used; i < arrows.Count; i++) arrows[i].enabled = false;
    }
}

/// <summary>Thống kê của một trận (hiện ở bảng tổng kết cuối trận).</summary>
public static class RunStats
{
    public static int Kills, EliteKills, MidBossKills, Evolutions;
    public static float Damage;
    public static void Reset() { Kills = EliteKills = MidBossKills = Evolutions = 0; Damage = 0f; }
}
