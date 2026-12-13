using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>
/// Hiệu ứng chiến đấu kiểu pixel: hạt nổ khi quái chết, tia lửa khi trúng đòn, vòng sóng, lấp lánh nhặt ngọc.
/// Tự tạo khi game chạy (không cần đặt vào scene). Mọi hạt chạy trong MỘT vòng Update (không dùng coroutine
/// cho từng hạt) để vẫn mượt khi có hàng trăm quái chết liên tục.
/// </summary>
public class CombatVFX : MonoBehaviour
{
    public static CombatVFX Instance { get; private set; }

    [Header("Số sát thương")]
    [SerializeField] private float popupDuration = 0.55f;
    [SerializeField] private float popupRiseSpeed = 2.8f;

    [Header("Giới hạn hạt (giữ FPS ổn định)")]
    [SerializeField] private int maxParticles = 700;

    private const float PixelUnit = 1f / 16f;   // 1 "pixel" ngoài thế giới game

    private struct Particle
    {
        public SpriteRenderer sr;
        public Vector2 vel;
        public float life, maxLife, size, drag;
        public Color color;
        public bool ring;          // vòng sóng: phóng to dần
        public float ringMax;
        public bool shrink;
        public Vector2 acc;        // gia tốc (lửa bay lên, tia lửa rơi xuống)
    }

    private readonly List<Particle> live = new List<Particle>(512);
    private readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>(512);
    private readonly Queue<TextMeshPro> popupPool = new Queue<TextMeshPro>();
    private Sprite pixelSprite, ringSprite, puffSprite;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("[CombatVFX]");
        DontDestroyOnLoad(go);
        go.AddComponent<CombatVFX>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        pixelSprite = MakeSquare();
        ringSprite = MakeRing(32, 13.5f, 15.5f);
        puffSprite = MakeDisc(16);
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => { if (m == UnityEngine.SceneManagement.LoadSceneMode.Single) ClearAll(); };
    }

    // ───────────────────────── API ─────────────────────────

    /// <summary>Quái chết: chùm hạt pixel + làn khói + vòng sóng nhỏ.</summary>
    public void PlayDeathBurst(Vector3 pos, Color burstColor)
    {
        PlayDeathBurst(pos, burstColor, 1f);
    }

    public void PlayDeathBurst(Vector3 pos, Color burstColor, float scale)
    {
        int n = Mathf.RoundToInt(7 * Mathf.Clamp(scale, 0.6f, 3f));
        Color light = Color.Lerp(burstColor, Color.white, 0.55f);
        for (int i = 0; i < n; i++)
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            float spd = Random.Range(2.5f, 6.5f) * Mathf.Sqrt(scale);
            Color c = i % 3 == 0 ? light : (i % 3 == 1 ? burstColor : Color.Lerp(burstColor, Color.black, 0.35f));
            Spawn(pixelSprite, pos, dir * spd, Random.Range(0.25f, 0.45f), PixelUnit * Random.Range(2, 4) * Mathf.Sqrt(scale), c, 5f, true);
        }
        for (int i = 0; i < 3; i++)   // khói
        {
            Vector2 v = Random.insideUnitCircle * 0.8f + Vector2.up * 0.6f;
            Spawn(puffSprite, pos + (Vector3)(Random.insideUnitCircle * 0.15f), v, Random.Range(0.3f, 0.45f),
                PixelUnit * Random.Range(5, 8) * scale, new Color(0.85f, 0.82f, 0.95f, 0.55f), 3f, true);
        }
        Ring(pos, light, 0.55f * scale, 0.18f);
    }

    /// <summary>Tia lửa nhỏ khi đạn trúng quái.</summary>
    public void PlayHitSpark(Vector3 pos, Color color)
    {
        if (live.Count > maxParticles * 0.8f) return;
        for (int i = 0; i < 3; i++)
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            Spawn(pixelSprite, pos, dir * Random.Range(3f, 6f), Random.Range(0.08f, 0.16f), PixelUnit * 2, i == 0 ? Color.white : color, 8f, true);
        }
    }

    /// <summary>Lấp lánh khi nhặt ngọc kinh nghiệm / máu.</summary>
    public void PlaySparkle(Vector3 pos, Color color)
    {
        if (live.Count > maxParticles * 0.85f) return;
        for (int i = 0; i < 4; i++)
        {
            Vector2 dir = new Vector2(Mathf.Cos(i * Mathf.PI / 2f), Mathf.Sin(i * Mathf.PI / 2f));
            Spawn(pixelSprite, pos, dir * 2.2f, 0.18f, PixelUnit * 2, i % 2 == 0 ? Color.white : color, 6f, true);
        }
    }

    /// <summary>Vòng sóng lan ra (lên cấp, nổ, mở rương...).</summary>
    public void Ring(Vector3 pos, Color color, float radius, float duration)
    {
        SpriteRenderer sr = Get(ringSprite);
        if (sr == null) return;
        sr.transform.position = pos;
        sr.transform.localScale = Vector3.one * 0.1f;
        sr.color = color;
        sr.sortingOrder = 19;
        live.Add(new Particle { sr = sr, life = duration, maxLife = duration, color = color, ring = true, ringMax = radius * 2f });
    }

    /// <summary>Bùng nổ lớn: hạt tỏa tròn đều + 2 vòng sóng (lên cấp, tiến hóa, quái tinh anh chết).</summary>
    public void PlayBigBurst(Vector3 pos, Color color, float radius = 2.2f)
    {
        int n = 24;
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2f / n + Random.Range(-0.1f, 0.1f);
            Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Color c = i % 2 == 0 ? Color.white : color;
            Spawn(pixelSprite, pos, dir * Random.Range(6f, 10f) * radius / 2.2f, Random.Range(0.35f, 0.6f), PixelUnit * 3, c, 4f, true);
        }
        Ring(pos, color, radius, 0.35f);
        Ring(pos, Color.white, radius * 0.6f, 0.25f);
    }

    /// <summary>Hạt tùy biến (dùng cho hiệu ứng trạng thái: lửa, băng, độc...). size tính bằng "pixel" game.</summary>
    public void Emit(Vector3 pos, Vector2 vel, float life, float sizePx, Color color, float drag = 2f, Vector2 acc = default, int order = 20, bool round = false)
    {
        if (live.Count > maxParticles * 0.75f) return;
        Spawn(round ? puffSprite : pixelSprite, pos, vel, life, PixelUnit * sizePx, color, drag, true, order, acc);
    }

    /// <summary>Bụi dưới chân khi chạy.</summary>
    public void Dust(Vector3 pos, float dirX)
    {
        if (live.Count > maxParticles * 0.6f) return;
        for (int i = 0; i < 2; i++)
        {
            Vector2 v = new Vector2(-dirX * Random.Range(0.4f, 1.0f) + Random.Range(-0.3f, 0.3f), Random.Range(0.2f, 0.6f));
            Spawn(puffSprite, pos + new Vector3(Random.Range(-0.12f, 0.12f), 0f, 0f), v, Random.Range(0.25f, 0.4f),
                PixelUnit * Random.Range(3, 5), new Color(0.86f, 0.8f, 0.68f, 0.55f), 3f, true, 4, Vector2.zero);
        }
    }

    /// <summary>Cổng triệu hồi nhỏ khi quái xuất hiện.</summary>
    public void SpawnPuff(Vector3 pos, Color color)
    {
        if (live.Count > maxParticles * 0.55f) return;
        for (int i = 0; i < 5; i++)
        {
            float a = i * Mathf.PI * 2f / 5f;
            Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.5f);
            Spawn(puffSprite, pos + (Vector3)(d * 0.35f), d * 0.9f + Vector2.up * 0.4f, 0.4f, PixelUnit * 5, new Color(color.r, color.g, color.b, 0.6f), 3f, true, 4, Vector2.zero);
        }
        for (int i = 0; i < 4; i++)
            Spawn(pixelSprite, pos + new Vector3(Random.Range(-0.3f, 0.3f), 0f, 0f), new Vector2(0f, Random.Range(1.5f, 3f)), 0.35f, PixelUnit * 2, Color.Lerp(color, Color.white, 0.5f), 2f, true, 21, Vector2.zero);
    }

    /// <summary>Pháo hoa khi mở rương: tia lửa bắn lên rồi rơi xuống, nhiều màu.</summary>
    public void Fireworks(Vector3 pos)
    {
        Color[] cols = { new Color(1f, 0.85f, 0.25f), new Color(0.4f, 0.9f, 1f), new Color(1f, 0.45f, 0.75f), new Color(0.6f, 1f, 0.45f), Color.white };
        for (int i = 0; i < 36; i++)
        {
            float a = Random.Range(20f, 160f) * Mathf.Deg2Rad;
            Vector2 v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(4f, 9f);
            Spawn(pixelSprite, pos, v, Random.Range(0.6f, 1.1f), PixelUnit * Random.Range(2, 4), cols[i % cols.Length], 1.2f, true, 22, new Vector2(0f, -9f));
        }
        Ring(pos, new Color(1f, 0.9f, 0.4f), 2.4f, 0.4f);
        Ring(pos, Color.white, 1.4f, 0.28f);
    }

    /// <summary>Số sát thương bay lên (dự phòng cho script nào còn gọi kiểu cũ).</summary>
    public void PlayHitEffect(SpriteRenderer targetRenderer, Vector3 hitPos, float damage, bool isCrit = false)
    {
        PlayHitSpark(hitPos, isCrit ? new Color(1f, 0.3f, 0.1f) : new Color(1f, 0.9f, 0.3f));
        if (!PlayerProgressStore.ShowDamageNumbers) return;
        TextMeshPro tmp = GetPopup();
        tmp.transform.position = hitPos + new Vector3(Random.Range(-0.35f, 0.35f), 0.4f, 0f);
        tmp.text = isCrit ? $"{Mathf.RoundToInt(damage)}!" : Mathf.RoundToInt(damage).ToString();
        tmp.fontSize = isCrit ? 7.5f : 5.2f;
        tmp.color = isCrit ? new Color(1f, 0.25f, 0.1f) : new Color(1f, 0.92f, 0.2f);
        tmp.gameObject.SetActive(true);
        StartCoroutine(PopupAnimateRoutine(tmp, isCrit ? 1.35f : 1.0f));
    }

    // ───────────────────────── Core ─────────────────────────

    private void Spawn(Sprite sp, Vector3 pos, Vector2 vel, float life, float size, Color color, float drag, bool shrink)
    {
        Spawn(sp, pos, vel, life, size, color, drag, shrink, 20, Vector2.zero);
    }

    private void Spawn(Sprite sp, Vector3 pos, Vector2 vel, float life, float size, Color color, float drag, bool shrink, int order, Vector2 acc)
    {
        if (live.Count >= maxParticles) return;
        SpriteRenderer sr = Get(sp);
        if (sr == null) return;
        // Bám lưới pixel để hạt trông "pixel art"
        pos.x = Mathf.Round(pos.x / PixelUnit) * PixelUnit;
        pos.y = Mathf.Round(pos.y / PixelUnit) * PixelUnit;
        sr.transform.position = pos;
        sr.transform.localScale = Vector3.one * size;
        sr.color = color;
        sr.sortingOrder = order;
        live.Add(new Particle { sr = sr, vel = vel, life = life, maxLife = life, size = size, color = color, drag = drag, shrink = shrink, acc = acc });
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        for (int i = live.Count - 1; i >= 0; i--)
        {
            Particle p = live[i];
            p.life -= dt;
            if (p.life <= 0f || p.sr == null)
            {
                Release(p.sr);
                live[i] = live[live.Count - 1];
                live.RemoveAt(live.Count - 1);
                continue;
            }
            float t = 1f - p.life / p.maxLife;   // 0 -> 1
            if (p.ring)
            {
                float s = Mathf.Lerp(0.1f, p.ringMax, 1f - (1f - t) * (1f - t));
                p.sr.transform.localScale = new Vector3(s, s, 1f);
                Color c = p.color; c.a *= 1f - t; p.sr.color = c;
            }
            else
            {
                p.vel *= Mathf.Max(0f, 1f - p.drag * dt);
                p.vel += p.acc * dt;
                p.sr.transform.position += (Vector3)(p.vel * dt);
                if (p.shrink)
                {
                    // thu nhỏ theo bậc (giữ cảm giác pixel), mờ dần ở 30% cuối
                    float steps = Mathf.Ceil((1f - t) * 3f) / 3f;
                    p.sr.transform.localScale = Vector3.one * p.size * Mathf.Max(0.34f, steps);
                }
                Color c = p.color; c.a *= t > 0.7f ? (1f - t) / 0.3f : 1f; p.sr.color = c;
            }
            live[i] = p;
        }
    }

    private SpriteRenderer Get(Sprite sp)
    {
        SpriteRenderer sr = pool.Count > 0 ? pool.Pop() : null;
        if (sr == null)
        {
            GameObject go = new GameObject("FX");
            go.transform.SetParent(transform);
            sr = go.AddComponent<SpriteRenderer>();
        }
        sr.sprite = sp;
        sr.gameObject.SetActive(true);
        return sr;
    }

    private void Release(SpriteRenderer sr)
    {
        if (sr == null) return;
        sr.gameObject.SetActive(false);
        pool.Push(sr);
    }

    private void ClearAll()
    {
        for (int i = 0; i < live.Count; i++) Release(live[i].sr);
        live.Clear();
    }

    private IEnumerator PopupAnimateRoutine(TextMeshPro tmp, float peakScale)
    {
        float elapsed = 0f;
        Vector3 startPos = tmp.transform.position;
        Color startColor = tmp.color;
        while (elapsed < popupDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / popupDuration;
            tmp.transform.position = startPos + Vector3.up * (popupRiseSpeed * t * (1.2f - 0.5f * t));
            float scale = t < 0.2f ? Mathf.Lerp(0.5f, peakScale, t / 0.2f) : Mathf.Lerp(peakScale, 0.85f, (t - 0.2f) / 0.8f);
            tmp.transform.localScale = Vector3.one * scale;
            tmp.color = new Color(startColor.r, startColor.g, startColor.b, 1f - Mathf.Pow(t, 2f));
            yield return null;
        }
        tmp.gameObject.SetActive(false);
        popupPool.Enqueue(tmp);
    }

    private TextMeshPro GetPopup()
    {
        if (popupPool.Count > 0) return popupPool.Dequeue();
        GameObject go = new GameObject("DmgPopup");
        go.transform.SetParent(transform);
        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.sortingOrder = 50;
        return tmp;
    }

    // ───────────────────────── Sprite tạo bằng code ─────────────────────────

    private static Texture2D NewTex(int w, int h)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Point;
        t.wrapMode = TextureWrapMode.Clamp;
        return t;
    }

    private static Sprite MakeSquare()
    {
        Texture2D t = NewTex(1, 1);
        t.SetPixel(0, 0, Color.white); t.Apply();
        return Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
    }

    private static Sprite MakeRing(int n, float r0, float r1)
    {
        Texture2D t = NewTex(n, n);
        Color clear = new Color(1, 1, 1, 0);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                t.SetPixel(x, y, d >= r0 && d <= r1 ? Color.white : clear);
            }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
    }

    private static Sprite MakeDisc(int n)
    {
        Texture2D t = NewTex(n, n);
        Color clear = new Color(1, 1, 1, 0);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                t.SetPixel(x, y, d <= n / 2f - 0.5f ? Color.white : clear);
            }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
    }
}
