using System.Collections;
using System.Collections.Generic;
using TopDownCharacter2D.Attacks.Range;
using UnityEngine;
using MyPooler;

[System.Serializable]
public class ActiveWeapon
{
    public WeaponData data;
    public int currentLevel = 1;
    public float cooldownTimer;
    [System.NonSerialized] public bool isBursting;
}

[System.Serializable]
public class ActivePassive
{
    public PassiveData data;
    public int currentLevel = 1;
}

public class WeaponManager : MonoBehaviour
{
    public static WeaponManager Instance { get; private set; }

    [Header("Starting Loadout")]
    [SerializeField] private WeaponData startingWeapon;
    [SerializeField] private float detectRadius = 16f;
    [SerializeField] private LayerMask enemyLayer;

    [Header("Giới Hạn Chỉ Số & Tách Tia")]
    [SerializeField] private float minFireRateMultiplier = 0.5f;
    [SerializeField] private float maxFireRateMultiplier = 3.6f;
    [SerializeField] private float maxMoveSpeedMultiplier = 2.6f;
    [SerializeField] private int maxArcanaStacks = 5;
    [SerializeField] private int maxProjectileCount = 24;
    [SerializeField] private float maxSpreadAngle = 120f;
    [SerializeField] private float focusSpreadAngle = 22f;
    [SerializeField] private float muzzleLateralSpacing = 0.22f;
    [SerializeField] private float damagePerLevelRatio = 0.25f;
    [SerializeField] private float cooldownReductionPerLevel = 0.06f;
    [SerializeField] private float minCooldownMultiplier = 0.36f;

    [Header("Cấu Hình Bắn Chùm & Nerf Huyết Khế")]
    [SerializeField] private int defaultBurstCount = 5;
    [SerializeField] private float defaultBurstDelay = 0.055f;
    [SerializeField] private float vampirismCritChancePerStack = 0.10f;
    [SerializeField] private float maxVampirismCritChance = 0.45f;
    [SerializeField] private float vampirismCritDamageMultiplier = 1.65f;
    [SerializeField] private float vampirismHealBase = 1.5f;
    [SerializeField] private float vampirismHealPerStack = 0.5f;
    [SerializeField] private int vampirismKillsPerHealBase = 45;
    [SerializeField] private int vampirismKillsPerHealStep = 5;
    [SerializeField] private int minKillsPerHeal = 20;
    [SerializeField] private float vampirismHealCooldown = 1.2f;
    [SerializeField] private float rareChestBonusDamage = 15f;

    [Header("Inventory Runtime")]
    public List<ActiveWeapon> equippedWeapons = new List<ActiveWeapon>();
    public List<ActivePassive> equippedPassives = new List<ActivePassive>();
    public List<ArcanaData> activeArcanas = new List<ArcanaData>();

    private int vampirismKillCounter = 0;
    private float lastVampirismHealTime = -10f;

    private void Awake() => Instance = this;
    public int MaxArcanaStacks => maxArcanaStacks;

    private void Start()
    {
        // Đòn đánh cơ bản phụ thuộc nhân vật (xem CharacterCatalog)
        switch (CharacterCatalog.Selected.basicAttack)
        {
            case BasicAttackStyle.Gun:
                if (startingWeapon != null) AddOrUpgradeWeapon(startingWeapon);
                break;
            case BasicAttackStyle.ShortSlash:
                AddOrUpgradeWeapon(CreateShortSlashWeapon());
                break;
            case BasicAttackStyle.None:
                break; // bắt đầu bằng vũ khí đặc biệt (SpecialWeaponManager cấp)
        }
    }

    /// <summary>Vũ khí chém tầm ngắn của Sát Thủ, tạo lúc chạy (không cần asset).</summary>
    private static WeaponData CreateShortSlashWeapon()
    {
        WeaponData w = ScriptableObject.CreateInstance<WeaponData>();
        w.name = "Weapon_KiemChemNgan";
        w.weaponId = "KiemChemNgan";
        w.weaponName = "Kiếm Chém";
        w.bulletPoolTag = "";
        w.baseDamage = 20f;
        w.baseCooldown = 0.55f;
        w.baseProjectileCount = 1;
        w.maxLevel = 5;
        w.useShortSlash = true;
        w.slashReach = 2.1f;
        w.slashArc = 110f;
        return w;
    }

    private static readonly List<EnemyController> slashBuf = new List<EnemyController>(64);
    private readonly HashSet<EnemyController> slashHit = new HashSet<EnemyController>();

    /// <summary>
    /// Chém tầm ngắn: tìm quái gần nhất trong tầm, quét hình quạt, trúng mọi quái trong quạt một lần.
    /// Thêm Đạn (PlayerStats.extraProjectiles) = thêm nhát chém chia đều 360 độ. Vẽ bằng hình elip.
    /// </summary>
    private void TryShortSlash(ActiveWeapon weapon, float speedMult, float levelCooldownMult)
    {
        WeaponData d = weapon.data;
        PlayerStats stats = PlayerStats.Instance;
        float reach = d.slashReach * (stats != null ? Mathf.Max(0.5f, stats.areaMultiplier) : 1f);
        Vector2 origin = transform.position;

        Transform target = EnemySwarmManager.FindNearestEnemyFast(origin, reach + 0.6f);
        if (target == null) { weapon.cooldownTimer = 0.1f; return; }

        Vector2 baseDir = (Vector2)target.position - origin;
        baseDir = baseDir.sqrMagnitude > 0.0001f ? baseDir.normalized : Vector2.right;

        int swings = 1 + (stats != null ? Mathf.Max(0, stats.extraProjectiles) : 0);
        swings = Mathf.Min(swings, 6);
        float baseDmg = d.BaseDamage * (1f + (weapon.currentLevel - 1) * damagePerLevelRatio);
        float halfArc = d.slashArc * 0.5f;

        slashHit.Clear();
        for (int s = 0; s < swings; s++)
        {
            Vector2 dir = Quaternion.Euler(0f, 0f, 360f * s / swings) * baseDir;

            int n = EnemySwarmManager.QueryEnemiesInRadius(origin, reach, slashBuf);
            for (int i = 0; i < n; i++)
            {
                EnemyController e = slashBuf[i];
                if (e == null || e.IsDead) continue;

                Vector2 to = (Vector2)e.transform.position - origin;
                if (to.sqrMagnitude > 0.0001f && Vector2.Angle(dir, to) > halfArc) continue;
                if (!slashHit.Add(e)) continue;

                float dmg = TopDownPlayerBridge.ScaleDamage(baseDmg);
                e.TakeDamage(dmg);
                SignatureUpgrades.OnPlayerHit(e, dmg);   // độc / chảy máu của Sát Thủ bám vào đòn chém

                if (!e.IsDead && !e.IsEliteOrBoss && to.sqrMagnitude > 0.0001f)
                    e.ApplySeparationOffset(to.normalized * 0.3f);
            }

            // Hình nhát chém: elip dài theo hướng chém
            SpecialFxRunner.FlashLine(origin + dir * (reach * 0.18f), origin + dir * reach, reach * 0.7f, d.slashColor, 0.15f);
        }

        weapon.cooldownTimer = Mathf.Max(0.08f, (d.BaseCooldown * levelCooldownMult) / speedMult);
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;

        Transform nearestEnemy = FindNearestEnemy();
        float speedMult = PlayerStats.Instance != null
            ? Mathf.Clamp(PlayerStats.Instance.fireRateMultiplier, minFireRateMultiplier, maxFireRateMultiplier)
            : 1f;

        foreach (var weapon in equippedWeapons)
        {
            if (weapon == null || weapon.data == null || weapon.isBursting) continue;

            if (weapon.cooldownTimer > 0f)
                weapon.cooldownTimer -= Time.deltaTime;

            if (weapon.cooldownTimer > 0f) continue;

            float levelCooldownMult = Mathf.Max(minCooldownMultiplier, 1f - (weapon.currentLevel - 1) * cooldownReductionPerLevel);

            // ── Chém tầm ngắn hình elip (Sát Thủ) ──
            if (weapon.data.useShortSlash)
            {
                TryShortSlash(weapon, speedMult, levelCooldownMult);
                continue;
            }

            // ── Vũ khí CẬN CHIẾN (MeleeAttackConfig + TopDownMelee) ──
            if (weapon.data.IsMelee)
            {
                TryMeleeSwing(weapon, speedMult, levelCooldownMult);
                continue;
            }

            // ── Vũ khí bắn đạn: mỗi vũ khí có thể có tầm tự động bắn riêng ──
            Transform target = nearestEnemy;
            float range = weapon.data.autoFireRange;
            if (range > 0f && !Mathf.Approximately(range, detectRadius))
                target = FindNearestEnemy(range);

            bool hasTarget = target != null && target.gameObject.activeInHierarchy;

            if (UsesBurstFire(weapon.data))
            {
                if (hasTarget)
                    StartCoroutine(FireBurstRoutine(weapon, target, speedMult));
            }
            else if (hasTarget)
            {
                FireSingleVolley(weapon, target);
                weapon.cooldownTimer = Mathf.Max(0.08f, (weapon.data.BaseCooldown * levelCooldownMult) / speedMult);
            }
            else if (!weapon.data.onlyFireWhenEnemyInRange)
            {
                // Không có quái nhưng vẫn bắn theo hướng ngắm hiện tại (giống TopDownShooting khi tắt onlyFireWhenEnemyInRange)
                Vector2 aim = PlayerWeaponVisuals.Instance != null ? PlayerWeaponVisuals.Instance.AimDirection : Vector2.right;
                FireSingleVolley(weapon, null, aim);
                weapon.cooldownTimer = Mathf.Max(0.08f, (weapon.data.BaseCooldown * levelCooldownMult) / speedMult);
            }
        }
    }

    /// <summary>Vung vũ khí cận chiến qua TopDownMelee: chỉ vung khi có quái trong tầm.</summary>
    private void TryMeleeSwing(ActiveWeapon weapon, float speedMult, float levelCooldownMult)
    {
        WeaponData d = weapon.data;
        float range = d.autoFireRange > 0f ? d.autoFireRange : 2.6f;

        Transform target = EnemySwarmManager.FindNearestEnemyFast(transform.position, range);
        if (target == null) return;

        Vector2 dir = (Vector2)target.position - (Vector2)transform.position;
        float dmg = TopDownPlayerBridge.ScaleDamage(d.BaseDamage * (1f + (weapon.currentLevel - 1) * damagePerLevelRatio));

        if (TopDownPlayerBridge.Swing(d.meleeConfig, dir, dmg))
            weapon.cooldownTimer = Mathf.Max(0.08f, (d.BaseCooldown * levelCooldownMult) / speedMult);
        else
            weapon.cooldownTimer = 0.25f; // Player chưa có TopDownMelee: thử lại sau
    }

    private Rigidbody2D playerRb;

    private void ApplyRecoil(Vector2 aimDir, float sizeFactor, float strength)
    {
        if (playerRb == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) p.TryGetComponent(out playerRb);
        }
        if (playerRb == null) return;

        playerRb.AddForce(-(aimDir * (sizeFactor * strength * 100f)), ForceMode2D.Impulse);
    }

    private bool UsesBurstFire(WeaponData data)
    {
        if (data == null) return false;
        return data.BaseProjectileCount >= 3 && data.requiredArcana != null;
    }

    private IEnumerator FireBurstRoutine(ActiveWeapon weapon, Transform initialTarget, float speedMult)
    {
        weapon.isBursting = true;

        int burstShots = Mathf.Min(defaultBurstCount + 2, defaultBurstCount + Mathf.Max(0, (weapon.currentLevel - 1) / 2));
        float stepDelay = Mathf.Max(0.03f, defaultBurstDelay / Mathf.Max(1f, speedMult * 0.85f));
        Transform lockedTarget = initialTarget;

        for (int b = 0; b < burstShots; b++)
        {
            while (Time.timeScale <= 0f)
                yield return null;

            if (lockedTarget == null || !lockedTarget.gameObject.activeInHierarchy)
            {
                lockedTarget = FindNearestEnemy();
                if (lockedTarget == null) break;
            }

            FireSingleVolley(weapon, lockedTarget);
            yield return new WaitForSeconds(stepDelay);
        }

        float levelCooldownMult = Mathf.Max(minCooldownMultiplier, 1f - (weapon.currentLevel - 1) * cooldownReductionPerLevel);
        weapon.cooldownTimer = Mathf.Max(0.12f, (weapon.data.BaseCooldown * 0.52f * levelCooldownMult) / speedMult);
        weapon.isBursting = false;
    }

    private bool ShouldFocusBeamsOnTarget(Transform target)
    {
        if (target == null) return false;
        if (!target.TryGetComponent(out EnemyController targetEnemy) || !targetEnemy.IsEliteOrBoss)
            return false;

        int normalCount = 0;
        var list = EnemySwarmManager.ActiveEnemies;
        for (int i = 0; i < list.Count; i++)
        {
            EnemyController e = list[i];
            if (e != null && !e.IsDead && !e.IsEliteOrBoss && e.gameObject.activeInHierarchy)
            {
                normalCount++;
                if (normalCount > 3) return false;
            }
        }
        return true;
    }

    private void FireSingleVolley(ActiveWeapon weapon, Transform target, Vector2? aimOverride = null)
    {
        if (Time.timeScale <= 0f || weapon == null || weapon.data == null) return;
        if (target == null && aimOverride == null) return;
        if (target != null && !target.gameObject.activeInHierarchy) return;

        if (ObjectPooler.Instance == null || string.IsNullOrEmpty(weapon.data.bulletPoolTag))
            return;

        Vector3 originPos = PlayerWeaponVisuals.Instance != null
            ? PlayerWeaponVisuals.Instance.MuzzlePosition
            : transform.position;

        Vector2 toTarget = target != null ? (Vector2)target.position - (Vector2)originPos : aimOverride.Value;
        Vector2 baseDir = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : Vector2.right;

        int bonusProjAtLv3 = weapon.currentLevel >= 3 ? 1 : 0;
        int baseCount = Mathf.Max(1, weapon.data.BaseProjectileCount + bonusProjAtLv3);
        int doubleStacks = Mathf.Min(maxArcanaStacks, GetArcanaStackCount(ArcanaEffectType.DoubleProjectile));

        int mult = 1 << doubleStacks;
        PlayerStats stats = PlayerStats.Instance;
        int extraShots = stats != null ? stats.extraProjectiles : 0;
        int count = Mathf.Min(maxProjectileCount, baseCount * mult + extraShots);

        int vampStacks = GetArcanaStackCount(ArcanaEffectType.VampirismCrit);
        float critChance = Mathf.Min(maxVampirismCritChance, vampStacks * vampirismCritChancePerStack);
        if (stats != null) critChance = Mathf.Min(0.75f, critChance + stats.critChance);
        bool isCritShot = critChance > 0f && Random.value < critChance;

        float bonusDmg = PlayerStats.Instance != null ? PlayerStats.Instance.bonusDamage : 0f;
        float critMult = vampirismCritDamageMultiplier + (stats != null ? stats.critDamageMultiplier - 1.75f : 0f);
        float statMult = stats != null ? stats.damageMultiplier * stats.projectileDamageMultiplier : 1f;
        float finalDamage = ((weapon.data.BaseDamage + bonusDmg) * (1f + (weapon.currentLevel - 1) * damagePerLevelRatio))
            * (isCritShot ? critMult : 1f) * statMult;

        int pierceCount = GetWeaponPierceCount(weapon.data) + (stats != null ? stats.pierceBonus : 0);

        bool isBurst = UsesBurstFire(weapon.data);
        bool isHeavyEvolved = weapon.data.requiredPassive == null && weapon.data.evolvedWeaponResult == null;
        BulletVisualStyle style = isHeavyEvolved
            ? BulletVisualStyle.CannonPlasma
            : (isBurst ? BulletVisualStyle.RapidYellow : BulletVisualStyle.Normal);

        Vector2 perpendicular = new Vector2(-baseDir.y, baseDir.x);
        bool focusFire = ShouldFocusBeamsOnTarget(target);

        float dataSpread = weapon.data.SpreadAngle > 0f ? weapon.data.SpreadAngle : 10f;
        float randomSpread = weapon.data.RandomSpread;
        RangedAttackConfig cfg = weapon.data.rangedConfig;
        float totalSpreadAngle = focusFire
            ? Mathf.Min(focusSpreadAngle, dataSpread * Mathf.Max(1, count - 1) * 0.22f)
            : Mathf.Min(maxSpreadAngle, dataSpread * Mathf.Max(0, count - 1));

        float totalWidth = focusFire
            ? Mathf.Min(0.45f, muzzleLateralSpacing * 0.2f * Mathf.Max(0, count - 1))
            : Mathf.Min(0.35f, muzzleLateralSpacing * 0.15f * Mathf.Max(0, count - 1));

        float angleStep = count > 1 ? totalSpreadAngle / (count - 1) : 0f;
        float startAngleOffset = -totalSpreadAngle * 0.5f;
        float startOffset = -totalWidth * 0.5f;
        float spacingStep = count > 1 ? totalWidth / (count - 1) : 0f;

        bool firedAnyBullet = false;

        for (int i = 0; i < count; i++)
        {
            float angleOffset = startAngleOffset + i * angleStep;
            Vector2 shotDir = (Quaternion.Euler(0f, 0f, angleOffset) * baseDir).normalized;
            if (randomSpread > 0f)
                shotDir = (Quaternion.Euler(0f, 0f, Random.Range(-randomSpread, randomSpread)) * shotDir).normalized;

            float forwardStagger = (i % 3) * 0.16f;
            Vector3 spawnPos = originPos
                + (Vector3)(perpendicular * (startOffset + i * spacingStep))
                + (Vector3)(shotDir * forwardStagger);

            float shotAngle = Mathf.Atan2(shotDir.y, shotDir.x) * Mathf.Rad2Deg;
            Quaternion bulletRot = Quaternion.Euler(0f, 0f, shotAngle);

            GameObject bulletObj = ObjectPooler.Instance.GetFromPool(weapon.data.bulletPoolTag, spawnPos, bulletRot);
            if (bulletObj != null)
            {
                bulletObj.transform.position = spawnPos;
                bulletObj.transform.rotation = bulletRot;
                if (!bulletObj.activeSelf) bulletObj.SetActive(true);

                firedAnyBullet = true;

                if (PlayerWeaponVisuals.Instance != null)
                    PlayerWeaponVisuals.Instance.ApplyBulletVisual(bulletObj);

                if (bulletObj.TryGetComponent(out Bullet bullet))
                {
                    bullet.SetDirection(shotDir, finalDamage, style, phaseOffset: i * 0.65f);
                    bullet.SetPierce(pierceCount);

                    if (cfg != null && weapon.data.applyConfigProjectileStats)
                        bullet.ApplyConfigOverrides(cfg.speed, cfg.duration, cfg.size, cfg.projectileColor);
                }
            }
        }

        if (firedAnyBullet)
        {
            if (PlayerWeaponVisuals.Instance != null)
                PlayerWeaponVisuals.Instance.OnWeaponFired(baseDir);

            if (weapon.data.recoilOnAutoFire)
                ApplyRecoil(baseDir, (cfg != null && weapon.data.recoilScalesWithSize) ? cfg.size : 1f, weapon.data.recoilStrength);

            int shootTier = isHeavyEvolved ? 2 : (isBurst ? 1 : 0);
            AudioManager.Instance?.PlayShoot(shootTier);
        }
    }

    public void NotifyEnemyKilled()
    {
        int vampStacks = GetArcanaStackCount(ArcanaEffectType.VampirismCrit);
        if (vampStacks <= 0 || PlayerHealth.Instance == null) return;

        vampirismKillCounter++;
        int killsNeeded = Mathf.Max(minKillsPerHeal, vampirismKillsPerHealBase - vampStacks * vampirismKillsPerHealStep);
        if (vampirismKillCounter >= killsNeeded && Time.time - lastVampirismHealTime >= vampirismHealCooldown)
        {
            vampirismKillCounter = 0;
            lastVampirismHealTime = Time.time;
            PlayerHealth.Instance.Heal(vampirismHealBase + vampStacks * vampirismHealPerStack);
        }
    }

    private int GetWeaponPierceCount(WeaponData data)
    {
        if (data == null) return 0;
        if (UsesBurstFire(data) || (data.requiredPassive == null && data.evolvedWeaponResult == null))
            return 999;

        int pierceStacks = GetArcanaStackCount(ArcanaEffectType.PiercingShots);
        if (pierceStacks > 0)
            return pierceStacks * 2;

        return HasArcana(ArcanaEffectType.DoubleProjectile) ? 1 : 0;
    }

    public void AddOrUpgradeWeapon(WeaponData data)
    {
        if (data == null) return;
        ActiveWeapon existing = equippedWeapons.Find(w => w.data == data);
        if (existing != null)
        {
            if (existing.currentLevel < data.maxLevel)
                existing.currentLevel++;
        }
        else
        {
            equippedWeapons.Add(new ActiveWeapon { data = data, currentLevel = 1 });
        }
    }

    public void AddOrUpgradePassive(PassiveData data)
    {
        if (data == null) return;
        ActivePassive existing = equippedPassives.Find(p => p.data == data);
        if (existing != null)
        {
            if (existing.currentLevel < data.maxLevel)
            {
                existing.currentLevel++;
                if (PlayerStats.Instance != null) PlayerStats.Instance.ApplyUpgrade(data.statEffect);
            }
        }
        else
        {
            equippedPassives.Add(new ActivePassive { data = data, currentLevel = 1 });
            if (PlayerStats.Instance != null) PlayerStats.Instance.ApplyUpgrade(data.statEffect);
        }
    }

    public int GetArcanaStackCount(ArcanaEffectType type)
    {
        int count = 0;
        for (int i = 0; i < activeArcanas.Count; i++)
        {
            if (activeArcanas[i] != null && activeArcanas[i].effectType == type)
                count++;
        }
        return count;
    }

    public bool HasArcana(ArcanaEffectType type)
    {
        return GetArcanaStackCount(type) > 0;
    }

    public void AddArcana(ArcanaData arcana)
    {
        if (arcana == null) return;
        if (!IsBasicStatCard(arcana) && GetArcanaStackCount(arcana.effectType) >= maxArcanaStacks) return;

        activeArcanas.Add(arcana);

        if (PlayerStats.Instance != null)
        {
            switch (arcana.effectType)
            {
                case ArcanaEffectType.SwiftFoot:
                    if (PlayerStats.Instance.moveSpeedMultiplier < maxMoveSpeedMultiplier)
                        PlayerStats.Instance.moveSpeedMultiplier = Mathf.Min(maxMoveSpeedMultiplier, PlayerStats.Instance.moveSpeedMultiplier + 0.22f);
                    break;
                case ArcanaEffectType.RapidFire:
                    if (PlayerStats.Instance.fireRateMultiplier < maxFireRateMultiplier)
                        PlayerStats.Instance.fireRateMultiplier = Mathf.Min(maxFireRateMultiplier, PlayerStats.Instance.fireRateMultiplier + 0.30f);
                    break;
                case ArcanaEffectType.VampirismCrit:
                    if (PlayerHealth.Instance != null)
                        PlayerHealth.Instance.Heal(8f);
                    break;
            }

            if (IsRareChestCard(arcana))
                PlayerStats.Instance.bonusDamage += rareChestBonusDamage;
        }
    }

    /// <summary>
    /// Nhận diện thẻ chỉ số cơ bản (+10 Sát thương, +HP, +Tốc độ...) để không gắn nhầm nhãn THẺ ARCANA.
    /// </summary>
    public static bool IsBasicStatCard(ArcanaData arcana)
    {
        if (arcana == null) return false;
        string raw = $"{arcana.name} {arcana.arcanaName}".ToLowerInvariant();
        return raw.Contains("cơ bản") || raw.Contains("co ban") || raw.Contains("basic") || raw.Contains("+10") || raw.Contains("+15");
    }

    public static bool IsRareChestCard(ArcanaData arcana)
    {
        if (arcana == null) return false;
        string raw = $"{arcana.name} {arcana.arcanaName}".ToLowerInvariant();
        return raw.Contains("kiem") || raw.Contains("kiếm") || raw.Contains("sword") || raw.Contains("hiem") || raw.Contains("hiếm");
    }

    public int GetRequiredPassiveLevelForEvolution(PassiveData requiredPassive)
    {
        if (requiredPassive == null) return 0;

        float totalSeconds = GameTimer.Instance != null ? GameTimer.Instance.TotalTime : 180f;
        if (totalSeconds <= 600f)
            return 1;

        float extraRatio = Mathf.Clamp01((totalSeconds - 600f) / 1200f);
        int scaledReq = 1 + Mathf.CeilToInt(extraRatio * 4f);
        return Mathf.Clamp(scaledReq, 1, Mathf.Max(1, requiredPassive.maxLevel));
    }

    public bool CanWeaponEvolve(ActiveWeapon weapon)
    {
        if (weapon == null || weapon.data == null || weapon.data.evolvedWeaponResult == null)
            return false;

        if (weapon.currentLevel < weapon.data.maxLevel)
            return false;

        if (weapon.data.requiredPassive != null)
        {
            int reqPassiveLv = GetRequiredPassiveLevelForEvolution(weapon.data.requiredPassive);
            ActivePassive ownedPassive = equippedPassives.Find(p => p.data == weapon.data.requiredPassive);
            if (ownedPassive == null || ownedPassive.currentLevel < reqPassiveLv)
                return false;
        }

        if (weapon.data.requiredArcana != null && !activeArcanas.Contains(weapon.data.requiredArcana))
            return false;

        return true;
    }

    public bool HasAnyEvolutionReady()
    {
        for (int i = 0; i < equippedWeapons.Count; i++)
        {
            if (CanWeaponEvolve(equippedWeapons[i]))
                return true;
        }
        return false;
    }

    public WeaponData TryEvolveWeapon()
    {
        for (int i = 0; i < equippedWeapons.Count; i++)
        {
            ActiveWeapon weapon = equippedWeapons[i];
            if (CanWeaponEvolve(weapon))
            {
                WeaponData result = weapon.data.evolvedWeaponResult;
                equippedWeapons[i] = new ActiveWeapon { data = result, currentLevel = 1, cooldownTimer = 0f };
                return result;
            }
        }
        return null;
    }

    private Transform FindNearestEnemy() => FindNearestEnemy(detectRadius);

    private Transform FindNearestEnemy(float radius)
    {
        var list = EnemySwarmManager.ActiveEnemies;
        Transform nearest = null;
        float minDistSq = radius * radius;
        Vector2 origin = transform.position;

        for (int i = 0; i < list.Count; i++)
        {
            EnemyController e = list[i];
            if (e == null || e.IsDead || !e.gameObject.activeInHierarchy) continue;

            float dSq = ((Vector2)e.transform.position - origin).sqrMagnitude;
            if (dSq < minDistSq)
            {
                minDistSq = dSq;
                nearest = e.transform;
            }
        }

        if (nearest == null)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(origin, detectRadius, enemyLayer);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] != null && hits[i].gameObject.activeInHierarchy)
                {
                    float dSq = ((Vector2)hits[i].transform.position - origin).sqrMagnitude;
                    if (dSq < minDistSq)
                    {
                        minDistSq = dSq;
                        nearest = hits[i].transform;
                    }
                }
            }
        }

        return nearest;
    }
}