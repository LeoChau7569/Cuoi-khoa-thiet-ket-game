using System.Collections.Generic;
using UnityEngine;

/// <summary>Hiệu ứng hình ảnh tự sinh (không cần file ảnh/prefab).</summary>
public static class SpecialFx
{
    private static Sprite circle;

    /// <summary>Hình tròn trắng đường kính đúng 1 đơn vị.</summary>
    public static Sprite Circle
    {
        get
        {
            if (circle != null) return circle;

            // Ưu tiên sprite hình tròn giữ chỗ trong Assets/Resources/Placeholders (có thể thay bằng ảnh vẽ tay)
            Sprite ph = Resources.Load<Sprite>("Placeholders/ph_circle");
            if (ph != null) { circle = ph; return circle; }

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float r = size * 0.5f;
            Color32[] px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    float a = Mathf.Clamp01((r - d) / 1.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return circle;
        }
    }

    /// <summary>Sprite hình khối giữ chỗ theo loại vũ khí (hoặc sprite riêng nếu data.visualSprite có giá trị).</summary>
    public static Sprite ShapeFor(SpecialWeaponData data, Sprite fallback)
    {
        if (data == null) return fallback;
        if (data.visualSprite != null) return data.visualSprite;
        Sprite world = ArtLookup.Try("SpecialWeapons", data.kind + "_world");   // ảnh vẽ tay trong thế giới game
        if (world != null) return world;
        string n = null;
        switch (data.kind)
        {
            case SpecialWeaponKind.OrbitShield: n = "ph_circle"; break;
            case SpecialWeaponKind.Boomerang: n = "ph_diamond"; break;
            case SpecialWeaponKind.Shuriken: n = "ph_star"; break;
            case SpecialWeaponKind.Mine: n = "ph_square"; break;
            case SpecialWeaponKind.Lance: n = "ph_bar"; break;
        }
        if (n == null) return fallback;
        Sprite s = Resources.Load<Sprite>("Placeholders/" + n);
        return s != null ? s : fallback;
    }

    /// <summary>true nếu vũ khí có ảnh vẽ tay (visualSprite hoặc *_world) - khi đó không được kéo méo tỉ lệ.</summary>
    public static bool HasArt(SpecialWeaponData data)
    {
        if (data == null) return false;
        return data.visualSprite != null || ArtLookup.Try("SpecialWeapons", data.kind + "_world") != null;
    }

    public static SpriteRenderer MakeCircle(string name, Color color, float diameter, int sortingOrder)
    {
        GameObject go = new GameObject(name);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Circle;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
        go.transform.localScale = Vector3.one * diameter;
        return sr;
    }

    /// <summary>Tạo vật thể hiển thị: dùng visualPrefab nếu có, không thì hình tròn màu.</summary>
    public static GameObject Spawn(SpecialWeaponData data, string name, float diameter, int sortingOrder)
    {
        if (data != null && data.visualPrefab != null)
        {
            GameObject inst = Object.Instantiate(data.visualPrefab);
            inst.name = name;
            return inst;
        }
        SpriteRenderer sr = MakeCircle(name, data != null ? data.color : Color.white, diameter, sortingOrder);
        sr.sprite = ShapeFor(data, sr.sprite);
        return sr.gameObject;
    }

    public static Color ElementColor(SpecialElement e)
    {
        switch (e)
        {
            case SpecialElement.Fire: return new Color(1f, 0.5f, 0.2f, 1f);
            case SpecialElement.Frost: return new Color(0.55f, 0.85f, 1f, 1f);
            case SpecialElement.Lightning: return new Color(0.78f, 0.6f, 1f, 1f);
        }
        return Color.white;
    }

    public static string ElementName(SpecialElement e)
    {
        switch (e)
        {
            case SpecialElement.Fire: return "Lửa";
            case SpecialElement.Frost: return "Băng";
            case SpecialElement.Lightning: return "Điện";
        }
        return "";
    }
}

/// <summary>Mỗi quái chỉ bị 1 vũ khí đánh lại sau 'interval' giây (tránh bị trừ máu mỗi frame).</summary>
public class HitGate
{
    private readonly Dictionary<EnemyController, float> next = new Dictionary<EnemyController, float>();
    private readonly List<EnemyController> pruneBuf = new List<EnemyController>();

    public bool TryHit(EnemyController e, float interval)
    {
        float now = Time.time;
        if (next.TryGetValue(e, out float t) && now < t) return false;
        next[e] = now + interval;
        if (next.Count > 300) Prune(now);
        return true;
    }

    private void Prune(float now)
    {
        pruneBuf.Clear();
        foreach (var kv in next)
            if (kv.Value < now) pruneBuf.Add(kv.Key);
        for (int i = 0; i < pruneBuf.Count; i++)
            next.Remove(pruneBuf[i]);
    }
}
