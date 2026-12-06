using UnityEngine;
using TopDownCharacter2D.Stats;

/// <summary>
/// Điểm DUY NHẤT trong hệ thống quái/spawn chạm vào code TopDownCharacter2D.
/// Nếu tên thuộc tính trong CharacterStatsHandler khác, chỉ cần sửa file này.
/// </summary>
public static class TopDownPlayerBridge
{
    public static float GetMoveSpeed(Transform player, float fallback)
    {
        if (player != null && player.TryGetComponent(out CharacterStatsHandler handler))
            return handler.CurrentStats.speed;
        return fallback;
    }

    private static CharacterStatsHandler cachedHandler;
    private static float cachedBaseSpeed;

    /// <summary>
    /// Áp hệ số tốc độ chạy (PlayerStats.moveSpeedMultiplier) vào TopDownCharacter2D.
    /// Nhớ tốc độ gốc ở lần gọi đầu tiên rồi luôn đặt = gốc x hệ số.
    /// </summary>
    public static void ApplyMoveSpeedMultiplier(Transform player, float multiplier)
    {
        if (player == null || !player.TryGetComponent(out CharacterStatsHandler handler)) return;

        if (handler != cachedHandler)
        {
            cachedHandler = handler;
            cachedBaseSpeed = handler.CurrentStats.speed;
        }
        handler.CurrentStats.speed = cachedBaseSpeed * multiplier;
    }
}
