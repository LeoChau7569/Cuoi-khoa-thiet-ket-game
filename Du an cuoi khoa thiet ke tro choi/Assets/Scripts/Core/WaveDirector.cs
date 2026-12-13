using UnityEngine;
using UnityEngine.Tilemaps;
using MyPooler;

public class WaveDirector : MonoBehaviour
{
    public static WaveDirector Instance { get; private set; }

    [Header("Spawn Settings")]
    [SerializeField] private string normalEnemyTag = "Enemy_Normal";
    [SerializeField] private string chestPoolTag = "TreasureChest";
    [SerializeField] private float baseSpawnInterval = 0.9f;
    [SerializeField] private float minSpawnInterval = 0.18f;
    [SerializeField] private float spawnRadius = 15f;

    [Header("Giới hạn số lượng quái trên map (Horde Mode)")]
    [SerializeField] private int baseMaxActiveEnemies = 140;
    [SerializeField] private int machineGunMaxEnemies = 170;
    [SerializeField] private int infinityCannonMaxEnemies = 200;

    [Header("Map Boundaries")]
    [SerializeField] private Tilemap groundTilemap;
    [SerializeField] private float spawnBorderPadding = 1.0f;

    [Header("Nhịp Elite & Tiến Hóa")]
    [SerializeField] private float eliteRespawnDelayAfterKill = 40f;
    [SerializeField] private float readyEvolutionEliteDelay = 8f;

    [Header("Progression Scaling")]
    public float timeMultiplier = 1f;
    [Tooltip("Trần của timeMultiplier: trước đây tăng vô hạn (+0.28 mỗi 20 giây) khiến cuối trận quái quá trâu")]
    [SerializeField] private float maxTimeMultiplier = 2.6f;
    [SerializeField] private float timeMultiplierStep = 0.15f;

    private Transform playerTransform;
    private float spawnTimer;

    private int lastEvoStep = 0;
    private float nextEliteCountdown = 40f;
    private float evolutionReadyTimer = 0f;
    private bool bossSpawned = false;

    private Vector2 minBounds;
    private Vector2 maxBounds;
    private bool hasBounds = false;

    private void Awake()
    {
        Instance = this;
        // Cân bằng: vũ khí mạnh chỉ tăng nhẹ mật độ quái, không còn "phạt" người chơi gấp 2-3 lần
        machineGunMaxEnemies = 170;
        infinityCannonMaxEnemies = 200;
        // Nhịp ra quái kiểu Vampire Survivors: đầu trận thưa, càng về sau càng đông
        baseSpawnInterval = 1.25f;
        minSpawnInterval = 0.24f;
        maxTimeMultiplier = 3.6f;   // cuối trận quái trâu hơn rõ rệt
    }

    private void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) playerTransform = playerObj.transform;

        // Tinh anh đầu tiên đến muộn hơn (~75 giây) để người chơi kịp lên vài cấp, như Vampire Survivors
        nextEliteCountdown = Mathf.Max(75f, eliteRespawnDelayAfterKill);
        CalculateMapBounds();
    }

    public void CalculateMapBounds()
    {
        // Ưu tiên lấy biên trực tiếp từ FixedMapManager
        if (FixedMapManager.Instance != null)
        {
            minBounds = FixedMapManager.Instance.MinBounds + Vector2.one * spawnBorderPadding;
            maxBounds = FixedMapManager.Instance.MaxBounds - Vector2.one * spawnBorderPadding;
            hasBounds = (maxBounds.x > minBounds.x && maxBounds.y > minBounds.y);
            if (hasBounds) return;
        }

        if (groundTilemap == null)
        {
            GameObject mapObj = GameObject.Find("Ground_Tilemap");
            if (mapObj != null) groundTilemap = mapObj.GetComponent<Tilemap>();
        }

        if (groundTilemap != null && groundTilemap.cellBounds.size.x > 1 && groundTilemap.cellBounds.size.y > 1)
        {
            groundTilemap.CompressBounds();
            Bounds bounds = groundTilemap.localBounds;
            Vector3 origin = groundTilemap.transform.position;

            minBounds = new Vector2(origin.x + bounds.min.x + spawnBorderPadding, origin.y + bounds.min.y + spawnBorderPadding);
            maxBounds = new Vector2(origin.x + bounds.max.x - spawnBorderPadding, origin.y + bounds.max.y - spawnBorderPadding);
            hasBounds = (maxBounds.x > minBounds.x && maxBounds.y > minBounds.y);
        }
    }

    private Vector2 ResolveSafeSpawnPos(Vector2 desiredPos)
    {
        if (!hasBounds) CalculateMapBounds();

        if (FixedMapManager.Instance != null)
            return FixedMapManager.Instance.GetSpawnPositionAroundPlayer(playerTransform.position, spawnRadius * 0.85f, spawnRadius * 1.25f);

        if (!hasBounds) return desiredPos;

        return new Vector2(
            Mathf.Clamp(desiredPos.x, minBounds.x, maxBounds.x),
            Mathf.Clamp(desiredPos.y, minBounds.y, maxBounds.y)
        );
    }

    private Vector2 ClampToMap(Vector2 pos)
    {
        if (!hasBounds) CalculateMapBounds();
        if (!hasBounds) return pos;
        return new Vector2(
            Mathf.Clamp(pos.x, minBounds.x, maxBounds.x),
            Mathf.Clamp(pos.y, minBounds.y, maxBounds.y)
        );
    }

    public int GetPlayerWeaponPowerTier()
    {
        if (WeaponManager.Instance == null || WeaponManager.Instance.equippedWeapons == null)
            return 0;

        int highestTier = 0;
        foreach (var w in WeaponManager.Instance.equippedWeapons)
        {
            if (w.data == null) continue;
            string raw = $"{w.data.name} {w.data.weaponName}".ToLowerInvariant();

            if (raw.Contains("daibac") || raw.Contains("đại bác") || raw.Contains("cannon") || raw.Contains("vodich") || raw.Contains("vô cực"))
                return 2;

            if (raw.Contains("lienthanh") || raw.Contains("liên thanh") || raw.Contains("smg") || raw.Contains("machine"))
                highestTier = Mathf.Max(highestTier, 1);
        }
        return highestTier;
    }

    private int GetCurrentMaxEnemies(int weaponTier)
    {
        if (weaponTier >= 2) return infinityCannonMaxEnemies;
        if (weaponTier == 1) return machineGunMaxEnemies;
        return baseMaxActiveEnemies;
    }

    public float GetPlayerThreatScaling()
    {
        float scale = 1f;
        if (WeaponManager.Instance != null)
        {
            scale += WeaponManager.Instance.activeArcanas.Count * 0.22f;
            foreach (var w in WeaponManager.Instance.equippedWeapons)
                scale += (w.currentLevel - 1) * 0.12f;
        }
        if (PlayerStats.Instance != null)
        {
            scale += Mathf.Max(0f, PlayerStats.Instance.bonusDamage) * 0.015f;
        }
        return scale;
    }

    private void Update()
    {
        if (playerTransform == null)
        {
            GameObject po = GameObject.FindGameObjectWithTag("Player");
            if (po != null) playerTransform = po.transform;
            if (playerTransform == null) return;
        }

        float totalDuration = GameTimer.Instance != null ? Mathf.Max(30f, GameTimer.Instance.TotalTime) : 180f;
        float progress = GameTimer.Instance != null ? GameTimer.Instance.Progress : 0f;
        float elapsed = totalDuration * progress;

        int weaponTier = GetPlayerWeaponPowerTier();
        // Giới hạn quái tăng dần theo tiến độ trận: ~40 con lúc đầu -> tối đa ở cuối trận
        float capRamp = Mathf.Lerp(0.3f, 1.35f, Mathf.Pow(Mathf.Clamp01(progress * 1.1f), 0.85f));   // cuối trận đông hơn hẳn
        int currentEnemyCap = Mathf.Clamp(Mathf.RoundToInt(GetCurrentMaxEnemies(weaponTier) * capRamp * PlayerProgressStore.EnemyCapMultiplier), 20, 240);

        int currentEvoStep = Mathf.FloorToInt(elapsed / 20f);
        if (currentEvoStep > lastEvoStep && !bossSpawned)
        {
            lastEvoStep = currentEvoStep;
            timeMultiplier = Mathf.Min(maxTimeMultiplier, timeMultiplier + timeMultiplierStep);
        }

        float weaponSpawnSpeedup = weaponTier == 2 ? 0.80f : (weaponTier == 1 ? 0.90f : 1.0f);
        float currentSpawnInterval = Mathf.Max(0.22f, Mathf.Lerp(baseSpawnInterval, minSpawnInterval, progress) * weaponSpawnSpeedup * PlayerProgressStore.SpawnIntervalMultiplier);

        if (elapsed < totalDuration - 15f && !bossSpawned)
        {
            if (EnemyController.ActiveEliteCount > 0)
            {
                nextEliteCountdown = eliteRespawnDelayAfterKill;
                evolutionReadyTimer = 0f;
            }
            else
            {
                nextEliteCountdown -= Time.deltaTime;
                if (nextEliteCountdown <= 0f)
                {
                    nextEliteCountdown = eliteRespawnDelayAfterKill;
                    evolutionReadyTimer = 0f;
                    int swarmSize = weaponTier >= 2 ? 30 : (weaponTier == 1 ? 24 : 18);
                    TriggerEliteWave(swarmSize, currentEnemyCap);
                }
                else
                {
                    bool readyToEvolve = WeaponManager.Instance != null && WeaponManager.Instance.HasAnyEvolutionReady();
                    if (readyToEvolve && !HasUncollectedChestOnMap())
                    {
                        evolutionReadyTimer += Time.deltaTime;
                        if (evolutionReadyTimer >= readyEvolutionEliteDelay)
                        {
                            evolutionReadyTimer = -30f;
                            nextEliteCountdown = eliteRespawnDelayAfterKill;
                            TriggerEliteWave(24, currentEnemyCap);
                        }
                    }
                    else if (evolutionReadyTimer > 0f)
                    {
                        evolutionReadyTimer = 0f;
                    }
                }
            }
        }

        if (!bossSpawned && elapsed < totalDuration - 20f)
            TickWaveEvents(elapsed, progress, currentEnemyCap);

        if (progress >= 1f && !bossSpawned)
        {
            OnTimerFinished();
        }

        if (bossSpawned) return;

        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f)
        {
            int activeNow = EnemyController.ActiveCount;
            if (activeNow < currentEnemyCap)
            {
                // Mật độ cao kiểu Vampire Survivors: lô đầu ván đã 5-7 con, tăng dần theo thời gian
                int batchSize = Mathf.RoundToInt(Mathf.Lerp(2f, 14f, progress * progress * 0.4f + progress * 0.6f)) + Random.Range(0, 3);
                if (weaponTier >= 2)
                    batchSize += Random.Range(4, 8);
                else if (weaponTier == 1)
                    batchSize += Random.Range(2, 5);

                int spawnCount = Mathf.Min(batchSize, currentEnemyCap - activeNow);
                float baseAngle = Random.Range(0f, 360f);
                for (int i = 0; i < spawnCount; i++)
                {
                    float angle = baseAngle + (360f * i / Mathf.Max(1, spawnCount)) + Random.Range(-10f, 10f);
                    float dist = spawnRadius + Random.Range(-2f, 4.5f);
                    Vector2 offset = Quaternion.Euler(0f, 0f, angle) * Vector2.right * dist;
                    SpawnAtPosition((Vector2)playerTransform.position + offset, false, swarmFodder: true);
                }
            }
            spawnTimer = currentSpawnInterval;
        }
    }

    private float chestScanTimer;
    private bool chestScanCached;

    private bool HasUncollectedChestOnMap()
    {
        // Quét toàn bộ Transform rất tốn (hàng trăm quái + đạn): chỉ quét lại mỗi 0.5 giây
        chestScanTimer -= Time.deltaTime;
        if (chestScanTimer > 0f) return chestScanCached;
        chestScanTimer = 0.5f;
        chestScanCached = ScanForUncollectedChest();
        return chestScanCached;
    }

    private bool ScanForUncollectedChest()
    {
        foreach (Transform tf in FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (tf == null || !tf.gameObject.activeInHierarchy) continue;
            if (tf.name.Contains(chestPoolTag) && tf.TryGetComponent(out SpriteRenderer sr) && sr.enabled)
                return true;
        }
        return false;
    }

    public void OnTimerFinished()
    {
        if (bossSpawned) return;
        bossSpawned = true;
        SpawnFinalBossWithEscorts();
    }

    private void TriggerEliteWave(int swarmCount, int currentEnemyCap)
    {
        int availableSlots = Mathf.Max(0, currentEnemyCap - EnemyController.ActiveCount);
        int actualCount = Mathf.Min(swarmCount, availableSlots);

        if (actualCount > 0)
        {
            float startAngle = Random.Range(0f, 360f);
            for (int i = 0; i < actualCount; i++)
            {
                float angle = startAngle + i * (360f / actualCount);
                Vector2 offset = Quaternion.Euler(0, 0, angle) * Vector2.right * spawnRadius;
                SpawnAtPosition((Vector2)playerTransform.position + offset, false, swarmFodder: true);
            }
        }

        SpawnEnemyAroundPlayer(true);
    }

    private void SpawnFinalBossWithEscorts()
    {
        Vector2 bossPos = ResolveSafeSpawnPos((Vector2)playerTransform.position + Vector2.up * spawnRadius);

        GameObject boss = ObjectPooler.Instance.GetFromPool(normalEnemyTag, bossPos, Quaternion.identity);
        if (boss != null)
        {
            if (boss.TryGetComponent(out EnemyController enemy))
                enemy.SetupSpecialEnemy(isElite: true, isBoss: true);

            BossHellController hellAI = boss.GetComponent<BossHellController>() ?? boss.AddComponent<BossHellController>();
            hellAI.ActivateBoss(playerTransform, GetPlayerThreatScaling());
            GameFeel.Banner("! TRÙM XUẤT HIỆN !", new Color(1f, 0.35f, 0.25f));
            CombatVFX.Instance?.SpawnPuff(boss.transform.position, new Color(1f, 0.3f, 0.2f));
            CombatVFX.Instance?.Ring(boss.transform.position, new Color(1f, 0.3f, 0.2f), 3f, 0.6f);
        }

        for (int i = 0; i < 3; i++)
        {
            float angle = i * 120f + 30f;
            Vector2 escortOffset = Quaternion.Euler(0f, 0f, angle) * Vector2.right * 3.2f;
            Vector2 escortPos = ClampToMap(bossPos + escortOffset);

            GameObject escort = ObjectPooler.Instance.GetFromPool(normalEnemyTag, escortPos, Quaternion.identity);
            if (escort != null && escort.TryGetComponent(out EnemyController eliteCtrl))
            {
                eliteCtrl.SetupSpecialEnemy(isElite: true, isBoss: false);
                BossEscortModifier escortMod = escort.GetComponent<BossEscortModifier>() ?? escort.AddComponent<BossEscortModifier>();
                escortMod.InitEscort(boss != null ? boss.transform : null, GetPlayerThreatScaling());
            }
        }
    }

    private void SpawnEnemyAroundPlayer(bool isElite)
    {
        Vector2 randomDir = Random.insideUnitCircle.normalized * spawnRadius;
        SpawnAtPosition((Vector2)playerTransform.position + randomDir, isElite, swarmFodder: false);
    }

#if UNITY_EDITOR
    private int debugMidBoss;
    /// <summary>Chỉ dùng thử trong Editor: gọi ngay trùm giữa trận kế tiếp trong danh sách.</summary>
    public void DebugSpawnMidBoss()
    {
        if (playerTransform == null) return;
        EnemyController mb = SpawnAtPosition((Vector2)playerTransform.position + Vector2.right * 7f, true);
        if (mb != null) GameFeel.Banner("! TRÙM GIỮA TRẬN: " + mb.MakeMidBoss(debugMidBoss++) + " !", new Color(1f, 0.65f, 0.2f));
    }
#endif

    /// <summary>Quái thường xuất hiện quanh một điểm (chiêu "gọi đàn em" của tinh anh / trùm).</summary>
    public void SpawnMinionsAround(Vector2 center, int count, float radius)
    {
        if (playerTransform == null || ObjectPooler.Instance == null) return;
        for (int i = 0; i < count; i++)
        {
            float a = i * Mathf.PI * 2f / Mathf.Max(1, count) + Random.Range(-0.2f, 0.2f);
            Vector2 pos = ClampToMap(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
            GameObject obj = ObjectPooler.Instance.GetFromPool(normalEnemyTag, pos, Quaternion.identity);
            if (obj != null && obj.TryGetComponent(out EnemyController e))
            {
                e.SetupSpecialEnemy(false, false);
                EnemyController.EnemyKind k = RollSpecialKind();
                if (k != EnemyController.EnemyKind.Normal) e.ApplyKind(k);
                CombatVFX.Instance?.SpawnPuff(pos, new Color(0.7f, 0.4f, 1f));
            }
        }
    }

    private EnemyController SpawnAtPosition(Vector2 pos, bool isElite, bool swarmFodder = false, EnemyController.EnemyKind? forced = null)
    {
        // Luôn phân bổ đều quanh rìa tầm nhìn Player, không bao giờ dồn 1 cục ở (0,0)
        Vector2 desiredOffset = pos - (Vector2)playerTransform.position;
        if (desiredOffset.sqrMagnitude < 4f)
            desiredOffset = Random.insideUnitCircle.normalized * spawnRadius;

        Vector2 safePos = ClampToMap((Vector2)playerTransform.position + desiredOffset);

        // Nếu bị kẹp vào cùng 1 góc map, đẩy ngược sang hướng thoáng bên trong map
        if (Vector2.Distance(safePos, playerTransform.position) < 7.5f && FixedMapManager.Instance != null)
            safePos = FixedMapManager.Instance.GetSpawnPositionAroundPlayer(playerTransform.position, spawnRadius * 0.8f, spawnRadius * 1.15f);

        GameObject obj = ObjectPooler.Instance.GetFromPool(normalEnemyTag, safePos, Quaternion.identity);
        if (obj != null && obj.TryGetComponent(out EnemyController enemy))
        {
            enemy.SetupSpecialEnemy(isElite, false);

            EnemyController.EnemyKind special = isElite ? EnemyController.EnemyKind.Normal : (forced ?? RollSpecialKind());
            if (special != EnemyController.EnemyKind.Normal)
            {
                enemy.ApplyKind(special);
                return enemy; // quái đặc biệt không nhận buff 'swarm fodder'
            }

            if (!isElite && swarmFodder)
            {
                SwarmFodderModifier mod = obj.GetComponent<SwarmFodderModifier>() ?? obj.AddComponent<SwarmFodderModifier>();
                mod.ApplySwarmSpeedBoost(1.22f);
            }
            return enemy;
        }
        return null;
    }

    // ═════════ ĐỢT QUÁI THEO PHÚT + TRÙM GIỮA TRẬN ═════════
    private float nextWaveAt = 60f;
    private int waveIndex;
    // Trùm giữa trận: 4 con ở 20% / 40% / 60% / 80% trận, mỗi con một loại (hình + bộ chiêu riêng), thứ tự ngẫu nhiên
    private static readonly float[] midBossMarks = { 0.2f, 0.4f, 0.6f, 0.8f };
    private int midBossIndex;
    private int[] midBossOrder;

    private void TickWaveEvents(float elapsed, float progress, int cap)
    {
        if (midBossIndex < midBossMarks.Length && progress >= midBossMarks[midBossIndex])
        {
            if (midBossOrder == null)
            {
                int total = EnemyController.MidBossRosterCount;
                midBossOrder = new int[total];
                for (int i = 0; i < total; i++) midBossOrder[i] = i;
                for (int i = total - 1; i > 0; i--) { int j = Random.Range(0, i + 1); int t = midBossOrder[i]; midBossOrder[i] = midBossOrder[j]; midBossOrder[j] = t; }
            }
            int count = midBossIndex >= 3 ? 2 : 1;   // lần cuối ra 2 trùm cùng lúc
            for (int k = 0; k < count; k++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                EnemyController mb = SpawnAtPosition((Vector2)playerTransform.position + dir * spawnRadius * 0.9f, true);
                if (mb == null) continue;
                string name = mb.MakeMidBoss(midBossOrder[(midBossIndex + k * 2) % midBossOrder.Length]);
                if (k == 0) GameFeel.Banner("! TRÙM GIỮA TRẬN: " + name + " !", new Color(1f, 0.65f, 0.2f));
                else GameFeel.MinorBanner("+ " + name + " cũng tới!", new Color(1f, 0.5f, 0.3f));
            }
            midBossIndex++;
            nextWaveAt = Mathf.Max(nextWaveAt, elapsed + 20f);   // cho người chơi tập trung đánh trùm
            return;
        }

        if (elapsed < nextWaveAt) return;
        nextWaveAt += 60f;

        // Vượt giới hạn quái một chút để đợt quái thực sự "tràn" tới
        int slots = Mathf.Max(0, cap + 25 - EnemyController.ActiveCount);
        if (slots <= 4) return;
        float scale = 1f + 0.35f * waveIndex * 0.5f + progress * 0.8f;   // đợt sau to hơn đợt trước
        Vector2 p = playerTransform.position;
        int kind = waveIndex % 4;
        waveIndex++;
        Color c = new Color(1f, 0.85f, 0.35f);

        switch (kind)
        {
            case 0: // Vòng vây: quái bao quanh thành vòng tròn
            {
                int n = Mathf.Min(slots, Mathf.RoundToInt(26 * scale));
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n;
                    SpawnAtPosition(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 9.5f, false, true, EnemyController.EnemyKind.Normal);
                }
                GameFeel.MinorBanner("ĐỢT " + waveIndex + ": VÒNG VÂY", c);
                break;
            }
            case 1: // Bom tràn tới từ một hướng
            {
                int n = Mathf.Min(slots, Mathf.RoundToInt(8 * scale));
                Vector2 d = Random.insideUnitCircle.normalized;
                Vector2 side = new Vector2(-d.y, d.x);
                for (int i = 0; i < n; i++)
                    SpawnAtPosition(p + d * spawnRadius + side * ((i - n * 0.5f) * 1.2f), false, false, EnemyController.EnemyKind.Bomber);
                GameFeel.MinorBanner("ĐỢT " + waveIndex + ": BOM TRÀN TỚI", new Color(1f, 0.6f, 0.2f));
                break;
            }
            case 2: // Phục kích: phun độc + lợn húc từ nhiều phía
            {
                int n = Mathf.Min(slots, Mathf.RoundToInt(9 * scale));
                for (int i = 0; i < n; i++)
                {
                    Vector2 d = Random.insideUnitCircle.normalized;
                    SpawnAtPosition(p + d * spawnRadius, false, false, i % 3 == 2 ? EnemyController.EnemyKind.Charger : EnemyController.EnemyKind.Spitter);
                }
                GameFeel.MinorBanner("ĐỢT " + waveIndex + ": PHỤC KÍCH", new Color(0.6f, 1f, 0.4f));
                break;
            }
            default: // Bầy tốc độ lao qua
            {
                int n = Mathf.Min(slots, Mathf.RoundToInt(16 * scale));
                Vector2 d = Random.insideUnitCircle.normalized;
                for (int i = 0; i < n; i++)
                    SpawnAtPosition(p + d * spawnRadius + Random.insideUnitCircle * 2.5f, false, false, EnemyController.EnemyKind.Speedster);
                GameFeel.MinorBanner("ĐỢT " + waveIndex + ": BẦY TỐC ĐỘ", new Color(0.5f, 0.9f, 1f));
                break;
            }
        }
    }

    /// <summary>Tỉ lệ quái đặc biệt tăng dần theo thời gian: Giáp từ 20s, Tốc Độ từ 45s, Bay từ 70s.</summary>
    private EnemyController.EnemyKind RollSpecialKind()
    {
        float elapsed = GameTimer.Instance != null ? GameTimer.Instance.ElapsedTime : 0f;
        float roll = Random.value;
        float tank = elapsed >= 20f ? 0.10f : 0f;
        float speed = elapsed >= 45f ? 0.08f : 0f;
        float floater = elapsed >= 70f ? 0.07f : 0f;
        if (roll < tank) return EnemyController.EnemyKind.Tank;
        roll -= tank;
        if (roll < speed) return EnemyController.EnemyKind.Speedster;
        roll -= speed;
        if (roll < floater) return EnemyController.EnemyKind.Floater;
        roll -= floater;
        // Quái có chiêu (luôn báo trước để né): xuất hiện dần theo thời gian
        float bomber = elapsed >= 50f ? 0.06f : 0f;
        float spitter = elapsed >= 75f ? 0.06f : 0f;
        float charger = elapsed >= 100f ? 0.05f : 0f;
        if (roll < bomber) return EnemyController.EnemyKind.Bomber;
        roll -= bomber;
        if (roll < spitter) return EnemyController.EnemyKind.Spitter;
        roll -= spitter;
        if (roll < charger) return EnemyController.EnemyKind.Charger;
        return EnemyController.EnemyKind.Normal;
    }

    private Vector3 prefabChestScale;
    private bool hasCachedChestScale = false;

    public GameObject DropChestAt(Vector3 pos)
    {
        GameObject chest = ObjectPooler.Instance.GetFromPool(chestPoolTag, ClampToMap(pos), Quaternion.identity);
        if (chest == null) return null;

        if (chest.transform.parent != null && chest.transform.parent.lossyScale != Vector3.one)
            chest.transform.SetParent(null, true);

        // 1. Lấy chiều cao thực tế của Player trên màn hình
        float playerWorldHeight = 0.95f;
        if (playerTransform != null)
        {
            SpriteRenderer pSr = playerTransform.GetComponentInChildren<SpriteRenderer>();
            if (pSr != null && pSr.bounds.size.y > 0.1f)
                playerWorldHeight = pSr.bounds.size.y;
        }

        // 2. Tính Scale chuẩn để rương cao đúng bằng Player, chiều ngang dài 1.25x cho cân đối
        Vector3 balancedScale = Vector3.one;
        SpriteRenderer cSr = chest.GetComponentInChildren<SpriteRenderer>();
        if (cSr != null && cSr.sprite != null)
        {
            float nativeHeight = cSr.sprite.rect.height / cSr.sprite.pixelsPerUnit;
            if (nativeHeight > 0.001f)
            {
                float scaleY = playerWorldHeight / nativeHeight;
                float scaleX = scaleY * 1.25f;
                balancedScale = new Vector3(scaleX, scaleY, 1f);
            }
        }

        ChestScaleLocker locker = chest.GetComponent<ChestScaleLocker>() ?? chest.AddComponent<ChestScaleLocker>();
        locker.LockExactScaleAndHitbox(balancedScale, playerTransform);
        return chest;
    }
}

public class ChestScaleLocker : MonoBehaviour
{
    private Vector3 lockedLocalScale = Vector3.one;
    private bool isLocked = false;
    private Transform cachedPlayer;
    private SpriteRenderer cachedSr;
    private bool hasTriggeredPickup = false;

    public void LockExactScaleAndHitbox(Vector3 targetScale, Transform playerTf)
    {
        lockedLocalScale = targetScale;
        isLocked = true;
        cachedPlayer = playerTf;
        hasTriggeredPickup = false;
        transform.localScale = lockedLocalScale;

        SyncColliderTo80PercentSprite();
    }

    private void OnEnable()
    {
        hasTriggeredPickup = false;
        if (isLocked)
        {
            transform.localScale = lockedLocalScale;
            SyncColliderTo80PercentSprite();
        }
    }

    /// <summary>
    /// Ép Collider2D luôn khớp chính xác 85% diện tích hình ảnh Sprite hiển thị của rương.
    /// </summary>
    private void SyncColliderTo80PercentSprite()
    {
        if (cachedSr == null)
            cachedSr = GetComponentInChildren<SpriteRenderer>();

        if (cachedSr == null || cachedSr.sprite == null) return;

        Vector2 spriteLocalSize = cachedSr.sprite.bounds.size;
        Vector2 spriteLocalCenter = cachedSr.sprite.bounds.center;

        BoxCollider2D box = GetComponent<BoxCollider2D>();
        if (box == null)
        {
            // Xóa CircleCollider2D cũ (nếu có) để dùng BoxCollider2D ôm sát hình chữ nhật của rương
            if (TryGetComponent(out CircleCollider2D oldCircle))
                Destroy(oldCircle);
            box = gameObject.AddComponent<BoxCollider2D>();
        }

        box.isTrigger = true;
        box.offset = spriteLocalCenter;
        box.size = spriteLocalSize * 0.85f;
    }

    private void LateUpdate()
    {
        if (!isLocked) return;

        if (transform.localScale != lockedLocalScale)
        {
            transform.localScale = lockedLocalScale;
            SyncColliderTo80PercentSprite();
        }

        // Quét vùng chạm 80% thể tích rương trực tiếp (bắt nhạy 100% kể cả khi Player lướt nhanh)
        if (hasTriggeredPickup || cachedSr == null || !cachedSr.enabled) return;

        if (cachedPlayer == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) cachedPlayer = p.transform;
            if (cachedPlayer == null) return;
        }

        Bounds b = cachedSr.bounds;
        Vector2 pPos = cachedPlayer.position;
        float halfW = b.extents.x * 0.80f + 0.22f;
        float halfH = b.extents.y * 0.80f + 0.22f;

        if (Mathf.Abs(pPos.x - b.center.x) <= halfW && Mathf.Abs(pPos.y - b.center.y) <= halfH)
        {
            hasTriggeredPickup = true;
            if (ChestSystem.Instance != null)
            {
                ChestSystem.Instance.OpenChest();
                gameObject.SetActive(false);
            }
            else
            {
                SendMessage("OnTriggerEnter2D", cachedPlayer.GetComponent<Collider2D>(), SendMessageOptions.DontRequireReceiver);
            }
        }
    }
}