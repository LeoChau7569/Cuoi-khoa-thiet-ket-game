using System.Collections.Generic;
using TopDownCharacter2D.Attacks.Melee;
using UnityEngine;

/// <summary>
/// Tự gắn vào mỗi nhát chém do TopDownMelee tạo ra (bởi AutoMeleeDriver).
/// MeleeAttackController gốc chỉ gây sát thương cho vật có HealthSystem qua OnTriggerEnter2D,
/// mà quái của game không có HealthSystem (quái thường còn tắt cả collider). Component này làm thay phần đó:
/// mỗi frame quét quái theo lưới swarm, lấy hình dạng collider của nhát chém để xét trúng, rồi gọi EnemyController.TakeDamage.
/// Mỗi quái chỉ bị trúng 1 lần cho mỗi nhát chém.
/// </summary>
public class MeleeSwarmAdapter : MonoBehaviour
{
    private static readonly List<EnemyController> buf = new List<EnemyController>(48);
    private readonly HashSet<EnemyController> hit = new HashSet<EnemyController>();

    private float baseDamage;
    private bool preScaled;   // true = sát thương đã tính xong chỉ số (do WeaponManager truyền vào)
    private float fallbackRadius = 0.8f;
    private Collider2D shape;

    public void Init(MeleeAttackConfig config, float damageOverride = -1f)
    {
        if (damageOverride >= 0f)
        {
            baseDamage = damageOverride;
            preScaled = true;
        }
        else
        {
            baseDamage = config.power;
            preScaled = false;
        }
        fallbackRadius = Mathf.Max(0.5f, config.size * 0.6f);

        shape = GetComponent<Collider2D>();
        if (shape == null) shape = GetComponentInChildren<Collider2D>();
    }

    private void Update()
    {
        bool useShape = shape != null && shape.enabled;

        Vector2 center;
        float queryRadius;
        if (useShape)
        {
            Bounds b = shape.bounds;
            center = b.center;
            queryRadius = Mathf.Max(b.extents.x, b.extents.y) + 0.3f;
        }
        else
        {
            center = transform.position;
            queryRadius = fallbackRadius;
        }

        int n = EnemySwarmManager.QueryEnemiesInRadius(center, queryRadius, buf);
        for (int i = 0; i < n; i++)
        {
            EnemyController e = buf[i];
            if (e == null || e.IsDead || hit.Contains(e)) continue;

            Vector2 ep = e.transform.position;

            if (useShape)
            {
                // Trúng khi điểm gần nhất trên lưỡi kiếm nằm trong thân quái
                Vector2 closest = shape.ClosestPoint(ep);
                float reach = Mathf.Max(0.2f, e.HitRadius * 0.8f);
                if ((closest - ep).sqrMagnitude > reach * reach) continue;
            }

            hit.Add(e);
            e.TakeDamage(preScaled ? baseDamage : TopDownPlayerBridge.ScaleDamage(baseDamage));

            if (!e.IsDead && !e.IsEliteOrBoss)
            {
                Vector2 away = ep - center;
                if (away.sqrMagnitude > 0.0001f)
                    e.ApplySeparationOffset(away.normalized * 0.5f);
            }
        }
    }
}
