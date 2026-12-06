using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Chạy các hiệu ứng chớp ngắn (vòng nổ, vệt giáo, phản ứng nguyên tố). Tự tạo khi cần, không cần đặt vào scene.
/// </summary>
public class SpecialFxRunner : MonoBehaviour
{
    private static SpecialFxRunner inst;

    private class Item
    {
        public SpriteRenderer sr;
        public float t, dur, d0, d1, len, width;
        public Color color;
        public bool line;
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

    /// <summary>Vòng tròn nở từ startDiameter đến endDiameter rồi mờ dần.</summary>
    public static void Flash(Vector2 pos, Color color, float startDiameter, float endDiameter, float duration)
    {
        Instance.Add(pos, 0f, color, startDiameter, endDiameter, 0f, 0f, duration, false);
    }

    /// <summary>Vệt thẳng từ a đến b (dùng cho giáo xuyên).</summary>
    public static void FlashLine(Vector2 a, Vector2 b, float width, Color color, float duration)
    {
        Vector2 d = b - a;
        float len = d.magnitude;
        if (len < 0.01f) return;
        float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        Instance.Add((a + b) * 0.5f, ang, color, 0f, 0f, len, width, duration, true);
    }

    private void Add(Vector2 pos, float angle, Color color, float d0, float d1, float len, float width, float dur, bool line)
    {
        SpriteRenderer sr = pool.Count > 0 ? pool.Pop() : null;
        if (sr == null)
        {
            sr = SpecialFx.MakeCircle("Fx", Color.white, 1f, 30);
            sr.transform.SetParent(transform, false);
        }
        sr.gameObject.SetActive(true);
        sr.transform.position = new Vector3(pos.x, pos.y, 0f);
        sr.transform.rotation = Quaternion.Euler(0f, 0f, angle);

        items.Add(new Item { sr = sr, t = 0f, dur = Mathf.Max(0.02f, dur), d0 = d0, d1 = d1, len = len, width = width, color = color, line = line });
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        for (int i = items.Count - 1; i >= 0; i--)
        {
            Item it = items[i];
            it.t += dt;
            float k = it.t / it.dur;

            if (k >= 1f)
            {
                it.sr.gameObject.SetActive(false);
                pool.Push(it.sr);
                items.RemoveAt(i);
                continue;
            }

            if (it.line)
                it.sr.transform.localScale = new Vector3(it.len, it.width * (1f - 0.5f * k), 1f);
            else
                it.sr.transform.localScale = Vector3.one * Mathf.Lerp(it.d0, it.d1, k);

            Color c = it.color;
            c.a = it.color.a * (1f - k);
            it.sr.color = c;
        }
    }

    private void OnDestroy()
    {
        if (inst == this) inst = null;
    }
}
