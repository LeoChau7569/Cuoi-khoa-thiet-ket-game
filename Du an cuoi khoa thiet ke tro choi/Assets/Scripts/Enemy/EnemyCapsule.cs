using UnityEngine;

/// <summary>Sprite viên nang (capsule) trắng, tạo bằng code — hình giữ chỗ cho quái đặc biệt (tô màu bằng SpriteRenderer.color).</summary>
public static class EnemyCapsule
{
    private static Sprite cached;

    /// <summary>Ảnh vẽ tay Assets/Resources/Sprites/Enemies/&lt;tank|speedster|floater&gt;.png nếu có, không thì viên nang giữ chỗ.</summary>
    public static Sprite For(string kindId)
    {
        Sprite hand = ArtLookup.Try("Enemies", kindId);
        return hand != null ? hand : Sprite;
    }

    public static Sprite Sprite
    {
        get
        {
            if (cached != null) return cached;
            Sprite ph = Resources.Load<Sprite>("Placeholders/ph_capsule");
            if (ph != null) { cached = ph; return cached; }
            const int w = 32, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "EnemyCapsule" };
            float r = w * 0.5f;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float cx = x + 0.5f - r;
                    float cy;
                    if (y + 0.5f < r) cy = y + 0.5f - r;                    // nửa tròn dưới
                    else if (y + 0.5f > h - r) cy = y + 0.5f - (h - r);     // nửa tròn trên
                    else cy = 0f;
                    float d = Mathf.Sqrt(cx * cx + cy * cy);
                    bool inside = d <= r;
                    bool edge = d > r - 2.5f;
                    byte shade = (byte)(edge ? 150 : 255);
                    px[y * w + x] = inside ? new Color32(shade, shade, shade, 255) : new Color32(0, 0, 0, 0);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            cached = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f);
            cached.name = "EnemyCapsule";
            return cached;
        }
    }
}
