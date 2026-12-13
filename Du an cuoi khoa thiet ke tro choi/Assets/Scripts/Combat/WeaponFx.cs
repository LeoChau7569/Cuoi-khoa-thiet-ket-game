using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bộ hiệu ứng "bắt mắt" cho vũ khí: quầng sáng, vệt bay, tia lửa khi trúng, vụ nổ, tia sét răng cưa, vệt chém lưỡi liềm.
/// Toàn bộ sprite tự sinh bằng code. Hạt nhỏ đi qua CombatVFX (có giới hạn số hạt để giữ FPS).
/// </summary>
public static class WeaponFx
{
    // ───────────── Sprite tự sinh ─────────────
    private static Sprite glow, ring, beam, crescent, spark;

    /// <summary>Quầng sáng tròn mềm (đường kính 1 đơn vị).</summary>
    public static Sprite Glow => glow != null ? glow : (glow = MakeRadial(64, (d) => { float a = Mathf.Clamp01(1f - d); return a * a; }, FilterMode.Bilinear));

    /// <summary>Vòng sóng mềm (đường kính 1 đơn vị).</summary>
    public static Sprite Ring => ring != null ? ring : (ring = MakeRadial(96, (d) =>
    {
        float edge = 1f - Mathf.Abs(d - 0.9f) / 0.1f;          // vành sáng ở 90% bán kính
        float inner = Mathf.Clamp01((d - 0.55f) / 0.35f) * 0.25f; // lớp mờ phía trong
        return d > 1f ? 0f : Mathf.Max(Mathf.Clamp01(edge), inner);
    }, FilterMode.Bilinear));

    /// <summary>Dải sáng ngang (dài 1 x cao 1), mềm ở hai mép và hai đầu.</summary>
    public static Sprite Beam
    {
        get
        {
            if (beam != null) return beam;
            const int w = 64, h = 32;
            Texture2D t = NewTex(w, h, FilterMode.Bilinear);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float v = Mathf.Abs((y + 0.5f) / h * 2f - 1f);
                    float u = Mathf.Abs((x + 0.5f) / w * 2f - 1f);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - v), 1.6f) * Mathf.Clamp01((1f - u) * 5f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply();
            return beam = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), w);
        }
    }

    /// <summary>Lưỡi liềm (vệt chém) quay về phía +X, kích thước 1x1 đơn vị.</summary>
    public static Sprite Crescent
    {
        get
        {
            if (crescent != null) return crescent;
            const int n = 64;
            Texture2D t = NewTex(n, n, FilterMode.Point);
            Vector2 c1 = new Vector2(n * 0.32f, n * 0.5f), c2 = new Vector2(n * 0.18f, n * 0.5f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float d1 = Vector2.Distance(p, c1) / (n * 0.66f);
                    float d2 = Vector2.Distance(p, c2) / (n * 0.62f);
                    float a = 0f;
                    if (d1 <= 1f && d2 > 1f)
                    {
                        float thick = Mathf.Clamp01((d2 - 1f) / 0.35f);       // dày ở giữa, mảnh ở hai đầu
                        float tip = 1f - Mathf.Abs((p.y / n) * 2f - 1f);
                        a = Mathf.Clamp01(thick * 1.6f) * Mathf.Clamp01(tip * 2.2f);
                        a = Mathf.Round(a * 4f) / 4f;                          // bậc màu kiểu pixel
                    }
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply();
            return crescent = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        }
    }

    /// <summary>Ngôi sao 4 cánh lấp lánh.</summary>
    public static Sprite Spark => spark != null ? spark : (spark = MakeRadial(32, (d) => 0f, FilterMode.Point, true));

    private static Texture2D NewTex(int w, int h, FilterMode f)
    {
        return new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = f, wrapMode = TextureWrapMode.Clamp };
    }

    private static Sprite MakeRadial(int n, System.Func<float, float> alpha, FilterMode f, bool star = false)
    {
        Texture2D t = NewTex(n, n, f);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float a;
                if (star)
                {
                    float ax = Mathf.Abs(dx), ay = Mathf.Abs(dy);
                    a = (ax < 0.13f && ay < 1f - ax * 4f) || (ay < 0.13f && ax < 1f - ay * 4f) ? 1f : 0f;
                    if (ax * ax + ay * ay < 0.06f) a = 1f;
                }
                else a = alpha(Mathf.Sqrt(dx * dx + dy * dy));
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
    }

    // ───────────── Sprite từ gói ngoài (CC0) ─────────────
    // Kenney Particle Pack (kenney.nl, CC0): đã pixel hóa, lưu ở Resources/VFX/K_<tên>.png
    // Ninja Adventure (pixel-boy & AAA, CC0): hoạt ảnh hiệu ứng, lưu ở Resources/VFX/NA_<tên>_<n>.png
    private static readonly Dictionary<string, Sprite> kCache = new Dictionary<string, Sprite>();
    private static readonly Dictionary<string, Sprite[]> naCache = new Dictionary<string, Sprite[]>();

    public static Sprite K(string name)
    {
        if (kCache.TryGetValue(name, out Sprite s)) return s;
        s = Resources.Load<Sprite>("VFX/K_" + name);
        kCache[name] = s;
        return s;
    }

    public static Sprite[] NA(string name)
    {
        if (naCache.TryGetValue(name, out Sprite[] f)) return f;
        List<Sprite> l = new List<Sprite>();
        for (int i = 0; i < 16; i++)
        {
            Sprite s = Resources.Load<Sprite>("VFX/NA_" + name + "_" + i);
            if (s == null) break;
            l.Add(s);
        }
        f = l.Count > 0 ? l.ToArray() : null;
        naCache[name] = f;
        return f;
    }

    /// <summary>Phát một hoạt ảnh hiệu ứng (flipbook) tại pos, cao worldSize đơn vị.</summary>
    public static void Flip(string name, Vector3 pos, float worldSize, float fps, Color tint, float angle = 0f, int order = 26)
    {
        Sprite[] f = NA(name);
        if (f == null) return;
        FlipbookRunner.Play(f, pos, worldSize, fps, tint, angle, order);
    }

    // ───────────── Màu nguyên tố ─────────────
    public static Color ElementTint(SpecialElement el, Color fallback)
    {
        switch (el)
        {
            case SpecialElement.Fire: return new Color(1f, 0.55f, 0.15f);
            case SpecialElement.Frost: return new Color(0.55f, 0.9f, 1f);
            case SpecialElement.Lightning: return new Color(1f, 0.95f, 0.4f);
        }
        return fallback;
    }

    // ───────────── Hiệu ứng ─────────────

    private static float impactBudget;
    private static float budgetTime;

    /// <summary>Tia lửa khi vũ khí trúng quái (theo nguyên tố). Tự giới hạn ~45 lần/giây.</summary>
    public static void Impact(Vector3 pos, SpecialElement el, Color weaponColor)
    {
        CombatVFX v = CombatVFX.Instance;
        if (v == null) return;
        float now = Time.time;
        impactBudget = Mathf.Min(8f, impactBudget + (now - budgetTime) * 45f);
        budgetTime = now;
        if (impactBudget < 1f) return;
        impactBudget -= 1f;

        Color c = ElementTint(el, weaponColor);
        Color light = Color.Lerp(c, Color.white, 0.6f);
        switch (el)
        {
            case SpecialElement.Fire:
                for (int i = 0; i < 4; i++)
                    v.Emit(pos, new Vector2(Random.Range(-2f, 2f), Random.Range(1f, 3.5f)), Random.Range(0.3f, 0.5f), Random.Range(2, 4),
                        i % 2 == 0 ? c : new Color(1f, 0.9f, 0.35f), 2.5f, new Vector2(0f, 3f), 22);
                break;
            case SpecialElement.Frost:
                for (int i = 0; i < 5; i++)
                {
                    Vector2 d = Random.insideUnitCircle.normalized;
                    v.Emit(pos, d * Random.Range(3f, 5.5f), Random.Range(0.25f, 0.4f), 2, i == 0 ? Color.white : light, 5f, new Vector2(0f, -4f), 22);
                }
                break;
            case SpecialElement.Lightning:
                for (int i = 0; i < 5; i++)
                {
                    Vector2 d = Random.insideUnitCircle.normalized;
                    v.Emit(pos, d * Random.Range(6f, 10f), 0.12f, 2, i % 2 == 0 ? Color.white : c, 9f, default, 22);
                }
                break;
            default:
                for (int i = 0; i < 4; i++)
                {
                    Vector2 d = Random.insideUnitCircle.normalized;
                    v.Emit(pos, d * Random.Range(3.5f, 6.5f), Random.Range(0.15f, 0.25f), 2, i == 0 ? Color.white : light, 7f, default, 22);
                }
                break;
        }
        Sprite star = K("star_07") ?? Spark;
        SpecialFxRunner.SpriteFx(star, pos, Random.Range(0f, 45f), 0.35f, 0.8f, new Color(light.r, light.g, light.b, 0.95f), 0.14f, 23);
    }

    /// <summary>Vụ nổ: chớp sáng + 2 vòng sóng + mảnh văng + khói + rung nhẹ.</summary>
    public static void Explosion(Vector2 pos, float radius, Color color, float shake = 0.08f)
    {
        AudioManager.Instance?.PlaySkill("boom", Mathf.Clamp(0.35f + radius * 0.12f, 0.4f, 0.8f));
        SpecialFxRunner.SpriteFx(Glow, pos, 0f, radius * 0.6f, radius * 2.6f, new Color(1f, 0.95f, 0.8f, 0.85f), 0.18f, 24);
        SpecialFxRunner.SpriteFx(Glow, pos, 0f, radius * 1.2f, radius * 2.4f, new Color(color.r, color.g, color.b, 0.55f), 0.35f, 23);
        SpecialFxRunner.SpriteFx(Ring, pos, 0f, radius * 0.4f, radius * 2.3f, Color.Lerp(color, Color.white, 0.4f), 0.3f, 25);
        Flip("smoke_orange", pos, radius * 2.4f, 16f, Color.Lerp(color, Color.white, 0.35f), Random.Range(0f, 360f), 26);
        Sprite scorch = K("scorch_02");
        if (scorch != null)   // vết cháy xém trên mặt đất, mờ dần
            SpecialFxRunner.SpriteFx(scorch, pos, Random.Range(0f, 360f), radius * 1.7f, radius * 1.8f, new Color(0.12f, 0.08f, 0.1f, 0.55f), 1.6f, -7, false);
        CombatVFX v = CombatVFX.Instance;
        if (v != null)
        {
            int n = Mathf.Clamp(Mathf.RoundToInt(10 + radius * 6f), 10, 28);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n + Random.Range(-0.2f, 0.2f);
                Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Color c = i % 3 == 0 ? Color.white : (i % 3 == 1 ? color : new Color(1f, 0.85f, 0.3f));
                v.Emit(pos, d * Random.Range(4f, 8f) * Mathf.Sqrt(radius), Random.Range(0.3f, 0.55f), Random.Range(2, 4), c, 4f, new Vector2(0f, -3f), 24);
            }
            for (int i = 0; i < 4; i++)
                v.Emit(pos + Random.insideUnitCircle * radius * 0.4f, new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(0.6f, 1.4f)),
                    Random.Range(0.5f, 0.8f), Random.Range(6, 10), new Color(0.35f, 0.3f, 0.38f, 0.5f), 2f, default, 21, true);
        }
        if (shake > 0f) GameFeel.Shake(shake, 0.15f);
    }

    /// <summary>Vụ nổ băng: vòng tuyết + mảnh băng văng ra.</summary>
    public static void FrostBurst(Vector2 pos, float radius, Color color)
    {
        AudioManager.Instance?.PlaySkill("ice", 0.5f);
        SpecialFxRunner.SpriteFx(Glow, pos, 0f, radius * 0.5f, radius * 2.2f, new Color(0.7f, 0.95f, 1f, 0.45f), 0.35f, 22);
        SpecialFxRunner.SpriteFx(Ring, pos, 0f, radius * 0.3f, radius * 2.05f, new Color(0.85f, 1f, 1f, 0.95f), 0.4f, 24);
        Flip("nova", pos, radius * 2.2f, 14f, new Color(0.7f, 0.95f, 1f, 1f), 0f, 25);
        Sprite twirl = K("twirl_01");
        if (twirl != null) SpecialFxRunner.SpriteFx(twirl, pos, Random.Range(0f, 360f), radius * 1.2f, radius * 2f, new Color(0.8f, 1f, 1f, 0.7f), 0.45f, 24);
        CombatVFX v = CombatVFX.Instance;
        if (v == null) return;
        int n = Mathf.Clamp(Mathf.RoundToInt(12 + radius * 5f), 12, 30);
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2f / n;
            Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            v.Emit(pos + d * 0.3f, d * radius * Random.Range(3.5f, 5f), Random.Range(0.3f, 0.45f), Random.Range(2, 4), i % 2 == 0 ? Color.white : color, 5f, default, 24);
        }
        for (int i = 0; i < 8; i++)
            v.Emit(pos + Random.insideUnitCircle * radius, new Vector2(Random.Range(-0.3f, 0.3f), -0.8f), Random.Range(0.6f, 1f), 2, Color.white, 1f, default, 24);
    }

    /// <summary>Tia sét răng cưa qua các điểm (2 lớp: viền màu + lõi trắng) và tia lửa ở mỗi điểm trúng.</summary>
    public static void Lightning(List<Vector3> pts, Color color, float width = 0.22f, float dur = 0.16f)
    {
        if (pts == null || pts.Count < 2) return;
        AudioManager.Instance?.PlaySkill("zap", 0.5f);
        List<Vector3> jag = new List<Vector3>(pts.Count * 6);
        for (int i = 0; i < pts.Count - 1; i++)
        {
            Vector3 a = pts[i], b = pts[i + 1];
            Vector3 d = b - a;
            Vector3 nrm = new Vector3(-d.y, d.x, 0f).normalized;
            int seg = Mathf.Clamp(Mathf.CeilToInt(d.magnitude / 0.45f), 2, 10);
            for (int s = 0; s < seg; s++)
            {
                float k = (float)s / seg;
                float off = s == 0 ? 0f : Random.Range(-0.28f, 0.28f);
                jag.Add(a + d * k + nrm * off);
            }
        }
        jag.Add(pts[pts.Count - 1]);
        LightningLine.Show(jag, color, width, dur);
        CombatVFX v = CombatVFX.Instance;
        for (int i = 1; i < pts.Count; i++)
        {
            SpecialFxRunner.SpriteFx(Glow, pts[i], 0f, 0.4f, 1.3f, new Color(color.r, color.g, color.b, 0.7f), 0.18f, 24);
            Flip("thunder", pts[i] + new Vector3(0f, 0.55f, 0f), 1.5f, 26f, Color.white, 0f, 27);
            if (v != null)
                for (int k = 0; k < 4; k++)
                    v.Emit(pts[i], Random.insideUnitCircle.normalized * Random.Range(5f, 9f), 0.14f, 2, k % 2 == 0 ? Color.white : color, 8f, default, 25);
        }
    }

    /// <summary>Vệt chém lưỡi liềm hướng theo dir.</summary>
    public static void Slash(Vector2 origin, Vector2 dir, float reach, Color color)
    {
        AudioManager.Instance?.PlaySkill("slash", 0.55f);
        float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        Vector2 c = origin + dir * reach * 0.5f;
        Color edge = Color.Lerp(color, Color.white, 0.35f); edge.a = 0.95f;
        SpecialFxRunner.SpriteFx(Crescent, c, ang, reach * 0.8f, reach * 1.25f, edge, 0.18f, 26, true);
        SpecialFxRunner.SpriteFx(Crescent, c + dir * 0.08f, ang, reach * 0.6f, reach * 1.05f, new Color(1f, 1f, 1f, 0.9f), 0.12f, 27, true);
        Sprite ks = K("slash_02");
        if (ks != null) SpecialFxRunner.SpriteFx(ks, c, ang - 90f, reach * 0.9f, reach * 1.3f, new Color(color.r, color.g, color.b, 0.85f), 0.2f, 25, true);
        Flip("slash", origin + dir * reach * 0.7f, reach * 0.8f, 22f, Color.white, ang - 45f, 28);
        CombatVFX v = CombatVFX.Instance;
        if (v == null) return;
        for (int i = 0; i < 6; i++)
        {
            float a = (ang + Random.Range(-55f, 55f)) * Mathf.Deg2Rad;
            Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            v.Emit(origin + d * reach * Random.Range(0.6f, 1f), d * Random.Range(2f, 4f), 0.2f, 2, i % 2 == 0 ? Color.white : color, 6f, default, 26);
        }
    }

    /// <summary>Gắn quầng sáng nhấp nháy + vệt bay cho một vật thể vũ khí (khiên, boomerang, phi tiêu...).</summary>
    public static void Decorate(GameObject go, Color color, float glowSize)
    {
        if (go == null || go.GetComponent<FxTrail>() != null) return;
        SpriteRenderer main = go.GetComponent<SpriteRenderer>();
        GameObject g = new GameObject("Glow");
        g.transform.SetParent(go.transform, false);
        SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = Glow;
        sr.sortingOrder = main != null ? main.sortingOrder - 1 : 19;
        FxTrail tr = go.AddComponent<FxTrail>();
        tr.Init(sr, color, glowSize);
    }
}

/// <summary>Quầng sáng đập nhẹ + để lại vệt hạt khi vật thể di chuyển.</summary>
public class FxTrail : MonoBehaviour
{
    private SpriteRenderer glow;
    private Color color;
    private float size, timer, phase;
    private Vector3 last;

    public void Init(SpriteRenderer g, Color c, float s)
    {
        glow = g; color = c; size = s; last = transform.position; phase = Random.value * 6f;
    }

    public void SetColor(Color c) { color = c; }

    private void LateUpdate()
    {
        if (glow != null)
        {
            // quầng sáng giữ kích thước thật (không bị kéo méo theo vật thể cha)
            Vector3 ls = transform.lossyScale;
            float k = size * (1f + 0.12f * Mathf.Sin(Time.time * 10f + phase));
            glow.transform.localScale = new Vector3(k / Mathf.Max(0.01f, Mathf.Abs(ls.x)), k / Mathf.Max(0.01f, Mathf.Abs(ls.y)), 1f);
            glow.transform.rotation = Quaternion.identity;
            Color c = color; c.a = 0.45f; glow.color = c;
        }

        Vector3 p = transform.position;
        Vector3 d = p - last;
        timer -= Time.deltaTime;
        if (timer <= 0f && d.sqrMagnitude > 0.0004f && CombatVFX.Instance != null)
        {
            timer = 0.035f;
            Color c = Random.value < 0.35f ? Color.white : color;
            CombatVFX.Instance.Emit(p, -(Vector2)d.normalized * 0.8f + Random.insideUnitCircle * 0.4f, 0.22f, 2, c, 4f, default, 18);
        }
        last = p;
    }
}

/// <summary>Đường sét 2 lớp, tự tắt sau 'dur' giây. Dùng lại một đối tượng cho mỗi lần gọi (pool nhỏ).</summary>
public class LightningLine : MonoBehaviour
{
    private static readonly Stack<LightningLine> pool = new Stack<LightningLine>();
    private LineRenderer outer, inner;
    private float t, dur;
    private Color color;

    public static void Show(List<Vector3> pts, Color color, float width, float dur)
    {
        LightningLine l = pool.Count > 0 ? pool.Pop() : null;
        if (l == null)
        {
            GameObject go = new GameObject("LightningLine");
            l = go.AddComponent<LightningLine>();
            l.outer = l.Make("Outer", 25);
            l.inner = l.Make("Inner", 26);
        }
        l.gameObject.SetActive(true);
        l.t = 0f; l.dur = dur; l.color = color;
        l.outer.positionCount = pts.Count; l.inner.positionCount = pts.Count;
        for (int i = 0; i < pts.Count; i++) { l.outer.SetPosition(i, pts[i]); l.inner.SetPosition(i, pts[i]); }
        l.outer.startWidth = width; l.outer.endWidth = width * 0.6f;
        l.inner.startWidth = width * 0.35f; l.inner.endWidth = width * 0.2f;
        l.Apply(0f);
    }

    private LineRenderer Make(string n, int order)
    {
        GameObject g = new GameObject(n);
        g.transform.SetParent(transform, false);
        LineRenderer lr = g.AddComponent<LineRenderer>();
        Shader sh = Shader.Find("Sprites/Default");
        if (sh != null) lr.material = new Material(sh);
        lr.useWorldSpace = true;
        lr.sortingOrder = order;
        lr.numCapVertices = 2;
        return lr;
    }

    private void Apply(float k)
    {
        bool flick = Mathf.Repeat(t * 40f, 1f) > 0.3f;
        Color c = color; c.a = (1f - k) * (flick ? 1f : 0.6f);
        outer.startColor = outer.endColor = c;
        Color w = Color.white; w.a = 1f - k;
        inner.startColor = inner.endColor = w;
    }

    private void Update()
    {
        t += Time.deltaTime;
        float k = t / Mathf.Max(0.01f, dur);
        if (k >= 1f) { gameObject.SetActive(false); pool.Push(this); return; }
        Apply(k);
    }
}

/// <summary>Chạy các hoạt ảnh hiệu ứng ngắn (sét, nova, khói...). Dùng lại SpriteRenderer, tự tạo khi cần.</summary>
public class FlipbookRunner : MonoBehaviour
{
    private class Item { public SpriteRenderer sr; public Sprite[] f; public float t, fps; public Color c; }
    private static FlipbookRunner inst;
    private readonly List<Item> items = new List<Item>();
    private readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();

    public static void Play(Sprite[] frames, Vector3 pos, float worldSize, float fps, Color tint, float angle, int order)
    {
        if (inst == null) inst = new GameObject("FlipbookRunner").AddComponent<FlipbookRunner>();
        if (inst.items.Count > 60) return;   // giới hạn để giữ FPS
        SpriteRenderer sr = null;
        while (inst.pool.Count > 0 && sr == null) sr = inst.pool.Pop();
        if (sr == null)
        {
            GameObject g = new GameObject("Flip");
            g.transform.SetParent(inst.transform, false);
            sr = g.AddComponent<SpriteRenderer>();
        }
        sr.gameObject.SetActive(true);
        sr.sprite = frames[0];
        sr.sortingOrder = order;
        sr.color = tint;
        float h = Mathf.Max(0.01f, frames[0].bounds.size.y);
        sr.transform.position = new Vector3(pos.x, pos.y, 0f);
        sr.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        sr.transform.localScale = Vector3.one * (worldSize / h);
        inst.items.Add(new Item { sr = sr, f = frames, t = 0f, fps = fps, c = tint });
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        for (int i = items.Count - 1; i >= 0; i--)
        {
            Item it = items[i];
            it.t += dt;
            int fr = (int)(it.t * it.fps);
            if (it.sr == null || fr >= it.f.Length)
            {
                if (it.sr != null) { it.sr.gameObject.SetActive(false); pool.Push(it.sr); }
                items.RemoveAt(i);
                continue;
            }
            it.sr.sprite = it.f[fr];
        }
    }

    private void OnDestroy() { if (inst == this) inst = null; }
}
