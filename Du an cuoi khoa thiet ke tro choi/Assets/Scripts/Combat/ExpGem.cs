using UnityEngine;

public class ExpGem : MonoBehaviour
{
    [SerializeField] private int expValue = 10;
    [SerializeField] private float magnetRadius = 7f;
    [SerializeField] private float moveSpeed = 14f;
    private Transform playerTransform;

    private void OnEnable()
    {
        if (playerTransform == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) playerTransform = player.transform;
        }
    }

    private void Update()
    {
        if (playerTransform == null) return;

        int lv = LevelSystem.Instance != null ? LevelSystem.Instance.CurrentLevel : 1;
        float effectiveMagnet = (magnetRadius + Mathf.Min(3.5f, (lv - 1) * 0.25f))
            * (PlayerStats.Instance != null ? PlayerStats.Instance.pickupRadiusMultiplier : 1f);

        float dist = Vector2.Distance(transform.position, playerTransform.position);
        if (dist <= effectiveMagnet)
        {
            transform.position = Vector3.MoveTowards(transform.position, playerTransform.position, moveSpeed * Time.deltaTime);
        }
    }

    private int GetScaledExpAmount()
    {
        float totalSeconds = GameTimer.Instance != null ? Mathf.Max(60f, GameTimer.Instance.TotalTime) : 360f;
        float progress = GameTimer.Instance != null ? GameTimer.Instance.Progress : 0f;

        // Tăng mạnh gấp 2.5 - 3 lần so với bản cũ:
        // - Màn 3p (180s): ~7.2x (~72 EXP/viên)
        // - Màn 6p (360s): ~5.8x (~58 EXP/viên -> lên Lv.20-25 cực nhanh)
        // - Màn 10p (600s): ~4.2x (~42 EXP/viên)
        // - Màn 15p - 30p: 3.0x -> 2.0x để farm đều cả trận dài
        float durationMult;
        if (totalSeconds <= 360f)
            durationMult = Mathf.Lerp(7.2f, 5.8f, Mathf.Clamp01((totalSeconds - 180f) / 180f));
        else if (totalSeconds <= 600f)
            durationMult = Mathf.Lerp(5.8f, 4.2f, (totalSeconds - 360f) / 240f);
        else
            durationMult = Mathf.Lerp(3.2f, 2.0f, Mathf.Clamp01((totalSeconds - 600f) / 1200f));

        // Tăng dần theo tiến độ trận đấu (+80% ở cuối trận) để bù ngưỡng EXP cao ở Lv.15+
        float lateGameBoost = 1f + progress * 0.80f;

        return Mathf.Max(1, Mathf.RoundToInt(expValue * durationMult * lateGameBoost));
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            if (LevelSystem.Instance != null)
                LevelSystem.Instance.AddExp(GetScaledExpAmount());
            AudioManager.Instance?.PlayPickupExp();
            gameObject.SetActive(false);
        }
    }
}