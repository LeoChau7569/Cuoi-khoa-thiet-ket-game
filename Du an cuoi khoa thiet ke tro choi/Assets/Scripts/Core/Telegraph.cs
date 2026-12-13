using UnityEngine;

/// <summary>
/// Cảnh báo trước đòn đánh (telegraph) để người chơi kịp né:
///  - Line: dải đường thẳng (lướt, tia laser, đạn bắn thẳng) — phần sáng chạy dần từ gốc tới ngọn.
///  - Circle: vùng tròn sắp nổ — phần đỏ lan dần từ tâm ra viền, chớp nhanh lúc sắp nổ.
///  - Mark: dấu "!" trên đầu quái sắp ra chiêu.
/// Mọi cảnh báo tự hủy khi hết thời gian. Dùng chung cho quái tinh anh, boss và quái đặc biệt.
/// </summary>
public class Telegraph : MonoBehaviour
{
    public enum Shape { Line, Circle, Mark }

    private Shape shape;
    private float duration, t;
    private Color color;
    private SpriteRenderer frame, fill, core;
    private Transform follow;
    private Vector3 followOffset;
    private float length, width, radius;

    private static Sprite pixel, disc, ring, bang;

    public static Telegraph Line(Vector2 origin, Vector2 dir, float length, float width, float duration, Color color)
    {
        Telegraph tg = Create(Shape.Line, duration, color);
        dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        tg.transform.position = origin;
        tg.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        tg.length = length; tg.width = width;
        tg.frame = tg.Layer(Pixel, 8, new Color(color.r, color.g, color.b, 0.18f));
        tg.fill = tg.Layer(Pixel, 9, new Color(color.r, color.g, color.b, 0.45f));
        tg.core = tg.Layer(Pixel, 10, new Color(1f, 1f, 1f, 0.7f));
        tg.Apply(0f);
        return tg;
    }

    public static Telegraph Circle(Vector2 pos, float radius, float duration, Color color)
    {
        Telegraph tg = Create(Shape.Circle, duration, color);
        tg.transform.position = pos;
        tg.radius = radius;
        tg.frame = tg.Layer(Ring, 9, new Color(color.r, color.g, color.b, 0.9f));
        tg.fill = tg.Layer(Disc, 8, new Color(color.r, color.g, color.b, 0.35f));
        tg.core = tg.Layer(Disc, 7, new Color(color.r, color.g, color.b, 0.12f));
        tg.frame.transform.localScale = Vector3.one * radius * 2f;
        tg.core.transform.localScale = Vector3.one * radius * 2f;
        tg.Apply(0f);
        return tg;
    }

    /// <summary>Dấu "!" bám theo một đối tượng (quái sắp ra chiêu).</summary>
    public static Telegraph Mark(Transform target, float height, float duration, Color color)
    {
        Telegraph tg = Create(Shape.Mark, duration, color);
        tg.follow = target;
        tg.followOffset = new Vector3(0f, height, 0f);
        tg.transform.position = target.position + tg.followOffset;
        tg.core = tg.Layer(Bang, 60, color);
        tg.core.transform.localScale = Vector3.one * 0.9f;
        return tg;
    }

    private static Telegraph Create(Shape s, float duration, Color color)
    {
        GameObject go = new GameObject("Telegraph_" + s);
        Telegraph tg = go.AddComponent<Telegraph>();
        tg.shape = s;
        tg.duration = Mathf.Max(0.05f, duration);
        tg.color = color;
        return tg;
    }

    private SpriteRenderer Layer(Sprite sp, int order, Color c)
    {
        GameObject g = new GameObject("L");
        g.transform.SetParent(transform, false);
        SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.sortingOrder = order;
        sr.color = c;
        return sr;
    }

    private void Update()
    {
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / duration);
        if (follow != null) transform.position = follow.position + followOffset;
        else if (shape == Shape.Mark) { Destroy(gameObject); return; }
        Apply(k);
        if (t >= duration) Destroy(gameObject);
    }

    private void Apply(float k)
    {
        // nhấp nháy nhanh dần ở 30% cuối để báo "sắp trúng"
        bool blink = k > 0.7f && Mathf.Repeat(t * (10f + k * 14f), 1f) > 0.5f;
        switch (shape)
        {
            case Shape.Line:
                frame.transform.localPosition = new Vector3(length * 0.5f, 0f, 0f);
                frame.transform.localScale = new Vector3(length, width, 1f);
                fill.transform.localPosition = new Vector3(length * k * 0.5f, 0f, 0f);
                fill.transform.localScale = new Vector3(length * k, width, 1f);
                core.transform.localPosition = new Vector3(length * 0.5f, 0f, 0f);
                core.transform.localScale = new Vector3(length, Mathf.Max(1f / 16f, width * 0.12f), 1f);
                Color fc = color; fc.a = blink ? 0.75f : 0.45f; fill.color = fc;
                break;
            case Shape.Circle:
                fill.transform.localScale = Vector3.one * radius * 2f * k;
                Color rc = blink ? Color.white : color; rc.a = 0.9f; frame.color = rc;
                break;
            case Shape.Mark:
                float pop = k < 0.15f ? Mathf.Lerp(0.3f, 1.15f, k / 0.15f) : 1f;
                core.transform.localScale = Vector3.one * 0.9f * pop;
                core.color = blink ? Color.white : color;
                break;
        }
    }

    // ───── sprite tạo bằng code (pixel, lọc Point) ─────
    private static Texture2D Tex(int w, int h)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        return t;
    }

    private static Sprite Pixel
    {
        get
        {
            if (pixel != null) return pixel;
            Texture2D t = Tex(1, 1); t.SetPixel(0, 0, Color.white); t.Apply();
            return pixel = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }
    }

    private static Sprite Disc
    {
        get
        {
            if (disc != null) return disc;
            const int n = 48; Texture2D t = Tex(n, n);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                t.SetPixel(x, y, Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(n / 2f, n / 2f)) <= n / 2f - .5f ? Color.white : Color.clear);
            t.Apply();
            return disc = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        }
    }

    private static Sprite Ring
    {
        get
        {
            if (ring != null) return ring;
            const int n = 48; Texture2D t = Tex(n, n);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(n / 2f, n / 2f));
                t.SetPixel(x, y, d <= n / 2f - .5f && d >= n / 2f - 2.5f ? Color.white : Color.clear);
            }
            t.Apply();
            return ring = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        }
    }

    private static Sprite Bang
    {
        get
        {
            if (bang != null) return bang;
            // dấu "!" pixel 7x12 có viền tối
            string[] rows = {
                ".ooooo.", "oWWWWWo", "oWWWWWo", ".oWWWo.", ".oWWWo.", ".oWWWo.",
                "..oWo..", "..ooo..", ".ooooo.", ".oWWWo.", ".oWWWo.", ".ooooo." };
            Texture2D t = Tex(7, 12);
            for (int y = 0; y < 12; y++) for (int x = 0; x < 7; x++)
            {
                char ch = rows[11 - y][x];
                t.SetPixel(x, y, ch == 'W' ? Color.white : (ch == 'o' ? new Color(0.1f, 0.06f, 0.16f, 1f) : Color.clear));
            }
            t.Apply();
            return bang = Sprite.Create(t, new Rect(0, 0, 7, 12), new Vector2(0.5f, 0f), 16f);
        }
    }
}
