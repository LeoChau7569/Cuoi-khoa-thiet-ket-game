using System;
using System.Collections;
using MyPooler;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Tilemaps;
using TMPro;
using Random = UnityEngine.Random;

[Serializable]
public class MapEnemyThemeVisual
{
    public string mapName;

    [Header("Quái Thường & Elite (Kéo e1_Controller -> e5_Controller)")]
    public RuntimeAnimatorController normalAnimator;
    public Sprite normalSprite;

    [Header("Elite Riêng (Bỏ trống sẽ dùng bộ trên + viền sáng tím)")]
    public RuntimeAnimatorController eliteAnimator;
    public Sprite eliteSprite;

    [Header("Boss Cuối Riêng Của Map (Kéo b1_Controller -> b5_Controller)")]
    public RuntimeAnimatorController bossAnimator;
    public Sprite bossSprite;
}

public partial class EnemyController : MonoBehaviour
{
    public static int ActiveCount => EnemySwarmManager.ActiveEnemies.Count;
    public static int ActiveEliteCount { get; private set; } = 0;

    [System.NonSerialized] public bool IsRegisteredInSwarm = false;
    [System.NonSerialized] public int SwarmIndex = -1;
    public bool IsDead => isDead;
    /// <summary>Tỉ lệ máu còn lại (0..1). Dùng cho đòn xử tử.</summary>
    public float HpRatio => currentMaxHp > 0f ? Mathf.Clamp01(currentHp / currentMaxHp) : 0f;
    /// <summary>Hạ gục ngay lập tức (không dùng cho Boss/Tinh Anh).</summary>
    public void Execute() { if (!isDead) TakeDamage(currentHp + 1f); }
    public bool IsEliteOrBoss => isEliteEnemy || isBossEnemy;
    public float HitRadius { get; private set; } = 0.45f;
    public bool HasCustomThemeVisual => hasCustomThemeVisual;

    [Header("Animation & Sprite Riêng Cho 5 Map")]
    [SerializeField] private MapEnemyThemeVisual[] mapEnemyVisuals = new MapEnemyThemeVisual[5];

    [Header("Chỉ số cơ bản quái thường")]
    [SerializeField] private float moveSpeed = 4.1f;
    [SerializeField] private float maxHp = 28f;
    [Header("Máu Tinh Anh (miniboss)")]
    [Tooltip("Máu sàn = maxHp x hệ số thời gian/cấp x số này (trước đây 55).")]
    [SerializeField] private float eliteHpBaseMultiplier = 20f;
    [Tooltip("Máu tối thiểu = số giây sát thương của người chơi (trước đây 18).")]
    [SerializeField] private float eliteHpDpsSeconds = 7f;
    [SerializeField] private float contactDamage = 34f;

    [Header("Hút EXP từ xa")]
    [SerializeField] private float basePickupMagnetRadius = 6.5f;
    [SerializeField] private float pickupMagnetPullSpeed = 15f;

    [Header("Rớt Cục Máu (Health_Orb)")]
    [SerializeField] private float healthOrbDropChance = 0.05f;
    [SerializeField] private int maxActiveHealthOrbs = 300;

    [Header("Map Boundaries")]
    [SerializeField] private float enemyBorderPadding = 0.25f;

    [Header("Visual Scale (Tỷ lệ chiều cao quái thường so với Player)")]
    [SerializeField] private float normalSizeRatio = 0.75f;


    [SerializeField] private float bossVictoryLingerSeconds = 15f;


    private float currentHp;
    private float currentMaxHp;
    private float currentMoveSpeed;
    private float currentDamage;
    private bool isEliteEnemy;
    private bool isBossEnemy;
    private bool isDead;
    private bool hasCustomThemeVisual;
    private Color baseTintColor = Color.white;

    private float approachAngleOffset;
    private float contactDamageCooldown = 0f;
    private Transform playerTransform;
    private SpriteRenderer spriteRenderer;
    private Animator enemyAnimator;
    private SpriteAnimator spriteAnimator;
    private Collider2D cachedCollider;
    private Collider2D playerCollider;

    // ── Hiệu ứng trạng thái do Vũ Khí Đặc Biệt gây ra (chậm / cháy / nhiễm điện) ──
    private float chillUntil, chillSlow;
    private float burnUntil, burnDps, burnTick;
    private float poisonUntil, poisonDps, poisonTick; private int poisonStacks;
    private float bleedUntil, bleedDps, bleedTick;
    private float dotBoostUntil, dotBoostMult = 1f;   // Độc Hóa (Băng+Độc): sát thương theo thời gian tăng nhiều lần
    private float reactionLockUntil;                  // chống kích phản ứng lặp ngay lập tức
    private float shockUntil;
    private bool statusTinted;

    private int animHashIdle;
    private int animHashMove;
    private int animHashSkill;
    private int animHashDie;
    private bool isCurrentlyMovingAnim;

    // ── GOM SÁT THƯƠNG CHÙM TIA (VD: 20 tia x 150 = 3,000!) ──
    private float accumulatedPopupDamage = 0f;
    private float popupFlushTimer = 0f;
    private bool accumulatedPopupCrit = false;
    private const float PopupBatchWindow = 0.10f;

    private static Vector2 minMapBounds;
    private static Vector2 maxMapBounds;
    private static bool hasMapBounds = false;
    private static Sprite cachedGlowOrbSprite;
    private static Sprite cachedRingSprite;
    private static Sprite cachedWhitePixelSprite;
    private static PickupMagnetGlobalHelper magnetHelperInstance;

    private static float lastHitPopupTime = -1f;
    private static float lastBossPopupTime = -1f;
    private static float deathBurstBudget = 28f;
    private static int lastBudgetFrame = -1;
    private static float lastOrbCountCheckTime = -1f;
    private static int cachedActiveHealthOrbs = 0;

    // ── BIẾN ĐIỀU KHIỂN CHIÊU THỨC ELITE & BOSS ──
    private float skillCooldownTimer = 0f;
    private int skillRotationIndex = 0;
    private bool isBusyCasting = false;
    private bool isCharging = false;
    private Vector2 chargeDirection = Vector2.zero;
    private float chargeTimeLeft = 0f;
    private float chargeSpeed = 0f;
    private float afterimageTimer = 0f;

    // ── THANH MÁU ELITE (TRÊN ĐẦU) & BOSS CUỐI (TOP HUD) ──
    private GameObject eliteHpBarRoot;
    private Transform eliteHpFillTransform;

    private static GameObject bossHudRoot;
    private static Image bossHudFillImage;
    private static TextMeshProUGUI bossHudHpText;


    public static void ResetStaticState()
    {
        EnemySwarmManager.ClearAll();
        ActiveEliteCount = 0;
        hasMapBounds = false;
        bossHudRoot = null;
        bossHudFillImage = null;
        bossHudHpText = null;
        lastHitPopupTime = -1f;
        lastBossPopupTime = -1f;
        lastOrbCountCheckTime = -1f;
        cachedActiveHealthOrbs = 0;
        Time.timeScale = 1f;
        AudioManager.Instance?.SetBossMusicIntensify(false);
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null) defaultSprite = spriteRenderer.sprite;

        enemyAnimator = GetComponent<Animator>();
        if (enemyAnimator == null)
            enemyAnimator = GetComponentInChildren<Animator>();

        spriteAnimator = GetComponent<SpriteAnimator>();
        if (spriteAnimator == null)
            spriteAnimator = GetComponentInChildren<SpriteAnimator>();

        cachedCollider = GetComponent<Collider2D>();
    }

    private void OnEnable()
    {
        if (Time.timeScale <= 0f && ActiveCount == 0)
            Time.timeScale = 1f;

        EnemySwarmManager.Register(this);
        CacheMapBounds();
        EnsureGlobalPickupMagnet();

        if (playerTransform == null)
        {
            if (sharedPlayer == null)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj != null) sharedPlayer = playerObj.transform;
            }
            playerTransform = sharedPlayer;
        }

        isDead = false;
        isBusyCasting = false;
        isCharging = false;
        hitPunching = false;
        hitFlashTimer = 0f;
        contactDamageCooldown = 0f;
        ClearAllStatuses();
        skillCooldownTimer = 1.4f;
        skillRotationIndex = 0;
        accumulatedPopupDamage = 0f;
        popupFlushTimer = 0f;
        accumulatedPopupCrit = false;
        approachAngleOffset = Random.Range(-42f, 42f);

        SetupSpecialEnemy(false, false);

        if (FixedMapManager.Instance != null && playerTransform != null)
        {
            float distToCenter = ((Vector2)transform.position).magnitude;
            float distToPlayer = Vector2.Distance(transform.position, playerTransform.position);
            if (distToCenter < 2.5f || distToPlayer < 7.5f)
            {
                Vector2 safeRingPos = FixedMapManager.Instance.GetSpawnPositionAroundPlayer(playerTransform.position);
                transform.position = new Vector3(safeRingPos.x, safeRingPos.y, 0f);
            }
        }
    }

    private void OnDisable()
    {
        EnemySwarmManager.Unregister(this);
        if (isEliteEnemy && !isBossEnemy)
            ActiveEliteCount = Mathf.Max(0, ActiveEliteCount - 1);
        if (isBossEnemy)
            AudioManager.Instance?.SetBossMusicIntensify(false);

        isEliteEnemy = false;
        isBossEnemy = false;
        recoilTimeLeft = 0f;
        isDead = false;
        isBusyCasting = false;
        isCharging = false;
        hitPunching = false;
        hitFlashTimer = 0f;
        accumulatedPopupDamage = 0f;

        StopAllCoroutines();
        HideHealthBars();
    }

    private void LateUpdate()
    {
        if (accumulatedPopupDamage > 0f)
        {
            popupFlushTimer -= Time.unscaledDeltaTime;
            if (popupFlushTimer <= 0f)
            {
                FlushAccumulatedDamagePopup(isKillingBlow: false);
            }
        }
    }

    private void EnsureGlobalPickupMagnet()
    {
        if (magnetHelperInstance != null) return;
        GameObject helperObj = new GameObject("PickupMagnet_GlobalController");
        magnetHelperInstance = helperObj.AddComponent<PickupMagnetGlobalHelper>();
        magnetHelperInstance.Configure(basePickupMagnetRadius, pickupMagnetPullSpeed);
    }

    private float GetBasePlayerSpeed()
    {
        // Lấy tốc độ từ CharacterStatsHandler (TopDownCharacter2D) thay vì PlayerController cũ
        float basePlayerSpd = TopDownPlayerBridge.GetMoveSpeed(playerTransform, 6.2f);
        return Mathf.Max(3.0f, basePlayerSpd);
    }

    private static void CacheMapBounds()
    {
        if (FixedMapManager.Instance != null)
        {
            minMapBounds = FixedMapManager.Instance.MinBounds;
            maxMapBounds = FixedMapManager.Instance.MaxBounds;
            hasMapBounds = true;
            return;
        }

        if (hasMapBounds) return;

        GameObject mapObj = GameObject.Find("Ground_Tilemap");
        if (mapObj != null && mapObj.TryGetComponent(out Tilemap groundTilemap))
        {
            groundTilemap.CompressBounds();
            if (groundTilemap.TryGetComponent(out TilemapRenderer tileRenderer))
            {
                Bounds bounds = tileRenderer.bounds;
                minMapBounds = new Vector2(bounds.min.x, bounds.min.y);
                maxMapBounds = new Vector2(bounds.max.x, bounds.max.y);
                hasMapBounds = true;
            }
        }
    }

    // Người chơi dùng chung cho mọi quái (tránh FindGameObjectWithTag mỗi lần quái hồi sinh từ pool)
    private static Transform sharedPlayer;
    // Chiều cao nhân vật đo 1 lần rồi giữ cố định: trước đây đo lại mỗi lần sinh quái nên kích thước quái
    // dao động theo khung hoạt ảnh của nhân vật, và tốn GetComponentInChildren mỗi con
    private static float cachedPlayerHeight;
    private static Transform cachedHeightOwner;

    private float GetPlayerReferenceHeight()
    {
        if (playerTransform == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = sharedPlayer = p.transform;
        }
        if (playerTransform != null)
        {
            if (cachedHeightOwner == playerTransform && cachedPlayerHeight > 0.1f) return cachedPlayerHeight;
            SpriteRenderer pSr = playerTransform.GetComponentInChildren<SpriteRenderer>();
            if (pSr != null && pSr.bounds.size.y > 0.1f)
            {
                cachedHeightOwner = playerTransform;
                cachedPlayerHeight = pSr.bounds.size.y;
                return cachedPlayerHeight;
            }
        }
        return 0.95f;
    }

    /// <summary>Thanh máu trùm cuối đang hiện (HUD trùm giữa trận nhường chỗ).</summary>
    public static bool BossBarVisible => bossHudRoot != null && bossHudRoot.activeInHierarchy;

    private float GetPlayerReferenceSpeed()
    {
        float basePlayerSpd = GetBasePlayerSpeed();
        if (PlayerStats.Instance != null)
            basePlayerSpd *= Mathf.Max(1f, PlayerStats.Instance.moveSpeedMultiplier);
        return Mathf.Max(2.5f, basePlayerSpd);
    }

    private void SetWorldHeightScale(float desiredWorldHeight)
    {
        if (spriteRenderer != null && spriteRenderer.sprite != null)
        {
            float spriteNativeHeight = spriteRenderer.sprite.rect.height / spriteRenderer.sprite.pixelsPerUnit;
            if (spriteNativeHeight > 0.001f)
            {
                float s = desiredWorldHeight / spriteNativeHeight;
                transform.localScale = new Vector3(s, s, 1f);
                return;
            }
        }
        transform.localScale = Vector3.one * desiredWorldHeight;
    }

    private void CacheClipHashes(RuntimeAnimatorController ctrl)
    {
        animHashIdle = animHashMove = animHashSkill = animHashDie = 0;
        if (ctrl == null) return;

        AnimationClip[] clips = ctrl.animationClips;
        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i] == null) continue;
            string n = clips[i].name;
            string lower = n.ToLowerInvariant();
            int h = Animator.StringToHash(n);

            if (lower.Contains("idle")) animHashIdle = h;
            else if (lower.Contains("move") || lower.Contains("walk") || lower.Contains("run")) animHashMove = h;
            else if (lower.Contains("skill") || lower.Contains("attack") || lower.Contains("cast")) animHashSkill = h;
            else if (lower.Contains("defeat") || lower.Contains("die") || lower.Contains("death")) animHashDie = h;
        }

        if (animHashIdle == 0 && clips.Length > 0 && clips[0] != null)
            animHashIdle = Animator.StringToHash(clips[0].name);
        if (animHashMove == 0) animHashMove = animHashIdle;
        if (animHashSkill == 0) animHashSkill = animHashMove;
    }

    private void ApplyMapThemeVisual(bool isElite, bool isBoss)
    {
        hasCustomThemeVisual = false;
        isCurrentlyMovingAnim = false;

        if (spriteAnimator != null)
        {
            spriteAnimator.ApplyThemeForCurrentMap(isBoss);
            hasCustomThemeVisual = true;
        }

        if (mapEnemyVisuals == null || mapEnemyVisuals.Length == 0) return;

        int mapIdx = Mathf.Clamp(PlayerProgressStore.SelectedMapIndex, 0, mapEnemyVisuals.Length - 1);
        MapEnemyThemeVisual theme = mapEnemyVisuals[mapIdx];
        if (theme == null) return;

        RuntimeAnimatorController targetCtrl;
        Sprite targetSprite;

        if (isBoss)
        {
            targetCtrl = theme.bossAnimator != null ? theme.bossAnimator : theme.normalAnimator;
            targetSprite = theme.bossSprite != null ? theme.bossSprite : theme.normalSprite;
        }
        else if (isElite)
        {
            targetCtrl = theme.eliteAnimator != null ? theme.eliteAnimator : theme.normalAnimator;
            targetSprite = theme.eliteSprite != null ? theme.eliteSprite : theme.normalSprite;
        }
        else
        {
            targetCtrl = theme.normalAnimator;
            targetSprite = theme.normalSprite;
        }

        if (targetCtrl != null || targetSprite != null)
            hasCustomThemeVisual = true;

        if (enemyAnimator != null)
        {
            if (targetCtrl != null)
            {
                if (spriteAnimator != null) spriteAnimator.enabled = false;
                enemyAnimator.enabled = true;
                enemyAnimator.speed = 1f;
                enemyAnimator.updateMode = AnimatorUpdateMode.Normal;
                enemyAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                enemyAnimator.runtimeAnimatorController = targetCtrl;
                CacheClipHashes(targetCtrl);

                enemyAnimator.Rebind();
                enemyAnimator.Update(0f);

                isCurrentlyMovingAnim = true;
                if (animHashMove != 0)
                    enemyAnimator.Play(animHashMove, 0, 0f);
                enemyAnimator.SetBool("IsMoving", true);
            }
            else if (targetSprite != null)
            {
                enemyAnimator.enabled = false;
            }
        }

        if (spriteRenderer != null && targetSprite != null)
            spriteRenderer.sprite = targetSprite;

        // Hình pixel art có hoạt ảnh (ưu tiên hơn sprite tĩnh cũ)
        if (PixelEnemyArt.ApplyRole(spriteRenderer, isElite, isBoss))
        {
            hasCustomThemeVisual = true;
            if (enemyAnimator != null) enemyAnimator.enabled = false;
            if (spriteAnimator != null) spriteAnimator.enabled = false;
        }
    }

    public void SetMovingAnimation(bool isMoving)
    {
        if (enemyAnimator == null || !enemyAnimator.enabled || enemyAnimator.runtimeAnimatorController == null) return;

        enemyAnimator.speed = 1f;
        enemyAnimator.SetBool("IsMoving", isMoving);

        if (isMoving && !isCurrentlyMovingAnim)
        {
            isCurrentlyMovingAnim = true;
            if (animHashMove != 0)
                enemyAnimator.Play(animHashMove, 0, 0f);
        }
        else if (!isMoving && isCurrentlyMovingAnim)
        {
            isCurrentlyMovingAnim = false;
            if (animHashIdle != 0)
                enemyAnimator.Play(animHashIdle, 0, 0f);
        }
    }

    public void TriggerSkillAnimation()
    {
        PixelEnemyArt.PlayCast(this);
        if (spriteAnimator != null && spriteAnimator.enabled)
            spriteAnimator.PlayAttackOnce();

        if (enemyAnimator != null && enemyAnimator.enabled && enemyAnimator.runtimeAnimatorController != null)
        {
            enemyAnimator.speed = 1f;
            isCurrentlyMovingAnim = false;
            enemyAnimator.SetTrigger("CastSkill");
            if (animHashSkill != 0)
                enemyAnimator.Play(animHashSkill, 0, 0f);
        }
    }


    // ====================== LOẠI QUÁI ĐẶC BIỆT ======================
    public enum EnemyKind { Normal, Tank, Speedster, Floater, Elite, Boss, Spitter, Bomber, Charger }
    public EnemyKind Kind { get; private set; } = EnemyKind.Normal;
    public bool IgnoresGroundZones => Kind == EnemyKind.Floater;
    private Sprite defaultSprite;

    public string KindId
    {
        get
        {
            switch (Kind)
            {
                case EnemyKind.Tank: return "tank";
                case EnemyKind.Speedster: return "speedster";
                case EnemyKind.Floater: return "floater";
                case EnemyKind.Elite: return "elite";
                case EnemyKind.Boss: return "boss";
                case EnemyKind.Spitter: return "spitter";
                case EnemyKind.Bomber: return "bomber";
                case EnemyKind.Charger: return "charger";
                default: return "normal";
            }
        }
    }

    /// <summary>Đưa quái thường (đã Setup) thành quái đặc biệt; hình giữ chỗ là viên nang (capsule) màu.</summary>
    public void ApplyKind(EnemyKind k)
    {
        if (k == EnemyKind.Normal || k == EnemyKind.Elite || k == EnemyKind.Boss) return;
        if (isEliteEnemy || isBossEnemy) return;

        Kind = k;
        if (spriteAnimator != null) spriteAnimator.enabled = false;
        if (enemyAnimator != null) enemyAnimator.enabled = false;
        if (spriteRenderer != null) spriteRenderer.sprite = EnemyCapsule.For(KindId);
        bool pixelKind = PixelEnemyArt.ApplyKind(spriteRenderer, KindId);

        float progress = GameTimer.Instance != null ? GameTimer.Instance.Progress : 0f;
        float shot = EstimatePlayerSingleShotDamage();
        float h = GetPlayerReferenceHeight() * normalSizeRatio;
        float baseSpeed = currentMoveSpeed;
        float playerSpeed = GetPlayerReferenceSpeed();
        float dmg = currentDamage;

        switch (k)
        {
            case EnemyKind.Tank:
                SetWorldHeightScale(h * 2f);   // cao và to gấp đôi quái thường
                HitRadius = 0.74f;
                currentMaxHp = shot * Mathf.Lerp(4.5f, 8f, progress);   // cần nhiều phát để hạ
                currentMoveSpeed = baseSpeed * 0.55f;
                currentDamage = dmg * 1.7f;
                baseTintColor = new Color(0.35f, 0.5f, 1f, 1f);
                if (spriteRenderer != null) spriteRenderer.sortingOrder = 6;
                break;

            case EnemyKind.Speedster:
                SetWorldHeightScale(h * 0.85f);
                HitRadius = 0.34f;
                currentMaxHp = Mathf.Max(1f, shot * 0.5f);
                currentMoveSpeed = Mathf.Min(baseSpeed * 1.7f, playerSpeed * 0.88f);   // nhanh nhưng vẫn chậm hơn người chơi
                currentDamage = dmg * 0.8f;
                baseTintColor = new Color(1f, 0.9f, 0.15f, 1f);
                if (spriteRenderer != null) spriteRenderer.sortingOrder = 5;
                break;

            case EnemyKind.Floater:
                SetWorldHeightScale(h * 1.05f);
                HitRadius = 0.40f;
                currentMaxHp = Mathf.Max(1f, shot * 0.8f);
                currentMoveSpeed = baseSpeed * 1.05f;
                baseTintColor = new Color(0.55f, 1f, 1f, 0.72f);
                if (spriteRenderer != null) spriteRenderer.sortingOrder = 12;
                break;

            case EnemyKind.Spitter:   // Cóc Phun Độc: giữ khoảng cách, gồng rồi nhổ cục độc chậm
                SetWorldHeightScale(h * 1.0f);
                HitRadius = 0.40f;
                currentMaxHp = Mathf.Max(1f, shot * Mathf.Lerp(1.2f, 2.2f, progress));
                currentMoveSpeed = baseSpeed * 0.8f;
                currentDamage = dmg * 0.9f;
                baseTintColor = new Color(0.5f, 1f, 0.4f, 1f);
                specialTimer = Random.Range(1.5f, 3f);
                if (spriteRenderer != null) spriteRenderer.sortingOrder = 5;
                break;

            case EnemyKind.Bomber:    // Bom Chạy: áp sát, châm ngòi 1 giây rồi nổ vùng tròn (có cảnh báo)
                SetWorldHeightScale(h * 1.0f);
                HitRadius = 0.38f;
                currentMaxHp = Mathf.Max(1f, shot * 0.9f);
                currentMoveSpeed = baseSpeed * 1.05f;
                currentDamage = dmg;
                baseTintColor = new Color(1f, 0.6f, 0.3f, 1f);
                if (spriteRenderer != null) spriteRenderer.sortingOrder = 5;
                break;

            case EnemyKind.Charger:   // Lợn Rừng Húc: dừng lại cào đất (hiện làn đỏ) rồi lao thẳng
                SetWorldHeightScale(h * 1.4f);
                HitRadius = 0.52f;
                currentMaxHp = Mathf.Max(1f, shot * Mathf.Lerp(2.5f, 4.5f, progress));
                currentMoveSpeed = baseSpeed * 0.75f;
                currentDamage = dmg * 1.3f;
                baseTintColor = new Color(0.8f, 0.5f, 0.3f, 1f);
                specialTimer = Random.Range(2f, 4f);
                if (spriteRenderer != null) spriteRenderer.sortingOrder = 6;
                break;
        }

        // Có ảnh vẽ tay (Resources/Sprites/Enemies/<id>.png) thì giữ nguyên màu ảnh, chỉ giữ độ mờ; hình giữ chỗ vẫn tô màu để phân biệt.
        if (pixelKind || ArtLookup.Try("Enemies", KindId) != null)
            baseTintColor = new Color(1f, 1f, 1f, baseTintColor.a);
        currentHp = currentMaxHp;
        if (spriteRenderer != null) spriteRenderer.color = baseTintColor;
        GameLibrary.RecordEnemySeen(KindId);
    }

    private void ResetKind(bool isElite, bool isBoss)
    {
        bool wasSpecial = Kind != EnemyKind.Normal && Kind != EnemyKind.Elite && Kind != EnemyKind.Boss;
        specialState = 0; specialTimer = 0f;
        if (wasSpecial && Kind == EnemyKind.Charger) isCharging = false;
        Kind = isBoss ? EnemyKind.Boss : (isElite ? EnemyKind.Elite : EnemyKind.Normal);
        if (wasSpecial && spriteRenderer != null && defaultSprite != null)
            spriteRenderer.sprite = defaultSprite;
        if (spriteAnimator != null && !spriteAnimator.enabled) spriteAnimator.enabled = true;
        if (enemyAnimator != null && !enemyAnimator.enabled) enemyAnimator.enabled = true;
    }

    public bool IsMidBoss { get; private set; }

    /// <summary>
    /// Trùm giữa trận (Gấu Mèo Khổng Lồ - hình Ninja Adventure): là Tinh Anh nhưng to, trâu gấp ~3.5 lần,
    /// dùng chung bộ chiêu có cảnh báo của Tinh Anh.
    /// </summary>
    public void MakeMidBoss() { MakeMidBoss(0); }

    public void SetupSpecialEnemy(bool isElite, bool isBoss)
    {
        IsMidBoss = false;
        ResetKind(isElite, isBoss);
        GameLibrary.RecordEnemySeen(KindId);
        SetupSpecialEnemyCore(isElite, isBoss);
    }

    private void SetupSpecialEnemyCore(bool isElite, bool isBoss)
    {
        if (isEliteEnemy && !isBossEnemy)
            ActiveEliteCount = Mathf.Max(0, ActiveEliteCount - 1);

        isEliteEnemy = isElite;
        isBossEnemy = isBoss;

        if (isEliteEnemy && !isBossEnemy)
            ActiveEliteCount++;

        ApplyMapThemeVisual(isElite, isBoss);

        if (cachedCollider != null)
        {
            cachedCollider.isTrigger = true;
            cachedCollider.enabled = (isElite || isBoss);
        }

        int playerLv = LevelSystem.Instance != null ? LevelSystem.Instance.CurrentLevel : 1;
        float timeMult = WaveDirector.Instance != null ? WaveDirector.Instance.timeMultiplier : 1f;
        float progress = GameTimer.Instance != null ? GameTimer.Instance.Progress : 0f;

        float playerHeight = GetPlayerReferenceHeight();
        float realPlayerDps = CalculateRealPlayerDPS();
        float estShotDamage = EstimatePlayerSingleShotDamage();

        float normalWorldHeight = playerHeight * normalSizeRatio;
        float hpScale = (1f + (playerLv - 1) * 0.25f) * timeMult;

        HideHealthBars();

        float basePlayerSpeed = GetBasePlayerSpeed();
        float actualPlayerSpeed = GetPlayerReferenceSpeed();

        if (isBoss)
        {
            SetWorldHeightScale(normalWorldHeight * 3.8f);
            HitRadius = 1.35f;
            baseTintColor = hasCustomThemeVisual ? Color.white : new Color(1f, 0.22f, 0.08f, 1f);
            if (spriteRenderer != null) spriteRenderer.sortingOrder = 15;

            // Cân bằng kiểu Vampire Survivors: boss to và trâu nhưng chậm hơn hẳn người chơi
            currentMoveSpeed = Mathf.Min(basePlayerSpeed * 0.72f, actualPlayerSpeed * 0.66f);

            float minThousandScaleHp = maxHp * 3200f * (1f + progress * 0.5f);
            currentMaxHp = Mathf.Max(minThousandScaleHp, realPlayerDps * 34f);
            currentHp = currentMaxHp;

            currentDamage = contactDamage * (0.6f + progress * 0.6f);   // chạm Boss đau nhưng không chết ngay (đòn lớn đã có cảnh báo riêng)
            skillCooldownTimer = 1.0f;

            ShowBossTopHealthBar();
            AudioManager.Instance?.SetBossMusicIntensify(true);
        }
        else if (isElite)
        {
            SetWorldHeightScale(normalWorldHeight * 2.8f);
            HitRadius = 0.88f;
            baseTintColor = hasCustomThemeVisual ? new Color(1f, 0.85f, 1f, 1f) : new Color(1f, 0.2f, 0.95f, 1f);
            if (spriteRenderer != null) spriteRenderer.sortingOrder = 10;

            float eliteSpd = basePlayerSpeed * Mathf.Lerp(0.50f, 0.60f, progress);
            currentMoveSpeed = Mathf.Min(eliteSpd, actualPlayerSpeed * 0.60f);

            // Miniboss (Tinh Anh): ~8 giây sát thương của người chơi, sàn thấp hơn trước (trước: 55x và 18 giây)
            currentMaxHp = Mathf.Max(maxHp * hpScale * eliteHpBaseMultiplier, realPlayerDps * eliteHpDpsSeconds);
            currentHp = currentMaxHp;

            currentDamage = contactDamage * (0.4f + progress * 0.6f);   // ~2.5 lần quái thường (trước: 1.35x = chạm 1 lần mất ~18 máu)
            skillCooldownTimer = 1.6f;
            RollEliteSkills();

            ShowEliteOverheadHealthBar();
        }
        else
        {
            SetWorldHeightScale(normalWorldHeight);
            HitRadius = 0.42f;
            baseTintColor = Color.white;
            if (spriteRenderer != null) spriteRenderer.sortingOrder = 5;

            // Kiểu Vampire Survivors: quái thường LUÔN chết trong 1 phát bắn/chém (HP < sát thương 1 đòn)
            // Đầu trận: chết 1 phát như Vampire Survivors. Từ ~1/3 trận trở đi quái lì dần: cuối trận cần 3-4 phát
            float toughness = progress < 0.33f
                ? Mathf.Lerp(0.6f, 0.9f, progress / 0.33f)
                : Mathf.Lerp(0.9f, 3.6f, Mathf.Pow((progress - 0.33f) / 0.67f, 1.2f));
            currentMaxHp = Mathf.Max(1f, estShotDamage * toughness);
            currentHp = currentMaxHp;

            // Kiểu Vampire Survivors: quái thường chậm (≈40-60% tốc độ người chơi), nguy hiểm vì ĐÔNG chứ không vì nhanh.
            // Người chơi luôn chạy thoát được nếu không bị bao vây. (Trước: 65-82%, gần bằng người chơi)
            float normalSpd = basePlayerSpeed * Mathf.Lerp(0.42f, 0.60f, progress) * Random.Range(0.92f, 1.08f);
            currentMoveSpeed = Mathf.Min(normalSpd, actualPlayerSpeed * 0.62f);

            // ~2 máu mỗi lần chạm đầu trận, tăng dần theo thời gian (trước: ~4 và tăng nhanh hơn)
            currentDamage = contactDamage * (0.16f + progress * 0.65f + progress * progress * 0.5f + (timeMult - 1f) * 0.12f);
        }

        if (spriteRenderer != null)
            spriteRenderer.color = baseTintColor;

        UpdateHealthBarVisuals();
    }

    private float EstimatePlayerSingleShotDamage()
    {
        float bonusDmg = PlayerStats.Instance != null ? PlayerStats.Instance.bonusDamage : 0f;
        int lv = LevelSystem.Instance != null ? LevelSystem.Instance.CurrentLevel : 1;
        return 14f + bonusDmg + (lv - 1) * 4f;
    }

    private float CalculateRealPlayerDPS()
    {
        float bonusDmg = PlayerStats.Instance != null ? PlayerStats.Instance.bonusDamage : 0f;
        float aspdMult = PlayerStats.Instance != null ? PlayerStats.Instance.fireRateMultiplier : 1f;

        if (WeaponManager.Instance == null || WeaponManager.Instance.equippedWeapons == null || WeaponManager.Instance.equippedWeapons.Count == 0)
            return Mathf.Max(30f, (12f + bonusDmg) * aspdMult * 2f);

        float totalDps = 0f;
        int doubleStacks = Mathf.Min(4, WeaponManager.Instance.GetArcanaStackCount(ArcanaEffectType.DoubleProjectile));
        int arcanaMult = 1 << doubleStacks;

        foreach (var w in WeaponManager.Instance.equippedWeapons)
        {
            if (w.data == null) continue;
            string wName = w.data.weaponName.ToLower();

            float dmgPerBullet = (w.data.BaseDamage * (1f + (w.currentLevel - 1) * 0.25f)) + bonusDmg;
            int projCount = Mathf.Min(16, (w.data.BaseProjectileCount + (w.currentLevel >= 3 ? 1 : 0)) * arcanaMult);

            float levelCdMult = Mathf.Max(0.35f, 1f - (w.currentLevel - 1) * 0.06f);
            float effectiveCd = Mathf.Max(0.08f, (w.data.BaseCooldown * levelCdMult) / Mathf.Max(0.5f, aspdMult));

            if (wName.Contains("liên thanh") || wName.Contains("machine"))
            {
                int burstShots = 4 + (w.currentLevel - 1) / 2;
                float cycleTime = effectiveCd * 0.58f + burstShots * 0.05f;
                totalDps += (dmgPerBullet * projCount * burstShots) / Mathf.Max(0.22f, cycleTime);
            }
            else if (wName.Contains("vô cực") || wName.Contains("đại pháo") || wName.Contains("đại bác") || wName.Contains("infinity"))
            {
                totalDps += (dmgPerBullet * projCount * 1.45f) / effectiveCd;
            }
            else
            {
                totalDps += (dmgPerBullet * projCount) / effectiveCd;
            }
        }

        return Mathf.Max(35f, totalDps);
    }

    // ── HỆ THỐNG HIỂN THỊ THANH MÁU ELITE & BOSS CUỐI ──────────
    private void ShowEliteOverheadHealthBar()
    {
        if (eliteHpBarRoot == null)
        {
            eliteHpBarRoot = new GameObject("Elite_WorldHealthBar");
            eliteHpBarRoot.transform.SetParent(transform, false);

            Sprite whitePx = GetWhitePixelSprite();

            GameObject borderObj = new GameObject("Border");
            borderObj.transform.SetParent(eliteHpBarRoot.transform, false);
            borderObj.transform.localScale = new Vector3(1.8f, 0.28f, 1f);
            SpriteRenderer borderSr = borderObj.AddComponent<SpriteRenderer>();
            borderSr.sprite = whitePx;
            borderSr.color = new Color(1f, 0.35f, 1f, 0.98f);
            borderSr.sortingOrder = 20;

            GameObject bgObj = new GameObject("BG");
            bgObj.transform.SetParent(eliteHpBarRoot.transform, false);
            bgObj.transform.localScale = new Vector3(1.7f, 0.2f, 1f);
            SpriteRenderer bgSr = bgObj.AddComponent<SpriteRenderer>();
            bgSr.sprite = whitePx;
            bgSr.color = new Color(0.08f, 0.05f, 0.12f, 0.95f);
            bgSr.sortingOrder = 21;

            GameObject pivotObj = new GameObject("FillPivot");
            pivotObj.transform.SetParent(eliteHpBarRoot.transform, false);
            pivotObj.transform.localPosition = new Vector3(-0.85f, 0f, 0f);
            eliteHpFillTransform = pivotObj.transform;

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(pivotObj.transform, false);
            fillObj.transform.localPosition = new Vector3(0.85f, 0f, 0f);
            fillObj.transform.localScale = new Vector3(1.7f, 0.2f, 1f);
            SpriteRenderer fillSr = fillObj.AddComponent<SpriteRenderer>();
            fillSr.sprite = whitePx;
            fillSr.color = new Color(0.95f, 0.2f, 1f, 1f);
            fillSr.sortingOrder = 22;
        }

        eliteHpBarRoot.SetActive(true);
        PositionEliteHealthBar();
    }

    private void PositionEliteHealthBar()
    {
        if (eliteHpBarRoot == null || !eliteHpBarRoot.activeSelf) return;

        float parentScale = Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y));
        float invScale = 1f / parentScale;
        eliteHpBarRoot.transform.localScale = new Vector3(invScale, invScale, 1f);

        float topOffset = (spriteRenderer != null && spriteRenderer.bounds.size.y > 0.1f)
            ? (spriteRenderer.bounds.extents.y + 0.35f) * invScale
            : 1.5f * invScale;
        eliteHpBarRoot.transform.localPosition = new Vector3(0f, topOffset, 0f);
    }

    private void ShowBossTopHealthBar()
    {
        if (bossHudRoot == null)
        {
            Canvas canvas = null;
            if (StatsHUD.Instance != null)
                canvas = StatsHUD.Instance.GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    if (c.renderMode == RenderMode.ScreenSpaceOverlay) { canvas = c; break; }
                }
            }
            if (canvas == null) canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            bossHudRoot = new GameObject("Boss_TopHealthBar_HUD", typeof(RectTransform));
            bossHudRoot.transform.SetParent(canvas.transform, false);
            RectTransform rootRt = bossHudRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.5f, 1f);
            rootRt.anchorMax = new Vector2(0.5f, 1f);
            rootRt.pivot = new Vector2(0.5f, 1f);
            rootRt.anchoredPosition = new Vector2(0f, -24f);
            rootRt.sizeDelta = new Vector2(460f, 44f);

            GameObject titleObj = new GameObject("BossTitle", typeof(RectTransform));
            titleObj.transform.SetParent(bossHudRoot.transform, false);
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 0.52f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.offsetMin = Vector2.zero;
            titleRt.offsetMax = Vector2.zero;

            TextMeshProUGUI titleTmp = titleObj.AddComponent<TextMeshProUGUI>();
            titleTmp.text = "[ TRÙM CUỐI ]";
            titleTmp.fontSize = 16f;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.color = new Color(1f, 0.82f, 0.25f, 1f);
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.outlineWidth = 0.25f;
            titleTmp.outlineColor = Color.black;

            GameObject barBgObj = new GameObject("BarBG", typeof(RectTransform));
            barBgObj.transform.SetParent(bossHudRoot.transform, false);
            RectTransform bgRt = barBgObj.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0f);
            bgRt.anchorMax = new Vector2(1f, 0.50f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            Image bgImg = barBgObj.AddComponent<Image>();
            bgImg.color = new Color(0.10f, 0.04f, 0.04f, 0.94f);

            Outline outline = barBgObj.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 0.35f, 0.15f, 1f);
            outline.effectDistance = new Vector2(2f, -2f);

            GameObject fillObj = new GameObject("BarFill", typeof(RectTransform));
            fillObj.transform.SetParent(barBgObj.transform, false);
            RectTransform fillRt = fillObj.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(2f, 2f);
            fillRt.offsetMax = new Vector2(-2f, -2f);

            bossHudFillImage = fillObj.AddComponent<Image>();
            bossHudFillImage.sprite = GetWhitePixelSprite();
            bossHudFillImage.type = Image.Type.Filled;
            bossHudFillImage.fillMethod = Image.FillMethod.Horizontal;
            bossHudFillImage.color = new Color(0.95f, 0.16f, 0.12f, 1f);

            GameObject hpTxtObj = new GameObject("HpValueText", typeof(RectTransform));
            hpTxtObj.transform.SetParent(barBgObj.transform, false);
            RectTransform hpTxtRt = hpTxtObj.GetComponent<RectTransform>();
            hpTxtRt.anchorMin = Vector2.zero;
            hpTxtRt.anchorMax = Vector2.one;
            hpTxtRt.offsetMin = Vector2.zero;
            hpTxtRt.offsetMax = Vector2.zero;

            bossHudHpText = hpTxtObj.AddComponent<TextMeshProUGUI>();
            bossHudHpText.fontSize = 13.5f;
            bossHudHpText.fontStyle = FontStyles.Bold;
            bossHudHpText.color = Color.white;
            bossHudHpText.alignment = TextAlignmentOptions.Center;
            bossHudHpText.outlineWidth = 0.22f;
            bossHudHpText.outlineColor = Color.black;
        }

        bossHudRoot.transform.SetAsLastSibling();
        bossHudRoot.SetActive(true);
    }

    private void UpdateHealthBarVisuals()
    {
        float ratio = currentMaxHp > 0f ? Mathf.Clamp01(currentHp / currentMaxHp) : 0f;

        if (isEliteEnemy && !isBossEnemy && eliteHpFillTransform != null)
        {
            eliteHpFillTransform.localScale = new Vector3(ratio, 1f, 1f);
        }

        if (isBossEnemy && bossHudRoot != null && bossHudRoot.activeSelf)
        {
            if (bossHudFillImage != null)
                bossHudFillImage.fillAmount = ratio;
            if (bossHudHpText != null)
                bossHudHpText.text = $"{Mathf.CeilToInt(Mathf.Max(0f, currentHp)):N0} / {Mathf.CeilToInt(currentMaxHp):N0}";
        }
    }

    private void HideHealthBars()
    {
        if (eliteHpBarRoot != null)
            eliteHpBarRoot.SetActive(false);

        if (isBossEnemy && bossHudRoot != null)
            bossHudRoot.SetActive(false);
    }

    // ---- Bật lùi sau khi chạm trúng Player (chỉ đòn chạm rời rạc, không áp dụng cho sát thương tồn tại lâu) ----
    [Header("Bật lùi khi chạm Player")]
    [SerializeField] private float contactRecoilDistance = 1.3f;
    [SerializeField] private float contactRecoilDuration = 0.22f;
    private Vector2 recoilVelocity;
    private float recoilTimeLeft;
    private float recoilTotal;

    /// <summary>Hất quái ra xa khỏi điểm 'from'. Elite/Boss không bị hất.</summary>
    public void LaunchAwayFrom(Vector2 from, float distance, float duration)
    {
        if (isDead || IsEliteOrBoss || duration <= 0.01f) return;
        Vector2 dir = (Vector2)transform.position - from;
        if (dir.sqrMagnitude < 0.0001f) dir = Random.insideUnitCircle;
        dir.Normalize();
        recoilVelocity = dir * (2f * distance / duration); // giảm tuyến tính về 0 => quãng đường = distance
        recoilTimeLeft = duration;
        recoilTotal = duration;
    }

    public void TickSwarmBehavior(Transform playerTf, Vector2 playerPos, float dt)
    {
        if (isDead) return;
        playerTransform = playerTf;

        TickStatuses(dt);
        if (isDead) return;
        TickHitFeedback(dt);

        Vector2 myPos = transform.position;
        Vector2 toPlayer = playerPos - myPos;
        float distSq = toPlayer.sqrMagnitude;

        if (recoilTimeLeft > 0f)
        {
            recoilTimeLeft -= dt;
            if (contactDamageCooldown > 0f) contactDamageCooldown -= dt;
            float k = Mathf.Clamp01(recoilTimeLeft / Mathf.Max(0.01f, recoilTotal));
            Vector2 step = recoilVelocity * k * dt;
            transform.position = ClampPosToMap(new Vector3(myPos.x + step.x, myPos.y + step.y, 0f));
            return;
        }

        if (contactDamageCooldown > 0f)
        {
            contactDamageCooldown -= dt;
        }
        else
        {
            bool touching;
            if (playerCollider == null) playerTf.TryGetComponent(out playerCollider);
            if (playerCollider != null)
            {
                // Chạm theo hình capsule thật của Player (không chỉ tâm); ClosestPoint = chính vị trí quái nếu nằm trong collider
                Vector2 closest = playerCollider.ClosestPoint(myPos);
                float reachC = HitRadius * 0.75f;
                touching = (closest - myPos).sqrMagnitude <= reachC * reachC;
            }
            else
            {
                float reach = HitRadius + 0.28f;
                touching = distSq <= reach * reach;
            }

            if (touching && PlayerHealth.Instance != null)
            {
                float tickInterval = 0.40f;
                float dmgMultiplier = isCharging ? 1.45f : 1.0f;
                PlayerHealth.Instance.TakeDamage(currentDamage * dmgMultiplier * tickInterval);
                TopDownPlayerBridge.NotifyPlayerHit(transform);
                LaunchAwayFrom(playerPos, contactRecoilDistance, contactRecoilDuration);
                contactDamageCooldown = tickInterval;
            }
        }

        if (isBossEnemy)
        {
            UpdateBossAI(toPlayer, distSq, dt);
        }
        else if (isEliteEnemy)
        {
            PositionEliteHealthBar();
            UpdateEliteAI(toPlayer, distSq, dt);
        }
        else
        {
            if (Kind >= EnemyKind.Spitter && TickSpecialKind(toPlayer, distSq, dt)) return;
            SetMovingAnimation(true);
            float dist = Mathf.Sqrt(Mathf.Max(0.0001f, distSq));
            Vector2 seekDir = toPlayer / dist;

            if (dist > 3.2f)
            {
                float fadeFactor = Mathf.Clamp01((dist - 3.2f) / 3.5f);
                float rad = approachAngleOffset * fadeFactor * Mathf.Deg2Rad;
                float cos = Mathf.Cos(rad);
                float sin = Mathf.Sin(rad);
                seekDir = new Vector2(seekDir.x * cos - seekDir.y * sin, seekDir.x * sin + seekDir.y * cos);
            }

            Vector2 finalMove = seekDir * (currentMoveSpeed * StatusSpeedMultiplier);
            if (spriteRenderer != null && Mathf.Abs(finalMove.x) > 0.05f)
                spriteRenderer.flipX = finalMove.x < 0f;

            Vector3 nextPos = new Vector3(myPos.x + finalMove.x * dt, myPos.y + finalMove.y * dt, 0f);
            transform.position = ClampPosToMap(nextPos);
        }
    }

    private void UpdateEliteAI(Vector2 toPlayer, float distSq, float dt)
    {
        if (isCharging)
        {
            SetMovingAnimation(true);
            chargeTimeLeft -= dt;
            // lướt thẳng theo làn đã cảnh báo (không bẻ lái đuổi theo người chơi)

            FaceDirection(chargeDirection);
            MoveAndClamp(chargeDirection * chargeSpeed, dt);
            SpawnDashAfterimage(new Color(0.95f, 0.25f, 1f, 0.42f), dt);

            if (chargeTimeLeft <= 0f)
            {
                isCharging = false;
                if (spriteRenderer != null) spriteRenderer.color = baseTintColor;
            }
            return;
        }

        if (isBusyCasting)
        {
            SetMovingAnimation(false);
            return;
        }

        skillCooldownTimer -= dt;
        if (skillCooldownTimer <= 0f)
        {
            skillCooldownTimer = EliteSkillCooldown;   // mỗi tinh anh / trùm giữa trận có bộ chiêu riêng
            StartCoroutine(CastNextEliteSkill());
            return;
        }

        SetMovingAnimation(true);
        Vector2 seekDir = toPlayer.normalized;
        FaceDirection(seekDir);
        MoveAndClamp(seekDir * currentMoveSpeed, dt);
    }

    private IEnumerator CastEliteComboRoutine()
    {
        isBusyCasting = true;
        SetMovingAnimation(false);
        TriggerSkillAnimation();
        if (spriteRenderer != null && !hasCustomThemeVisual)
            spriteRenderer.color = new Color(1f, 0.78f, 1f, 1f);

        float playerSpd = GetBasePlayerSpeed();
        float bulletSpd = playerSpd * 0.95f;          // đạn chậm hơn người chơi: nhìn thấy là né được
        Color warn = new Color(1f, 0.25f, 0.85f, 1f);

        // Khóa hướng ngay khi bắt đầu gồng + hiện cảnh báo: dấu "!" + 5 tia đạn + làn lướt
        Vector2 aim = playerTransform != null ? ((Vector2)playerTransform.position - (Vector2)transform.position).normalized : Vector2.right;
        FaceDirection(aim);
        const float windupTime = 0.9f;
        Telegraph.Mark(transform, 1.6f, windupTime, new Color(1f, 0.85f, 0.2f));
        for (int i = 0; i < 5; i++)
        {
            Vector2 d = Quaternion.Euler(0, 0, -24f + 12f * i) * aim;
            Telegraph.Line(transform.position, d, 7f, 0.18f, windupTime, warn);
        }
        float dashLen = playerSpd * 1.25f * 0.7f;
        Telegraph.Line(transform.position, aim, dashLen, 1.3f, windupTime, new Color(1f, 0.2f, 0.2f, 1f));

        float windup = windupTime;
        while (windup > 0f)
        {
            if (isDead || playerTransform == null) { isBusyCasting = false; yield break; }
            windup -= Time.deltaTime;
            yield return null;
        }

        AudioManager.Instance?.PlayBossSkill();
        GameFeel.Shake(0.08f, 0.15f);
        FireFanProjectiles(aim, 5, 48f, bulletSpd, currentDamage * 0.55f, new Color(0.95f, 0.25f, 1f, 1f), 0.62f);

        isBusyCasting = false;
        isCharging = true;
        chargeDirection = aim;
        chargeSpeed = playerSpd * 1.25f;
        chargeTimeLeft = 0.70f;
        if (spriteRenderer != null && !hasCustomThemeVisual)
            spriteRenderer.color = new Color(1f, 0.18f, 0.88f, 1f);
    }

    private void UpdateBossAI(Vector2 toPlayer, float distSq, float dt)
    {
        if (TryGetComponent(out BossHellController hellCtrl))
        {
            bool casting = hellCtrl.IsExecutingMajorSkill;
            SetMovingAnimation(!casting);
            Vector2 dir = toPlayer.normalized;
            FaceDirection(dir);
            if (!casting)
                MoveAndClamp(dir * currentMoveSpeed, dt);
            return;
        }

        if (isCharging)
        {
            SetMovingAnimation(true);
            chargeTimeLeft -= dt;
            Vector2 dir = toPlayer.normalized;
            chargeDirection = Vector2.Lerp(chargeDirection, dir, dt * 0.9f).normalized;

            FaceDirection(chargeDirection);
            MoveAndClamp(chargeDirection * chargeSpeed, dt);
            SpawnDashAfterimage(new Color(1f, 0.28f, 0.08f, 0.45f), dt);

            if (chargeTimeLeft <= 0f)
            {
                isCharging = false;
                if (spriteRenderer != null) spriteRenderer.color = baseTintColor;
            }
            return;
        }

        if (isBusyCasting)
        {
            SetMovingAnimation(false);
            return;
        }

        skillCooldownTimer -= dt;
        if (skillCooldownTimer <= 0f)
        {
            bool enraged = currentHp <= currentMaxHp * 0.5f;
            skillCooldownTimer = enraged ? 1.35f : 1.75f;

            int pattern = skillRotationIndex % 3;
            skillRotationIndex++;

            if (pattern == 0)
                StartCoroutine(BossSkill_HomingCharge(enraged));
            else if (pattern == 1)
                StartCoroutine(BossSkill_MeteorRain(enraged));
            else
                StartCoroutine(BossSkill_SpiralFireballs(enraged));
            return;
        }

        SetMovingAnimation(true);
        Vector2 seekDir = toPlayer.normalized;
        FaceDirection(seekDir);
        MoveAndClamp(seekDir * currentMoveSpeed, dt);
    }

    private void SpawnDashAfterimage(Color ghostColor, float dt)
    {
        afterimageTimer -= dt;
        if (afterimageTimer > 0f || spriteRenderer == null || spriteRenderer.sprite == null) return;
        afterimageTimer = 0.055f;

        GameObject ghost = new GameObject("Boss_DashAfterimage");
        ghost.transform.position = transform.position;
        ghost.transform.localScale = transform.localScale;

        SpriteRenderer sr = ghost.AddComponent<SpriteRenderer>();
        sr.sprite = spriteRenderer.sprite;
        sr.flipX = spriteRenderer.flipX;
        sr.color = ghostColor;
        sr.sortingOrder = spriteRenderer.sortingOrder - 1;

        ghost.AddComponent<FadeAndDestroyVisual>().Init(0.24f);
    }

    private IEnumerator BossSkill_HomingCharge(bool enraged)
    {
        isBusyCasting = true;
        SetMovingAnimation(false);
        TriggerSkillAnimation();
        if (spriteRenderer != null && !hasCustomThemeVisual)
            spriteRenderer.color = new Color(1f, 0.85f, 0.2f, 1f);

        float playerSpd = GetPlayerReferenceSpeed();
        float bulletSpd = playerSpd * 2.15f;

        float windup = 0.42f;
        while (windup > 0f)
        {
            if (isDead || playerTransform == null) yield break;
            windup -= Time.deltaTime;
            FaceDirection(GetPredictedDirection(bulletSpd));
            yield return null;
        }

        AudioManager.Instance?.PlayBossSkill();
        Vector2 predictedDir = GetPredictedDirection(bulletSpd);
        FireFanProjectiles(predictedDir, enraged ? 9 : 7, 72f, bulletSpd, currentDamage * 0.78f, new Color(1f, 0.38f, 0.08f, 1f), 0.84f);

        isBusyCasting = false;
        isCharging = true;
        chargeDirection = predictedDir;
        chargeSpeed = playerSpd * (enraged ? 2.25f : 2.0f);
        chargeTimeLeft = 0.95f;
        if (spriteRenderer != null && !hasCustomThemeVisual)
            spriteRenderer.color = new Color(1f, 0.1f, 0.1f, 1f);
    }

    private IEnumerator BossSkill_MeteorRain(bool enraged)
    {
        isBusyCasting = true;
        SetMovingAnimation(false);
        TriggerSkillAnimation();
        if (spriteRenderer != null && !hasCustomThemeVisual)
            spriteRenderer.color = new Color(1f, 0.55f, 0.15f, 1f);
        AudioManager.Instance?.PlayBossSkill();

        int meteorCount = enraged ? 12 : 8;
        float blastRadius = enraged ? 2.8f : 2.35f;

        for (int i = 0; i < meteorCount; i++)
        {
            if (isDead || playerTransform == null) yield break;

            Vector2 targetPos = (i % 3 == 0)
                ? (Vector2)playerTransform.position + EnemySwarmManager.PlayerVelocity * 0.42f
                : (Vector2)playerTransform.position + Random.insideUnitCircle * 7.2f;

            targetPos = ClampPosToMap(targetPos);
            RunDetached(SpawnSingleMeteorStrike(targetPos, blastRadius, currentDamage * 1.05f, 0.82f));
            yield return new WaitForSeconds(0.09f);
        }

        yield return new WaitForSeconds(0.15f);
        isBusyCasting = false;
        if (spriteRenderer != null) spriteRenderer.color = baseTintColor;
    }

    private IEnumerator SpawnSingleMeteorStrike(Vector2 strikePos, float radius, float dmg, float teleDuration)
    {
        GameObject warnRoot = new GameObject("Meteor_Telegraph");
        warnRoot.transform.position = strikePos;

        GameObject fillObj = new GameObject("DangerFill");
        fillObj.transform.SetParent(warnRoot.transform, false);
        fillObj.transform.localScale = Vector3.one * (radius * 2f);
        SpriteRenderer fillSr = fillObj.AddComponent<SpriteRenderer>();
        fillSr.sprite = GetGlowOrbSprite();
        fillSr.sortingOrder = 4;

        GameObject outerRingObj = new GameObject("OuterBorderRing");
        outerRingObj.transform.SetParent(warnRoot.transform, false);
        outerRingObj.transform.localScale = Vector3.one * (radius * 2f);
        SpriteRenderer outerSr = outerRingObj.AddComponent<SpriteRenderer>();
        outerSr.sprite = GetRingSprite();
        outerSr.color = new Color(1f, 0.35f, 0.08f, 0.92f);
        outerSr.sortingOrder = 5;

        GameObject shrinkRingObj = new GameObject("CountdownRing");
        shrinkRingObj.transform.SetParent(warnRoot.transform, false);
        SpriteRenderer shrinkSr = shrinkRingObj.AddComponent<SpriteRenderer>();
        shrinkSr.sprite = GetRingSprite();
        shrinkSr.color = new Color(1f, 0.88f, 0.25f, 0.95f);
        shrinkSr.sortingOrder = 6;

        float t = 0f;
        while (t < teleDuration)
        {
            if (warnRoot == null) yield break;   // scene đã đổi / bị dọn
            t += Time.deltaTime;
            float ratio = Mathf.Clamp01(t / teleDuration);
            float pulse = Mathf.PingPong(t * 10f, 1f);

            fillSr.color = new Color(1f, 0.16f, 0.06f, 0.16f + ratio * 0.26f + pulse * 0.10f);
            float shrinkScale = Mathf.Lerp(radius * 2f, 0.15f, ratio);
            shrinkRingObj.transform.localScale = Vector3.one * shrinkScale;
            yield return null;
        }

        if (warnRoot == null) yield break;
        SpawnShockwaveRing(strikePos, radius, new Color(1f, 0.65f, 0.15f, 0.95f));
        CombatVFX.Instance?.PlayDeathBurst(strikePos, new Color(1f, 0.42f, 0.08f, 1f));

        if (playerTransform != null && PlayerHealth.Instance != null)
        {
            if (Vector2.Distance(playerTransform.position, strikePos) <= radius * 0.92f)
            {
                PlayerHealth.Instance.TakeDamage(dmg);
                TopDownPlayerBridge.NotifyPlayerHit(transform);
            }
        }

        Destroy(warnRoot);
    }

    private void SpawnShockwaveRing(Vector2 pos, float targetRadius, Color col)
    {
        GameObject waveObj = new GameObject("Meteor_Shockwave");
        waveObj.transform.position = pos;
        waveObj.transform.localScale = Vector3.one * 0.35f;

        SpriteRenderer sr = waveObj.AddComponent<SpriteRenderer>();
        sr.sprite = GetRingSprite();
        sr.color = col;
        sr.sortingOrder = 17;

        waveObj.AddComponent<ExpandAndFadeRing>().Init(targetRadius * 2.3f, 0.28f);
    }

    private IEnumerator BossSkill_SpiralFireballs(bool enraged)
    {
        isBusyCasting = true;
        SetMovingAnimation(false);
        TriggerSkillAnimation();
        if (spriteRenderer != null && !hasCustomThemeVisual)
            spriteRenderer.color = new Color(1f, 0.65f, 0.15f, 1f);
        AudioManager.Instance?.PlayBossSkill();

        float bulletSpd = GetPlayerReferenceSpeed() * 1.95f;
        int waves = enraged ? 4 : 3;
        int bulletsPerWave = enraged ? 16 : 12;

        for (int w = 0; w < waves; w++)
        {
            if (isDead || playerTransform == null) yield break;

            float baseAngle = Vector2.SignedAngle(Vector2.right, (Vector2)playerTransform.position - (Vector2)transform.position) + (w * 15f);
            for (int b = 0; b < bulletsPerWave; b++)
            {
                float angle = baseAngle + b * (360f / bulletsPerWave);
                Vector2 dir = Quaternion.Euler(0, 0, angle) * Vector2.right;
                SpawnBossProjectile(transform.position, dir, bulletSpd, currentDamage * 0.75f, new Color(1f, 0.32f, 0.06f, 1f), 0.78f);
            }
            yield return new WaitForSeconds(0.24f);
        }

        isBusyCasting = false;
        if (spriteRenderer != null) spriteRenderer.color = baseTintColor;
    }

    private void FireFanProjectiles(Vector2 centerDir, int count, float spreadAngle, float speed, float dmg, Color col, float size)
    {
        if (count <= 1)
        {
            SpawnBossProjectile(transform.position, centerDir, speed, dmg, col, size);
            return;
        }

        float startAngle = -spreadAngle * 0.5f;
        float step = spreadAngle / (count - 1);
        for (int i = 0; i < count; i++)
        {
            Vector2 dir = Quaternion.Euler(0, 0, startAngle + step * i) * centerDir;
            SpawnBossProjectile(transform.position, dir, speed, dmg, col, size);
        }
    }

    private void SpawnBossProjectile(Vector3 origin, Vector2 dir, float speed, float dmg, Color col, float size)
    {
        GameObject proj = new GameObject("Boss_EnergyOrb");
        proj.transform.position = origin;
        proj.transform.localScale = Vector3.one * size;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        proj.transform.rotation = Quaternion.Euler(0f, 0f, angle);

        SpriteRenderer outerSr = proj.AddComponent<SpriteRenderer>();
        outerSr.sprite = GetGlowOrbSprite();
        outerSr.color = col;
        outerSr.sortingOrder = 16;

        GameObject coreObj = new GameObject("Core");
        coreObj.transform.SetParent(proj.transform, false);
        coreObj.transform.localScale = Vector3.one * 0.52f;
        SpriteRenderer coreSr = coreObj.AddComponent<SpriteRenderer>();
        coreSr.sprite = GetGlowOrbSprite();
        coreSr.color = new Color(1f, 0.96f, 0.78f, 1f);
        coreSr.sortingOrder = 17;

        GameObject tailObj = new GameObject("Tail");
        tailObj.transform.SetParent(proj.transform, false);
        tailObj.transform.localPosition = new Vector3(-0.55f, 0f, 0f);
        tailObj.transform.localScale = new Vector3(1.55f, 0.45f, 1f);
        SpriteRenderer tailSr = tailObj.AddComponent<SpriteRenderer>();
        tailSr.sprite = GetGlowOrbSprite();
        tailSr.color = new Color(col.r, col.g, col.b, 0.58f);
        tailSr.sortingOrder = 15;

        BossFireballProjectile logic = proj.AddComponent<BossFireballProjectile>();
        logic.Init(dir.normalized, speed, dmg, playerTransform, col);
    }

    private Vector2 GetPredictedDirection(float projectileSpeed)
    {
        if (playerTransform == null) return Vector2.down;
        Vector2 toPlayer = (Vector2)playerTransform.position - (Vector2)transform.position;
        float travelTime = Mathf.Clamp(toPlayer.magnitude / Mathf.Max(1f, projectileSpeed), 0.08f, 0.7f);
        Vector2 predictedPos = (Vector2)playerTransform.position + EnemySwarmManager.PlayerVelocity * (travelTime * 0.65f);
        return (predictedPos - (Vector2)transform.position).normalized;
    }

    private static Sprite GetGlowOrbSprite()
    {
        if (cachedGlowOrbSprite != null) return cachedGlowOrbSprite;
        Sprite ph = Resources.Load<Sprite>("Placeholders/ph_circle");
        if (ph != null) { cachedGlowOrbSprite = ph; return ph; }
        int res = 48;
        Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        Color[] cols = new Color[res * res];
        Vector2 c = new Vector2(res * 0.5f, res * 0.5f);
        float maxR = res * 0.48f;
        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), c);
                float norm = Mathf.Clamp01(1f - (d / maxR));
                float alpha = Mathf.Pow(norm, 1.45f);
                cols[y * res + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        tex.SetPixels(cols);
        tex.Apply();
        cachedGlowOrbSprite = Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f), res);
        return cachedGlowOrbSprite;
    }

    private static Sprite GetRingSprite()
    {
        if (cachedRingSprite != null) return cachedRingSprite;
        Sprite phRing = Resources.Load<Sprite>("Placeholders/ph_ring");
        if (phRing != null) { cachedRingSprite = phRing; return phRing; }
        int res = 64;
        Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        Color[] cols = new Color[res * res];
        Vector2 c = new Vector2(res * 0.5f, res * 0.5f);
        float outerR = res * 0.47f;
        float innerR = res * 0.40f;
        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), c);
                if (d <= outerR && d >= innerR)
                {
                    float edge = 1f - Mathf.Abs(d - (outerR + innerR) * 0.5f) / ((outerR - innerR) * 0.5f);
                    cols[y * res + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(edge * 1.4f));
                }
                else
                {
                    cols[y * res + x] = Color.clear;
                }
            }
        }
        tex.SetPixels(cols);
        tex.Apply();
        cachedRingSprite = Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f), res);
        return cachedRingSprite;
    }

    private static Sprite GetWhitePixelSprite()
    {
        if (cachedWhitePixelSprite != null) return cachedWhitePixelSprite;
        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        tex.Apply();
        cachedWhitePixelSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
        return cachedWhitePixelSprite;
    }

    private void FaceDirection(Vector2 dir)
    {
        if (spriteRenderer != null && Mathf.Abs(dir.x) > 0.05f)
            spriteRenderer.flipX = dir.x < 0f;
    }

    // ═════════ QUÁI ĐẶC BIỆT CÓ CHIÊU (Cóc Phun Độc / Bom Chạy / Lợn Rừng Húc) ═════════
    private float statusFxTimer;
    private int specialState;          // 0 bình thường, 1 gồng/châm ngòi, 2 lao, 3 nghỉ
    private float specialTimer;
    private float specialStateTime;
    private Vector2 specialDir;

    private float MarkHeight => spriteRenderer != null ? spriteRenderer.bounds.max.y - transform.position.y + 0.12f : 1f;

    /// <summary>Trả về true nếu đã tự xử lý di chuyển frame này.</summary>
    private bool TickSpecialKind(Vector2 toPlayer, float distSq, float dt)
    {
        float dist = Mathf.Sqrt(Mathf.Max(0.0001f, distSq));
        Vector2 dir = toPlayer / dist;
        float spd = currentMoveSpeed * StatusSpeedMultiplier;

        switch (Kind)
        {
            case EnemyKind.Spitter:
                if (specialState == 1)
                {
                    specialStateTime -= dt;
                    SetMovingAnimation(false);
                    if (specialStateTime <= 0f)
                    {
                        specialState = 0;
                        specialTimer = Random.Range(3.5f, 5f);
                        Color g = new Color(0.6f, 1f, 0.25f, 1f);
                        SpawnBossProjectile(transform.position, specialDir, GetBasePlayerSpeed() * 0.5f, Mathf.Max(4f, currentDamage * 0.9f), g, 0.5f);
                        CombatVFX.Instance?.Emit(transform.position, specialDir * 2.5f, 0.25f, 3, g, 4f);
                    }
                    return true;
                }
                specialTimer -= dt;
                if (specialTimer <= 0f && dist < 9f)
                {
                    specialState = 1;
                    specialStateTime = 0.8f;
                    specialDir = dir;
                    if (spriteRenderer != null) spriteRenderer.flipX = dir.x < 0f;
                    Telegraph.Mark(transform, MarkHeight, 0.8f, new Color(0.7f, 1f, 0.3f));
                    Telegraph.Line(transform.position, dir, 8f, 0.32f, 0.8f, new Color(0.55f, 1f, 0.2f));
                    PixelEnemyArt.PlayCast(this);
                    return true;
                }
                // giữ khoảng cách 4–6.5 đơn vị, lượn ngang khi ở vừa tầm
                Vector2 mv;
                if (dist > 6.5f) mv = dir;
                else if (dist < 4f) mv = -dir * 0.7f;
                else mv = new Vector2(-dir.y, dir.x) * (approachAngleOffset >= 0f ? 0.5f : -0.5f);
                SetMovingAnimation(true);
                if (spriteRenderer != null) spriteRenderer.flipX = dir.x < 0f;
                MoveAndClamp(mv * spd, dt);
                return true;

            case EnemyKind.Bomber:
                if (specialState == 1)
                {
                    specialStateTime -= dt;
                    SetMovingAnimation(false);
                    if (spriteRenderer != null)
                    {
                        bool on = Mathf.Repeat(specialStateTime * (6f + (1f - specialStateTime) * 14f), 1f) > 0.5f;
                        spriteRenderer.color = on ? new Color(1f, 0.35f, 0.25f, 1f) : Color.white;
                    }
                    if (Random.value < 0.35f)
                        CombatVFX.Instance?.Emit(transform.position + new Vector3(0.25f, MarkHeight - 0.1f, 0f), new Vector2(Random.Range(-1f, 1f), Random.Range(1f, 2.5f)), 0.25f, 1, new Color(1f, 0.8f, 0.2f), 2f);
                    if (specialStateTime <= 0f) BomberExplode();
                    return true;
                }
                if (dist < 1.7f)
                {
                    specialState = 1;
                    specialStateTime = 1.0f;
                    Telegraph.Circle(transform.position, 1.9f, 1.0f, new Color(1f, 0.45f, 0.1f));
                    Telegraph.Mark(transform, MarkHeight, 1.0f, new Color(1f, 0.6f, 0.2f));
                    return true;
                }
                return false;

            case EnemyKind.Charger:
                if (specialState == 1)
                {
                    specialStateTime -= dt;
                    SetMovingAnimation(false);
                    // cào đất: bụi bay sau chân
                    if (Random.value < 0.3f) CombatVFX.Instance?.Dust(transform.position + new Vector3(0f, -0.3f, 0f), specialDir.x >= 0f ? 1f : -1f);
                    if (specialStateTime <= 0f) { specialState = 2; specialStateTime = 0.65f; isCharging = true; }
                    return true;
                }
                if (specialState == 2)
                {
                    specialStateTime -= dt;
                    SetMovingAnimation(true);
                    MoveAndClamp(specialDir * GetBasePlayerSpeed() * 1.15f, dt);
                    SpawnDashAfterimage(new Color(1f, 0.55f, 0.3f, 0.4f), dt);
                    if (specialStateTime <= 0f) { specialState = 3; specialStateTime = 0.7f; isCharging = false; }
                    return true;
                }
                if (specialState == 3)
                {
                    specialStateTime -= dt;
                    SetMovingAnimation(false);
                    if (specialStateTime <= 0f) { specialState = 0; specialTimer = Random.Range(3.5f, 5.5f); }
                    return true;
                }
                specialTimer -= dt;
                if (specialTimer <= 0f && dist < 6.5f)
                {
                    specialState = 1;
                    specialStateTime = 0.9f;
                    specialDir = dir;
                    if (spriteRenderer != null) spriteRenderer.flipX = dir.x < 0f;
                    float len = GetBasePlayerSpeed() * 1.15f * 0.65f;
                    Telegraph.Line(transform.position, dir, len, 0.95f, 0.9f, new Color(1f, 0.2f, 0.15f));
                    Telegraph.Mark(transform, MarkHeight, 0.9f, new Color(1f, 0.85f, 0.2f));
                    return true;
                }
                return false;
        }
        return false;
    }

    private void BomberExplode()
    {
        if (isDead) return;
        Vector3 pos = transform.position;
        Color orange = new Color(1f, 0.55f, 0.15f);
        CombatVFX.Instance?.PlayBigBurst(pos, orange, 1.9f);
        CombatVFX.Instance?.PlayDeathBurst(pos, new Color(0.3f, 0.3f, 0.35f), 2f);
        GameFeel.Shake(0.12f, 0.2f);
        AudioManager.Instance?.PlayBossSkill();
        if (playerTransform != null && Vector2.Distance(playerTransform.position, pos) <= 1.9f && PlayerHealth.Instance != null)
        {
            PlayerHealth.Instance.TakeDamage(Mathf.Max(6f, currentDamage * 2.2f));
            TopDownPlayerBridge.NotifyPlayerHit(transform);
        }
        if (spriteRenderer != null) spriteRenderer.color = baseTintColor;
        isDead = true;
        Die();
    }

    private void MoveAndClamp(Vector2 movement, float dt)
    {
        Vector3 nextPos = transform.position + (Vector3)(movement * dt);
        transform.position = ClampPosToMap(nextPos);
    }

    // ═════════ TRẠNG THÁI (dùng bởi SpecialWeaponManager) ═════════
    public bool IsChilled => Time.time < chillUntil;
    public bool IsBurning => Time.time < burnUntil;
    public bool IsShocked => Time.time < shockUntil;
    public bool IsPoisoned => Time.time < poisonUntil;
    public bool IsBleeding => Time.time < bleedUntil;

    /// <summary>Hệ số tốc độ do bị làm chậm (chỉ áp dụng cho quái thường).</summary>
    public float StatusSpeedMultiplier => IsChilled ? 1f - chillSlow : 1f;

    public void ApplyChill(float slow, float duration)
    {
        if (isDead) return;
        chillSlow = Mathf.Clamp(slow, 0f, 0.8f);
        chillUntil = Mathf.Max(chillUntil, Time.time + duration);
    }

    public void ApplyBurn(float dps, float duration)
    {
        if (isDead) return;
        burnDps = Mathf.Max(IsBurning ? burnDps : 0f, dps);
        burnUntil = Mathf.Max(burnUntil, Time.time + duration);
    }

    /// <summary>Độc: cộng dồn tới maxStacks lớp, mỗi lớp gây dpsPerStack ST/giây.</summary>
    public void ApplyPoison(float dpsPerStack, float duration, int maxStacks)
    {
        if (isDead) return;
        poisonStacks = IsPoisoned ? Mathf.Min(maxStacks, poisonStacks + 1) : 1;
        poisonDps = Mathf.Max(poisonDps * (IsPoisoned ? 1f : 0f), dpsPerStack);
        poisonUntil = Mathf.Max(poisonUntil, Time.time + duration);
    }

    /// <summary>Chảy máu: gây dps ST/giây trong duration giây (làm mới nếu mạnh hơn).</summary>
    public void ApplyBleed(float dps, float duration)
    {
        if (isDead) return;
        bleedDps = Mathf.Max(IsBleeding ? bleedDps : 0f, dps);
        bleedUntil = Mathf.Max(bleedUntil, Time.time + duration);
    }

    public void ApplyShock(float duration)
    {
        if (isDead) return;
        shockUntil = Mathf.Max(shockUntil, Time.time + duration);
    }

    public void ClearChill() { chillUntil = 0f; }
    public void ClearBurn() { burnUntil = 0f; }
    public void ClearShock() { shockUntil = 0f; }
    public void ClearPoison() { poisonUntil = 0f; poisonStacks = 0; }

    // ── Đọc trạng thái cho hệ Phản Ứng Nguyên Tố (ElementalReactions) ──
    public float ChillRemaining => Mathf.Max(0f, chillUntil - Time.time);
    public float BurnRemaining => Mathf.Max(0f, burnUntil - Time.time);
    public float ShockRemaining => Mathf.Max(0f, shockUntil - Time.time);
    public float PoisonRemaining => Mathf.Max(0f, poisonUntil - Time.time);
    /// <summary>Tổng sát thương Cháy còn lại nếu để cháy hết thời gian.</summary>
    public float BurnDamageRemaining => IsBurning ? burnDps * BurnRemaining : 0f;
    public float PoisonDamageRemaining => IsPoisoned ? poisonDps * poisonStacks * PoisonRemaining : 0f;
    public SpriteRenderer MainRenderer => spriteRenderer;
    public bool ReactionLocked => Time.time < reactionLockUntil;
    private float radiatedCdUntil;
    public bool RadiatedReady => Time.time >= radiatedCdUntil;
    public void MarkRadiated(float cooldown) { radiatedCdUntil = Time.time + cooldown; }
    public void LockReactions(float seconds) { reactionLockUntil = Mathf.Max(reactionLockUntil, Time.time + seconds); }

    /// <summary>Độc Hóa: mọi sát thương theo thời gian (cháy, độc, chảy máu) nhân 'mult' trong 'duration' giây.</summary>
    public void ApplyDotBoost(float mult, float duration)
    {
        if (isDead) return;
        dotBoostMult = mult;
        dotBoostUntil = Mathf.Max(dotBoostUntil, Time.time + duration);
    }
    public bool IsDotBoosted => Time.time < dotBoostUntil;
    private float DotMult => Time.time < dotBoostUntil ? dotBoostMult : 1f;

    private void ClearAllStatuses()
    {
        chillUntil = 0f; burnUntil = 0f; shockUntil = 0f;
        poisonUntil = 0f; bleedUntil = 0f; poisonStacks = 0; poisonTick = 0f; bleedTick = 0f;
        dotBoostUntil = 0f; reactionLockUntil = 0f; radiatedCdUntil = 0f;
        burnTick = 0f; statusTinted = false;
    }

    private void TickStatuses(float dt)
    {
        bool chilled = IsChilled, burning = IsBurning, shocked = IsShocked;
        bool poisoned = IsPoisoned, bleeding = IsBleeding;

        // Hiệu ứng nhìn thấy được cho trạng thái: lửa bốc lên, bông tuyết, bong bóng độc, tia điện, giọt máu
        if ((chilled || burning || shocked || poisoned || bleeding) && CombatVFX.Instance != null)
        {
            statusFxTimer -= dt;
            if (statusFxTimer <= 0f)
            {
                statusFxTimer = ActiveCount > 120 ? 0.45f : 0.22f;
                float hh = spriteRenderer != null ? spriteRenderer.bounds.extents.y : 0.4f;
                float ww = spriteRenderer != null ? spriteRenderer.bounds.extents.x * 0.7f : 0.3f;
                Vector3 p0 = transform.position + new Vector3(Random.Range(-ww, ww), Random.Range(-hh * 0.4f, hh * 0.6f), 0f);
                if (burning)
                    CombatVFX.Instance.Emit(p0, new Vector2(Random.Range(-0.2f, 0.2f), 1.6f), 0.4f, 2, Random.value < 0.5f ? new Color(1f, 0.55f, 0.1f) : new Color(1f, 0.9f, 0.3f), 1f, new Vector2(0f, 1.5f), 21);
                if (chilled)
                    CombatVFX.Instance.Emit(p0, new Vector2(Random.Range(-0.3f, 0.3f), -0.6f), 0.5f, 2, new Color(0.75f, 0.95f, 1f), 1f, default, 21);
                if (poisoned)
                    CombatVFX.Instance.Emit(p0, new Vector2(0f, 0.9f), 0.5f, 2, new Color(0.55f, 1f, 0.3f, 0.9f), 1f, default, 21, true);
                if (shocked)
                    CombatVFX.Instance.Emit(p0, Random.insideUnitCircle * 3f, 0.12f, 2, new Color(1f, 1f, 0.55f), 6f, default, 21);
                if (bleeding)
                    CombatVFX.Instance.Emit(p0, new Vector2(Random.Range(-0.5f, 0.5f), 0.4f), 0.4f, 1, new Color(0.85f, 0.1f, 0.15f), 1f, new Vector2(0f, -6f), 21);
            }
        }

        if (poisoned)
        {
            poisonTick -= dt;
            if (poisonTick <= 0f)
            {
                poisonTick = 0.5f;
                TakeDamage(poisonDps * poisonStacks * 0.5f * DotMult);
                if (isDead) return;
            }
        }
        if (bleeding)
        {
            bleedTick -= dt;
            if (bleedTick <= 0f)
            {
                bleedTick = 0.5f;
                TakeDamage(bleedDps * 0.5f * DotMult);
                if (isDead) return;
            }
        }

        if (burning)
        {
            burnTick -= dt;
            if (burnTick <= 0f)
            {
                burnTick = 0.5f;
                TakeDamage(burnDps * 0.5f * DotMult);
                if (isDead) return;
            }
        }

        if ((chilled || burning || shocked || poisoned || bleeding) && spriteRenderer != null && !isCharging && !isBusyCasting)
        {
            Color tint = burning ? new Color(1f, 0.45f, 0.2f, 1f)
                       : shocked ? new Color(0.75f, 0.55f, 1f, 1f)
                       : poisoned ? new Color(0.5f, 1f, 0.45f, 1f)
                       : bleeding ? new Color(0.95f, 0.25f, 0.3f, 1f)
                       : new Color(0.55f, 0.85f, 1f, 1f);
            spriteRenderer.color = Color.Lerp(baseTintColor, tint, 0.55f);
            statusTinted = true;
        }
        else if (statusTinted)
        {
            statusTinted = false;
            if (spriteRenderer != null && !isCharging && !isBusyCasting)
                spriteRenderer.color = baseTintColor;
        }
    }

    /// <summary>Đẩy nhẹ quái để không chồng lên nhau (do EnemySwarmManager gọi).</summary>
    public void ApplySeparationOffset(Vector2 delta)
    {
        if (isDead) return;
        Vector3 pos = transform.position;
        transform.position = ClampPosToMap(new Vector3(pos.x + delta.x, pos.y + delta.y, 0f));
    }

    public Vector3 ClampPosToMap(Vector3 pos)
    {
        if (!hasMapBounds) return pos;
        float halfSize = (spriteRenderer != null) ? Mathf.Min(spriteRenderer.bounds.extents.x, 2.2f) : enemyBorderPadding;
        pos.x = Mathf.Clamp(pos.x, minMapBounds.x + halfSize, maxMapBounds.x - halfSize);
        pos.y = Mathf.Clamp(pos.y, minMapBounds.y + halfSize, maxMapBounds.y - halfSize);
        return pos;
    }

    private static void RefreshVfxBudgets()
    {
        int frame = Time.frameCount;
        if (frame != lastBudgetFrame)
        {
            lastBudgetFrame = frame;
            deathBurstBudget = Mathf.Min(28f, deathBurstBudget + Time.unscaledDeltaTime * 30f);
        }
    }

    private void FlushAccumulatedDamagePopup(bool isKillingBlow)
    {
        if (accumulatedPopupDamage <= 0f) return;

        bool canShow = isKillingBlow
            || ((isEliteEnemy || isBossEnemy) && Time.unscaledTime - lastBossPopupTime >= 0.08f)
            || (!isEliteEnemy && !isBossEnemy && Time.unscaledTime - lastHitPopupTime >= 0.04f);

        if (canShow)
        {
            if (isEliteEnemy || isBossEnemy) lastBossPopupTime = Time.unscaledTime;
            else lastHitPopupTime = Time.unscaledTime;

            bool isBigHit = accumulatedPopupCrit || accumulatedPopupDamage >= 120f || isEliteEnemy || isBossEnemy;
            EpicDamagePopup.Spawn(transform.position, accumulatedPopupDamage, isBigHit, isBossEnemy, isKillingBlow);
        }

        accumulatedPopupDamage = 0f;
        accumulatedPopupCrit = false;
    }

    private const float HitFlashTime = 0.09f;
    private static readonly Color HitFlashColor = new Color(1f, 0.55f, 0.55f, 1f);
    private float hitFlashTimer;
    private bool hitPunching;
    private Vector3 hitPunchBaseScale;

    private void StartHitFeedback(float amount)
    {
        hitFlashTimer = HitFlashTime;
        if (!hitPunching) { hitPunchBaseScale = transform.localScale; hitPunching = true; }
        if (spriteRenderer != null && !isCharging && !isBusyCasting)
            spriteRenderer.color = HitFlashColor;
        if (!IsEliteOrBoss && recoilTimeLeft <= 0f && playerTransform != null && amount >= 1f)
            LaunchAwayFrom(playerTransform.position, 0.22f, 0.08f);
        if (Random.value < 0.35f)
            CombatVFX.Instance?.PlayHitSpark(transform.position, new Color(1f, 0.85f, 0.35f));
    }

    private void TickHitFeedback(float dt)
    {
        if (!hitPunching) return;
        hitFlashTimer -= dt;
        float k = Mathf.Clamp01(hitFlashTimer / HitFlashTime);
        // nảy: phình ngang, dẹt dọc (squash) rồi trở về
        transform.localScale = new Vector3(hitPunchBaseScale.x * (1f + 0.16f * k), hitPunchBaseScale.y * (1f - 0.10f * k), hitPunchBaseScale.z);
        if (hitFlashTimer <= 0f)
        {
            hitPunching = false;
            transform.localScale = hitPunchBaseScale;
            if (spriteRenderer != null && !isCharging && !isBusyCasting)
                spriteRenderer.color = baseTintColor;
        }
    }

    public void TakeDamage(float amount)
    {
        if (isDead) return;

        if (IsShocked) amount *= 1f + (PlayerStats.Instance != null ? PlayerStats.Instance.shockBonus : 0.2f); // Nhiễm điện: nhận thêm sát thương

        if (isBossEnemy && ActiveEliteCount > 0)
            amount *= 0.65f;

        RunStats.Damage += Mathf.Max(0f, Mathf.Min(amount, currentHp));
        currentHp -= amount;
        bool isKillingBlow = currentHp <= 0f;
        UpdateHealthBarVisuals();

        // Phản hồi khi trúng đòn (kiểu Vampire Survivors): chớp đỏ-trắng, nảy nhẹ, bị đẩy lùi một chút
        if (!isKillingBlow) StartHitFeedback(amount);

        // Gom sát thương chùm tia trúng trong 0.10s thành 1 con số tổng duy nhất
        accumulatedPopupDamage += amount;
        if (amount >= 45f) accumulatedPopupCrit = true;
        if (popupFlushTimer <= 0f)
            popupFlushTimer = PopupBatchWindow;

        AudioManager.Instance?.PlayHitEnemy();

        if (isKillingBlow)
        {
            isDead = true;
            FlushAccumulatedDamagePopup(isKillingBlow: true);
            Die();
        }
    }

    private static int GetActiveHealthOrbCount()
    {
        if (Time.unscaledTime - lastOrbCountCheckTime < 0.25f)
            return cachedActiveHealthOrbs;

        lastOrbCountCheckTime = Time.unscaledTime;
        cachedActiveHealthOrbs = HealthPickup.Active.Count;   // trước đây quét mọi SpriteRenderer trong scene mỗi 0.25 giây
        return cachedActiveHealthOrbs;
    }

    /// <summary>Màu hạt nổ theo loại quái / map (dơi tím ở Hầm Ngục, dung nham cam ở Hang Dung Nham...).</summary>
    private static Color DeathColorFor(string kindId)
    {
        string k = (kindId ?? "").ToLowerInvariant();
        if (k.Contains("tank")) return new Color(0.45f, 0.6f, 1f);
        if (k.Contains("speed")) return new Color(1f, 0.9f, 0.3f);
        if (k.Contains("float")) return new Color(0.5f, 1f, 1f);
        if (k.Contains("spitter")) return new Color(0.55f, 1f, 0.3f);
        if (k.Contains("bomber")) return new Color(1f, 0.6f, 0.2f);
        if (k.Contains("charger")) return new Color(0.85f, 0.5f, 0.3f);
        if (PlayerProgressStore.SelectedMapIndex == 1) return new Color(1f, 0.45f, 0.12f);
        return new Color(0.72f, 0.45f, 1f);
    }

    private void Die()
    {
        GameLibrary.RecordEnemyKill(KindId);
        RunStats.Kills++;
        if (IsMidBoss) RunStats.MidBossKills++;
        else if (isEliteEnemy) RunStats.EliteKills++;
        SignatureUpgrades.OnEnemyKilled(this, transform.position, IsBurning, IsPoisoned, IsBleeding);
        StopAllCoroutines();
        HideHealthBars();
        EnemySwarmManager.Unregister(this);

        WeaponManager.Instance?.NotifyEnemyKilled();

        RefreshVfxBudgets();
        if (deathBurstBudget >= 1f || isEliteEnemy || isBossEnemy)
        {
            deathBurstBudget -= 1f;
            AudioManager.Instance?.PlayEnemyDie(isEliteEnemy || isBossEnemy);

            Color burstColor = isBossEnemy
                ? new Color(1f, 0.85f, 0.1f)
                : (isEliteEnemy ? new Color(0.8f, 0.2f, 1f) : DeathColorFor(KindId));

            CombatVFX.Instance?.PlayDeathBurst(transform.position, burstColor, isBossEnemy ? 3f : (isEliteEnemy ? 2f : 1f));
            if (isEliteEnemy || isBossEnemy) GameFeel.OnBigKill(transform.position, burstColor, isBossEnemy);
        }

        int gemCount = isBossEnemy ? 20 : (isEliteEnemy ? 5 : (ActiveCount > 150 ? (Random.value < 0.55f ? 1 : 0) : 1));
        for (int i = 0; i < gemCount; i++)
        {
            Vector2 scatter = Random.insideUnitCircle * (isBossEnemy ? 1.8f : 0.45f);
            ObjectPooler.Instance.GetFromPool("EXP_Gem", transform.position + (Vector3)scatter, Quaternion.identity);
        }

        // Tỷ lệ rớt 5% từ quái thường (100% từ Elite/Boss), tối đa 50 cục máu cùng lúc trên sân
        // Bình máu hiếm như Vampire Survivors: ~1.5% mỗi con, tối đa 10 bình nằm trên đất
        if (GetActiveHealthOrbCount() < Mathf.Min(maxActiveHealthOrbs, 10) && (isEliteEnemy || isBossEnemy || Random.value < Mathf.Min(healthOrbDropChance, 0.015f)))
        {
            ObjectPooler.Instance.GetFromPool("Health_Orb", transform.position, Quaternion.identity);
            cachedActiveHealthOrbs++;
        }

        if ((isEliteEnemy || isBossEnemy) && WaveDirector.Instance != null)
        {
            WaveDirector.Instance.DropChestAt(transform.position);
        }

        if (isBossEnemy)
        {
            isBossEnemy = false;
            PlayerProgressStore.RecordBossDefeated();
            AudioManager.Instance?.SetBossMusicIntensify(false);

            // Ngắt mọi đòn đánh Boss & tắt collider để người chơi đi lại tự do nhặt đồ
            if (TryGetComponent(out BossHellController hellAI))
                hellAI.StopBossImmediately();
            if (cachedCollider != null)
                cachedCollider.enabled = false;

            // Chạy animation Hàng 4 (Boss hóa thành đống củi / vũng độc / đống đá / đống tro / lưỡi hái)
            StartCoroutine(BossDeathRemainsAndLingerRoutine());
            return;
        }

        gameObject.SetActive(false);
    }
    private void TriggerVictoryMusicContinuous()
    {
        if (AudioManager.Instance == null) return;

        // Gọi PlayVictoryMusic() nếu AudioManager có sẵn hàm này
        var method = typeof(AudioManager).GetMethod("PlayVictoryMusic",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        if (method != null)
        {
            method.Invoke(AudioManager.Instance, null);
        }
        else
        {
            AudioManager.Instance.PlayLevelUp();
        }

        // Bật chế độ loop trên AudioSource nhạc nền để nhạc Victory phát liên tục tới khi về Menu
        foreach (AudioSource src in AudioManager.Instance.GetComponentsInChildren<AudioSource>(true))
        {
            if (src != null && src.isPlaying && src.clip != null && src.clip.length > 3f)
            {
                src.loop = true;
            }
        }
    }
    private IEnumerator BossDeathRemainsAndLingerRoutine()
    {
        AudioManager.Instance?.PlayVictory();
        // 1. Phát animation chết (hàng 4 của sprite 4x4)
        if (enemyAnimator != null && enemyAnimator.enabled && animHashDie != 0)
        {
            enemyAnimator.speed = 1f;
            enemyAnimator.Play(animHashDie, 0, 0f);
            yield return new WaitForSeconds(0.75f);
            // Khóa cứng ở frame cuối cùng (đống củi / đá / tro / vũng độc / lưỡi hái nằm lại trên sân)
            enemyAnimator.Play(animHashDie, 0, 0.99f);
            enemyAnimator.speed = 0f;
        }

        // 2. Tạo banner đếm ngược tận hưởng thành quả (10-30s) ngay phía trên màn hình
        Canvas canvas = StatsHUD.Instance != null
            ? StatsHUD.Instance.GetComponentInParent<Canvas>()
            : UnityEngine.Object.FindAnyObjectByType<Canvas>();

        GameObject bannerObj = null;
        TextMeshProUGUI bannerTxt = null;
        if (canvas != null)
        {
            bannerObj = new GameObject("BossVictoryLingerBanner", typeof(RectTransform));
            bannerObj.transform.SetParent(canvas.transform, false);
            RectTransform rt = bannerObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -24f);
            rt.sizeDelta = new Vector2(620f, 44f);

            bannerTxt = bannerObj.AddComponent<TextMeshProUGUI>();
            bannerTxt.fontSize = 20f;
            bannerTxt.fontStyle = FontStyles.Bold;
            bannerTxt.color = new Color(1f, 0.88f, 0.28f, 1f);
            bannerTxt.alignment = TextAlignmentOptions.Center;
            bannerTxt.outlineWidth = 0.28f;
            bannerTxt.outlineColor = Color.black;
        }

        float linger = Mathf.Clamp(bossVictoryLingerSeconds, 10f, 30f);
        while (linger > 0f)
        {
            linger -= Time.deltaTime;
            if (bannerTxt != null)
                bannerTxt.text = $"ĐÃ HẠ GỤC BOSS! TẬN HƯỞNG CHIẾN LỢI PHẨM... ({Mathf.CeilToInt(Mathf.Max(0f, linger))}s)";
            yield return null;
        }

        if (bannerObj != null)
            Destroy(bannerObj);

        if (PlayerHealth.Instance != null)
            PlayerHealth.Instance.TriggerVictory();

        gameObject.SetActive(false);
    }
}

public class BossFireballProjectile : MonoBehaviour
{
    private Vector2 moveDir;
    private float speed;
    private float damage;
    private Transform targetPlayer;
    private Color burstColor;
    private float lifeTime = 4.2f;

    public void Init(Vector2 dir, float spd, float dmg, Transform player, Color col)
    {
        moveDir = dir;
        speed = spd;
        damage = dmg;
        targetPlayer = player;
        burstColor = col;
    }

    private void Update()
    {
        transform.position += (Vector3)(moveDir * speed * Time.deltaTime);
        lifeTime -= Time.deltaTime;

        if (targetPlayer != null && PlayerHealth.Instance != null)
        {
            float hitRadius = transform.localScale.x * 0.40f + 0.22f;
            if (Vector2.Distance(transform.position, targetPlayer.position) <= hitRadius)
            {
                PlayerHealth.Instance.TakeDamage(damage);
                TopDownPlayerBridge.NotifyPlayerHit(transform);
                CombatVFX.Instance?.PlayDeathBurst(transform.position, burstColor);
                Destroy(gameObject);
                return;
            }
        }

        if (lifeTime <= 0f)
            Destroy(gameObject);
    }
}

public class FadeAndDestroyVisual : MonoBehaviour
{
    private SpriteRenderer sr;
    private float duration;
    private float elapsed;
    private Color startColor;

    public void Init(float dur)
    {
        sr = GetComponent<SpriteRenderer>();
        duration = Mathf.Max(0.05f, dur);
        if (sr != null) startColor = sr.color;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float ratio = Mathf.Clamp01(elapsed / duration);
        if (sr != null)
            sr.color = new Color(startColor.r, startColor.g, startColor.b, startColor.a * (1f - ratio));

        if (ratio >= 1f)
            Destroy(gameObject);
    }
}

public class ExpandAndFadeRing : MonoBehaviour
{
    private SpriteRenderer sr;
    private float targetScale;
    private float duration;
    private float elapsed;
    private Color startColor;

    public void Init(float endScale, float dur)
    {
        sr = GetComponent<SpriteRenderer>();
        targetScale = endScale;
        duration = Mathf.Max(0.05f, dur);
        if (sr != null) startColor = sr.color;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float ratio = Mathf.Clamp01(elapsed / duration);
        float s = Mathf.Lerp(0.35f, targetScale, ratio);
        transform.localScale = Vector3.one * s;

        if (sr != null)
            sr.color = new Color(startColor.r, startColor.g, startColor.b, startColor.a * (1f - ratio));

        if (ratio >= 1f)
            Destroy(gameObject);
    }
}

public class PickupMagnetGlobalHelper : MonoBehaviour
{
    private float magnetRadius = 6.5f;
    private float pullSpeed = 15f;
    private Transform playerTf;
    private float scanTimer = 0f;
    private static readonly Collider2D[] magnetHitsBuffer = new Collider2D[96];

    public void Configure(float radius, float speed)
    {
        magnetRadius = radius;
        pullSpeed = speed;
    }

    private void Update()
    {
        if (playerTf == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTf = p.transform;
            else return;
        }

        int lv = LevelSystem.Instance != null ? LevelSystem.Instance.CurrentLevel : 1;
        float effectiveRadius = magnetRadius + Mathf.Min(3.5f, (lv - 1) * 0.25f);

        scanTimer -= Time.deltaTime;
        if (scanTimer > 0f) return;
        scanTimer = 0.08f;

        int hitCount = Physics2D.OverlapCircleNonAlloc(playerTf.position, effectiveRadius, magnetHitsBuffer);
        for (int i = 0; i < hitCount; i++)
        {
            Transform itemTf = magnetHitsBuffer[i].transform;
            if (itemTf == null || !itemTf.gameObject.activeInHierarchy) continue;

            string n = itemTf.name;
            if (n.Contains("EXP_Gem") || n.Contains("ExpGem"))
            {
                itemTf.position = Vector3.MoveTowards(itemTf.position, playerTf.position, pullSpeed * 0.08f);
            }
        }
    }
}

public class EpicDamagePopup : MonoBehaviour
{
    private static readonly System.Collections.Generic.Queue<EpicDamagePopup> pool = new System.Collections.Generic.Queue<EpicDamagePopup>(64);
    private static int activePopups = 0;

    private TextMeshPro tmp;
    private float elapsed;
    private float lifetime;
    private Vector3 velocity;
    private Vector3 targetScale;
    private Color baseColor;

    public static void Spawn(Vector3 worldPos, float dmgAmount, bool isCrit, bool isBossHit, bool isKill)
    {
        if (!PlayerProgressStore.ShowDamageNumbers) return;   // tôn trọng tùy chọn "Damage Numbers" trong Cài đặt (trước đây bật/tắt không có tác dụng)
        if (activePopups >= 48 && !isBossHit && !isKill) return;

        EpicDamagePopup popup = null;
        while (pool.Count > 0 && popup == null)
            popup = pool.Dequeue();

        if (popup == null)
        {
            GameObject go = new GameObject("EpicDamagePopup");
            popup = go.AddComponent<EpicDamagePopup>();
            popup.tmp = go.AddComponent<TextMeshPro>();
            popup.tmp.alignment = TextAlignmentOptions.Center;
            popup.tmp.fontStyle = FontStyles.Bold;
            popup.tmp.sortingOrder = 120;
            popup.tmp.outlineWidth = 0.38f;
            popup.tmp.outlineColor = Color.black;
        }

        popup.gameObject.SetActive(true);
        popup.Init(worldPos, dmgAmount, isCrit, isBossHit, isKill);
    }

    private void Init(Vector3 worldPos, float dmgAmount, bool isCrit, bool isBossHit, bool isKill)
    {
        activePopups++;
        elapsed = 0f;
        // Kiểu Vampire Survivors: số nhỏ, trắng, bay nhanh rồi biến mất; chí mạng vàng cam có "!", boss đỏ
        lifetime = isBossHit ? 1.0f : (isCrit ? 0.85f : 0.65f);

        float jitterX = isBossHit ? Random.Range(-1.0f, 1.0f) : Random.Range(-0.35f, 0.35f);
        float jitterY = isBossHit ? Random.Range(0.45f, 1.0f) : Random.Range(0.3f, 0.6f);
        transform.position = worldPos + new Vector3(jitterX, jitterY, 0f);

        int val = Mathf.Max(1, Mathf.RoundToInt(dmgAmount));
        tmp.text = isCrit && !isBossHit ? $"{val:N0}!" : $"{val:N0}";

        float size = isBossHit ? 6.2f : (isCrit ? 5.6f : 4.4f);
        if (val >= 200) size += 0.6f;
        tmp.fontSize = size;

        baseColor = isBossHit
            ? new Color(1f, 0.25f, 0.25f, 1f)
            : (isCrit
                ? new Color(1f, 0.78f, 0.2f, 1f)
                : new Color(1f, 1f, 1f, 1f));
        tmp.color = baseColor;

        targetScale = Vector3.one * (isBossHit ? 1.18f : (isKill ? 1.16f : 1.0f));
        transform.localScale = targetScale * 0.4f;

        velocity = new Vector3(Random.Range(-0.65f, 0.65f), Random.Range(1.5f, 2.3f), 0f);
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;

        elapsed += Time.deltaTime;
        float t = elapsed / lifetime;

        if (t < 0.12f)
        {
            float p = t / 0.12f;
            transform.localScale = Vector3.Lerp(targetScale * 0.4f, targetScale * 1.42f, p);
        }
        else if (t < 0.24f)
        {
            float p = (t - 0.12f) / 0.12f;
            transform.localScale = Vector3.Lerp(targetScale * 1.42f, targetScale, p);
        }

        transform.position += velocity * Time.deltaTime;
        velocity *= (1f - Time.deltaTime * 1.4f);

        if (t > 0.65f)
        {
            float alpha = 1f - ((t - 0.65f) / 0.35f);
            tmp.color = new Color(baseColor.r, baseColor.g, baseColor.b, Mathf.Clamp01(alpha));
        }

        if (elapsed >= lifetime)
        {
            activePopups = Mathf.Max(0, activePopups - 1);
            gameObject.SetActive(false);
            pool.Enqueue(this);
        }
    }
}