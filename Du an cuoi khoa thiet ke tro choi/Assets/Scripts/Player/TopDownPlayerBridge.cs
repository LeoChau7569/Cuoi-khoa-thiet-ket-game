using UnityEngine;
using TopDownCharacter2D.Stats;

public static class TopDownPlayerBridge
{
    public static float GetMoveSpeed(Transform player, float fallback)
    {
        if (player != null && player.TryGetComponent(out CharacterStatsHandler handler))
            return handler.CurrentStats.speed;
        return fallback;
    }
}