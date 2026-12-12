using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Quản lý tập trung tới 1.000+ quái trên sân trong 1 vòng lặp duy nhất + Spatial Hash Grid O(1)
/// Tự động làm sạch dữ liệu khi chuyển Scene để chơi lại nhiều ván liên tiếp không mất mục tiêu.
/// </summary>
public class EnemySwarmManager : MonoBehaviour
{
    public static EnemySwarmManager Instance { get; private set; }

    public static readonly List<EnemyController> ActiveEnemies = new List<EnemyController>(1024);

    private const float CellSize = 2.0f;
    private static readonly Dictionary<int, List<EnemyController>> spatialGrid = new Dictionary<int, List<EnemyController>>(512);
    private static readonly Stack<List<EnemyController>> listPool = new Stack<List<EnemyController>>(512);

    [Header("Tách quái (Separation) - chống chồng thành 1 cục")]
    [SerializeField] private float separationStrength = 8f;
    [Tooltip("Hệ số cho khoảng cách tối thiểu giữa 2 quái (nhân tổng HitRadius). Càng lớn quái càng thưa.")]
    [SerializeField] private float separationSpacing = 0.8f;
    [Tooltip("Tối đa số hàng xóm xét cho mỗi quái (giới hạn chi phí khi quái rất đông)")]
    [SerializeField] private int maxNeighborChecks = 10;
    [Tooltip("Mỗi frame chỉ xử lý 1/N số quái (2 = một nửa). Tăng lên nếu tụt FPS.")]
    [SerializeField] private int separationFrameStagger = 2;
    private int separationFrame;

    private Transform playerTransform;
    private Vector3 lastPlayerPos;
    public static Vector2 PlayerVelocity { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBootstrap()
    {
        EnsureExists();
    }

    private static void EnsureExists()
    {
        if (Instance == null)
        {
            GameObject go = new GameObject("EnemySwarmManager_Core");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<EnemySwarmManager>();
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return; // Scene phụ (vd. "Settings" nạp Additive) không được reset trận đấu
        Time.timeScale = 1f;
        playerTransform = null;
        PlayerVelocity = Vector2.zero;
        EnemyController.ResetStaticState();
    }

    public static void Register(EnemyController enemy)
    {
        EnsureExists();
        if (enemy != null && !enemy.IsRegisteredInSwarm)
        {
            enemy.IsRegisteredInSwarm = true;
            enemy.SwarmIndex = ActiveEnemies.Count;
            ActiveEnemies.Add(enemy);
        }
    }

    public static void Unregister(EnemyController enemy)
    {
        if (enemy == null || !enemy.IsRegisteredInSwarm) return;

        int idx = enemy.SwarmIndex;
        int lastIdx = ActiveEnemies.Count - 1;
        if (idx >= 0 && idx <= lastIdx)
        {
            EnemyController last = ActiveEnemies[lastIdx];
            ActiveEnemies[idx] = last;
            last.SwarmIndex = idx;
            ActiveEnemies.RemoveAt(lastIdx);
        }

        enemy.IsRegisteredInSwarm = false;
        enemy.SwarmIndex = -1;
    }

    public static void ClearAll()
    {
        ActiveEnemies.Clear();
        ClearGrid();
    }

    private static int GetCellKey(float x, float y)
    {
        int cx = Mathf.FloorToInt(x / CellSize);
        int cy = Mathf.FloorToInt(y / CellSize);
        return (cx * 73856093) ^ (cy * 19349663);
    }

    private static void ClearGrid()
    {
        foreach (var kv in spatialGrid)
        {
            kv.Value.Clear();
            listPool.Push(kv.Value);
        }
        spatialGrid.Clear();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || ActiveEnemies.Count == 0) return;

        if (playerTransform == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null)
            {
                playerTransform = p.transform;
                lastPlayerPos = playerTransform.position;
            }
            else return;
        }

        float dt = Time.deltaTime;
        if (dt > 0.0001f)
        {
            Vector2 instantVel = ((Vector2)playerTransform.position - (Vector2)lastPlayerPos) / dt;
            PlayerVelocity = Vector2.Lerp(PlayerVelocity, instantVel, dt * 12f);
            lastPlayerPos = playerTransform.position;
        }

        ClearGrid();
        Vector2 playerPos = playerTransform.position;

        for (int i = ActiveEnemies.Count - 1; i >= 0; i--)
        {
            EnemyController e = ActiveEnemies[i];
            if (e == null || !e.gameObject.activeInHierarchy)
            {
                if (e != null) Unregister(e);
                else ActiveEnemies.RemoveAt(i);
                continue;
            }

            e.TickSwarmBehavior(playerTransform, playerPos, dt);

            Vector3 pos = e.transform.position;
            int key = GetCellKey(pos.x, pos.y);
            if (!spatialGrid.TryGetValue(key, out var cellList))
            {
                cellList = listPool.Count > 0 ? listPool.Pop() : new List<EnemyController>(16);
                spatialGrid[key] = cellList;
            }
            cellList.Add(e);
        }

        ApplySeparation(dt);
    }

    private void ApplySeparation(float dt)
    {
        int stagger = Mathf.Max(1, separationFrameStagger);
        separationFrame++;
        float step = Mathf.Min(1f, separationStrength * dt * stagger);

        for (int i = separationFrame % stagger; i < ActiveEnemies.Count; i += stagger)
        {
            EnemyController a = ActiveEnemies[i];
            if (a == null || a.IsDead || a.IsEliteOrBoss) continue; // Elite/Boss to, không bị đẩy

            Vector2 pa = a.transform.position;
            int cx = Mathf.FloorToInt(pa.x / CellSize);
            int cy = Mathf.FloorToInt(pa.y / CellSize);

            Vector2 push = Vector2.zero;
            int checks = 0;
            bool full = false;

            for (int dx = -1; dx <= 1 && !full; dx++)
            {
                for (int dy = -1; dy <= 1 && !full; dy++)
                {
                    int key = ((cx + dx) * 73856093) ^ ((cy + dy) * 19349663);
                    if (!spatialGrid.TryGetValue(key, out var list)) continue;

                    for (int j = 0; j < list.Count; j++)
                    {
                        EnemyController b = list[j];
                        if (b == null || b == a || b.IsDead) continue;

                        Vector2 d = pa - (Vector2)b.transform.position;
                        float minDist = (a.HitRadius + b.HitRadius) * separationSpacing;
                        float sq = d.sqrMagnitude;
                        if (sq >= minDist * minDist) continue;

                        float dist = Mathf.Sqrt(sq);
                        Vector2 dir;
                        if (dist > 0.0001f)
                            dir = d / dist;
                        else
                        {
                            // 2 quái trùng đúng 1 điểm: chọn hướng cố định theo index để chúng tách ra
                            float ang = a.SwarmIndex * 2.399f;
                            dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                        }

                        push += dir * (minDist - dist);
                        if (++checks >= maxNeighborChecks) { full = true; break; }
                    }
                }
            }

            if (push.sqrMagnitude > 0f)
                a.ApplySeparationOffset(push * step);
        }
    }

    public static Transform FindNearestEnemyFast(Vector2 origin, float radius)
    {
        Transform nearest = null;
        float minDistSq = radius * radius;

        int minCx = Mathf.FloorToInt((origin.x - radius) / CellSize);
        int maxCx = Mathf.FloorToInt((origin.x + radius) / CellSize);
        int minCy = Mathf.FloorToInt((origin.y - radius) / CellSize);
        int maxCy = Mathf.FloorToInt((origin.y + radius) / CellSize);

        for (int cx = minCx; cx <= maxCx; cx++)
        {
            for (int cy = minCy; cy <= maxCy; cy++)
            {
                int key = (cx * 73856093) ^ (cy * 19349663);
                if (!spatialGrid.TryGetValue(key, out var list)) continue;

                for (int i = 0; i < list.Count; i++)
                {
                    EnemyController e = list[i];
                    if (e == null || e.IsDead || !e.gameObject.activeInHierarchy) continue;

                    Vector2 diff = (Vector2)e.transform.position - origin;
                    float dSq = diff.sqrMagnitude;
                    if (dSq < minDistSq)
                    {
                        minDistSq = dSq;
                        nearest = e.transform;
                    }
                }
            }
        }
        return nearest;
    }

    public static int QueryEnemiesInRadius(Vector2 center, float radius, List<EnemyController> results)
    {
        results.Clear();

        int minCx = Mathf.FloorToInt((center.x - radius) / CellSize);
        int maxCx = Mathf.FloorToInt((center.x + radius) / CellSize);
        int minCy = Mathf.FloorToInt((center.y - radius) / CellSize);
        int maxCy = Mathf.FloorToInt((center.y + radius) / CellSize);

        for (int cx = minCx; cx <= maxCx; cx++)
        {
            for (int cy = minCy; cy <= maxCy; cy++)
            {
                int key = (cx * 73856093) ^ (cy * 19349663);
                if (!spatialGrid.TryGetValue(key, out var list)) continue;

                for (int i = 0; i < list.Count; i++)
                {
                    EnemyController e = list[i];
                    if (e == null || e.IsDead || !e.gameObject.activeInHierarchy) continue;

                    float effectiveR = radius + e.HitRadius;
                    if (((Vector2)e.transform.position - center).sqrMagnitude <= effectiveR * effectiveR)
                    {
                        results.Add(e);
                    }
                }
            }
        }
        return results.Count;
    }
}