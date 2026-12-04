using UnityEngine;
using TMPro;

public class GameTimer : MonoBehaviour
{
    public static GameTimer Instance { get; private set; }

    [SerializeField] private float totalTime = 180f; // Giá trị dự phòng nếu chạy thẳng SampleScene
    [SerializeField] private TextMeshProUGUI timerText;

    private float remainingTime;
    private bool isTimeUp = false;

    public float TotalTime => Mathf.Max(1f, totalTime);
    public float RemainingTime => remainingTime;
    public float ElapsedTime => Mathf.Clamp(TotalTime - remainingTime, 0f, TotalTime);

    // Tỷ lệ hoàn thành trận đấu từ 0.0 (mới vào) -> 1.0 (hết giờ)
    public float Progress => Mathf.Clamp01(ElapsedTime / TotalTime);

    private void Awake()
    {
        Instance = this;

        // Lấy mốc thời gian (3, 6, 9, 12, 15, 18, 21, 24, 27, 30 phút) người chơi đã chọn ở Menu
        if (PlayerProgressStore.HasSelectedDuration)
        {
            totalTime = PlayerProgressStore.SelectedRunDurationSeconds;
        }

        remainingTime = TotalTime;
    }

    private void Start()
    {
        UpdateTimerDisplay(remainingTime);
    }

    private void Update()
    {
        if (remainingTime > 0f)
        {
            remainingTime -= Time.deltaTime;
            if (remainingTime < 0f) remainingTime = 0f;
            UpdateTimerDisplay(remainingTime);
        }
        else if (!isTimeUp)
        {
            isTimeUp = true;
            UpdateTimerDisplay(0f);
            if (WaveDirector.Instance != null)
                WaveDirector.Instance.OnTimerFinished();
        }
    }

    private void UpdateTimerDisplay(float timeToDisplay)
    {
        int minutes = Mathf.FloorToInt(timeToDisplay / 60f);
        int seconds = Mathf.FloorToInt(timeToDisplay % 60f);
        if (timerText != null)
        {
            timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
            timerText.color = (Progress >= 0.85f) ? new Color(1f, 0.35f, 0.35f, 1f) : Color.white;
        }
    }
}