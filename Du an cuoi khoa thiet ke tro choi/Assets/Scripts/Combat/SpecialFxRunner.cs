using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Chạy các hiệu ứng chớp ngắn (vòng nổ, vệt giáo, phản ứng nguyên tố...). Tự tạo khi cần, không cần đặt vào scene.
/// Flash = quầng sáng mềm + vòng sóng + hạt văng. FlashLine = dải sáng + lõi trắng + tia lửa dọc đường.
/// </summary>
public class SpecialFxRunner : MonoBehaviour
{
    private static SpecialFxRunner inst;

    private class Item
    {
        public SpriteRenderer sr;
        public float t, dur, d0, d1, len, width;
        public Color color;
        public bool line, easeOut, stretchX;
    }

    private readonly List<Item> items = new List<Item>();
    private readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();

    private static SpecialFxRunner Instance
    {
        get
        {
            if (inst == null)
            {
                GameObject go = new GameObject("SpecialFxRunner");
                inst = go.AddComponent<SpecialFxRunner>();
            }
            return inst;
        }
    }

    /// <summary>Vòng nổ từ startDiameter đến endDiameter rồi mờ dần (kèm quầng sáng và hạt văng).</summary>
    public static void Flash(Vector2 pos, Color color, float startDiameter, float endDiameter, float duration)
    {
        if (endDiameter > 1.5f) AudioManager.Instance?.PlaySkill("magic", 0.35f);
        Color glowCol = color; glowCol.a = Mathf.Min(1f, color.a * 0.7f);
        Instance.Add(WeaponFx.Glow, pos, 0f, glowCol, startDiameter, endDiameter * 1.1f, 0f, 0f, duration * 0.8f, false, true, 22);
        Color ringCol = Color.Lerp(color, Color.white, 0.35f); ringCol.a = Mathf.Min(1f, color.a + 0.3f);
        Instance.Add(WeaponFx.Ring, pos, 0f, ringCol, startDiameter, endDiameter, 0f, 0f, duration, false, true, 23);

        CombatVFX v = CombatVFX.Instance;
        if (v != null && endDiameter > 0.6f)
        {
            int n = Mathf.Clamp(Mathf.RoundToInt(6 + endDiameter * 2.5f), 6, 18);
            Color solid = color; solid.a = 1f;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n + Random.Range(-0.15f, 0.15f);
                Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                v.Emit(pos + d * startDiameter * 0.4f, d * endDiameter * Random.Range(1.6f, 2.6f) / Mathf.Max(0.15f, duration * 2f),
                    Random.Range(duration, duration * 1.6f), Random.Range(2, 4), i % 3 == 0 ? Color.white : solid, 5f, default, 24);
            }
        }
    }

    /// <summary>Vệt thẳng từ a đến b (giáo xuyên, hơi thở rồng...).</summary>
    public static void FlashLine(Vector2 a, Vector2 b, float width, Color color, float duration)
    {
        Vector2 d = b - a;
        float len = d.magnitude;
        if (len < 0.01f) return;
        AudioManager.Instance?.PlaySkill("whoosh", 0.45f);
        float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        Vector2 mid = (a + b) * 0.5f;
        Instance.Add(WeaponFx.Beam, mid, ang, color, 0f, 0f, len * 1.08f, width * 1.6f, duration, true, false, 22);
        Color core = Color.Lerp(color, Color.white, 0.75f); core.a = 0.95f;
        Instance.Add(WeaponFx.Beam, mid, ang, core, 0f, 0f, len, Mathf.Max(0.08f, width * 0.35f), duration * 0.8f, true, false, 23);

        CombatVFX v = CombatVFX.Instance;
        if (v != null)
        {
            Vector2 dir = d / len, nrm = new Vector2(-dir.y, dir.x);
            int n = Mathf.Clamp(Mathf.RoundToInt(len * 1.5f), 3, 12);
            Color solid = color; solid.a = 1f;
            for (int i = 0; i < n; i++)
            {
                Vector2 p = a + d * Random.value + nrm * Random.Range(-width, width) * 0.4f;
                v.Emit(p, dir * Random.Range(2f, 5f) + nrm * Random.Range(-1.5f, 1.5f), Random.Range(0.18f, 0.32f), 2,
                    i % 2 == 0 ? Color.white : solid, 5f, default, 24);
            }
        }
    }

    /// <summary>Một sprite bất kỳ phóng to từ d0 đến d1 rồi mờ dần (dùng cho tia lửa, vệt chém...).</summary>
    public static void SpriteFx(Sprite sp, Vector2 pos, float angle, float d0, float d1, Color color, float duration, int order, bool easeOut = true)
    {
        Instance.Add(sp, pos, angle, color, d0, d1, 0f, 0f, duration, false, easeOut, order);
    }

    private void Add(Sprite sp, Vector2 pos, float angle, Color color, float d0, float d1, float len, float width, float dur, bool line, bool easeOut, int order)
    {
        SpriteRenderer sr = null;
        while (pool.Count > 0 && sr == null) sr = pool.Pop();
        if (sr == null)
        {
            sr = SpecialFx.MakeCircle("Fx", Color.white, 1f, 30);
            sr.transform.SetParent(transform, false);
        }
        sr.sprite = sp != null ? sp : SpecialFx.Circle;
        sr.sortingOrder = order;
        sr.gameObject.SetActive(true);
        sr.transform.position = new Vector3(pos.x, pos.y, 0f);
        sr.transform.rotation = Quaternion.Euler(0f, 0f, angle);

        items.Add(new Item { sr = sr, t = 0f, dur = Mathf.Max(0.02f, dur), d0 = d0, d1 = d1, len = len, width = width, color = color, line = line, easeOut = easeOut });
        Apply(items[items.Count - 1], 0f);
    }

    private static void Apply(Item it, float k)
    {
        float e = it.easeOut ? 1f - (1f - k) * (1f - k) * (1f - k) : k;
        if (it.line)
            it.sr.transform.localScale = new Vector3(it.len, it.width * (1f - 0.6f * k), 1f);
        else
            it.sr.transform.localScale = Vector3.one * Mathf.Lerp(it.d0, it.d1, e);

        Color c = it.color;
        c.a = it.color.a * (1f - k * k);
        it.sr.color = c;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        for (int i = items.Count - 1; i >= 0; i--)
        {
            Item it = items[i];
            it.t += dt;
            float k = it.t / it.dur;

            if (k >= 1f || it.sr == null)
            {
                if (it.sr != null) { it.sr.gameObject.SetActive(false); pool.Push(it.sr); }
                items.RemoveAt(i);
                continue;
            }
            Apply(it, k);
        }
    }

    private void OnDestroy()
    {
        if (inst == this) inst = null;
    }
}
