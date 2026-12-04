using System.Collections.Generic;
using UnityEngine;

public class ChestGlowVFX : MonoBehaviour
{
    [Header("Cấu hình hào quang rương báu")]
    [SerializeField] private Color glowColor = new Color(1f, 0.85f, 0.15f, 0.9f);
    [SerializeField] private float haloSizeMultiplier = 2.6f;
    [SerializeField] private float rotateSpeed = 45f;
    [SerializeField] private float pulseSpeed = 4f;

    private Transform haloTransform;
    private SpriteRenderer haloRenderer;
    private SpriteRenderer chestRenderer;
    private Vector3 baseChestScale;
    private float timeOffset;
    private float sparkleTimer;

    private static Sprite cachedSunburstSprite;
    private static Sprite cachedSparkleSprite;
    private static Material additiveMat;

    private void Start()
    {
        baseChestScale = transform.localScale;
        timeOffset = Random.Range(0f, 10f);

        chestRenderer = GetComponent<SpriteRenderer>();
        if (chestRenderer != null && chestRenderer.sortingOrder < 8)
            chestRenderer.sortingOrder = 8;

        CreateGoldenHalo();
    }

    public void SetRarityGlow(PixelArtUITheme.ItemRarityTier tier)
    {
        glowColor = tier switch
        {
            PixelArtUITheme.ItemRarityTier.RareBlue => new Color(0.22f, 0.78f, 1f, 0.95f),
            PixelArtUITheme.ItemRarityTier.LegendaryGold => new Color(1f, 0.84f, 0.14f, 1f),
            _ => new Color(0.92f, 0.95f, 1f, 0.75f)
        };
        if (haloRenderer != null)
            haloRenderer.color = glowColor;
    }

    private void CreateGoldenHalo()
    {
        Transform old = transform.Find("Chest_GoldenHalo");
        if (old != null) Destroy(old.gameObject);

        GameObject haloObj = new GameObject("Chest_GoldenHalo");
        haloObj.transform.SetParent(transform, false);
        haloObj.transform.localPosition = Vector3.zero;
        haloTransform = haloObj.transform;

        haloRenderer = haloObj.AddComponent<SpriteRenderer>();
        haloRenderer.sprite = GetSunburstHaloSprite();
        haloRenderer.color = glowColor;
        haloRenderer.sortingOrder = (chestRenderer != null ? chestRenderer.sortingOrder : 8) + 1;
        Material mat = GetAdditiveMaterial();
        if (mat != null) haloRenderer.material = mat;

        float chestWorldWidth = (chestRenderer != null && chestRenderer.sprite != null)
            ? chestRenderer.sprite.bounds.size.x
            : 1f;
        haloTransform.localScale = Vector3.one * (chestWorldWidth * haloSizeMultiplier);
    }

    private void Update()
    {
        float t = Time.time * pulseSpeed + timeOffset;
        float wave = Mathf.Sin(t) * 0.5f + 0.5f;

        if (haloTransform != null && haloRenderer != null)
        {
            haloTransform.Rotate(0f, 0f, -rotateSpeed * Time.deltaTime);
            float chestWorldWidth = (chestRenderer != null && chestRenderer.sprite != null)
                ? chestRenderer.sprite.bounds.size.x
                : 1f;
            float pulseScale = chestWorldWidth * haloSizeMultiplier * (0.9f + wave * 0.25f);
            haloTransform.localScale = Vector3.one * pulseScale;

            Color c = glowColor;
            c.a = Mathf.Lerp(0.45f, 0.95f, wave);
            haloRenderer.color = c;
        }

        if (chestRenderer != null)
        {
            chestRenderer.color = Color.Lerp(Color.white, new Color(1f, 0.96f, 0.72f, 1f), wave * 0.55f);
        }

        float bounce = 1f + Mathf.Sin(t * 1.2f) * 0.06f;
        transform.localScale = new Vector3(baseChestScale.x * bounce, baseChestScale.y * (2f - bounce), baseChestScale.z);

        sparkleTimer += Time.deltaTime;
        if (sparkleTimer >= 0.22f)
        {
            sparkleTimer = 0f;
            SpawnGoldenSparkle();
        }
    }

    private void SpawnGoldenSparkle()
    {
        GameObject spObj = new GameObject("Chest_Sparkle");
        Vector2 offset = new Vector2(Random.Range(-0.45f, 0.45f), Random.Range(-0.2f, 0.25f));
        spObj.transform.position = transform.position + (Vector3)offset;
        spObj.transform.localScale = Vector3.one * Random.Range(0.18f, 0.32f);

        SpriteRenderer sr = spObj.AddComponent<SpriteRenderer>();
        sr.sprite = GetSparkleSprite();
        sr.color = new Color(glowColor.r, glowColor.g, glowColor.b, 1f);
        sr.sortingOrder = (chestRenderer != null ? chestRenderer.sortingOrder : 8) + 2;
        Material mat = GetAdditiveMaterial();
        if (mat != null) sr.material = mat;

        spObj.AddComponent<ChestSparkleParticle>();
    }

    private static Material GetAdditiveMaterial()
    {
        if (additiveMat != null) return additiveMat;
        Shader sh = Shader.Find("Legacy Shaders/Particles/Additive");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        if (sh != null) additiveMat = new Material(sh);
        return additiveMat;
    }

    private static Sprite GetSunburstHaloSprite()
    {
        if (cachedSunburstSprite != null) return cachedSunburstSprite;

        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] cols = new Color[size * size];
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 d = new Vector2(x, y) - center;
                float dist = d.magnitude / (size * 0.5f);
                float angle = Mathf.Atan2(d.y, d.x);

                float rays = Mathf.Pow(Mathf.Cos(angle * 6f) * 0.5f + 0.5f, 1.5f);
                float core = Mathf.Clamp01(1f - dist);
                float alpha = Mathf.Clamp01((core * core * 0.65f) + (rays * core * 0.75f));

                cols[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(cols);
        tex.Apply();
        cachedSunburstSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 128f);
        if (tex != null) tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
        if (cachedSunburstSprite != null) cachedSunburstSprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
        return cachedSunburstSprite;
    }

    private static Sprite GetSparkleSprite()
    {
        if (cachedSparkleSprite != null) return cachedSparkleSprite;

        int size = 16;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color[] cols = new Color[size * size];
        Vector2 c = new Vector2(size * 0.5f, size * 0.5f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x - c.x);
                float dy = Mathf.Abs(y - c.y);
                float star = Mathf.Clamp01(1f - (dx + dy) / 7f);
                cols[y * size + x] = new Color(1f, 1f, 1f, star * star);
            }
        }
        tex.SetPixels(cols);
        tex.Apply();
        cachedSparkleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
        if (tex != null) tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
        if (cachedSparkleSprite != null) cachedSparkleSprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
        return cachedSparkleSprite;
    }
}

public class ChestSparkleParticle : MonoBehaviour
{
    private float life = 0.65f;
    private float maxLife = 0.65f;
    private SpriteRenderer sr;

    private void Start() => sr = GetComponent<SpriteRenderer>();

    private void Update()
    {
        transform.position += Vector3.up * (0.75f * Time.deltaTime);
        life -= Time.deltaTime;
        if (sr != null)
        {
            Color c = sr.color;
            c.a = Mathf.Clamp01(life / maxLife);
            sr.color = c;
        }
        if (life <= 0f) Destroy(gameObject);
    }
}