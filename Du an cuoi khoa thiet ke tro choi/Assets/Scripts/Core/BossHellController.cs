using System.Collections;
using System.Reflection;
using UnityEngine;

/// <summary>
/// AI Boss Cuối 5 Map (Không ảnh hưởng AnimatorController hiện tại):
/// - Điểm phát chiêu chuẩn theo tạo hình từng Boss (Tay Cổ Thụ / 3 Đầu Rắn / Lõi Ngực Pharaoh / Miệng Rồng / Đầu Lưỡi Hái).
/// - Đủ 4 nhịp đòn: Đánh thường -> Quét 360° nhanh -> Ủi Aim đón đầu -> Chiêu Riêng Diện Rộng.
/// </summary>
public class BossHellController : MonoBehaviour
{
    private struct BossThemeConfig
    {
        public int mapIndex;
        public Color primaryColor;
        public Color secondaryColor;
        public Color warningColor;
        public Vector2 emitterOffset; // Offset chuẩn hóa theo kích thước sprite (x theo hướng mặt, y theo chiều cao)
        public float laserSweepSpeed;
        public float orbSpeed;
        public float dashSpeed;
    }

    private Transform player;
    private EnemyController enemyCtrl;
    private SpriteRenderer spriteRenderer;
    private LineRenderer laserLine;
    private bool isBossActive = false;

    private float attackCycleTimer = 1.0f;
    private int attackIndex = 0;
    private bool isExecutingMajorSkill = false;
    private float lastLaserHitTime = -10f;
    private BossThemeConfig theme;

    private static Sprite cachedCircleSprite;

    public bool IsExecutingMajorSkill => isExecutingMajorSkill;

    public void ActivateBoss(Transform targetPlayer, float playerThreatScaling)
    {
        player = targetPlayer;
        isBossActive = true;
        isExecutingMajorSkill = false;
        attackCycleTimer = 2.5f;
        attackIndex = 0;

        enemyCtrl = GetComponent<EnemyController>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        ResolveBossThemeForCurrentMap();
        // Nhịp chậm kiểu Vampire Survivors: đạn/lướt/tia quét chậm hơn người chơi để luôn né được
        theme.orbSpeed *= 0.42f;
        theme.dashSpeed *= 0.55f;
        theme.laserSweepSpeed *= 0.55f;
        SetupLaserRenderer();
    }

    public void StopBossImmediately()
    {
        isBossActive = false;
        isExecutingMajorSkill = false;
        StopAllCoroutines();
        if (laserLine != null) laserLine.enabled = false;
    }

    private void OnDisable()
    {
        StopBossImmediately();
        Destroy(this);
    }

    private void ResolveBossThemeForCurrentMap()
    {
        int mapIdx = Mathf.Clamp(PlayerProgressStore.SelectedMapIndex, 0, 4);
        switch (mapIdx)
        {
            case 0: // Map 1 (b1): Cổ Thụ Tinh Vương — Phát từ 2 bàn tay trước ngực
                theme = new BossThemeConfig
                {
                    mapIndex = 0,
                    primaryColor = new Color(0.18f, 0.96f, 0.38f, 1f),
                    secondaryColor = new Color(0.72f, 1f, 0.25f, 1f),
                    warningColor = new Color(0.22f, 0.88f, 0.32f, 0.85f),
                    emitterOffset = new Vector2(0.42f, -0.10f),
                    laserSweepSpeed = 105f,
                    orbSpeed = 11.5f,
                    dashSpeed = 26f
                };
                break;

            case 1: // Map 2 (b2): Mãng Xà 3 Đầu — Phát từ miệng 3 đầu rắn
                theme = new BossThemeConfig
                {
                    mapIndex = 1,
                    primaryColor = new Color(0.78f, 0.16f, 1f, 1f),
                    secondaryColor = new Color(0.25f, 0.96f, 0.48f, 1f),
                    warningColor = new Color(0.75f, 0.15f, 0.95f, 0.85f),
                    emitterOffset = new Vector2(0.45f, 0.12f),
                    laserSweepSpeed = 118f,
                    orbSpeed = 12.8f,
                    dashSpeed = 30f
                };
                break;

            case 2: // Map 3 (b3): Pharaoh Golem — Phát từ lõi năng lượng giữa ngực
                theme = new BossThemeConfig
                {
                    mapIndex = 2,
                    primaryColor = new Color(0.12f, 0.94f, 1f, 1f),
                    secondaryColor = new Color(1f, 0.86f, 0.20f, 1f),
                    warningColor = new Color(0.15f, 0.88f, 1f, 0.85f),
                    emitterOffset = new Vector2(0.24f, 0.06f),
                    laserSweepSpeed = 125f,
                    orbSpeed = 12.6f,
                    dashSpeed = 28f
                };
                break;

            case 3: // Map 4 (b4): Cổ Long Nham Thạch — Phát từ miệng rồng
                theme = new BossThemeConfig
                {
                    mapIndex = 3,
                    primaryColor = new Color(1f, 0.36f, 0.05f, 1f),
                    secondaryColor = new Color(1f, 0.90f, 0.16f, 1f),
                    warningColor = new Color(1f, 0.25f, 0.05f, 0.88f),
                    emitterOffset = new Vector2(0.46f, -0.04f),
                    laserSweepSpeed = 115f,
                    orbSpeed = 13.0f,
                    dashSpeed = 31f
                };
                break;

            default: // Map 5 (b5): Chúa Tể Hắc Ám — Phát từ đầu lưỡi hái tím
                theme = new BossThemeConfig
                {
                    mapIndex = 4,
                    primaryColor = new Color(0.70f, 0.12f, 0.98f, 1f),
                    secondaryColor = new Color(1f, 0.12f, 0.38f, 1f),
                    warningColor = new Color(0.90f, 0.10f, 0.40f, 0.88f),
                    emitterOffset = new Vector2(0.54f, 0.05f),
                    laserSweepSpeed = 128f,
                    orbSpeed = 13.5f,
                    dashSpeed = 33f
                };
                break;
        }
    }

    /// <summary>
    /// Tính tọa độ thế giới chính xác của vị trí phát chiêu (ngực / miệng / lưỡi hái) theo hướng flipX của Boss.
    /// </summary>
    private Vector2 GetEmitterWorldPos(Vector2 extraNormalizedOffset = default)
    {
        Vector2 basePos = transform.position;
        if (spriteRenderer == null) return basePos;

        float facingSign = spriteRenderer.flipX ? -1f : 1f;
        Vector2 ext = spriteRenderer.bounds.extents;
        Vector2 totalNorm = theme.emitterOffset + extraNormalizedOffset;

        return new Vector2(
            basePos.x + facingSign * ext.x * totalNorm.x,
            basePos.y + ext.y * totalNorm.y
        );
    }

    private void SetupLaserRenderer()
    {
        laserLine = GetComponent<LineRenderer>();
        if (laserLine == null)
            laserLine = gameObject.AddComponent<LineRenderer>();

        laserLine.positionCount = 2;
        laserLine.useWorldSpace = true;
        laserLine.material = new Material(Shader.Find("Sprites/Default"));
        laserLine.sortingOrder = 25;
        laserLine.enabled = false;
    }

    private void Update()
    {
        if (!isBossActive || Time.timeScale <= 0f) return;
        if (enemyCtrl != null && enemyCtrl.IsDead)
        {
            StopBossImmediately();
            return;
        }

        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
            if (player == null) return;
        }

        if (isExecutingMajorSkill) return;

        attackCycleTimer -= Time.deltaTime;
        if (attackCycleTimer <= 0f)
        {
            ExecuteNextBossSkill();
        }
    }

    private void ExecuteNextBossSkill()
    {
        int skill = attackIndex % 4;
        attackIndex++;

        switch (skill)
        {
            case 0: // Đánh thường: Bắn loạt đạn chuẩn từ vị trí vũ khí/miệng/3 đầu
                StartCoroutine(Skill_NormalAttackRoutine());
                attackCycleTimer = 3.4f;
                break;
            case 1: // Quét 360° nhanh từ đúng điểm phát chiêu
                StartCoroutine(Skill_Fast360SweepLaserRoutine());
                attackCycleTimer = 6.0f;
                break;
            case 2: // Ủi Aim đón đầu tốc độ cao
                StartCoroutine(Skill_PredictiveAimDashRoutine());
                attackCycleTimer = 3.6f;
                break;
            case 3: // Chiêu riêng diện rộng của từng Boss
                StartCoroutine(Skill_SignatureWideAoeRoutine());
                attackCycleTimer = 4.4f;
                break;
        }
    }

    // ── ĐÒN 1: ĐÁNH THƯỜNG (PHÁT TỪ ĐÚNG VỊ TRÍ CƠ THỂ / 3 ĐẦU) ──
    private IEnumerator Skill_NormalAttackRoutine()
    {
        isExecutingMajorSkill = true;
        enemyCtrl?.TriggerSkillAnimation();
        // Cảnh báo: dấu "!" + các tia ngắm (hướng bắn khóa từ lúc này)
        Vector2 lockedTarget = player != null ? (Vector2)player.position : (Vector2)transform.position + Vector2.down;
        {
            Vector2 o = GetEmitterWorldPos();
            Vector2 d0 = (lockedTarget - o).normalized;
            Telegraph.Mark(transform, 3.2f, 0.75f, new Color(1f, 0.85f, 0.2f));
            int lines = theme.mapIndex == 1 ? 3 : 5;
            float spr = theme.mapIndex == 1 ? 28f : 52f;
            for (int i = 0; i < lines; i++)
                Telegraph.Line(o, Quaternion.Euler(0, 0, -spr * 0.5f + spr * i / (lines - 1)) * d0, 9f, 0.22f, 0.75f, theme.primaryColor);
        }
        yield return new WaitForSeconds(0.75f);

        for (int w = 0; w < 3; w++)
        {
            if (player == null || !isBossActive) break;

            if (theme.mapIndex == 1)
            {
                // Mãng Xà 3 Đầu: Bắn đồng thời từ 3 đầu rắn (trái - giữa - phải)
                Vector2[] headOffsets = { new Vector2(-0.18f, 0.22f), new Vector2(0.0f, 0.28f), new Vector2(0.16f, 0.14f) };
                for (int h = 0; h < headOffsets.Length; h++)
                {
                    Vector2 origin = GetEmitterWorldPos(headOffsets[h]);
                    Vector2 dir = (lockedTarget - origin).normalized;
                    float baseAng = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + (h - 1) * 14f;
                    Vector2 shotDir = Quaternion.Euler(0f, 0f, baseAng) * Vector2.right;
                    SpawnBossEnergyOrb(origin, shotDir, theme.orbSpeed, 0.52f);
                }
            }
            else
            {
                Vector2 origin = GetEmitterWorldPos();
                Vector2 dir = (lockedTarget - origin).normalized;
                float baseAng = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

                int count = 5;
                float spread = 52f;
                for (int i = 0; i < count; i++)
                {
                    float ang = baseAng - spread * 0.5f + (spread * i / (count - 1));
                    Vector2 shotDir = Quaternion.Euler(0f, 0f, ang) * Vector2.right;
                    SpawnBossEnergyOrb(origin, shotDir, theme.orbSpeed, 0.54f);
                }
            }

            yield return new WaitForSeconds(0.32f);
        }

        isExecutingMajorSkill = false;
    }

    // ── ĐÒN 2: QUÉT 360 ĐỘ NHANH TỪ ĐÚNG ĐIỂM PHÁT CHIÊU ──
    private IEnumerator Skill_Fast360SweepLaserRoutine()
    {
        isExecutingMajorSkill = true;
        enemyCtrl?.TriggerSkillAnimation();

        float laserLength = 36f;
        Vector2 origin = GetEmitterWorldPos();
        float startAngle = Mathf.Atan2(player.position.y - origin.y, player.position.x - origin.x) * Mathf.Rad2Deg - 36f;
        float sweepDir = Random.value > 0.5f ? 1f : -1f;

        laserLine.enabled = true;
        laserLine.startWidth = 0.14f;
        laserLine.endWidth = 0.14f;
        laserLine.startColor = theme.warningColor;
        laserLine.endColor = new Color(theme.warningColor.r, theme.warningColor.g, theme.warningColor.b, 0.35f);

        float warnTimer = 1.3f;
        Telegraph.Mark(transform, 3.2f, 1.3f, new Color(1f, 0.3f, 0.3f));
        Telegraph.Line(GetEmitterWorldPos(), Quaternion.Euler(0f, 0f, startAngle) * Vector2.right, laserLength, 1.2f, 1.3f, theme.warningColor);
        // mũi tên chỉ chiều quét
        Telegraph.Line(GetEmitterWorldPos(), Quaternion.Euler(0f, 0f, startAngle + 25f * sweepDir) * Vector2.right, 6f, 0.25f, 1.3f, Color.white);
        while (warnTimer > 0f && isBossActive)
        {
            warnTimer -= Time.deltaTime;
            origin = GetEmitterWorldPos();
            Vector2 dir = Quaternion.Euler(0f, 0f, startAngle) * Vector2.right;
            laserLine.SetPosition(0, origin);
            laserLine.SetPosition(1, origin + dir * laserLength);
            yield return null;
        }

        // Quét đủ 360 độ nhanh (~3.0 - 3.4 giây)
        float totalSweepDeg = 360f;
        float swept = 0f;
        float currentAngle = startAngle;

        while (swept < totalSweepDeg && isBossActive)
        {
            float step = theme.laserSweepSpeed * Time.deltaTime;
            swept += step;
            currentAngle += step * sweepDir;

            origin = GetEmitterWorldPos();
            Vector2 dir = Quaternion.Euler(0f, 0f, currentAngle) * Vector2.right;
            Vector2 endPos = origin + dir * laserLength;

            float widthPulse = 0.66f + 0.14f * Mathf.Sin(Time.time * 28f);
            laserLine.startWidth = widthPulse;
            laserLine.endWidth = widthPulse * 0.88f;

            Color beamCol = Color.Lerp(theme.primaryColor, theme.secondaryColor, 0.5f + 0.5f * Mathf.Sin(Time.time * 22f));
            laserLine.startColor = beamCol;
            laserLine.endColor = beamCol;

            laserLine.SetPosition(0, origin);
            laserLine.SetPosition(1, endPos);

            if (player != null && Time.time - lastLaserHitTime >= 0.75f)
            {
                if (DistancePointToSegment(player.position, origin, endPos) <= 0.58f)
                {
                    lastLaserHitTime = Time.time;
                    DealPercentHpDamageToPlayer(0.15f);
                }
            }

            yield return null;
        }

        laserLine.enabled = false;
        isExecutingMajorSkill = false;
    }

    // ── ĐÒN 3: ỦI AIM ĐÓN ĐẦU + DƯ ẢNH ──
    private IEnumerator Skill_PredictiveAimDashRoutine()
    {
        isExecutingMajorSkill = true;
        enemyCtrl?.TriggerSkillAnimation();

        if (player == null)
        {
            isExecutingMajorSkill = false;
            yield break;
        }

        Vector2 playerVel = EnemySwarmManager.PlayerVelocity;
        if (playerVel.sqrMagnitude < 0.01f && player.TryGetComponent(out Rigidbody2D prb))
            playerVel = prb.linearVelocity;

        Vector2 targetPoint = (Vector2)player.position + playerVel * 0.2f;
        Vector2 dashDir = (targetPoint - (Vector2)transform.position).normalized;

        // Cảnh báo làn lướt (rộng bằng thân boss) trong 0.85 giây rồi mới lướt
        float laneWidth = spriteRenderer != null ? Mathf.Max(1.2f, spriteRenderer.bounds.size.x * 0.7f) : 2f;
        Telegraph.Mark(transform, 3.2f, 0.85f, new Color(1f, 0.85f, 0.2f));
        Telegraph.Line(transform.position, dashDir, theme.dashSpeed * 0.42f, laneWidth, 0.85f, new Color(1f, 0.15f, 0.15f, 1f));
        yield return new WaitForSeconds(0.85f);
        GameFeel.Shake(0.15f, 0.3f);

        enemyCtrl?.SetMovingAnimation(true);
        float dashDuration = 0.42f;
        float t = 0f;
        float ghostTimer = 0f;

        while (t < dashDuration && isBossActive)
        {
            t += Time.deltaTime;
            ghostTimer -= Time.deltaTime;
            if (ghostTimer <= 0f && spriteRenderer != null && spriteRenderer.sprite != null)
            {
                ghostTimer = 0.045f;
                SpawnBossAfterimage();
            }

            Vector3 nextPos = transform.position + (Vector3)(dashDir * theme.dashSpeed * Time.deltaTime);
            transform.position = enemyCtrl != null ? enemyCtrl.ClampPosToMap(nextPos) : nextPos;
            yield return null;
        }

        isExecutingMajorSkill = false;
    }

    // ── ĐÒN 4: CHIÊU RIÊNG DIỆN RỘNG ĐẶC TRƯNG TỪNG BOSS ──
    private IEnumerator Skill_SignatureWideAoeRoutine()
    {
        isExecutingMajorSkill = true;
        enemyCtrl?.TriggerSkillAnimation();
        Telegraph.Mark(transform, 3.2f, 0.6f, new Color(1f, 0.3f, 0.3f));
        yield return new WaitForSeconds(0.6f);

        Vector2 center = player != null ? (Vector2)player.position : (Vector2)transform.position;

        if (theme.mapIndex == 0)
        {
            // Cổ Thụ Tinh Vương: Vòng Rễ Cây Nổ Diện Rộng (2 vòng đồng tâm chừa khe lách)
            float gap = Random.Range(0f, 360f);
            for (int i = 0; i < 12; i++)
            {
                float ang = gap + 40f + (280f * i / 12f);
                float r = (i % 2 == 0) ? 2.8f : 5.4f;
                Vector2 pos = center + (Vector2)(Quaternion.Euler(0f, 0f, ang) * Vector2.right * r);
                if (enemyCtrl != null) pos = enemyCtrl.ClampPosToMap(pos);
                StartCoroutine(SpawnWarningExplosionZone(pos, 2.65f, 0.85f));
            }
        }
        else if (theme.mapIndex == 1)
        {
            // Mãng Xà 3 Đầu: Mưa Độc Tố 14 Vũng Axit Tím Diện Rộng + Phun Xoáy 12 Tia
            for (int i = 0; i < 14; i++)
            {
                Vector2 pos = center + Random.insideUnitCircle * 6.8f;
                if (enemyCtrl != null) pos = enemyCtrl.ClampPosToMap(pos);
                StartCoroutine(SpawnWarningExplosionZone(pos, 2.35f, 0.80f));
            }
            Vector2 origin = GetEmitterWorldPos();
            for (int i = 0; i < 12; i++)
            {
                Vector2 d = Quaternion.Euler(0f, 0f, i * 30f) * Vector2.right;
                SpawnBossEnergyOrb(origin, d, theme.orbSpeed * 0.9f, 0.56f);
            }
        }
        else if (theme.mapIndex == 2)
        {
            // Pharaoh Golem: Thập Tự Ánh Sáng Cổ Đại (8 cột năng lượng xếp hình chữ thập + 4 góc)
            for (int arm = 0; arm < 4; arm++)
            {
                float ang = arm * 90f + 45f;
                for (int step = 1; step <= 3; step++)
                {
                    Vector2 pos = center + (Vector2)(Quaternion.Euler(0f, 0f, ang) * Vector2.right * (step * 2.4f));
                    if (enemyCtrl != null) pos = enemyCtrl.ClampPosToMap(pos);
                    StartCoroutine(SpawnWarningExplosionZone(pos, 2.2f, 0.78f + step * 0.08f));
                }
            }
        }
        else if (theme.mapIndex == 3)
        {
            // Cổ Long Nham Thạch: Mưa Thiên Thạch Dung Nham Liên Hoàn (15 điểm nổ)
            for (int i = 0; i < 15; i++)
            {
                if (!isBossActive) break;
                Vector2 pos = (i % 4 == 0 && player != null)
                    ? (Vector2)player.position + EnemySwarmManager.PlayerVelocity * 0.35f
                    : center + Random.insideUnitCircle * 7.2f;
                if (enemyCtrl != null) pos = enemyCtrl.ClampPosToMap(pos);
                StartCoroutine(SpawnWarningExplosionZone(pos, 2.6f, 0.78f));
                yield return new WaitForSeconds(0.05f);
            }
        }
        else
        {
            // Chúa Tể Hắc Ám: Vòng Tròn Trảm Hồn (16 lưỡi hái tỏa xoáy + 10 vùng nổ huyết nguyệt)
            Vector2 origin = GetEmitterWorldPos();
            for (int wave = 0; wave < 2; wave++)
            {
                for (int i = 0; i < 16; i++)
                {
                    Vector2 d = Quaternion.Euler(0f, 0f, i * 22.5f + wave * 11f) * Vector2.right;
                    SpawnBossEnergyOrb(origin, d, theme.orbSpeed, 0.58f);
                }
                yield return new WaitForSeconds(0.22f);
            }
            for (int i = 0; i < 10; i++)
            {
                Vector2 pos = center + Random.insideUnitCircle * 6.5f;
                if (enemyCtrl != null) pos = enemyCtrl.ClampPosToMap(pos);
                StartCoroutine(SpawnWarningExplosionZone(pos, 2.5f, 0.82f));
            }
        }

        yield return new WaitForSeconds(0.85f);
        isExecutingMajorSkill = false;
    }

    private void SpawnBossAfterimage()
    {
        GameObject ghost = new GameObject("Boss_ElementalAfterimage");
        ghost.transform.position = transform.position;
        ghost.transform.localScale = transform.localScale;

        SpriteRenderer sr = ghost.AddComponent<SpriteRenderer>();
        sr.sprite = spriteRenderer.sprite;
        sr.flipX = spriteRenderer.flipX;
        sr.color = new Color(theme.primaryColor.r, theme.primaryColor.g, theme.primaryColor.b, 0.48f);
        sr.sortingOrder = spriteRenderer.sortingOrder - 1;

        ghost.AddComponent<FadeAndDestroyVisual>().Init(0.24f);
    }

    private void SpawnBossEnergyOrb(Vector2 pos, Vector2 dir, float speed, float radius)
    {
        GameObject orb = new GameObject("BossHellOrb");
        orb.transform.position = pos;
        orb.transform.localScale = Vector3.one * (radius * 2.4f);

        SpriteRenderer sr = orb.AddComponent<SpriteRenderer>();
        sr.sprite = GetCircleSprite();
        sr.sortingOrder = 22;

        BossHellOrbProjectile proj = orb.AddComponent<BossHellOrbProjectile>();
        proj.Init(dir, speed, radius, player, theme.primaryColor, theme.secondaryColor);
    }

    private IEnumerator SpawnWarningExplosionZone(Vector2 pos, float radius, float delay)
    {
        delay += 0.45f;   // thêm thời gian để kịp chạy khỏi vùng
        Telegraph.Circle(pos, radius * 0.92f, delay, theme.primaryColor);
        GameObject zone = new GameObject("BossExplosionWarning");
        zone.transform.position = pos;
        zone.transform.localScale = Vector3.one * (radius * 2f);

        SpriteRenderer sr = zone.AddComponent<SpriteRenderer>();
        sr.sprite = GetCircleSprite();
        sr.color = new Color(theme.primaryColor.r, theme.primaryColor.g, theme.primaryColor.b, 0.30f);
        sr.sortingOrder = 5;

        float t = 0f;
        while (t < delay)
        {
            if (!isBossActive) { Destroy(zone); yield break; }
            t += Time.deltaTime;
            float ratio = t / delay;
            Color c = Color.Lerp(theme.primaryColor, theme.secondaryColor, ratio);
            sr.color = new Color(c.r, c.g, c.b, Mathf.Lerp(0.26f, 0.78f, ratio));
            yield return null;
        }

        sr.color = new Color(theme.secondaryColor.r, theme.secondaryColor.g, theme.secondaryColor.b, 1f);
        CombatVFX.Instance?.PlayDeathBurst(pos, theme.primaryColor, 1.6f);
        CombatVFX.Instance?.Ring(pos, theme.secondaryColor, radius, 0.25f);
        GameFeel.Shake(0.06f, 0.12f);

        if (player != null && Vector2.Distance(player.position, pos) <= radius * 0.92f)
        {
            DealPercentHpDamageToPlayer(0.15f);
        }

        yield return new WaitForSeconds(0.14f);
        Destroy(zone);
    }

    public static float GetPlayerMaxHpSafe()
    {
        if (PlayerHealth.Instance != null)
        {
            var prop = typeof(PlayerHealth).GetProperty("MaxHp", BindingFlags.Instance | BindingFlags.Public);
            if (prop != null && prop.PropertyType == typeof(float))
            {
                float v = (float)prop.GetValue(PlayerHealth.Instance);
                if (v > 1f) return v;
            }
        }
        return 120f;
    }

    private void DealPercentHpDamageToPlayer(float percent)
    {
        if (PlayerHealth.Instance == null) return;
        float dmg = Mathf.Max(8f, GetPlayerMaxHpSafe() * percent);
        PlayerHealth.Instance.TakeDamage(dmg);
        TopDownPlayerBridge.NotifyPlayerHit(transform);
    }

    private static float DistancePointToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq < 0.0001f) return Vector2.Distance(p, a);
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
        return Vector2.Distance(p, a + t * ab);
    }

    private static Sprite GetCircleSprite()
    {
        if (cachedCircleSprite != null) return cachedCircleSprite;
        Sprite ph = Resources.Load<Sprite>("Placeholders/ph_circle");
        if (ph != null) { cachedCircleSprite = ph; return ph; }
        int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float r = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(r, r)) / r;
                float a = d <= 1f ? Mathf.Clamp01((1f - d) * 3f) : 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        cachedCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return cachedCircleSprite;
    }
}

public class BossHellOrbProjectile : MonoBehaviour
{
    private Vector2 dir;
    private float speed;
    private float hitRadius;
    private Transform player;
    private SpriteRenderer sr;
    private Color colorA;
    private Color colorB;
    private float life = 4.2f;

    public void Init(Vector2 direction, float moveSpeed, float radius, Transform target, Color primaryCol, Color secondaryCol)
    {
        dir = direction.normalized;
        speed = moveSpeed;
        hitRadius = radius;
        player = target;
        colorA = primaryCol;
        colorB = secondaryCol;
        sr = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;

        life -= Time.deltaTime;
        if (life <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        transform.position += (Vector3)(dir * speed * Time.deltaTime);

        if (sr != null)
        {
            float t = 0.5f + 0.5f * Mathf.Sin(Time.time * 10f);
            sr.color = Color.Lerp(colorA, colorB, t);
        }

        if (player != null && Vector2.Distance(transform.position, player.position) <= hitRadius)
        {
            if (PlayerHealth.Instance != null)
            {
                PlayerHealth.Instance.TakeDamage(Mathf.Max(6f, BossHellController.GetPlayerMaxHpSafe() * 0.10f));
                CombatVFX.Instance?.PlayDeathBurst(transform.position, colorA);
                TopDownPlayerBridge.NotifyPlayerHit(transform);
            }
            Destroy(gameObject);
        }
    }
}

public class BossEscortModifier : MonoBehaviour
{
    private Transform bossTransform;
    private EnemyController enemyCtrl;
    private SpriteRenderer sr;
    private float orbitAngle;

    public void InitEscort(Transform boss, float threatScale)
    {
        bossTransform = boss;
        enemyCtrl = GetComponent<EnemyController>();
        sr = GetComponentInChildren<SpriteRenderer>();
        orbitAngle = Random.Range(0f, 360f);
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;

        if (sr != null && (enemyCtrl == null || !enemyCtrl.HasCustomThemeVisual))
            sr.color = new Color(0.92f, 0.22f, 1f, 1f);

        if (bossTransform != null && bossTransform.gameObject.activeInHierarchy)
        {
            orbitAngle += 42f * Time.deltaTime;
            Vector2 desired = (Vector2)bossTransform.position + (Vector2)(Quaternion.Euler(0f, 0f, orbitAngle) * Vector2.right * 4.2f);
            transform.position = Vector2.MoveTowards(transform.position, desired, 3.2f * Time.deltaTime);
        }
    }

    private void OnDisable()
    {
        Destroy(this);
    }
}

public class SwarmFodderModifier : MonoBehaviour
{
    private float speedMult = 1.25f;
    private Transform player;

    public void ApplySwarmSpeedBoost(float mult)
    {
        speedMult = mult;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || player == null) return;
        Vector2 dir = ((Vector2)player.position - (Vector2)transform.position).normalized;
        transform.position += (Vector3)(dir * (speedMult - 1f) * 2.5f * Time.deltaTime);
    }

    private void OnDisable()
    {
        Destroy(this);
    }
}