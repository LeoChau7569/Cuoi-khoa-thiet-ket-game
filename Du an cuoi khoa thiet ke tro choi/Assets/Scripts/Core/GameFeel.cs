using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// "Cảm giác game" (game feel / juice): rung màn hình, chớp đỏ khi trúng đòn, nhấp nháy bất tử,
/// bùng sáng khi lên cấp, vòng sóng khi quái tinh anh / boss chết.
/// Tự tạo khi game chạy, gọi qua các hàm static (an toàn khi chưa có Instance).
/// </summary>
public class GameFeel : MonoBehaviour
{
    public static GameFeel Instance { get; private set; }

    private float shakeTime, shakeDuration, shakeStrength;
    private Vector3 shakeOffset;
    public static Vector3 ShakeOffset => Instance != null ? Instance.shakeOffset : Vector3.zero;

    private Image vignette;
    private float vignetteAlpha;
    private Color vignetteColor = new Color(0.85f, 0.05f, 0.1f, 1f);
    private Coroutine blinkRoutine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("[GameFeel]");
        DontDestroyOnLoad(go);
        go.AddComponent<GameFeel>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildOverlay();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this) { Instance = null; SceneManager.sceneLoaded -= OnSceneLoaded; }
    }

    private void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        if (m != LoadSceneMode.Single) return;
        shakeTime = 0f; shakeOffset = Vector3.zero; vignetteAlpha = 0f;
        playerSmoothed = false; playerCheckTimer = 0f;
    }

    // ─────────────── API ───────────────

    public static void Shake(float strength, float duration)
    {
        GameFeel g = Instance;
        if (g == null || !PlayerProgressStore.EnableScreenShake) return;   // tôn trọng tùy chọn "Screen Shake"
        float current = g.shakeTime > 0f ? g.shakeStrength * (g.shakeTime / Mathf.Max(0.01f, g.shakeDuration)) : 0f;
        if (strength < current) return;   // đang rung mạnh hơn thì giữ nguyên
        g.shakeStrength = strength;
        g.shakeDuration = duration;
        g.shakeTime = duration;
    }

    public static void Flash(Color color, float alpha)
    {
        GameFeel g = Instance;
        if (g == null) return;
        g.vignetteColor = color;
        g.vignetteAlpha = Mathf.Max(g.vignetteAlpha, alpha);
    }

    /// <summary>Người chơi trúng đòn: rung nhẹ + viền đỏ + nhấp nháy trong thời gian bất tử.</summary>
    public static void OnPlayerHit(Transform player, float invulDuration, float damage)
    {
        if (Instance == null) return;
        Shake(Mathf.Clamp(0.06f + damage * 0.006f, 0.06f, 0.22f), 0.18f);
        Flash(new Color(0.85f, 0.05f, 0.1f, 1f), Mathf.Clamp(0.35f + damage * 0.02f, 0.35f, 0.7f));
        if (player != null)
        {
            if (Instance.blinkRoutine != null) Instance.StopCoroutine(Instance.blinkRoutine);
            Instance.blinkRoutine = Instance.StartCoroutine(Instance.Blink(player, invulDuration));
        }
    }

    public static void OnLevelUp(Vector3 pos)
    {
        CombatVFX.Instance?.PlayBigBurst(pos, new Color(1f, 0.85f, 0.25f), 2.6f);
        Flash(new Color(1f, 0.9f, 0.4f, 1f), 0.35f);
        WeaponFx.Flip("nova", pos, 3.6f, 12f, new Color(1f, 0.9f, 0.45f, 1f), 0f, 30);
        WeaponFx.Flip("aura", pos + new Vector3(0f, 0.3f, 0f), 2.4f, 10f, new Color(1f, 0.95f, 0.6f, 1f), 0f, 31);
    }

    public static void OnBigKill(Vector3 pos, Color color, bool boss)
    {
        CombatVFX.Instance?.PlayBigBurst(pos, color, boss ? 4.5f : 2.4f);
        WeaponFx.Flip("smoke2", pos, boss ? 6f : 3f, 12f, Color.Lerp(color, Color.white, 0.5f), 0f, 27);
        WeaponFx.Flip("nova", pos, boss ? 7f : 3.5f, 14f, Color.white, 0f, 28);
        Shake(boss ? 0.45f : 0.18f, boss ? 0.6f : 0.25f);
        if (boss) Flash(Color.white, 0.6f);
    }

    public static void OnHeal(Vector3 pos)
    {
        CombatVFX.Instance?.Ring(pos, new Color(0.4f, 1f, 0.5f), 1.4f, 0.3f);
        Flash(new Color(0.3f, 1f, 0.45f, 1f), 0.25f);
    }

    /// <summary>Băng rôn cảnh báo giữa màn hình (Trùm xuất hiện...). Chạy theo thời gian thực, không bị dừng khi slow-mo.</summary>
    public static void Banner(string text, Color color)
    {
        if (Instance == null) return;
        Instance.StartCoroutine(Instance.BannerRoutine(text, color, true));
    }

    /// <summary>Băng rôn nhỏ (báo đợt quái): mỏng hơn, không rung màn hình.</summary>
    public static void MinorBanner(string text, Color color)
    {
        if (Instance == null) return;
        Instance.StartCoroutine(Instance.BannerRoutine(text, color, false));
    }

    // ─────────────── Internals ───────────────

    private Canvas overlayCanvas;
    private float heartbeat;

    private IEnumerator BannerRoutine(string text, Color color, bool major)
    {
        if (overlayCanvas == null) yield break;
        GameObject bar = new GameObject("Banner", typeof(RectTransform), typeof(Image));
        bar.transform.SetParent(overlayCanvas.transform, false);
        RectTransform rt = bar.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0.5f); rt.anchorMax = new Vector2(1f, 0.5f);
        rt.sizeDelta = new Vector2(0f, 0f);
        Image bg = bar.GetComponent<Image>();
        bg.raycastTarget = false;
        bg.color = new Color(0.05f, 0.02f, 0.08f, 0.82f);

        GameObject tgo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        tgo.transform.SetParent(bar.transform, false);
        RectTransform trt = tgo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
        TextMeshProUGUI tmp = tgo.GetComponent<TextMeshProUGUI>();
        if (UIKit.TitleFont != null) UIKit.SetFont(tmp, UIKit.TitleFont);
        tmp.text = text;
        tmp.fontSize = major ? 64f : 40f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.raycastTarget = false;
        UIKit.StyleText(tmp, 0.08f);

        if (major) { Flash(color, 0.5f); Shake(0.2f, 0.5f); }
        float t = 0f, total = major ? 2.4f : 1.8f;
        float barH = major ? 120f : 72f;
        while (t < total)
        {
            t += Time.unscaledDeltaTime;
            float open = Mathf.Clamp01(t / 0.18f) * Mathf.Clamp01((total - t) / 0.3f);
            rt.sizeDelta = new Vector2(0f, barH * open);
            if (!major) rt.anchoredPosition = new Vector2(0f, 220f);
            bool blink = Mathf.Repeat(t * 3f, 1f) > 0.25f;
            Color c = color; c.a = open * (blink ? 1f : 0.55f);
            tmp.color = c;
            yield return null;
        }
        Destroy(bar);
    }

    /// <summary>Máu dưới 30%: viền đỏ đập theo nhịp tim để người chơi biết đang nguy hiểm.</summary>
    private void TickHeartbeat(float dt)
    {
        PlayerHealth ph = PlayerHealth.Instance;
        if (ph == null || Time.timeScale <= 0f || ph.MaxHp <= 0f) { heartbeat = 0f; return; }
        float r = ph.CurrentHp / ph.MaxHp;
        if (r <= 0f || r > 0.3f) { heartbeat = 0f; return; }
        heartbeat -= dt;
        if (heartbeat <= 0f)
        {
            heartbeat = Mathf.Lerp(0.55f, 1.0f, r / 0.3f);
            Flash(new Color(0.85f, 0.05f, 0.1f, 1f), Mathf.Lerp(0.55f, 0.32f, r / 0.3f));
        }
    }

    private bool playerSmoothed;
    private float playerCheckTimer;

    /// <summary>Rigidbody của Player di chuyển theo nhịp vật lý (50 lần/giây) còn camera theo khung hình:
    /// không bật nội suy thì nhân vật bị giật nhẹ. Bật Interpolate một lần cho mỗi màn.</summary>
    private void EnsurePlayerInterpolation()
    {
        if (playerSmoothed) return;
        playerCheckTimer -= Time.unscaledDeltaTime;
        if (playerCheckTimer > 0f) return;
        playerCheckTimer = 1f;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p == null) return;
        if (p.TryGetComponent(out Rigidbody2D rb) && rb.interpolation == RigidbodyInterpolation2D.None)
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        playerSmoothed = true;
    }

    private void Update()
    {
        EnsurePlayerInterpolation();
        float dt = Time.unscaledDeltaTime;
        TickHeartbeat(dt);
        if (shakeTime > 0f && Time.timeScale > 0f)
        {
            shakeTime -= dt;
            float k = Mathf.Clamp01(shakeTime / Mathf.Max(0.01f, shakeDuration));
            float s = shakeStrength * k * k;
            // bước theo lưới pixel (1/16) để hình không bị nhòe
            float px = 1f / 16f;
            shakeOffset = new Vector3(Mathf.Round(Random.Range(-s, s) / px) * px, Mathf.Round(Random.Range(-s, s) / px) * px, 0f);
        }
        else shakeOffset = Vector3.zero;

        if (vignette != null)
        {
            vignetteAlpha = Mathf.MoveTowards(vignetteAlpha, 0f, dt * 2.2f);
            Color c = vignetteColor; c.a = vignetteAlpha;
            vignette.color = c;
            vignette.enabled = vignetteAlpha > 0.01f;
        }
    }

    private IEnumerator Blink(Transform player, float duration)
    {
        List<SpriteRenderer> srs = new List<SpriteRenderer>();
        foreach (SpriteRenderer sr in player.GetComponentsInChildren<SpriteRenderer>())
            if (sr.enabled && sr.GetComponentInParent<Canvas>() == null) srs.Add(sr);
        float t = 0f;
        bool dim = false;
        while (t < duration)
        {
            dim = !dim;
            foreach (SpriteRenderer sr in srs)
                if (sr != null) { Color c = sr.color; c.a = dim ? 0.35f : 1f; sr.color = c; }
            yield return new WaitForSeconds(0.07f);
            t += 0.07f;
        }
        foreach (SpriteRenderer sr in srs)
            if (sr != null) { Color c = sr.color; c.a = 1f; sr.color = c; }
        blinkRoutine = null;
    }

    private void BuildOverlay()
    {
        GameObject cgo = new GameObject("FeelOverlay", typeof(Canvas), typeof(CanvasScaler));
        cgo.transform.SetParent(transform, false);
        Canvas canvas = cgo.GetComponent<Canvas>();
        overlayCanvas = canvas;
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler cs = cgo.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.matchWidthOrHeight = 0.5f;
        canvas.sortingOrder = 900;

        GameObject vgo = new GameObject("Vignette", typeof(RectTransform), typeof(Image));
        vgo.transform.SetParent(cgo.transform, false);
        RectTransform rt = vgo.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        vignette = vgo.GetComponent<Image>();
        vignette.raycastTarget = false;
        vignette.sprite = MakeVignette();
        vignette.enabled = false;
    }

    private static Sprite MakeVignette()
    {
        const int W = 128, H = 72;
        Texture2D t = new Texture2D(W, H, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float nx = (x + 0.5f) / W * 2f - 1f, ny = (y + 0.5f) / H * 2f - 1f;
                float d = Mathf.Sqrt(nx * nx * 0.9f + ny * ny * 1.1f);
                float a = Mathf.Clamp01((d - 0.62f) / 0.55f);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
    }
}
