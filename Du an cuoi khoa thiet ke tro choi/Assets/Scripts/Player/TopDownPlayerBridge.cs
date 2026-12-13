using UnityEngine;
using TopDownCharacter2D;
using TopDownCharacter2D.Attacks.Melee;
using TopDownCharacter2D.Stats;

/// <summary>
/// Điểm vào duy nhất của hệ thống quái/spawn/vũ khí tới code TopDownCharacter2D.
/// Nếu tên thuộc tính trong CharacterStatsHandler khác, chỉ cần sửa file này.
/// </summary>
public static class TopDownPlayerBridge
{
    private static float cachedSpeed = -1f;
    private static float cachedAt = -100f;
    private static TopDownPlayerLink cachedLink;
    private static CharacterStatsHandler cachedHandler;
    private static float cachedBaseSpeed;
    private static TopDownMelee cachedMelee;
    private static bool warnedNoMelee;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        cachedSpeed = -1f;
        cachedAt = -100f;
        cachedLink = null;
        cachedHandler = null;
        cachedBaseSpeed = 0f;
        cachedMelee = null;
        warnedNoMelee = false;
    }

    /// <summary>
    /// Tốc độ chạy THỰC TẾ của Player (đơn vị/giây).
    /// TopDownMovement cộng 'speed' vào vận tốc mỗi FixedUpdate rồi Rigidbody2D.linearDamping kìm lại,
    /// nên vận tốc tối đa = speed / (fixedDeltaTime x linearDamping). Ví dụ speed 3, damping 25, 50Hz -> 6 đơn vị/giây.
    /// Quái dùng giá trị này làm mốc để chạy nhanh/chậm hơn người chơi.
    /// </summary>
    public static float GetMoveSpeed(Transform player, float fallback)
    {
        if (player == null) return fallback;

        // Hàm này được gọi rất nhiều lần mỗi frame bởi hàng trăm quái -> lưu tạm 0.25 giây
        if (cachedSpeed > 0f && Time.time - cachedAt < 0.25f) return cachedSpeed;

        if (!player.TryGetComponent(out CharacterStatsHandler handler)) return fallback;

        if (handler.CurrentStats == null) return fallback;
        float speed = handler.CurrentStats.speed;
        if (player.TryGetComponent(out Rigidbody2D rb) && rb.linearDamping > 0.0001f)
            speed = speed / (Time.fixedDeltaTime * rb.linearDamping);

        cachedSpeed = speed;
        cachedAt = Time.time;
        return speed;
    }

    /// <summary>
    /// Áp hệ số tốc độ chạy (PlayerStats.moveSpeedMultiplier) vào TopDownCharacter2D.
    /// Nhớ tốc độ gốc ở lần gọi đầu tiên rồi luôn đặt = gốc x hệ số.
    /// </summary>
    public static void ApplyMoveSpeedMultiplier(Transform player, float multiplier)
    {
        if (player == null || !player.TryGetComponent(out CharacterStatsHandler handler)) return;

        if (handler.CurrentStats == null) return;
        if (handler != cachedHandler)
        {
            cachedHandler = handler;
            cachedBaseSpeed = handler.CurrentStats.speed;
        }
        handler.CurrentStats.speed = cachedBaseSpeed * Mathf.Clamp(multiplier, 0.5f, 1.5f);
        cachedAt = -100f; // buộc GetMoveSpeed tính lại
    }

    /// <summary>
    /// Áp chỉ số Survivor (sát thương cộng thêm, hệ số sát thương, chí mạng) lên sát thương gốc của một đòn
    /// đến từ các script TopDownCharacter2D (ví dụ nhát chém của TopDownMelee).
    /// </summary>
    public static float ScaleDamage(float baseDamage)
    {
        PlayerStats s = PlayerStats.Instance;
        if (s == null) return baseDamage;

        float dmg = (baseDamage + s.bonusDamage * 0.5f) * s.damageMultiplier;
        if (s.critChance > 0f && Random.value < s.critChance)
            dmg *= s.critDamageMultiplier;
        return dmg;
    }

    /// <summary>
    /// Vung một nhát cận chiến qua TopDownMelee trên Player (dùng cho vũ khí có meleeConfig trong WeaponManager).
    /// 'damage' là sát thương đã tính xong chỉ số game.
    /// </summary>
    public static bool Swing(MeleeAttackConfig config, Vector2 direction, float damage)
    {
        if (config == null) return false;

        if (cachedMelee == null) cachedMelee = Object.FindFirstObjectByType<TopDownMelee>();
        if (cachedMelee == null)
        {
            if (!warnedNoMelee)
            {
                warnedNoMelee = true;
                Debug.LogWarning("[WeaponManager] Có vũ khí cận chiến (meleeConfig) nhưng Player chưa có TopDownMelee.");
            }
            return false;
        }

        cachedMelee.Swing(config, direction, damage);
        return true;
    }

    /// <summary>Báo cho Player biết vừa bị đánh bởi 'source' (để đẩy lùi qua TopDownKnockBack nếu có).</summary>
    public static void NotifyPlayerHit(Transform source)
    {
        if (cachedLink == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p == null) return;
            cachedLink = TopDownPlayerLink.GetOrAdd(p.transform);
        }
        cachedLink?.NotifyHit(source);
    }
}
