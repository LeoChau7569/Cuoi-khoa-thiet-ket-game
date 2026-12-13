using System.Collections;
using UnityEngine;

/// <summary>
/// Bộ chiêu đa dạng cho TINH ANH và TRÙM GIỮA TRẬN. Mọi chiêu đều có cảnh báo trước (dấu "!", vòng tròn, làn đỏ)
/// để người chơi kịp né. Mỗi tinh anh rút ngẫu nhiên 2 chiêu; mỗi trùm giữa trận có bộ 3 chiêu + hình riêng.
/// </summary>
public partial class EnemyController
{
    public enum EliteSkill { FanDash, RingBurst, GroundSlam, TripleDash, Summon, StrikeRain, Spiral, Blink }

    private struct MidBossDef
    {
        public string id, castId, name;
        public Color color;
        public float fps, size, hp;
        public EliteSkill[] skills;
    }

    private static readonly MidBossDef[] MidBossRoster =
    {
        new MidBossDef { id = "raccoon", castId = "raccoon_cast", name = "GẤU MÈO KHỔNG LỒ", color = new Color(1f, 0.65f, 0.2f), fps = 7f, size = 2.4f, hp = 3.5f,
            skills = new[] { EliteSkill.GroundSlam, EliteSkill.TripleDash, EliteSkill.Summon } },
        new MidBossDef { id = "spirit", castId = null, name = "HỒN MA CỔ THỤ", color = new Color(0.55f, 0.95f, 1f), fps = 8f, size = 2.3f, hp = 3.2f,
            skills = new[] { EliteSkill.Blink, EliteSkill.RingBurst, EliteSkill.Spiral } },
        new MidBossDef { id = "squid", castId = null, name = "MỰC KHỔNG LỒ", color = new Color(0.75f, 0.45f, 1f), fps = 8f, size = 2.4f, hp = 3.6f,
            skills = new[] { EliteSkill.StrikeRain, EliteSkill.Spiral, EliteSkill.RingBurst } },
        new MidBossDef { id = "lich", castId = "lich_cast", name = "PHÁP SƯ XƯƠNG", color = new Color(0.6f, 1f, 0.55f), fps = 7f, size = 2.4f, hp = 3.4f,
            skills = new[] { EliteSkill.Summon, EliteSkill.StrikeRain, EliteSkill.Blink } },
        new MidBossDef { id = "magma_demon", castId = "magma_demon_cast", name = "QUỶ DUNG NHAM", color = new Color(1f, 0.4f, 0.15f), fps = 7f, size = 2.5f, hp = 4f,
            skills = new[] { EliteSkill.FanDash, EliteSkill.StrikeRain, EliteSkill.GroundSlam } },
        new MidBossDef { id = "bamboo", castId = null, name = "TRE YÊU NGÀN NĂM", color = new Color(0.55f, 0.9f, 0.3f), fps = 8f, size = 2.4f, hp = 3.8f,
            skills = new[] { EliteSkill.TripleDash, EliteSkill.RingBurst, EliteSkill.Summon } },
    };

    public static int MidBossRosterCount => MidBossRoster.Length;
    public bool IsBossKind => isBossEnemy;

    private EliteSkill[] eliteSkills;
    private int eliteSkillIdx;
    public string MidBossName { get; private set; }
    private Color skillColor = new Color(1f, 0.25f, 0.85f);

    /// <summary>Tinh anh thường: rút ngẫu nhiên 2 chiêu khác nhau (càng về cuối trận càng có chiêu khó).</summary>
    private void RollEliteSkills()
    {
        float p = GameTimer.Instance != null ? GameTimer.Instance.Progress : 0f;
        EliteSkill[] pool = p < 0.3f
            ? new[] { EliteSkill.FanDash, EliteSkill.RingBurst, EliteSkill.GroundSlam, EliteSkill.TripleDash }
            : new[] { EliteSkill.FanDash, EliteSkill.RingBurst, EliteSkill.GroundSlam, EliteSkill.TripleDash, EliteSkill.Summon, EliteSkill.StrikeRain, EliteSkill.Blink };
        int a = Random.Range(0, pool.Length);
        int b = (a + Random.Range(1, pool.Length)) % pool.Length;
        eliteSkills = new[] { pool[a], pool[b] };
        eliteSkillIdx = 0;
        MidBossName = null;
        skillColor = new Color(1f, 0.25f, 0.85f);
    }

    /// <summary>Biến tinh anh này thành trùm giữa trận số 'index' trong danh sách (mỗi trùm có hình + bộ chiêu riêng).</summary>
    public string MakeMidBoss(int index)
    {
        if (!isEliteEnemy) return null;
        MidBossDef d = MidBossRoster[((index % MidBossRoster.Length) + MidBossRoster.Length) % MidBossRoster.Length];
        IsMidBoss = true;
        MidBossName = d.name;
        float p = GameTimer.Instance != null ? GameTimer.Instance.Progress : 0f;
        currentMaxHp *= d.hp * (1f + p * 0.8f);   // trùm càng về sau càng trâu
        currentHp = currentMaxHp;
        currentDamage *= 1.15f + p * 0.4f;
        SetWorldHeightScale(GetPlayerReferenceHeight() * normalSizeRatio * d.size);
        HitRadius = 0.85f;
        if (PixelEnemyArt.ApplyId(spriteRenderer, d.id, d.castId, d.fps))
        {
            hasCustomThemeVisual = true;
            baseTintColor = Color.white;
            if (spriteRenderer != null) spriteRenderer.color = Color.white;
        }
        eliteSkills = d.skills;
        eliteSkillIdx = 0;
        skillColor = d.color;
        skillCooldownTimer = 2.2f;
        CombatVFX.Instance?.SpawnPuff(transform.position, d.color);
        AudioManager.Instance?.PlaySkill("roar", 0.8f);
        CombatVFX.Instance?.Ring(transform.position, d.color, 3f, 0.6f);
        return d.name;
    }

    /// <summary>
    /// Chạy coroutine trên CombatVFX (sống suốt game) thay vì trên chính con quái: khi quái chết giữa chừng,
    /// StopAllCoroutines() sẽ không cắt ngang làm vòng cảnh báo kẹt lại vĩnh viễn trên bản đồ.
    /// </summary>
    private void RunDetached(IEnumerator routine)
    {
        if (CombatVFX.Instance != null) CombatVFX.Instance.StartCoroutine(routine);
        else StartCoroutine(routine);
    }

    private float EliteSkillCooldown => IsMidBoss ? 3.0f : 4.6f;

    private IEnumerator CastNextEliteSkill()
    {
        if (eliteSkills == null || eliteSkills.Length == 0) RollEliteSkills();
        EliteSkill s = eliteSkills[eliteSkillIdx % eliteSkills.Length];
        eliteSkillIdx++;
        switch (s)
        {
            case EliteSkill.RingBurst: return Skill_RingBurst();
            case EliteSkill.GroundSlam: return Skill_GroundSlam();
            case EliteSkill.TripleDash: return Skill_TripleDash();
            case EliteSkill.Summon: return Skill_Summon();
            case EliteSkill.StrikeRain: return Skill_StrikeRain();
            case EliteSkill.Spiral: return Skill_Spiral();
            case EliteSkill.Blink: return Skill_Blink();
            default: return CastEliteComboRoutine();
        }
    }

    private bool BeginCast(float markTime)
    {
        if (isDead || playerTransform == null) return false;
        isBusyCasting = true;
        SetMovingAnimation(false);
        TriggerSkillAnimation();
        Telegraph.Mark(transform, IsMidBoss ? 2.4f : 1.6f, markTime, new Color(1f, 0.85f, 0.2f));
        AudioManager.Instance?.PlaySkill("warn", IsMidBoss ? 0.4f : 0.25f);
        return true;
    }

    private void EndCast()
    {
        isBusyCasting = false;
        if (spriteRenderer != null) spriteRenderer.color = baseTintColor;
    }

    private IEnumerator WaitAlive(float t)
    {
        while (t > 0f && !isDead) { t -= Time.deltaTime; yield return null; }
    }

    private float SkillBulletSpeed => GetBasePlayerSpeed() * (IsMidBoss ? 0.9f : 0.8f);

    // ── Vòng đạn: 2 vòng tròn đạn chậm lệch nhau, chừa khe để né ──
    private IEnumerator Skill_RingBurst()
    {
        if (!BeginCast(0.8f)) yield break;
        Telegraph.Circle(transform.position, IsMidBoss ? 2.6f : 1.8f, 0.8f, skillColor);
        yield return WaitAlive(0.8f);
        if (isDead) { EndCast(); yield break; }
        AudioManager.Instance?.PlayBossSkill();
        int n = IsMidBoss ? 16 : 12;
        int waves = IsMidBoss ? 3 : 2;
        for (int w = 0; w < waves && !isDead; w++)
        {
            float off = w * (180f / n);
            for (int i = 0; i < n; i++)
            {
                Vector2 dir = Quaternion.Euler(0, 0, off + 360f * i / n) * Vector2.right;
                SpawnBossProjectile(transform.position, dir, SkillBulletSpeed, currentDamage * 0.5f, skillColor, 0.6f);
            }
            CombatVFX.Instance?.Ring(transform.position, skillColor, 2.2f, 0.3f);
            yield return WaitAlive(0.38f);
        }
        EndCast();
    }

    // ── Dậm đất: vòng đỏ quanh mình, sau 1 giây nổ chấn động + đạn văng ra ──
    private IEnumerator Skill_GroundSlam()
    {
        if (!BeginCast(1.0f)) yield break;
        float r = IsMidBoss ? 3.6f : 2.6f;
        Vector2 at = transform.position;
        RunDetached(SpawnSingleMeteorStrike(at, r, currentDamage * 1.1f, 1.0f));
        Vector3 baseScale = transform.localScale;
        float t = 0f;
        while (t < 1.0f && !isDead)
        {
            t += Time.deltaTime;
            float sq = 1f + Mathf.Sin(t * 14f) * 0.06f * t;   // gồng mình rung rung
            transform.localScale = new Vector3(baseScale.x * sq, baseScale.y / sq, baseScale.z);
            yield return null;
        }
        transform.localScale = baseScale;
        if (isDead) { EndCast(); yield break; }
        GameFeel.Shake(0.18f, IsMidBoss ? 0.35f : 0.22f);
        AudioManager.Instance?.PlaySkill("boom", 0.7f);
        int n = IsMidBoss ? 10 : 6;
        for (int i = 0; i < n; i++)
        {
            Vector2 dir = Quaternion.Euler(0, 0, Random.Range(0f, 360f)) * Vector2.right;
            SpawnBossProjectile(at, dir, SkillBulletSpeed * 0.9f, currentDamage * 0.45f, new Color(0.85f, 0.6f, 0.3f), 0.55f);
        }
        yield return WaitAlive(0.3f);
        EndCast();
    }

    // ── Lướt 3 lần: mỗi lần hiện làn đỏ rồi lao theo ──
    private IEnumerator Skill_TripleDash()
    {
        if (!BeginCast(0.6f)) yield break;
        float spd = GetBasePlayerSpeed() * (IsMidBoss ? 2.4f : 2.1f);
        float dashTime = 0.32f;
        for (int k = 0; k < 3 && !isDead && playerTransform != null; k++)
        {
            Vector2 dir = ((Vector2)playerTransform.position - (Vector2)transform.position).normalized;
            if (dir.sqrMagnitude < 0.01f) dir = Vector2.right;
            FaceDirection(dir);
            float tele = k == 0 ? 0.6f : 0.42f;
            Telegraph.Line(transform.position, dir, spd * dashTime + 0.6f, IsMidBoss ? 1.6f : 1.2f, tele, new Color(1f, 0.2f, 0.2f));
            yield return WaitAlive(tele);
            float t = 0f;
            while (t < dashTime && !isDead)
            {
                t += Time.deltaTime;
                MoveAndClamp(dir * spd, Time.deltaTime);
                SpawnDashAfterimage(new Color(skillColor.r, skillColor.g, skillColor.b, 0.45f), Time.deltaTime);
                if (playerTransform != null && PlayerHealth.Instance != null &&
                    Vector2.Distance(transform.position, playerTransform.position) < HitRadius + 0.35f)
                {
                    PlayerHealth.Instance.TakeDamage(currentDamage * 0.8f);
                    TopDownPlayerBridge.NotifyPlayerHit(transform);
                    t = dashTime;
                }
                yield return null;
            }
        }
        EndCast();
    }

    // ── Gọi đàn em: vòng triệu hồi rồi 4-7 quái xuất hiện quanh mình ──
    private IEnumerator Skill_Summon()
    {
        if (!BeginCast(0.9f)) yield break;
        Telegraph.Circle(transform.position, 2.2f, 0.9f, new Color(0.7f, 0.4f, 1f));
        yield return WaitAlive(0.9f);
        if (isDead) { EndCast(); yield break; }
        AudioManager.Instance?.PlaySkill("magic", 0.6f);
        int n = IsMidBoss ? Random.Range(6, 9) : Random.Range(4, 6);
        WaveDirector.Instance?.SpawnMinionsAround(transform.position, n, 2.4f);
        CombatVFX.Instance?.Ring(transform.position, new Color(0.7f, 0.4f, 1f), 3f, 0.4f);
        yield return WaitAlive(0.3f);
        EndCast();
    }

    // ── Mưa đòn đánh: nhiều vòng cảnh báo rơi quanh người chơi ──
    private IEnumerator Skill_StrikeRain()
    {
        if (!BeginCast(0.5f)) yield break;
        AudioManager.Instance?.PlayBossSkill();
        int n = IsMidBoss ? 9 : 5;
        for (int i = 0; i < n && !isDead && playerTransform != null; i++)
        {
            Vector2 tp = i == 0
                ? (Vector2)playerTransform.position
                : (Vector2)playerTransform.position + Random.insideUnitCircle * 4.5f;
            Vector3 cl = ClampPosToMap(new Vector3(tp.x, tp.y, 0f));
            RunDetached(SpawnSingleMeteorStrike(cl, IsMidBoss ? 1.9f : 1.6f, currentDamage * 0.9f, 1.0f));
            yield return WaitAlive(0.14f);
        }
        yield return WaitAlive(0.5f);
        EndCast();
    }

    // ── Xoắn ốc: bắn liên tục theo vòng xoắn (chừa đường đi giữa các tay) ──
    private IEnumerator Skill_Spiral()
    {
        if (!BeginCast(0.75f)) yield break;
        Telegraph.Circle(transform.position, 2.4f, 0.75f, skillColor);
        yield return WaitAlive(0.75f);
        AudioManager.Instance?.PlayBossSkill();
        int arms = IsMidBoss ? 4 : 3;
        float ang = Random.Range(0f, 360f);
        float dur = IsMidBoss ? 2.2f : 1.5f;
        float t = 0f, shot = 0f;
        while (t < dur && !isDead)
        {
            t += Time.deltaTime; shot -= Time.deltaTime;
            ang += 95f * Time.deltaTime;
            if (shot <= 0f)
            {
                shot = 0.12f;
                for (int a = 0; a < arms; a++)
                {
                    Vector2 dir = Quaternion.Euler(0, 0, ang + 360f * a / arms) * Vector2.right;
                    SpawnBossProjectile(transform.position, dir, SkillBulletSpeed, currentDamage * 0.4f, skillColor, 0.5f);
                }
            }
            yield return null;
        }
        EndCast();
    }

    // ── Dịch chuyển: biến mất, hiện vòng tại chỗ sắp xuất hiện cạnh người chơi, rồi bắn quạt ──
    private IEnumerator Skill_Blink()
    {
        if (!BeginCast(0.5f)) yield break;
        yield return WaitAlive(0.5f);
        if (isDead || playerTransform == null) { EndCast(); yield break; }
        Vector2 side = Random.insideUnitCircle.normalized;
        Vector3 dest = ClampPosToMap((Vector2)playerTransform.position + side * 4.2f);
        Telegraph.Circle(dest, 1.4f, 0.7f, skillColor);
        CombatVFX.Instance?.SpawnPuff(transform.position, skillColor);
        Color keep = spriteRenderer != null ? spriteRenderer.color : Color.white;
        if (spriteRenderer != null) spriteRenderer.color = new Color(keep.r, keep.g, keep.b, 0.15f);
        yield return WaitAlive(0.7f);
        if (isDead) { EndCast(); yield break; }
        transform.position = dest;
        if (spriteRenderer != null) spriteRenderer.color = baseTintColor;
        CombatVFX.Instance?.SpawnPuff(dest, skillColor);
        AudioManager.Instance?.PlaySkill("whoosh", 0.6f);
        if (playerTransform != null)
        {
            Vector2 aim = ((Vector2)playerTransform.position - (Vector2)dest).normalized;
            FaceDirection(aim);
            for (int i = 0; i < 5; i++)
                Telegraph.Line(dest, Quaternion.Euler(0, 0, -30f + 15f * i) * aim, 6f, 0.16f, 0.45f, skillColor);
            yield return WaitAlive(0.45f);
            if (!isDead) FireFanProjectiles(aim, IsMidBoss ? 7 : 5, 60f, SkillBulletSpeed * 1.1f, currentDamage * 0.5f, skillColor, 0.6f);
        }
        EndCast();
    }
}
