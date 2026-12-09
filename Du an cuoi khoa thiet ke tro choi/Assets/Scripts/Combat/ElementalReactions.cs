using System.Collections.Generic;
using UnityEngine;

public static class ElementalReactions
{
    public const float OverloadRadius = 1.6f;
    public const float SteamRadius = 2.2f;
    public const float FieldRadius = 3.0f;

    private static readonly List<EnemyController> buf = new List<EnemyController>(48);
    private static int depth;

    private static float Area => PlayerStats.Instance != null ? PlayerStats.Instance.areaMultiplier : 1f;

    /// <summary>Kiểm tra và kích các phản ứng theo trạng thái hiện có của quái. triggerDmg = sát thương đòn vừa trúng.</summary>
    public static void Run(EnemyController e, float triggerDmg)
    {
        if (e == null || e.IsDead || e.ReactionLocked || depth > 0) return;
        depth++;
        try
        {
            Vector2 pos = e.transform.position;

            // 1) HƠI NƯỚC: Băng + Cháy
            if (e.IsChilled && e.IsBurning)
            {
                float combined = e.ChillRemaining + e.BurnRemaining;
                float scale = Mathf.Lerp(1f, 2f, Mathf.Clamp01(combined / 5f));
                float blast = scale * e.BurnDamageRemaining + triggerDmg;
                e.ClearChill(); e.ClearBurn();
                float r = SteamRadius * Area;
                SpecialFxRunner.Flash(pos, new Color(0.9f, 0.97f, 1f, 0.8f), 0.5f, r * 2f, 0.3f);
                Blast(pos, r, blast, false);
            }

            // 2) QUÁ TẢI: Cháy + Điện
            if (e.IsBurning && e.IsShocked)
            {
                e.ClearBurn(); e.ClearShock();
                SpecialFxRunner.Flash(pos, new Color(1f, 0.9f, 0.3f, 0.85f), 0.5f, 3.2f, 0.25f);
                Blast(pos, OverloadRadius, triggerDmg * 0.6f, false);
            }

            // 3) KHÓI ĐỘC: Cháy + Độc (nổ như Quá tải, kèm Độc)
            if (e.IsBurning && e.IsPoisoned)
            {
                e.ClearBurn(); e.ClearPoison();
                SpecialFxRunner.Flash(pos, new Color(0.55f, 0.9f, 0.3f, 0.85f), 0.5f, 3.2f, 0.3f);
                Blast(pos, OverloadRadius, triggerDmg * 0.6f, true);
            }

            // 4) ĐỘC HÓA: Băng + Độc -> sát thương theo thời gian x3
            if (e.IsChilled && e.IsPoisoned && !e.IsDotBoosted)
            {
                float dur = 0.5f * (e.ChillRemaining + e.PoisonRemaining);
                e.ApplyDotBoost(3f, Mathf.Max(0.5f, dur));
                SpecialFxRunner.Flash(pos, new Color(0.45f, 1f, 0.7f, 0.7f), 0.4f, 1.8f, 0.3f);
            }

            // 5) PHÓNG XẠ: Điện + Độc -> 0.5 giây mọi trạng thái cơ bản
            if (e.IsShocked && e.IsPoisoned && e.RadiatedReady)
            {
                e.MarkRadiated(1.5f);
                e.ApplyChill(0.45f, 0.5f);
                e.ApplyBurn(Mathf.Max(3f, triggerDmg * 0.4f), 0.5f);
                e.ApplyShock(0.5f);
                e.ApplyBleed(Mathf.Max(3f, triggerDmg * 0.3f), 0.5f);
                // Độc đã có sẵn trên quái (là điều kiện của phản ứng này)
                e.LockReactions(0.4f);   // các trạng thái mới không kích phản ứng khác ngay lập tức
                SpecialFxRunner.Flash(pos, new Color(0.7f, 1f, 0.4f, 0.75f), 0.4f, 2.4f, 0.3f);
            }
        }
        finally { depth--; }
    }

    private static void Blast(Vector2 pos, float radius, float dmg, bool poison)
    {
        int n = EnemySwarmManager.QueryEnemiesInRadius(pos, radius, buf);
        for (int i = 0; i < n; i++)
        {
            EnemyController other = buf[i];
            if (other == null || other.IsDead) continue;
            other.TakeDamage(dmg);   // đánh thẳng, không kích phản ứng tiếp (tránh nổ dây chuyền vô hạn)
            if (poison && !other.IsDead) other.ApplyPoison(2f + dmg * 0.1f, 4f, 3);
        }
    }

    /// <summary>TỪ TRƯỜNG: sinh vùng từ trường quanh xác quái vừa chết. Thời gian = nửa tổng thời gian còn lại của Băng và Điện.</summary>
    public static void SpawnMagneticField(EnemyController dead, Vector2 pos, float chillRemaining, float shockRemaining)
    {
        float duration = Mathf.Max(0.8f, 0.5f * (chillRemaining + shockRemaining));
        MagneticField.Create(pos, FieldRadius * Area, duration, dead != null ? dead.MainRenderer : null,
                             dead != null ? dead.transform.lossyScale : Vector3.one);
    }
}

/// <summary>
/// Vùng từ trường hình tròn. Trong thời gian tồn tại: mọi đạn bay vào vùng sẽ sống thêm đúng bằng thời gian còn lại của vùng,
/// xuyên vô hạn và chỉ quay quanh tâm. Sprite quái được giữ lại trên màn hình đến khi vùng kết thúc.
/// </summary>
public class MagneticField : MonoBehaviour
{
    public Vector2 Center { get; private set; }
    public float Radius { get; private set; }
    private float endTime, scanTimer;
    private SpriteRenderer fill, ring, ghost;
    private static readonly List<Bullet> scanBuf = new List<Bullet>(64);

    public bool Alive => this != null && Time.time < endTime;
    public float Remaining => Mathf.Max(0f, endTime - Time.time);

    public static MagneticField Create(Vector2 pos, float radius, float duration, SpriteRenderer source, Vector3 sourceScale)
    {
        GameObject go = new GameObject("MagneticField");
        go.transform.position = pos;
        MagneticField f = go.AddComponent<MagneticField>();
        f.Center = pos; f.Radius = radius; f.endTime = Time.time + duration;

        f.fill = SpecialFx.MakeCircle("Fill", new Color(0.55f, 0.6f, 1f, 0.22f), radius * 2f, 4);
        f.fill.transform.SetParent(go.transform, false); f.fill.transform.localPosition = Vector3.zero;
        f.ring = SpecialFx.MakeCircle("Ring", new Color(0.8f, 0.9f, 1f, 0.16f), radius * 2.06f, 3);
        f.ring.transform.SetParent(go.transform, false); f.ring.transform.localPosition = Vector3.zero;

        if (source != null && source.sprite != null)
        {
            GameObject g = new GameObject("DeadEnemyGhost");
            g.transform.SetParent(go.transform, false);
            g.transform.localPosition = Vector3.zero;
            g.transform.localScale = sourceScale;
            f.ghost = g.AddComponent<SpriteRenderer>();
            f.ghost.sprite = source.sprite;
            f.ghost.flipX = source.flipX;
            f.ghost.sortingLayerID = source.sortingLayerID;
            f.ghost.sortingOrder = source.sortingOrder + 1;
            f.ghost.color = new Color(0.85f, 0.9f, 1f, 1f);
        }
        return f;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;

        float left = Remaining;
        if (left <= 0f) { Destroy(gameObject); return; }

        float pulse = 1f + 0.03f * Mathf.Sin(Time.time * 9f);
        if (fill != null) fill.transform.localScale = Vector3.one * (Radius * 2f * pulse);
        if (ring != null) ring.transform.Rotate(0f, 0f, 40f * Time.deltaTime);
        if (ghost != null)
        {
            Color c = ghost.color; c.a = left < 0.4f ? left / 0.4f : 1f;   // mờ dần ở 0.4 giây cuối
            ghost.color = c;
        }

        scanTimer -= Time.deltaTime;
        if (scanTimer > 0f) return;
        scanTimer = 0.08f;

        scanBuf.Clear();
        Bullet[] all = FindObjectsByType<Bullet>(FindObjectsSortMode.None);
        float r2 = Radius * Radius;
        for (int i = 0; i < all.Length; i++)
        {
            Bullet b = all[i];
            if (b == null || b.IsCaptured) continue;
            if (((Vector2)b.transform.position - Center).sqrMagnitude <= r2)
                b.EnterField(this, left);
        }
    }
}
