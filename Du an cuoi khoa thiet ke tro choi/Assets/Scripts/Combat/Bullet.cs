using System.Collections.Generic;
using UnityEngine;

public enum BulletVisualStyle
{
    Normal,
    RapidYellow,   // Súng Liên Thanh (màu vàng)
    CannonPlasma   // Đại Bác (màu xanh plasma)
}

public class Bullet : MonoBehaviour
{
    /// <summary>Đạn đang bay (để Từ Trường bắt đạn mà không phải FindObjectsByType mỗi 0.08 giây).</summary>
    public static readonly System.Collections.Generic.List<Bullet> Active = new System.Collections.Generic.List<Bullet>(256);
    private void OnEnable() { Active.Add(this); }
    private void OnDisable() { Active.Remove(this); }

    [SerializeField] private float speed = 16f;
    [SerializeField] private float lifeTime = 1.35f;

    private Vector2 moveDir;
    private Vector2 perpDir;
    private float damage;
    private float timer;
    private float age;
    private int remainingPierce = 0;
    private float hitRadius = 0.28f;
    // Hitbox + kích thước hiển thị của đạn cơ bản (tăng để dễ trúng quái hơn)
    private const float HitboxScale = 1.9f;
    private const float VisualBoost = 1.3f;
    private float collisionCheckTimer = 0f;
    private bool hasCustomVisualScale = false;
    private BulletVisualStyle visualStyle = BulletVisualStyle.Normal;
    private Vector3 baseScale = Vector3.one;
    private float visualPhase;
    private SpriteRenderer cachedSr;
    private float trailTimer;
    private bool defaultsCaptured;
    private float defaultSpeed;
    private float defaultLifeTime;

    // Từ Trường (Băng+Điện): đạn bị giữ lại quay quanh tâm, xuyên vô hạn, sống thêm bằng thời gian từ trường
    private MagneticField field;
    private float orbitAngle, orbitRadius, orbitSign = 1f, orbitRehit;
    public bool IsCaptured => field != null;

    private readonly HashSet<EnemyController> hitTargets = new HashSet<EnemyController>();
    private static readonly List<EnemyController> swarmQueryBuffer = new List<EnemyController>(16);

    private void Awake()
    {
        cachedSr = GetComponentInChildren<SpriteRenderer>();
    }

    public void SetDirection(Vector2 dir, float dmg = 12f, BulletVisualStyle style = BulletVisualStyle.Normal, float phaseOffset = 0f)
    {
        // Đạn dùng lại từ pool: luôn trả speed / lifeTime về mặc định trước khi áp config của vũ khí mới
        if (!defaultsCaptured)
        {
            defaultSpeed = speed;
            defaultLifeTime = lifeTime;
            defaultsCaptured = true;
        }
        speed = defaultSpeed;
        lifeTime = defaultLifeTime;

        moveDir = dir.normalized;
        perpDir = new Vector2(-moveDir.y, moveDir.x);
        damage = dmg;
        timer = lifeTime;
        age = 0f;
        remainingPierce = 0;
        hitRadius = 0.28f * HitboxScale;
        collisionCheckTimer = 0f;
        visualStyle = style;
        visualPhase = phaseOffset;
        hitTargets.Clear();
        field = null;

        if (cachedSr != null)
            cachedSr.color = Color.white;
    }
    public void SyncBaseScaleFromVisual(Vector3 visualScale)
    {
        baseScale = visualScale * VisualBoost;
        hasCustomVisualScale = true;
        transform.localScale = baseScale;
    }
    public void SetPierce(int pierceCount)
    {
        remainingPierce = Mathf.Max(0, pierceCount);

        if (visualStyle == BulletVisualStyle.CannonPlasma || remainingPierce >= 5)
            hitRadius = 0.42f * HitboxScale;
        else if (visualStyle == BulletVisualStyle.RapidYellow || remainingPierce >= 2)
            hitRadius = 0.34f * HitboxScale;
        else
            hitRadius = 0.28f * HitboxScale;

        if (!hasCustomVisualScale)
        {
            baseScale = (remainingPierce >= 5 ? Vector3.one * 1.45f
                      : (remainingPierce >= 2 ? Vector3.one * 1.15f : Vector3.one)) * VisualBoost;
        }
        transform.localScale = baseScale;
    }

    /// <summary>
    /// Áp chỉ số từ RangedAttackConfig (TopDownShooting) lên viên đạn này. Gọi SAU SetDirection và SetPierce.
    /// Giá trị &lt;= 0 (hoặc màu trong suốt / trắng) nghĩa là giữ mặc định của viên đạn.
    /// </summary>
    public void ApplyConfigOverrides(float speedOverride, float lifeOverride, float sizeMult, Color tint)
    {
        if (speedOverride > 0f) speed = speedOverride;

        if (lifeOverride > 0f)
        {
            lifeTime = lifeOverride;
            timer = lifeOverride;
        }

        if (sizeMult > 0f && !Mathf.Approximately(sizeMult, 1f))
        {
            baseScale *= sizeMult;
            transform.localScale = baseScale;
            hitRadius *= Mathf.Clamp(sizeMult, 0.5f, 3f);
        }

        if (tint.a > 0.01f && tint != Color.white && cachedSr != null)
            cachedSr.color = tint;
    }

    /// <summary>Bị từ trường bắt: sống thêm 'extraLife' giây, xuyên vô hạn, chỉ quay quanh tâm từ trường.</summary>
    public void EnterField(MagneticField f, float extraLife)
    {
        if (f == null || field != null) return;
        field = f;
        timer += extraLife;
        Vector2 rel = (Vector2)transform.position - f.Center;
        orbitRadius = Mathf.Clamp(rel.magnitude, 0.6f, Mathf.Max(0.7f, f.Radius * 0.85f));
        orbitAngle = Mathf.Atan2(rel.y, rel.x);
        orbitSign = Vector2.Dot(new Vector2(-rel.y, rel.x), moveDir) >= 0f ? 1f : -1f;   // quay theo chiều đang bay
        orbitRehit = 0f;
        hitTargets.Clear();
    }

    private void ReleaseFromField()
    {
        // Hết từ trường: bay tiếp theo hướng tiếp tuyến lúc đó
        Vector2 rel = (Vector2)transform.position - field.Center;
        Vector2 tangent = new Vector2(-rel.y, rel.x).normalized * orbitSign;
        if (tangent.sqrMagnitude > 0.01f) { moveDir = tangent; perpDir = new Vector2(-moveDir.y, moveDir.x); }
        field = null;
    }

    public void MultiplyBaseScale(float mult)
    {
        baseScale *= mult;
        transform.localScale = baseScale;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;

        float dt = Time.deltaTime;
        age += dt;

        // Vệt đạn: vài hạt pixel rơi lại phía sau (giới hạn theo ngân sách hạt của CombatVFX)
        trailTimer -= dt;
        if (trailTimer <= 0f && CombatVFX.Instance != null)
        {
            trailTimer = 0.045f;
            Color tc = cachedSr != null ? cachedSr.color : Color.white;
            if (tc == Color.white) tc = new Color(1f, 0.92f, 0.55f);
            tc.a = 0.8f;
            CombatVFX.Instance.Emit(transform.position, -moveDir * 0.6f + Random.insideUnitCircle * 0.3f, 0.16f, 2, tc, 6f, default, 14);
        }

        // Di chuyển mượt + hiệu ứng riêng từng loại đạn
        Vector2 step = moveDir * (speed * dt);
        if (visualStyle == BulletVisualStyle.RapidYellow)
        {
            // Súng Liên Thanh: giãn dài nhẹ theo đà bay + lượn sóng ngang siêu mượt
            float sway = Mathf.Cos(age * 14f + visualPhase) * 1.15f * dt;
            step += perpDir * sway;

            float stretchX = Mathf.Lerp(0.85f, 1.22f, Mathf.Clamp01(age * 10f));
            transform.localScale = new Vector3(baseScale.x * stretchX, baseScale.y * 0.96f, baseScale.z);
        }
        else if (visualStyle == BulletVisualStyle.CannonPlasma)
        {
            // Đại Bác Plasma: nhịp thở năng lượng phồng mượt + sáng lõi
            float pulse = 1f + 0.14f * Mathf.Sin(age * 12f + visualPhase);
            transform.localScale = new Vector3(baseScale.x * pulse, baseScale.y * pulse, baseScale.z);

            if (cachedSr != null)
            {
                float glow = 0.5f + 0.5f * Mathf.Sin(age * 16f + visualPhase);
                cachedSr.color = Color.Lerp(Color.white, new Color(0.75f, 1f, 0.95f, 1f), glow);
            }
        }

        if (field != null)
        {
            if (!field.Alive) ReleaseFromField();
            else
            {
                orbitAngle += orbitSign * (speed / orbitRadius) * dt;
                Vector2 c = field.Center;
                transform.position = new Vector3(c.x + Mathf.Cos(orbitAngle) * orbitRadius,
                                                 c.y + Mathf.Sin(orbitAngle) * orbitRadius, transform.position.z);
                orbitRehit -= dt;
                if (orbitRehit <= 0f) { orbitRehit = 0.45f; hitTargets.Clear(); }   // cho phép đánh lại mỗi vòng
                step = Vector2.zero;
            }
        }
        transform.position += (Vector3)step;

        // Giãn nhịp check va chạm 0.03s giúp giảm 50% tải CPU khi Đại Bác xả kín 360 độ
        collisionCheckTimer -= dt;
        if (collisionCheckTimer <= 0f)
        {
            collisionCheckTimer = 0.03f;
            CheckSwarmCollisions();
            if (!gameObject.activeInHierarchy) return;
        }

        timer -= dt;
        if (timer <= 0f)
            gameObject.SetActive(false);
    }

    private void CheckSwarmCollisions()
    {
        int count = EnemySwarmManager.QueryEnemiesInRadius(transform.position, hitRadius, swarmQueryBuffer);
        for (int i = 0; i < count; i++)
        {
            EnemyController enemy = swarmQueryBuffer[i];
            if (enemy != null && !enemy.IsDead && enemy.gameObject.activeInHierarchy)
            {
                ApplyHitToEnemy(enemy);
                if (!gameObject.activeInHierarchy) return;
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.TryGetComponent(out EnemyController enemy))
            enemy = other.GetComponentInParent<EnemyController>();

        if (enemy != null && !enemy.IsDead)
        {
            ApplyHitToEnemy(enemy);
        }
    }

    private void ApplyHitToEnemy(EnemyController enemy)
    {
        if (!hitTargets.Add(enemy)) return;

        float bonus = PlayerStats.Instance != null ? PlayerStats.Instance.bonusDamage : 0f;
        enemy.TakeDamage(damage + bonus);
        SignatureUpgrades.OnPlayerHit(enemy, damage + bonus);

        if (field != null) return;   // đang trong từ trường: xuyên vô hạn, không mất sát thương

        // Chặn tuyệt đối: đạn Liên Thanh / Đại Bác không xuyên qua Elite và Boss Cuối
        if (enemy.IsEliteOrBoss)
        {
            gameObject.SetActive(false);
            return;
        }

        if (remainingPierce > 0)
        {
            remainingPierce--;
            damage *= 0.88f;
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
}