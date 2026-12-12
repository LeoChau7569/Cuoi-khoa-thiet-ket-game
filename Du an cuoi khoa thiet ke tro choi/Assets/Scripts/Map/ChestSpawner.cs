using MyPooler;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cho rương xuất hiện định kỳ tại các ChestSpawnPoint trong scene.
/// Đặt trên GameManager. Muốn đổi chỗ rương: kéo các object ChestSpawnPoint trong Scene view.
/// (Rương vẫn rơi thêm khi hạ Tinh Anh như cũ.)
/// </summary>
public class ChestSpawner : MonoBehaviour
{
    [Tooltip("Rương đầu tiên xuất hiện sau bao nhiêu giây kể từ đầu trận")]
    [SerializeField] private float firstChestDelay = 40f;
    [Tooltip("Khoảng cách giữa các lần ra rương (giây)")]
    [SerializeField] private float interval = 60f;
    [Tooltip("Tối đa số rương chưa nhặt trên map cùng lúc")]
    [SerializeField] private int maxChestsAtOnce = 2;
    [Tooltip("Không ra rương ở điểm gần Player hơn khoảng này (mét)")]
    [SerializeField] private float minDistanceFromPlayer = 6f;

    private float timer;
    private readonly List<GameObject> alive = new List<GameObject>();
    private readonly List<ChestSpawnPoint> candidates = new List<ChestSpawnPoint>();
    private Transform player;

    private void Start() { timer = firstChestDelay; }

    private void Update()
    {
        if (WaveDirector.Instance == null || ObjectPooler.Instance == null) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = Mathf.Max(5f, interval);

        alive.RemoveAll(c => c == null || !c.activeInHierarchy);
        if (alive.Count >= maxChestsAtOnce) return;

        SpawnOne();
    }

    /// <summary>Ra 1 rương ngay lập tức tại 1 điểm hợp lệ (có thể gọi từ nơi khác / nút test).</summary>
    public GameObject SpawnOne()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        ChestSpawnPoint[] points = FindObjectsByType<ChestSpawnPoint>(FindObjectsSortMode.None);
        candidates.Clear();
        float total = 0f;
        foreach (var pt in points)
        {
            if (pt == null || pt.weight <= 0f) continue;
            Vector3 pos = pt.transform.position;
            if (player != null && ((Vector2)player.position - (Vector2)pos).sqrMagnitude < minDistanceFromPlayer * minDistanceFromPlayer) continue;

            bool taken = false;
            foreach (var c in alive)
                if (c != null && ((Vector2)c.transform.position - (Vector2)pos).sqrMagnitude < 1f) { taken = true; break; }
            if (taken) continue;

            candidates.Add(pt);
            total += pt.weight;
        }
        if (candidates.Count == 0) return null;

        float roll = Random.value * total;
        ChestSpawnPoint chosen = candidates[candidates.Count - 1];
        foreach (var c in candidates)
        {
            roll -= c.weight;
            if (roll <= 0f) { chosen = c; break; }
        }

        GameObject chest = WaveDirector.Instance.DropChestAt(chosen.transform.position);
        if (chest != null) alive.Add(chest);
        return chest;
    }
}
