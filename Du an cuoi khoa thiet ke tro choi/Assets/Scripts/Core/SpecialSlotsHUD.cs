using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD ô vũ khí đặc biệt: hiện số ô đang dùng / số ô tối đa, và số ô có thể mở thêm (tối đa 6).
/// Một hàng ô DÙNG CHUNG cho vũ khí đặc biệt thường và vũ khí rương (khung vàng = vũ khí rương).
/// Tự tạo khi SpecialWeaponManager khởi động, không cần đặt vào scene. Nằm giữa mép trái màn hình.
/// Ô trống để dạng khung mờ, ô chưa mở (cần thẻ "Mở Rộng") để dạng khóa mờ hơn.
/// </summary>
public class SpecialSlotsHUD : MonoBehaviour
{
    private const int HardMaxSlots = 6;
    private const float SlotSize = 46f;
    private const float Gap = 6f;

    private static SpecialSlotsHUD instance;

    private RectTransform root;
    private TextMeshProUGUI normalTitle;
    private readonly Slot[] normalSlots = new Slot[HardMaxSlots];
    private string lastSignature = "";
    private float nextRefresh;

    private class Slot
    {
        public Image frame, icon;
        public TextMeshProUGUI level;
    }

    public static void EnsureExists()
    {
        if (instance != null) return;
        GameObject go = new GameObject("SpecialSlotsHUD");
        instance = go.AddComponent<SpecialSlotsHUD>();
    }

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        Build();
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void Build()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        GameObject rootObj = new GameObject("Root", typeof(RectTransform));
        rootObj.transform.SetParent(transform, false);
        root = rootObj.GetComponent<RectTransform>();
        root.anchorMin = root.anchorMax = new Vector2(0f, 0.5f);
        root.pivot = new Vector2(0f, 0.5f);
        root.anchoredPosition = new Vector2(14f, -20f);
        root.sizeDelta = new Vector2(HardMaxSlots * (SlotSize + Gap), 90f);

        // nền bán trong suốt phía sau để chữ luôn đọc được
        Image bg = rootObj.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.35f);
        bg.raycastTarget = false;

        normalTitle = MakeText("TitleNormal", new Vector2(8f, -6f), 14f);
        for (int i = 0; i < HardMaxSlots; i++)
            normalSlots[i] = MakeSlot("N" + i, new Vector2(8f + i * (SlotSize + Gap), -30f));

    }

    private TextMeshProUGUI MakeText(string name, Vector2 pos, float size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(root, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(HardMaxSlots * (SlotSize + Gap) - 8f, 22f);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.fontSize = size;
        t.fontStyle = FontStyles.Bold;
        t.color = new Color(1f, 0.92f, 0.55f, 1f);
        t.alignment = TextAlignmentOptions.MidlineLeft;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    private Slot MakeSlot(string name, Vector2 pos)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(root, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(SlotSize, SlotSize);

        Slot s = new Slot();
        s.frame = go.AddComponent<Image>();
        s.frame.raycastTarget = false;

        GameObject ic = new GameObject("Icon", typeof(RectTransform));
        ic.transform.SetParent(go.transform, false);
        RectTransform irt = ic.GetComponent<RectTransform>();
        irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
        irt.offsetMin = new Vector2(5f, 5f); irt.offsetMax = new Vector2(-5f, -5f);
        s.icon = ic.AddComponent<Image>();
        s.icon.preserveAspect = true;
        s.icon.raycastTarget = false;

        GameObject lv = new GameObject("Level", typeof(RectTransform));
        lv.transform.SetParent(go.transform, false);
        RectTransform lrt = lv.GetComponent<RectTransform>();
        lrt.anchorMin = new Vector2(0f, 0f); lrt.anchorMax = new Vector2(1f, 0f);
        lrt.pivot = new Vector2(0.5f, 0f);
        lrt.anchoredPosition = new Vector2(0f, 1f);
        lrt.sizeDelta = new Vector2(0f, 16f);
        s.level = lv.AddComponent<TextMeshProUGUI>();
        s.level.fontSize = 11f;
        s.level.fontStyle = FontStyles.Bold;
        s.level.alignment = TextAlignmentOptions.Center;
        s.level.color = Color.white;
        s.level.raycastTarget = false;
        return s;
    }

    private void Update()
    {
        if (root != null)
        {
            // Ẩn khi game đang dừng (bảng lên cấp, menu tạm dừng, mở rương) để không đè lên các bảng đó
            bool show = Time.timeScale > 0f;
            if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
        }

        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + 0.2f;

        SpecialWeaponManager mgr = SpecialWeaponManager.Instance;
        if (mgr == null || root == null) return;

        // Chỉ vẽ lại khi có thay đổi
        StringBuilder sb = new StringBuilder();
        sb.Append(mgr.MaxSlots).Append('|');
        for (int i = 0; i < mgr.equipped.Count; i++)
            sb.Append(mgr.equipped[i].data != null ? mgr.equipped[i].data.GetInstanceID() : 0).Append(':').Append(mgr.equipped[i].level).Append(',');
        string sig = sb.ToString();
        if (sig == lastSignature) return;
        lastSignature = sig;

        Refresh(mgr);
    }

    private void Refresh(SpecialWeaponManager mgr)
    {
        int max = mgr.MaxSlots;
        int used = mgr.equipped.Count;

        string extra = max < HardMaxSlots ? "  (mở thêm tới " + HardMaxSlots + ")" : "  (tối đa)";
        normalTitle.text = "VŨ KHÍ ĐẶC BIỆT  " + used + "/" + max + extra;

        int n = 0;
        for (int i = 0; i < mgr.equipped.Count && n < HardMaxSlots; i++)
            Fill(normalSlots[n++], mgr.equipped[i], mgr.equipped[i].data.chestOnly);

        for (; n < HardMaxSlots; n++) Empty(normalSlots[n], n >= max);
    }

    private static void Fill(Slot s, SpecialWeaponManager.ActiveSpecial a, bool chest)
    {
        Color col = a.data.color;
        s.frame.color = chest ? new Color(1f, 0.78f, 0.25f, 0.95f) : new Color(col.r * 0.6f, col.g * 0.6f, col.b * 0.6f, 0.95f);
        // Ưu tiên icon gán trong asset, rồi icon pixel art theo tên (Resources/Sprites/SpecialWeapons/<Kind>.png)
        Sprite art = a.data.icon != null ? a.data.icon : ArtLookup.Try("SpecialWeapons", a.data.kind.ToString());
        Sprite sp = art != null ? art : SpecialFx.Circle;
        s.icon.sprite = sp;
        s.icon.color = art != null ? Color.white : col;
        s.icon.enabled = true;
        s.level.color = Color.white;
        s.level.text = a.level >= a.data.maxLevel ? "MAX" : "Lv" + a.level;
    }

    private static void Empty(Slot s, bool locked)
    {
        s.frame.color = locked ? new Color(0.1f, 0.1f, 0.12f, 0.35f) : new Color(0.25f, 0.28f, 0.34f, 0.8f);
        s.icon.enabled = false;
        s.level.text = locked ? "khóa" : "";
        s.level.color = locked ? new Color(1f, 1f, 1f, 0.35f) : Color.white;
    }
}
