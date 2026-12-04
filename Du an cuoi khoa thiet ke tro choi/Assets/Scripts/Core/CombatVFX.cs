using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class CombatVFX : MonoBehaviour
{
    public static CombatVFX Instance { get; private set; }

    [Header("Cấu hình Số Sát Thương Nảy Liên Tục")]
    [SerializeField] private float popupDuration = 0.55f;
    [SerializeField] private float popupRiseSpeed = 2.8f;

    [Header("Cấu hình Hạt Nổ Khi Quái Chết")]
    [SerializeField] private int burstParticleCount = 14;

    private readonly Queue<TextMeshPro> popupPool = new Queue<TextMeshPro>();
    private readonly Queue<SpriteRenderer> particlePool = new Queue<SpriteRenderer>();
    private Sprite squareSprite;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        // Tạo sẵn 1 pixel trắng làm hạt nổ siêu nhẹ
        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        squareSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
    }

    // 1. Gọi khi quái trúng đạn: Chớp trắng + Nảy số sát thương
    public void PlayHitEffect(SpriteRenderer targetRenderer, Vector3 hitPos, float damage, bool isCrit = false)
    {
        if (targetRenderer != null && targetRenderer.gameObject.activeInHierarchy)
            StartCoroutine(FlashWhiteRoutine(targetRenderer));

        SpawnDamageNumber(hitPos, damage, isCrit);
    }

    // 2. Gọi khi quái chết: Nổ tung hạt màu rực rỡ
    public void PlayDeathBurst(Vector3 pos, Color burstColor)
    {
        for (int i = 0; i < burstParticleCount; i++)
        {
            SpriteRenderer sr = GetParticle();
            sr.transform.position = pos;
            sr.color = Color.Lerp(burstColor, Color.yellow, Random.value * 0.5f);
            float size = Random.Range(0.18f, 0.38f);
            sr.transform.localScale = Vector3.one * size;
            sr.gameObject.SetActive(true);

            Vector2 dir = Random.insideUnitCircle.normalized * Random.Range(3.5f, 8.5f);
            StartCoroutine(ParticleFlyRoutine(sr, dir, Random.Range(0.25f, 0.45f)));
        }
    }

    private IEnumerator FlashWhiteRoutine(SpriteRenderer sr)
    {
        Color original = sr.color;
        sr.color = new Color(3f, 3f, 3f, 1f); // Đẩy sáng rực khi trúng đạn
        yield return new WaitForSeconds(0.06f);
        if (sr != null) sr.color = original;
    }

    private void SpawnDamageNumber(Vector3 pos, float damage, bool isCrit)
    {
        TextMeshPro tmp = GetPopup();
        tmp.transform.position = pos + new Vector3(Random.Range(-0.35f, 0.35f), 0.4f, 0f);
        tmp.text = isCrit ? $"{Mathf.RoundToInt(damage)}!" : Mathf.RoundToInt(damage).ToString();
        tmp.fontSize = isCrit ? 7.5f : 5.2f;
        tmp.color = isCrit ? new Color(1f, 0.25f, 0.1f) : new Color(1f, 0.92f, 0.2f);
        tmp.gameObject.SetActive(true);

        StartCoroutine(PopupAnimateRoutine(tmp, isCrit ? 1.35f : 1.0f));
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

    private IEnumerator ParticleFlyRoutine(SpriteRenderer sr, Vector2 velocity, float duration)
    {
        float elapsed = 0f;
        Vector3 startScale = sr.transform.localScale;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            sr.transform.position += (Vector3)(velocity * (1f - t) * Time.deltaTime);
            sr.transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
            yield return null;
        }

        sr.gameObject.SetActive(false);
        particlePool.Enqueue(sr);
    }

    private TextMeshPro GetPopup()
    {
        if (popupPool.Count > 0) return popupPool.Dequeue();

        GameObject go = new GameObject("DmgPopup");
        go.transform.SetParent(transform);
        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontStyle = FontStyles.Bold;
        tmp.outlineWidth = 0.22f;
        tmp.outlineColor = Color.black;
        tmp.sortingOrder = 50;
        return tmp;
    }

    private SpriteRenderer GetParticle()
    {
        if (particlePool.Count > 0) return particlePool.Dequeue();

        GameObject go = new GameObject("VFX_Particle");
        go.transform.SetParent(transform);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = squareSprite;
        sr.sortingOrder = 20;
        return sr;
    }
}