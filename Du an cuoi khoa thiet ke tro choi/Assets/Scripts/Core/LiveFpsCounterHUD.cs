using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LiveFpsCounterHUD : MonoBehaviour
{
    [Header("Ô FPS (Chỉnh qua Inspector)")]
    [SerializeField] private bool showFpsBox = true;
    [SerializeField] private Vector2 anchoredPosition = new Vector2(-24f, -115f);
    [SerializeField] private Vector2 boxSize = new Vector2(120f, 32f);
    [SerializeField] private float fontSize = 14f;
    [SerializeField] private float sampleInterval = 0.25f;

    private TextMeshProUGUI fpsText;
    private GameObject boxRoot;
    private float timer;
    private int frames;

    private void Start()
    {
        if (!showFpsBox) return;
        BuildFpsInCurrentCanvas();
    }

    private void OnDestroy()
    {
        if (boxRoot != null)
            Destroy(boxRoot);
    }

    private void BuildFpsInCurrentCanvas()
    {
        Canvas canvas = GetComponentInParent<Canvas>() ?? FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        boxRoot = new GameObject("Player_FpsBox", typeof(RectTransform));
        boxRoot.transform.SetParent(canvas.transform, false);

        RectTransform rt = boxRoot.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = anchoredPosition;
        rt.sizeDelta = boxSize;

        Image bg = boxRoot.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.08f, 0.14f, 0.85f);
        bg.raycastTarget = false;

        GameObject txtObj = new GameObject("FpsText", typeof(RectTransform));
        txtObj.transform.SetParent(boxRoot.transform, false);
        RectTransform tRt = txtObj.GetComponent<RectTransform>();
        tRt.anchorMin = Vector2.zero;
        tRt.anchorMax = Vector2.one;
        tRt.offsetMin = Vector2.zero;
        tRt.offsetMax = Vector2.zero;

        fpsText = txtObj.AddComponent<TextMeshProUGUI>();
        fpsText.fontSize = fontSize;
        fpsText.fontStyle = FontStyles.Bold;
        fpsText.alignment = TextAlignmentOptions.Center;
        fpsText.color = new Color32(124, 232, 164, 255);
        fpsText.raycastTarget = false;
        fpsText.text = "FPS: --";
    }

    private void Update()
    {
        if (!showFpsBox || fpsText == null) return;

        frames++;
        timer += Time.unscaledDeltaTime;

        if (timer >= sampleInterval)
        {
            int fps = Mathf.RoundToInt(frames / timer);
            frames = 0;
            timer = 0f;
            fpsText.text = $"FPS: {fps}";
        }
    }
}