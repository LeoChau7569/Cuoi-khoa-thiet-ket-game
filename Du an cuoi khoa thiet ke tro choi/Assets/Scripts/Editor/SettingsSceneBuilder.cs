#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu: Survivor2D > Settings > Create Settings Scene
/// Dựng scene "Settings" bằng object + sprite THẬT (không vẽ bằng code lúc chạy) và bố cục tự co giãn:
///  - CanvasScaler "Expand" 1920x1080 -> cửa sổ luôn nằm trọn trong màn hình ở mọi tỉ lệ (4:3, 16:9, 21:9...)
///  - Layout Group + ScrollRect -> thêm / xóa hàng chỉ cần nhân đôi hoặc xóa object, không phải tính tọa độ
/// </summary>
public static class SettingsSceneBuilder
{
    private static TMP_FontAsset font;

    [MenuItem("Survivor2D/Settings/Create Settings Scene")]
    public static void CreateSettingsScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        string folder = FindScenesFolder();
        string path = folder + "/" + SettingsSceneLauncher.SceneName + ".unity";

        if (File.Exists(path) &&
            !EditorUtility.DisplayDialog("Settings scene đã tồn tại",
                "Đã có " + path + ".\nTạo lại sẽ GHI ĐÈ mọi chỉnh sửa của bạn trong scene này. Tiếp tục?", "Ghi đè", "Hủy"))
            return;

        PixelThemeSpriteExporter.EnsureExported();
        font = FindPixelFont();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        BuildAll();
        EditorSceneManager.SaveScene(scene, path);
        AddToBuildSettings(path);

        AssetDatabase.Refresh();
        Debug.Log("[Survivor2D] Đã tạo scene Settings tại " + path + " và thêm vào Build Settings."
            + (font == null ? " (Chưa tìm thấy font pixel: gán TMP Font Asset vào 'Font Override' trên Settings_Canvas.)" : ""));
    }

    private static string FindScenesFolder()
    {
        string[] guids = AssetDatabase.FindAssets("t:Scene SampleScene");
        if (guids.Length > 0)
        {
            string p = AssetDatabase.GUIDToAssetPath(guids[0]);
            return Path.GetDirectoryName(p).Replace('\\', '/');
        }
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
        return "Assets/Scenes";
    }

    private static void AddToBuildSettings(string path)
    {
        List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        for (int i = 0; i < list.Count; i++)
            if (list[i].path == path) return;
        list.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    private static TMP_FontAsset FindPixelFont()
    {
        string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
        for (int i = 0; i < guids.Length; i++)
        {
            string p = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (p.ToLowerInvariant().Contains("pixel"))
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(p);
        }
        return null;
    }

    private static Sprite Sp(string spriteName)
    {
        return PixelThemeSpriteExporter.Get(spriteName);
    }

    // ═════════════════════════ DỰNG GIAO DIỆN ═════════════════════════

    private static void BuildAll()
    {
        // ── Canvas: Expand 1920x1080 => luôn thấy trọn khung thiết kế ở mọi tỉ lệ màn hình ──
        GameObject canvasGo = new GameObject("Settings_Canvas", typeof(RectTransform));
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        canvasGo.AddComponent<GraphicRaycaster>();
        SettingsSceneController ctrl = canvasGo.AddComponent<SettingsSceneController>();

        // ── Lớp tối nền phủ kín màn hình (stretch) ──
        GameObject overlay = NewUI("Overlay", canvasGo.transform);
        Stretch(overlay.GetComponent<RectTransform>());
        overlay.AddComponent<Image>().color = new Color(0.02f, 0.03f, 0.06f, 0.78f);

        // ── Cửa sổ chính: neo giữa, 1100 x 660 ──
        GameObject window = NewUI("Window", overlay.transform);
        RectTransform winRt = window.GetComponent<RectTransform>();
        winRt.anchorMin = winRt.anchorMax = new Vector2(0.5f, 0.5f);
        winRt.sizeDelta = new Vector2(1100f, 660f);
        SetSliced(window.AddComponent<Image>(), Sp("Panel_Gold"));

        // Header: neo dọc mép trên, kéo giãn ngang
        GameObject header = NewUI("Header", window.transform);
        RectTransform hRt = header.GetComponent<RectTransform>();
        hRt.anchorMin = new Vector2(0f, 1f);
        hRt.anchorMax = new Vector2(1f, 1f);
        hRt.offsetMin = new Vector2(0f, -88f);
        hRt.offsetMax = Vector2.zero;
        TextMeshProUGUI title = NewText(header.transform, "Title", "SETTINGS", 38f, FontStyles.Bold,
            PixelArtUITheme.GoldHighlight, TextAlignmentOptions.Center);
        Stretch(title.rectTransform);

        Button closeX = NewButton(header.transform, "CloseX", "", "Crimson", 18f);
        RectTransform cRt = closeX.GetComponent<RectTransform>();
        cRt.anchorMin = cRt.anchorMax = new Vector2(1f, 0.5f);
        cRt.pivot = new Vector2(1f, 0.5f);
        cRt.anchoredPosition = new Vector2(-28f, 0f);
        cRt.sizeDelta = new Vector2(52f, 52f);
        GameObject cross = NewUI("Cross", closeX.transform);
        RectTransform crossRt = cross.GetComponent<RectTransform>();
        crossRt.anchorMin = crossRt.anchorMax = new Vector2(0.5f, 0.5f);
        crossRt.sizeDelta = new Vector2(26f, 26f);
        Image crossImg = cross.AddComponent<Image>();
        crossImg.sprite = Sp("Icon_Close");
        crossImg.raycastTarget = false;

        // ── Thân: sidebar + nội dung, xếp ngang bằng HorizontalLayoutGroup ──
        GameObject body = NewUI("Body", window.transform);
        RectTransform bRt = body.GetComponent<RectTransform>();
        bRt.anchorMin = Vector2.zero;
        bRt.anchorMax = Vector2.one;
        bRt.offsetMin = new Vector2(36f, 110f);
        bRt.offsetMax = new Vector2(-36f, -96f);
        HorizontalLayoutGroup bodyLayout = body.AddComponent<HorizontalLayoutGroup>();
        bodyLayout.spacing = 22f;
        bodyLayout.childControlWidth = true;
        bodyLayout.childControlHeight = true;
        bodyLayout.childForceExpandWidth = false;
        bodyLayout.childForceExpandHeight = true;

        // Sidebar (tab dọc)
        GameObject sidebar = NewUI("Sidebar", body.transform);
        SetSliced(sidebar.AddComponent<Image>(), Sp("Panel_Slate"));
        AddLayoutElement(sidebar, prefW: 260f, flexW: 0f);
        VerticalLayoutGroup sideLayout = sidebar.AddComponent<VerticalLayoutGroup>();
        sideLayout.padding = new RectOffset(18, 18, 20, 20);
        sideLayout.spacing = 16f;
        sideLayout.childControlWidth = true;
        sideLayout.childControlHeight = true;
        sideLayout.childForceExpandWidth = true;
        sideLayout.childForceExpandHeight = false;

        string[] tabNames = { "Audio", "Graphics", "Gameplay", "Controls" };
        Button[] tabButtons = new Button[tabNames.Length];
        for (int i = 0; i < tabNames.Length; i++)
        {
            Button tab = NewButton(sidebar.transform, "Tab_" + tabNames[i], tabNames[i], "Slate", 24f);
            AddLayoutElement(tab.gameObject, prefH: 68f);
            // Tab đổi sprite theo trạng thái nên dùng ColorTint cho hover/nhấn
            tab.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = tab.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.6f, 0.6f, 0.6f, 1f);
            cb.fadeDuration = 0.08f;
            tab.colors = cb;
            tabButtons[i] = tab;
        }

        // Khung nội dung (co giãn chiếm phần còn lại)
        GameObject content = NewUI("Content", body.transform);
        SetSliced(content.AddComponent<Image>(), Sp("Panel_Slate"));
        AddLayoutElement(content, flexW: 1f);

        RectTransform audioContent = NewScrollPage("Page_Audio", content.transform, out GameObject pageAudio);
        RectTransform graphicsContent = NewScrollPage("Page_Graphics", content.transform, out GameObject pageGraphics);
        RectTransform gameplayContent = NewScrollPage("Page_Gameplay", content.transform, out GameObject pageGameplay);
        RectTransform controlsContent = NewScrollPage("Page_Controls", content.transform, out GameObject pageControls);

        // ── Trang AUDIO ──
        NewVolumeRow(audioContent, "Master Volume", AudioChannel.Master);
        NewSubHeader(audioContent, "GAMEPLAY AUDIO (NHÓM ĐỘC LẬP)");
        NewVolumeRow(audioContent, "Weapon Sounds", AudioChannel.Weapons);
        NewVolumeRow(audioContent, "Enemy Sounds", AudioChannel.Enemies);
        NewVolumeRow(audioContent, "EXP & Level Up", AudioChannel.Exp);
        NewVolumeRow(audioContent, "Chest & Rewards", AudioChannel.ItemsRewards);
        Button fullMixer = NewButton(audioContent, "OpenFullMixerBtn", "OPEN FULL 10-CHANNEL AUDIO MIXER", "Emerald", 18f);
        AddLayoutElement(fullMixer.gameObject, prefH: 56f);

        // ── Trang GRAPHICS ──
        NewSubHeader(graphicsContent, "GRAPHICS & PIXEL RENDERING");
        NewToggleRow(graphicsContent, "Display Mode", SettingsToggleKind.Fullscreen);
        NewToggleRow(graphicsContent, "Target Frame Rate", SettingsToggleKind.TargetFps);
        NewToggleRow(graphicsContent, "Camera Screen Shake", SettingsToggleKind.ScreenShake);
        NewInfoRow(graphicsContent, "Pixel Filter Mode", "POINT (PIXEL-PERFECT)");

        // ── Trang GAMEPLAY ──
        NewSubHeader(gameplayContent, "GAMEPLAY & COMBAT OPTIONS");
        NewInfoRow(gameplayContent, "Auto-Aim & Auto-Fire", "ACTIVE (8-DIRECTIONAL)");
        NewToggleRow(gameplayContent, "Damage Numbers Popup", SettingsToggleKind.DamageNumbers);
        NewToggleRow(gameplayContent, "Auto-Pause On Focus Loss", SettingsToggleKind.AutoPauseOnFocusLoss);
        NewInfoRow(gameplayContent, "Run Duration & Boss", "30:00 MIN  |  BOSS AT 30:00");

        // ── Trang CONTROLS ──
        NewSubHeader(controlsContent, "CONTROLS & KEYBINDINGS");
        NewInfoRow(controlsContent, "Move Character (8-Dir)", "W A S D  /  ARROW KEYS");
        NewInfoRow(controlsContent, "Weapon Fire & Aim", "AUTOMATIC NEAREST TARGET");
        NewInfoRow(controlsContent, "Pause / Audio Settings", "ESC  /  HUD PAUSE BUTTON");
        NewInfoRow(controlsContent, "Chest & Card Selection", "LEFT MOUSE CLICK");

        pageGraphics.SetActive(false);
        pageGameplay.SetActive(false);
        pageControls.SetActive(false);

        // ── Footer: neo mép dưới, nút căn phải bằng HorizontalLayoutGroup ──
        GameObject footer = NewUI("Footer", window.transform);
        RectTransform fRt = footer.GetComponent<RectTransform>();
        fRt.anchorMin = new Vector2(0f, 0f);
        fRt.anchorMax = new Vector2(1f, 0f);
        fRt.offsetMin = Vector2.zero;
        fRt.offsetMax = new Vector2(0f, 100f);
        HorizontalLayoutGroup fl = footer.AddComponent<HorizontalLayoutGroup>();
        fl.padding = new RectOffset(36, 40, 22, 22);
        fl.spacing = 22f;
        fl.childAlignment = TextAnchor.MiddleRight;
        fl.childControlWidth = true;
        fl.childControlHeight = true;
        fl.childForceExpandWidth = false;
        fl.childForceExpandHeight = true;

        Button resetBtn = NewButton(footer.transform, "ResetBtn", "Reset", "Slate", 22f);
        AddLayoutElement(resetBtn.gameObject, prefW: 220f);
        Button backBtn = NewButton(footer.transform, "BackBtn", "Back", "Gold", 24f);
        AddLayoutElement(backBtn.gameObject, prefW: 240f);

        // ── Nối tham chiếu cho SettingsSceneController ──
        SetRef(ctrl, "windowRoot", overlay);
        SetRef(ctrl, "animatedWindow", window.transform);
        SetRef(ctrl, "closeButton", closeX);
        SetRef(ctrl, "backButton", backBtn);
        SetRef(ctrl, "resetButton", resetBtn);
        SetRef(ctrl, "openFullMixerButton", fullMixer);
        SetRef(ctrl, "tabActiveSprite", Sp("Btn_Gold_Normal"));
        SetRef(ctrl, "tabInactiveSprite", Sp("Btn_Slate_Normal"));
        SetRefArray(ctrl, "tabButtons", tabButtons);
        SetRefArray(ctrl, "tabPages", new Object[] { pageAudio, pageGraphics, pageGameplay, pageControls });
        if (font != null) SetRef(ctrl, "fontOverride", font);
    }

    // ═════════════════════════ THÀNH PHẦN CƠ BẢN ═════════════════════════

    private static GameObject NewUI(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void SetSliced(Image img, Sprite sp)
    {
        img.sprite = sp;
        img.type = (sp != null && sp.border.sqrMagnitude > 0f) ? Image.Type.Sliced : Image.Type.Simple;
    }

    private static LayoutElement AddLayoutElement(GameObject go, float prefW = -1f, float prefH = -1f,
        float minW = -1f, float minH = -1f, float flexW = -1f, float flexH = -1f)
    {
        LayoutElement le = go.GetComponent<LayoutElement>();
        if (le == null) le = go.AddComponent<LayoutElement>();
        if (prefW >= 0f) le.preferredWidth = prefW;
        if (prefH >= 0f) le.preferredHeight = prefH;
        if (minW >= 0f) le.minWidth = minW;
        if (minH >= 0f) le.minHeight = minH;
        if (flexW >= 0f) le.flexibleWidth = flexW;
        if (flexH >= 0f) le.flexibleHeight = flexH;
        return le;
    }

    private static TextMeshProUGUI NewText(Transform parent, string name, string text, float size, FontStyles style,
        Color color, TextAlignmentOptions align)
    {
        GameObject go = NewUI(name, parent);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
        tmp.raycastTarget = false;
        return tmp;
    }

    /// <summary>Nút dùng sprite thật: Btn_{style}_Normal/Hover/Pressed + Btn_Disabled (SpriteSwap).</summary>
    private static Button NewButton(Transform parent, string name, string label, string style, float fontSize)
    {
        GameObject go = NewUI(name, parent);
        Image img = go.AddComponent<Image>();
        SetSliced(img, Sp("Btn_" + style + "_Normal"));

        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.SpriteSwap;
        btn.spriteState = new SpriteState
        {
            highlightedSprite = Sp("Btn_" + style + "_Hover"),
            pressedSprite = Sp("Btn_" + style + "_Pressed"),
            selectedSprite = Sp("Btn_" + style + "_Hover"),
            disabledSprite = Sp("Btn_Disabled")
        };

        Color textColor = style == "Gold" ? new Color32(36, 20, 4, 255) : PixelArtUITheme.TextCream;
        TextMeshProUGUI tmp = NewText(go.transform, "Label", label, fontSize, FontStyles.Bold, textColor, TextAlignmentOptions.Center);
        Stretch(tmp.rectTransform);
        return btn;
    }

    /// <summary>Trang cuộn: ScrollRect + Viewport(RectMask2D) + Content(VerticalLayoutGroup + ContentSizeFitter).</summary>
    private static RectTransform NewScrollPage(string name, Transform parent, out GameObject pageRoot)
    {
        GameObject page = NewUI(name, parent);
        RectTransform pRt = page.GetComponent<RectTransform>();
        pRt.anchorMin = Vector2.zero;
        pRt.anchorMax = Vector2.one;
        pRt.offsetMin = new Vector2(16f, 16f);
        pRt.offsetMax = new Vector2(-16f, -16f);

        GameObject viewport = NewUI("Viewport", page.transform);
        Stretch(viewport.GetComponent<RectTransform>());
        viewport.AddComponent<RectMask2D>();

        GameObject contentGo = NewUI("Content", viewport.transform);
        RectTransform cRt = contentGo.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0f, 1f);
        cRt.anchorMax = new Vector2(1f, 1f);
        cRt.pivot = new Vector2(0.5f, 1f);
        cRt.anchoredPosition = Vector2.zero;
        cRt.sizeDelta = Vector2.zero;

        VerticalLayoutGroup vl = contentGo.AddComponent<VerticalLayoutGroup>();
        vl.padding = new RectOffset(8, 8, 8, 8);
        vl.spacing = 14f;
        vl.childAlignment = TextAnchor.UpperCenter;
        vl.childControlWidth = true;
        vl.childControlHeight = true;
        vl.childForceExpandWidth = true;
        vl.childForceExpandHeight = false;

        ContentSizeFitter fitter = contentGo.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

        ScrollRect sr = page.AddComponent<ScrollRect>();
        sr.viewport = viewport.GetComponent<RectTransform>();
        sr.content = cRt;
        sr.horizontal = false;
        sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped;
        sr.scrollSensitivity = 40f;

        pageRoot = page;
        return cRt;
    }

    private static void NewSubHeader(Transform parent, string text)
    {
        TextMeshProUGUI t = NewText(parent, "Header", text, 22f, FontStyles.Bold, PixelArtUITheme.GoldHighlight, TextAlignmentOptions.Left);
        AddLayoutElement(t.gameObject, prefH: 38f);
    }

    private static GameObject NewRowBase(Transform parent, string name, float height)
    {
        GameObject row = NewUI(name, parent);
        row.AddComponent<Image>().color = new Color(0.11f, 0.14f, 0.22f, 0.9f);
        AddLayoutElement(row, prefH: height);

        HorizontalLayoutGroup hl = row.AddComponent<HorizontalLayoutGroup>();
        hl.padding = new RectOffset(20, 20, 6, 6);
        hl.spacing = 16f;
        hl.childAlignment = TextAnchor.MiddleLeft;
        hl.childControlWidth = true;
        hl.childControlHeight = true;
        hl.childForceExpandWidth = false;
        hl.childForceExpandHeight = false;
        return row;
    }

    private static void NewToggleRow(Transform parent, string title, SettingsToggleKind kind)
    {
        GameObject row = NewRowBase(parent, "Row_" + kind, 64f);
        TextMeshProUGUI t = NewText(row.transform, "Title", title, 21f, FontStyles.Bold, PixelArtUITheme.TextCream, TextAlignmentOptions.Left);
        AddLayoutElement(t.gameObject, flexW: 1f, minW: 120f, prefH: 40f);

        Button btn = NewButton(row.transform, "ValBtn", "", "Emerald", 18f);
        AddLayoutElement(btn.gameObject, prefW: 320f, prefH: 46f);

        SettingsToggleRow comp = row.AddComponent<SettingsToggleRow>();
        SetEnum(comp, "kind", (int)kind);
        SetRef(comp, "button", btn);
        SetRef(comp, "valueText", btn.GetComponentInChildren<TextMeshProUGUI>());
    }

    private static void NewInfoRow(Transform parent, string title, string value)
    {
        GameObject row = NewRowBase(parent, "Info_" + title, 64f);
        TextMeshProUGUI t = NewText(row.transform, "Title", title, 21f, FontStyles.Bold, PixelArtUITheme.TextCream, TextAlignmentOptions.Left);
        AddLayoutElement(t.gameObject, flexW: 1f, minW: 120f, prefH: 40f);

        Button btn = NewButton(row.transform, "ValBtn", value, "Slate", 18f);
        AddLayoutElement(btn.gameObject, prefW: 320f, prefH: 46f);
        btn.interactable = false; // chỉ hiển thị thông tin
    }

    private static void NewVolumeRow(Transform parent, string label, AudioChannel ch)
    {
        GameObject row = NewRowBase(parent, "Row_" + ch, 58f);

        TextMeshProUGUI lbl = NewText(row.transform, "Label", label, 21f, FontStyles.Bold, PixelArtUITheme.TextCream, TextAlignmentOptions.Left);
        AddLayoutElement(lbl.gameObject, prefW: 250f, minW: 120f, prefH: 36f);

        // Thanh trượt: dùng sprite thật, co giãn theo chiều ngang còn lại
        GameObject sliderObj = NewUI("Slider", row.transform);
        SetSliced(sliderObj.AddComponent<Image>(), Sp("Slider_Track"));
        AddLayoutElement(sliderObj, minW: 140f, prefW: 260f, flexW: 1f, prefH: 24f);

        GameObject fillArea = NewUI("FillArea", sliderObj.transform);
        RectTransform faRt = fillArea.GetComponent<RectTransform>();
        Stretch(faRt);
        faRt.offsetMin = new Vector2(4f, 4f);
        faRt.offsetMax = new Vector2(-4f, -4f);

        GameObject fill = NewUI("Fill", fillArea.transform);
        Image fillImg = fill.AddComponent<Image>();
        fillImg.sprite = Sp("Slider_Fill");
        fillImg.color = new Color32(56, 182, 255, 255);

        GameObject handleArea = NewUI("HandleArea", sliderObj.transform);
        RectTransform haRt = handleArea.GetComponent<RectTransform>();
        Stretch(haRt);
        haRt.offsetMin = new Vector2(9f, 0f);
        haRt.offsetMax = new Vector2(-9f, 0f);

        GameObject handle = NewUI("Handle", handleArea.transform);
        handle.GetComponent<RectTransform>().sizeDelta = new Vector2(18f, 32f);
        Image knob = handle.AddComponent<Image>();
        knob.sprite = Sp("Slider_Knob");

        Slider slider = sliderObj.AddComponent<Slider>();
        slider.fillRect = fill.GetComponent<RectTransform>();
        slider.handleRect = handle.GetComponent<RectTransform>();
        slider.targetGraphic = knob;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;

        TextMeshProUGUI pct = NewText(row.transform, "Pct", "100%", 20f, FontStyles.Bold, PixelArtUITheme.GoldHighlight, TextAlignmentOptions.Right);
        AddLayoutElement(pct.gameObject, prefW: 84f, prefH: 36f);

        Button mute = NewButton(row.transform, "Mute", "", "Slate", 14f);
        AddLayoutElement(mute.gameObject, prefW: 50f, prefH: 42f);
        GameObject icon = NewUI("Icon", mute.transform);
        RectTransform iRt = icon.GetComponent<RectTransform>();
        iRt.anchorMin = iRt.anchorMax = new Vector2(0.5f, 0.5f);
        iRt.sizeDelta = new Vector2(26f, 26f);
        Image iconImg = icon.AddComponent<Image>();
        iconImg.sprite = Sp("Icon_SpeakerOn");
        iconImg.raycastTarget = false;

        SettingsVolumeRow comp = row.AddComponent<SettingsVolumeRow>();
        SetEnum(comp, "channel", (int)ch);
        SetRef(comp, "slider", slider);
        SetRef(comp, "percentText", pct);
        SetRef(comp, "muteButton", mute);
        SetRef(comp, "muteIcon", iconImg);
        SetRef(comp, "speakerOnSprite", Sp("Icon_SpeakerOn"));
        SetRef(comp, "speakerMutedSprite", Sp("Icon_SpeakerMuted"));
    }

    // ═════════════════════════ GHI TRƯỜNG SERIALIZED ═════════════════════════

    private static void SetRef(Object target, string field, Object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null) { Debug.LogWarning("Không tìm thấy trường " + field + " trên " + target.GetType().Name); return; }
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetRefArray(Object target, string field, Object[] values)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null) { Debug.LogWarning("Không tìm thấy trường " + field + " trên " + target.GetType().Name); return; }
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetEnum(Object target, string field, int index)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null) return;
        p.enumValueIndex = index;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
#endif
