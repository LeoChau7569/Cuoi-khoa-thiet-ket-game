using UnityEngine;

public class ExpGem : MonoBehaviour
{
    [SerializeField] private int expValue = 4;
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

        // Cân bằng lại: bản cũ nhân 6-7 lần khiến 1 viên ngọc lên 1-2 cấp, màn hình chọn thẻ hiện liên tục.
        // Giờ khoảng 3 viên đầu ván mới lên Lv.2, nhịp lên cấp ~10-20 giây.
        float durationMult;
        if (totalSeconds <= 360f)
            durationMult = Mathf.Lerp(1.9f, 1.5f, Mathf.Clamp01((totalSeconds - 180f) / 180f));
        else if (totalSeconds <= 600f)
            durationMult = Mathf.Lerp(1.5f, 1.15f, (totalSeconds - 360f) / 240f);
        else
            durationMult = Mathf.Lerp(1.05f, 0.8f, Mathf.Clamp01((totalSeconds - 600f) / 1200f));

        // Tăng dần theo tiến độ trận để bù ngưỡng EXP cao ở cấp cao
        float lateGameBoost = 1f + progress * 0.6f;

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