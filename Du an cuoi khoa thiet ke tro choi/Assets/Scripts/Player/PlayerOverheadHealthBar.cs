using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Thanh máu World-Space gắn ngay trên đầu Player (giống thanh máu trên đầu Elite),
/// luôn đi theo Player 100% ở mọi góc map và tự ẩn thanh máu UI tâm màn hình cũ.
/// </summary>
public class PlayerOverheadHealthBar : MonoBehaviour
{
    [Header("Kích thước & Vị trí trên đầu Player")]
    [SerializeField] private float barWidth = 1.45f;
    [SerializeField] private float barHeight = 0.20f;
    [SerializeField] private float heightPadding = 0.25f;

    private GameObject hpBarRoot;
    private Transform fillPivot;
    private SpriteRenderer fillRenderer;
    private SpriteRenderer spriteRenderer;
    private static Sprite cachedWhiteSprite;

    private PropertyInfo propCurrentHp;
    private PropertyInfo propMaxHp;
    private FieldInfo fieldCurrentHp;
    private FieldInfo fieldMaxHp;
    private bool reflectionCached = false;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>() ?? GetComponentInChildren<SpriteRenderer>();
        BuildOverheadBar();
    }

    private void Start()
    {
        HideLegacyCenterScreenHpBar();
        UpdateBarPositionAndScale();
        UpdateHpFill();
    }

    private void LateUpdate()
    {
        UpdateBarPositionAndScale();
        UpdateHpFill();
    }

    private void BuildOverheadBar()
    {
        if (hpBarRoot != null) return;

        hpBarRoot = new GameObject("Player_OverheadHealthBar");
        hpBarRoot.transform.SetParent(transform, false);

        Sprite whitePx = GetWhitePixelSprite();

        // Viền ngoài tối màu
        GameObject borderObj = new GameObject("Border");
        borderObj.transform.SetParent(hpBarRoot.transform, false);
        borderObj.transform.localScale = new Vector3(barWidth + 0.08f, barHeight + 0.07f, 1f);
        SpriteRenderer borderSr = borderObj.AddComponent<SpriteRenderer>();
        borderSr.sprite = whitePx;
        borderSr.color = new Color(0.05f, 0.08f, 0.05f, 0.96f);
        borderSr.sortingOrder = 30;

        // Nền thanh máu
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(hpBarRoot.transform, false);
        bgObj.transform.localScale = new Vector3(barWidth, barHeight, 1f);
        SpriteRenderer bgSr = bgObj.AddComponent<SpriteRenderer>();
        bgSr.sprite = whitePx;
        bgSr.color = new Color(0.18f, 0.06f, 0.06f, 0.92f);
        bgSr.sortingOrder = 31;

        // Điểm neo bên trái để co giãn thanh máu từ trái sang phải
        GameObject pivotObj = new GameObject("FillPivot");
        pivotObj.transform.SetParent(hpBarRoot.transform, false);
        pivotObj.transform.localPosition = new Vector3(-barWidth * 0.5f, 0f, 0f);
        fillPivot = pivotObj.transform;

        GameObject fillObj = new GameObject("Fill");
        fillObj.transform.SetParent(pivotObj.transform, false);
        fillObj.transform.localPosition = new Vector3(barWidth * 0.5f, 0f, 0f);
        fillObj.transform.localScale = new Vector3(barWidth, barHeight, 1f);
        fillRenderer = fillObj.AddComponent<SpriteRenderer>();
        fillRenderer.sprite = whitePx;
        fillRenderer.color = new Color(0.18f, 0.92f, 0.28f, 1f);
        fillRenderer.sortingOrder = 32;
    }

    private CharacterSkin skin;

    private void UpdateBarPositionAndScale()
    {
        if (hpBarRoot == null) return;
        if (skin == null) skin = GetComponent<CharacterSkin>();

        // Thanh máu là con của Player (không bị lật) -> đặt theo đỉnh đầu thật của sprite, tính bằng toạ độ thế giới
        Vector3 ls = transform.lossyScale;
        float sx = Mathf.Max(0.01f, Mathf.Abs(ls.x));
        float sy = Mathf.Max(0.01f, Mathf.Abs(ls.y));
        hpBarRoot.transform.localScale = new Vector3(1f / sx, 1f / sy, 1f);

        float topY;
        if (skin != null) topY = skin.HeadTopWorldY;
        else if (spriteRenderer != null && spriteRenderer.enabled && spriteRenderer.bounds.size.y > 0.1f) topY = spriteRenderer.bounds.max.y;
        else topY = transform.position.y + 0.9f;

        float worldY = topY + heightPadding;
        hpBarRoot.transform.position = new Vector3(transform.position.x, worldY, transform.position.z);
        hpBarRoot.transform.rotation = Quaternion.identity;
    }

    private void UpdateHpFill()
    {
        if (fillPivot == null) return;

        float ratio = GetPlayerHpRatio();
        fillPivot.localScale = new Vector3(ratio, 1f, 1f);

        if (fillRenderer != null)
        {
            // Xanh lá khi đầy máu -> Vàng cam khi trung bình -> Đỏ tươi khi sắp hết máu
            fillRenderer.color = ratio > 0.5f
                ? new Color(0.18f, 0.92f, 0.28f, 1f)
                : (ratio > 0.25f ? new Color(1f, 0.78f, 0.12f, 1f) : new Color(1f, 0.18f, 0.15f, 1f));
        }
    }

    private float GetPlayerHpRatio()
    {
        if (PlayerHealth.Instance == null) return 1f;

        if (!reflectionCached)
        {
            reflectionCached = true;
            var t = typeof(PlayerHealth);
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            propCurrentHp = t.GetProperty("CurrentHp", flags) ?? t.GetProperty("CurrentHealth", flags);
            propMaxHp = t.GetProperty("MaxHp", flags) ?? t.GetProperty("MaxHealth", flags);
            fieldCurrentHp = t.GetField("currentHp", flags) ?? t.GetField("currentHealth", flags) ?? t.GetField("hp", flags);
            fieldMaxHp = t.GetField("maxHp", flags) ?? t.GetField("maxHealth", flags);
        }

        float cur = 100f;
        float max = 100f;

        if (propCurrentHp != null && propCurrentHp.PropertyType == typeof(float))
            cur = (float)propCurrentHp.GetValue(PlayerHealth.Instance);
        else if (fieldCurrentHp != null && fieldCurrentHp.FieldType == typeof(float))
            cur = (float)fieldCurrentHp.GetValue(PlayerHealth.Instance);

        if (propMaxHp != null && propMaxHp.PropertyType == typeof(float))
            max = (float)propMaxHp.GetValue(PlayerHealth.Instance);
        else if (fieldMaxHp != null && fieldMaxHp.FieldType == typeof(float))
            max = (float)fieldMaxHp.GetValue(PlayerHealth.Instance);

        return max > 0.01f ? Mathf.Clamp01(cur / max) : 1f;
    }

    /// <summary>
    /// Tự động ẩn thanh máu xanh lá cũ đang bị ghim cố định ở giữa màn hình.
    /// </summary>
    private void HideLegacyCenterScreenHpBar()
    {
        Vector2 screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        Image[] images = FindObjectsByType<Image>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        for (int i = 0; i < images.Length; i++)
        {
            Image img = images[i];
            if (img == null) continue;

            bool isGreenish = img.color.g > 0.55f && img.color.g > img.color.r * 1.4f;
            bool nearCenter = Vector2.Distance(img.rectTransform.position, screenCenter) < 160f;
            bool smallBar = img.rectTransform.rect.width < 260f && img.rectTransform.rect.height < 45f;

            if (isGreenish && nearCenter && smallBar)
            {
                if (img.transform.parent != null && img.transform.parent.GetComponent<Canvas>() == null
                    && ((RectTransform)img.transform.parent).rect.width < 280f)
                {
                    img.transform.parent.gameObject.SetActive(false);
                }
                else
                {
                    img.gameObject.SetActive(false);
                }
            }
        }
    }

    private static Sprite GetWhitePixelSprite()
    {
        if (cachedWhiteSprite != null) return cachedWhiteSprite;
        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        tex.Apply();
        cachedWhiteSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
        return cachedWhiteSprite;
    }
}