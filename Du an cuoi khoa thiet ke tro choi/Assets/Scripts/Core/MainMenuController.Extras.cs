using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Phần mở rộng của menu chính: màn chọn trước trận (nhân vật/map/arcana), Thư viện, mã Konami.</summary>
public partial class MainMenuController
{
    // ====================== MÃ KONAMI ======================
    private TextMeshProUGUI devBadge;
    private TextMeshProUGUI toastText;
    private Coroutine toastRoutine;

    private void SetupKonami(Transform root)
    {
        if (GetComponent<KonamiCode>() == null)
            gameObject.AddComponent<KonamiCode>().OnToggled = OnKonamiToggled;

        devBadge = CreateText(root, "DevBadge", "[DEV: MỞ KHÓA TẤT CẢ]", 13f, FontStyles.Bold,
            new Color32(120, 255, 170, 255), Vector2.zero, new Vector2(220f, 24f), TextAlignmentOptions.Left);
        RectTransform r = devBadge.rectTransform;
        r.anchorMin = r.anchorMax = new Vector2(0f, 0f);
        r.pivot = new Vector2(0f, 0f);
        r.anchoredPosition = new Vector2(20f, 40f);
        devBadge.gameObject.SetActive(GameLibrary.DevUnlockAll);
    }

    private void OnKonamiToggled(bool on)
    {
        if (on && PlayerProgressStore.Gold < 99999) PlayerProgressStore.Gold = 99999;
        if (devBadge != null) devBadge.gameObject.SetActive(on);
        if (goldHeaderText != null) goldHeaderText.text = $"GOLD: {PlayerProgressStore.Gold:N0}";
        RefreshMainRightSummary();
        ShowToast(on ? "MÃ DEV: ĐÃ MỞ KHÓA TẤT CẢ" : "MÃ DEV: ĐÃ TẮT");
        AudioManager.Instance?.PlayConfirm();
        if (loadoutOverlay != null && loadoutOverlay.activeSelf) RebuildLoadout();
        if (libraryOverlay != null && libraryOverlay.activeSelf) SelectLibraryTab(libraryTab);
    }

    private void ShowToast(string msg)
    {
        if (menuCanvas == null) return;
        if (toastText == null)
        {
            toastText = CreateText(menuCanvas.transform, "Toast", msg, 24f, FontStyles.Bold,
                new Color32(120, 255, 170, 255), Vector2.zero, new Vector2(700f, 44f), TextAlignmentOptions.Center);
            RectTransform r = toastText.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
            r.pivot = new Vector2(0.5f, 1f);
            r.anchoredPosition = new Vector2(0f, -80f);
        }
        toastText.text = msg;
        toastText.transform.SetAsLastSibling();
        toastText.gameObject.SetActive(true);
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(HideToastLater());
    }

    private IEnumerator HideToastLater()
    {
        yield return new WaitForSecondsRealtime(3f);
        if (toastText != null) toastText.gameObject.SetActive(false);
    }

    // ====================== TIỆN ÍCH UI ======================
    private GameObject MakeOverlay(Transform root, string name, string header, out RectTransform window)
    {
        GameObject ov = new GameObject(name, typeof(RectTransform));
        ov.transform.SetParent(root, false);
        RectTransform rt = ov.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        ov.AddComponent<Image>().color = new Color(0.02f, 0.03f, 0.06f, 0.92f);

        GameObject win = new GameObject(name + "_Window", typeof(RectTransform));
        win.transform.SetParent(ov.transform, false);
        window = win.GetComponent<RectTransform>();
        window.sizeDelta = new Vector2(960f, 580f);
        ApplyCustomPanel(win.AddComponent<Image>(), true);

        CreateText(win.transform, "Header", header, 26f, FontStyles.Bold,
            new Color32(255, 218, 88, 255), new Vector2(0f, 244f), new Vector2(860f, 38f), TextAlignmentOptions.Center);
        return ov;
    }

    private RectTransform MakeBody(RectTransform window, Vector2 pos, Vector2 size)
    {
        GameObject body = new GameObject("BodyBox", typeof(RectTransform));
        body.transform.SetParent(window, false);
        RectTransform r = body.GetComponent<RectTransform>();
        r.anchoredPosition = pos; r.sizeDelta = size;
        body.AddComponent<Image>().color = new Color(0.06f, 0.08f, 0.14f, 0.94f);
        return r;
    }

    private static void ClearChildren(Transform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--) Destroy(t.GetChild(i).gameObject);
    }

    /// <summary>Danh sách cuộn dọc; trả về Content để thêm hàng vào.</summary>
    private RectTransform MakeScrollList(RectTransform parent, Vector2 size)
    {
        GameObject sv = new GameObject("Scroll", typeof(RectTransform));
        sv.transform.SetParent(parent, false);
        RectTransform svRt = sv.GetComponent<RectTransform>();
        svRt.anchorMin = svRt.anchorMax = new Vector2(0.5f, 0.5f);
        svRt.sizeDelta = size;
        ScrollRect sr = sv.AddComponent<ScrollRect>();

        GameObject vp = new GameObject("Viewport", typeof(RectTransform));
        vp.transform.SetParent(sv.transform, false);
        RectTransform vpRt = vp.GetComponent<RectTransform>();
        vpRt.anchorMin = Vector2.zero; vpRt.anchorMax = Vector2.one;
        vpRt.offsetMin = Vector2.zero; vpRt.offsetMax = Vector2.zero;
        vp.AddComponent<RectMask2D>();
        vp.AddComponent<Image>().color = new Color(0, 0, 0, 0);

        GameObject content = new GameObject("Content", typeof(RectTransform));
        content.transform.SetParent(vp.transform, false);
        RectTransform cRt = content.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0f, 1f); cRt.anchorMax = new Vector2(1f, 1f);
        cRt.pivot = new Vector2(0.5f, 1f);
        cRt.anchoredPosition = Vector2.zero; cRt.sizeDelta = new Vector2(0f, 0f);
        var vlg = content.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 6f; vlg.padding = new RectOffset(10, 10, 8, 8);
        vlg.childControlWidth = true; vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;
        content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        sr.viewport = vpRt; sr.content = cRt;
        sr.horizontal = false; sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped;
        sr.scrollSensitivity = 40f;
        return cRt;
    }

    private void AddListRow(RectTransform content, string text, Color? swatch, Color textColor, float height = 46f, float fontSize = 15f)
    {
        GameObject row = new GameObject("Row", typeof(RectTransform));
        row.transform.SetParent(content, false);
        row.AddComponent<Image>().color = new Color(0.10f, 0.13f, 0.21f, 0.95f);
        var le = row.AddComponent<LayoutElement>();
        le.minHeight = height; le.preferredHeight = height;

        float left = 14f;
        if (swatch.HasValue)
        {
            GameObject sw = new GameObject("Swatch", typeof(RectTransform));
            sw.transform.SetParent(row.transform, false);
            RectTransform sRt = sw.GetComponent<RectTransform>();
            sRt.anchorMin = sRt.anchorMax = new Vector2(0f, 0.5f);
            sRt.pivot = new Vector2(0f, 0.5f);
            sRt.anchoredPosition = new Vector2(12f, 0f);
            sRt.sizeDelta = new Vector2(22f, 30f);
            sw.AddComponent<Image>().color = swatch.Value;
            left = 46f;
        }

        TextMeshProUGUI tmp = CreateText(row.transform, "Text", text, fontSize, FontStyles.Bold, textColor,
            Vector2.zero, new Vector2(100f, 30f), TextAlignmentOptions.MidlineLeft);
        RectTransform tr = tmp.rectTransform;
        tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(left, 4f); tr.offsetMax = new Vector2(-12f, -4f);
        tmp.enableAutoSizing = true; tmp.fontSizeMin = 11f; tmp.fontSizeMax = fontSize;
    }

    // ====================== MÀN CHỌN TRƯỚC TRẬN ======================
    private GameObject loadoutOverlay;
    private RectTransform loadoutBody;

    private static readonly string[] CharNames = { "Pháp Sư Áo Xanh", "Sát Thủ Bóng Đêm" };
    private static readonly string[] CharHints =
    {
        "Chắc tay, dễ làm quen  •  Lửa & Thánh",
        "Nhanh tay, hiểm hóc  •  Độc & Chảy máu"
    };
    private static readonly string[] MapNames = { "Hầm Ngục Cổ", "Hang Dung Nham" };

    private void OpenLoadoutScreen()
    {
        if (menuCanvas == null) return;
        if (loadoutOverlay == null) BuildLoadoutShell();
        loadoutOverlay.transform.SetAsLastSibling();
        loadoutOverlay.SetActive(true);
        RebuildLoadout();
    }

    private void BuildLoadoutShell()
    {
        loadoutOverlay = MakeOverlay(menuCanvas.transform, "Loadout_Overlay", "CHỌN TRƯỚC KHI VÀO TRẬN", out RectTransform win);
        loadoutBody = MakeBody(win, new Vector2(0f, 4f), new Vector2(900f, 440f));
        loadoutBody.GetComponent<Image>().color = new Color(0, 0, 0, 0); // chỉ làm khung chứa

        Button back = CreatePixelButton(win, "Loadout_Back", "BACK", PixelButtonStyle.SlateNeutral,
            new Vector2(-340f, -246f), new Vector2(180f, 46f), 18f, out _);
        back.onClick.AddListener(() => { AudioManager.Instance?.PlayBack(); loadoutOverlay.SetActive(false); RefreshMainRightSummary(); });

        Button start = CreatePixelButton(win, "Loadout_Start", "BẮT ĐẦU", PixelButtonStyle.GoldPrimary,
            new Vector2(320f, -246f), new Vector2(260f, 52f), 22f, out _);
        start.onClick.AddListener(() =>
        {
            AudioManager.Instance?.PlayConfirm();
            GameLibrary.BeginRun();
            loadoutOverlay.SetActive(false);
            EnterGameplaySceneSafely();
        });
    }

    private void RebuildLoadout()
    {
        ClearChildren(loadoutBody);

        // --- Nhân vật ---
        CreateText(loadoutBody, "L_Char", "NHÂN VẬT", 18f, FontStyles.Bold, new Color32(255, 224, 92, 255),
            new Vector2(0f, 200f), new Vector2(860f, 26f), TextAlignmentOptions.Center);
        for (int i = 0; i < 2; i++)
        {
            int idx = i;
            bool unlocked = PlayerProgressStore.IsCharacterUnlocked(idx);
            bool sel = unlocked && PlayerProgressStore.SelectedCharacterIndex == idx;
            Button b = CreatePixelButton(loadoutBody, "Char_" + i,
                (sel ? "[CHỌN] " : "") + CharNames[i] + "\n<size=78%>" + CharHints[i] + "</size>",
                sel ? PixelButtonStyle.GoldPrimary : PixelButtonStyle.SlateNeutral,
                new Vector2(i == 0 ? -222f : 222f, 148f), new Vector2(430f, 64f), 15f, out _);
            b.interactable = unlocked;
            b.onClick.AddListener(() => { PlayerProgressStore.SelectedCharacterIndex = idx; RebuildLoadout(); });
        }

        // --- Map ---
        CreateText(loadoutBody, "L_Map", "MAP", 18f, FontStyles.Bold, new Color32(255, 224, 92, 255),
            new Vector2(0f, 90f), new Vector2(860f, 26f), TextAlignmentOptions.Center);
        for (int i = 0; i < 2; i++)
        {
            int idx = i;
            bool sel = PlayerProgressStore.SelectedMapIndex == idx;
            Button b = CreatePixelButton(loadoutBody, "Map_" + i,
                (sel ? "[CHỌN] " : "") + "Map " + (i + 1) + ": " + MapNames[i],
                sel ? PixelButtonStyle.EmeraldSuccess : PixelButtonStyle.SlateNeutral,
                new Vector2(i == 0 ? -222f : 222f, 44f), new Vector2(430f, 52f), 16f, out _);
            b.onClick.AddListener(() => { PlayerProgressStore.SelectedMapIndex = idx; RebuildLoadout(); });
        }

        // --- Arcana khởi đầu ---
        CreateText(loadoutBody, "L_Arc", "ARCANA KHỞI ĐẦU (tùy chọn)", 18f, FontStyles.Bold, new Color32(255, 224, 92, 255),
            new Vector2(0f, -10f), new Vector2(860f, 26f), TextAlignmentOptions.Center);

        List<ArcanaCardConfig> deck = GetSanitizedArcanaDeck();
        string eq = PlayerProgressStore.EquippedArcanaId;
        bool none = string.IsNullOrEmpty(eq);

        Button noneBtn = CreatePixelButton(loadoutBody, "Arc_None", (none ? "[CHỌN] " : "") + "Không mang",
            none ? PixelButtonStyle.GoldPrimary : PixelButtonStyle.SlateNeutral,
            new Vector2(-352f, -62f), new Vector2(168f, 64f), 14f, out _);
        noneBtn.onClick.AddListener(() => { PlayerProgressStore.EquippedArcanaId = ""; RebuildLoadout(); });

        string desc = none ? "Không mang thẻ: +30% vàng thưởng." : "";
        int shown = Mathf.Min(deck.Count, 4);
        for (int i = 0; i < shown; i++)
        {
            ArcanaCardConfig card = deck[i];
            bool unlocked = PlayerProgressStore.IsArcanaUnlocked(card.arcanaId);
            bool isEq = unlocked && eq == card.arcanaId;
            if (isEq) desc = card.title + ": " + card.description;
            Button b = CreatePixelButton(loadoutBody, "Arc_" + i,
                (isEq ? "[CHỌN] " : (unlocked ? "" : "[KHÓA] ")) + card.title,
                isEq ? PixelButtonStyle.GoldPrimary : PixelButtonStyle.SlateNeutral,
                new Vector2(-176f + i * 176f, -62f), new Vector2(168f, 64f), 13f, out _);
            b.interactable = unlocked;
            string id = card.arcanaId;
            if (unlocked) b.onClick.AddListener(() => { PlayerProgressStore.EquippedArcanaId = id; RebuildLoadout(); });
        }

        CreateText(loadoutBody, "L_ArcDesc", desc, 13.5f, FontStyles.Bold, new Color32(195, 210, 232, 255),
            new Vector2(0f, -122f), new Vector2(860f, 50f), TextAlignmentOptions.Center);

        CreateText(loadoutBody, "L_Hint",
            "Arcana khóa sẽ mở khi tìm thấy trong Rương lúc đang chơi.",
            12f, FontStyles.Bold, new Color32(160, 175, 200, 255),
            new Vector2(0f, -176f), new Vector2(860f, 24f), TextAlignmentOptions.Center);
    }

    // ====================== THƯ VIỆN ======================
    private GameObject libraryOverlay;
    private RectTransform libraryBody;
    private Button[] libraryTabButtons;
    private int libraryTab;

    private void OpenLibraryScreen()
    {
        AudioManager.Instance?.PlayMenuTransition();
        if (menuCanvas == null) return;
        if (libraryOverlay == null) BuildLibraryShell();
        libraryOverlay.transform.SetAsLastSibling();
        libraryOverlay.SetActive(true);
        SelectLibraryTab(0);
    }

    private void BuildLibraryShell()
    {
        libraryOverlay = MakeOverlay(menuCanvas.transform, "Library_Overlay", "THƯ VIỆN", out RectTransform win);

        string[] tabs = { "Nâng cấp đã nhận", "Quái đã gặp", "Arcana" };
        libraryTabButtons = new Button[tabs.Length];
        for (int i = 0; i < tabs.Length; i++)
        {
            int idx = i;
            libraryTabButtons[i] = CreatePixelButton(win, "LibTab_" + i, tabs[i], PixelButtonStyle.SlateNeutral,
                new Vector2(-250f + i * 250f, 194f), new Vector2(240f, 40f), 15f, out _);
            libraryTabButtons[i].onClick.AddListener(() => SelectLibraryTab(idx));
        }

        libraryBody = MakeBody(win, new Vector2(0f, -12f), new Vector2(880f, 356f));

        Button back = CreatePixelButton(win, "Library_Back", "BACK", PixelButtonStyle.EmeraldSuccess,
            new Vector2(350f, -236f), new Vector2(180f, 46f), 18f, out _);
        back.onClick.AddListener(() => { AudioManager.Instance?.PlayBack(); libraryOverlay.SetActive(false); });
    }

    private void SelectLibraryTab(int idx)
    {
        libraryTab = idx;
        ClearChildren(libraryBody);
        for (int i = 0; i < libraryTabButtons.Length; i++)
            ApplyCustomButtonStyle(libraryTabButtons[i], i == idx ? PixelButtonStyle.GoldPrimary : PixelButtonStyle.SlateNeutral, 15f);

        RectTransform list = MakeScrollList(libraryBody, new Vector2(870f, 346f));
        Color cream = new Color32(235, 238, 248, 255);
        Color dim = new Color32(130, 140, 160, 255);

        if (idx == 0)
        {
            var total = GameLibrary.TotalUpgrades();
            var run = GameLibrary.LastRunUpgrades();
            if (total.Count == 0)
            {
                AddListRow(list, "Chưa nhận nâng cấp nào. Hãy vào trận và lên cấp!", null, dim);
                return;
            }
            var sorted = new List<KeyValuePair<string, int>>(total);
            sorted.Sort((a, b) => b.Value.CompareTo(a.Value));
            AddListRow(list, "Tổng cộng đã nhận (trong ngoặc: ván gần nhất)", null, new Color32(255, 218, 88, 255), 34f, 14f);
            foreach (var kv in sorted)
            {
                run.TryGetValue(kv.Key, out int rc);
                AddListRow(list, $"{kv.Key}   x{kv.Value}" + (rc > 0 ? $"   (ván gần nhất: {rc})" : ""), null, cream);
            }
        }
        else if (idx == 1)
        {
            foreach (var e in GameLibrary.AllEnemies)
            {
                bool seen = GameLibrary.HasSeen(e.id);
                string text = seen
                    ? $"{e.name}  —  Đã hạ: {GameLibrary.KillCount(e.id)}\n<size=80%>{e.desc}</size>"
                    : "???  —  Chưa gặp";
                AddListRow(list, text, seen ? e.color : new Color(0.25f, 0.27f, 0.33f), seen ? cream : dim, 60f, 15f);
            }
        }
        else
        {
            AddListRow(list, "Đang mang", null, new Color32(255, 218, 88, 255), 34f, 14f);
            var cur = GameLibrary.CurrentArcanaNames();
            if (cur.Count == 0) AddListRow(list, "Không có arcana nào (ván gần nhất).", null, dim);
            foreach (var n in cur) AddListRow(list, n, new Color32(255, 218, 88, 255), cream);

            AddListRow(list, "Kho arcana", null, new Color32(255, 218, 88, 255), 34f, 14f);
            foreach (var card in GetSanitizedArcanaDeck())
            {
                bool unlocked = PlayerProgressStore.IsArcanaUnlocked(card.arcanaId);
                bool isEq = unlocked && PlayerProgressStore.EquippedArcanaId == card.arcanaId;
                string tag = !unlocked ? "[KHÓA]" : (isEq ? "[ĐANG TRANG BỊ]" : "[ĐÃ MỞ]");
                AddListRow(list, $"{tag} {card.title}\n<size=80%>{card.description}</size>", null, unlocked ? cream : dim, 58f, 15f);
            }
        }
    }
}
