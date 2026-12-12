using System.Collections.Generic;
using TopDownCharacter2D.Attacks.Range;
using UnityEngine;

/// <summary>
/// Tự gắn vào mỗi đạn do ProjectileManager bắn ra (xem ProjectileManager.ShootBullet).
/// RangedAttackController gốc chỉ gây sát thương cho vật có HealthSystem qua va chạm, mà quái của game
/// không có HealthSystem (quái thường còn tắt collider). Component này làm thay phần đó:
/// mỗi frame quét dọc quãng đường đạn vừa bay trên lưới swarm và gọi EnemyController.TakeDamage.
/// Đạn biến mất (trả về pool) khi hết số lần xuyên; số lần xuyên = PlayerStats.pierceBonus.
/// </summary>
public class SwarmProjectileAdapter : MonoBehaviour
{
    private static readonly List<EnemyController> buf = new List<EnemyController>(32);
    private readonly HashSet<EnemyController> hit = new HashSet<EnemyController>();

    private RangedAttackConfig config;
    private float baseDamage;
    private float radius = 0.3f;
    private int pierceLeft;
    private Vector2 lastPos;
    private bool armed;

    public void Arm(RangedAttackConfig cfg)
    {
        config = cfg;
        baseDamage = cfg.power;
        radius = Mathf.Max(0.25f, cfg.size * 0.5f);
        pierceLeft = PlayerStats.Instance != null ? PlayerStats.Instance.pierceBonus : 0;
        hit.Clear();
        lastPos = transform.position;
        armed = true;
    }

    private void OnDisable()
    {
        armed = false;
    }

    private void Update()
    {
        if (!armed) return;

        Vector2 cur = transform.position;
        float dist = Vector2.Distance(lastPos, cur);

        // Đạn nhanh có thể bay qua quái trong 1 frame -> kiểm tra nhiều điểm dọc đường bay
        int steps = Mathf.Max(1, Mathf.CeilToInt(dist / Mathf.Max(0.15f, radius)));
        for (int s = 1; s <= steps; s++)
        {
            Vector2 p = Vector2.Lerp(lastPos, cur, (float)s / steps);
            int n = EnemySwarmManager.QueryEnemiesInRadius(p, radius, buf);
            for (int i = 0; i < n; i++)
            {
                EnemyController e = buf[i];
                if (e == null || e.IsDead || hit.Contains(e)) continue;

                hit.Add(e);
                e.TakeDamage(TopDownPlayerBridge.ScaleDamage(baseDamage));

                if (ProjectileManager.instance != null)
                    ProjectileManager.instance.CreateImpactParticlesAtPosition(p, config);

                pierceLeft--;
                if (pierceLeft < 0)
                {
                    armed = false;
                    gameObject.SetActive(false); // trả đạn về pool
                    return;
                }
            }
        }

        lastPos = cur;
    }
}
