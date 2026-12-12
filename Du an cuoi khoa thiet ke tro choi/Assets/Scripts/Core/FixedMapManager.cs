using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using Random = UnityEngine.Random;

[Serializable]
public class MapThemeConfig
{
    public string mapName;
    public Color cameraBackgroundColor = new Color(0.10f, 0.14f, 0.10f, 1f);
    [Tooltip("Kéo thẳng tấm ảnh nền vuông (Sprite) của map này vào đây")]
    public Sprite groundSprite;
    [Tooltip("Màu nhân lên ô nền (2 màu xen kẽ tạo hiệu ứng bàn cờ)")]
    public Color groundTint = Color.white;
    public Color groundAltTint = new Color(0.93f, 0.93f, 0.93f, 1f);
    [Tooltip("4 ảnh vật trang trí của map này")]
    public Sprite[] propSprites = new Sprite[4];
}

[DefaultExecutionOrder(500)] // Chạy sau CameraFollow để khóa cứng Camera không bao giờ lòi vùng xanh ngoài map
public class FixedMapManager : MonoBehaviour
{
    public static FixedMapManager Instance { get; private set; }

    [Header("Kích thước Map Cố Định (Đơn vị: mét)")]
    [SerializeField] private float mapWidth = 84f;
    [SerializeField] private float mapHeight = 84f;
    [SerializeField] private float groundTileWorldSize = 8f;

    [Header("Biên di chuyển Player & Camera")]
    [Tooltip("Nửa chiều rộng/cao nhân vật (~0.65f) để nhân vật đứng sát mép mà không bị lòi mất nửa người")]
    [SerializeField] private float playerEdgePadding = 0.65f;
    [SerializeField] private float outerVisualMargin = 28f;

    [Header("Map vẽ tay bằng Tilemap (xem Tile Palette 'Palette_Dungeon')")]
    [Tooltip("Tilemap 'Ground_Tilemap_Painted'. Nếu bạn đã vẽ ít nhất 1 ô lên đó thì game dùng MAP VẼ TAY (biên = vùng đã vẽ) thay cho sàn tự sinh.")]
    [SerializeField] private Tilemap paintedGround;

    [Header("Mật độ vật trang trí (Dày đặc nhưng cân đối)")]
    [Tooltip("Mặc định TẮT: map chỉ là sàn dungeon trơn, không có vật trang trí. Bật lên để rải trụ / khối tường ngẫu nhiên.")]
    [SerializeField] private bool scatterProps = false;
    [SerializeField] private int propCount = 280;
    [SerializeField] private float minSpacingBetweenProps = 2.3f;
    [SerializeField] private float clearRadiusAroundCenter = 5.5f;
    [SerializeField] private float propWorldHeight = 1.45f;

    [Header("Cấu hình 5 Map (0 -> 4)")]
    [SerializeField] private MapThemeConfig[] mapConfigs = new MapThemeConfig[5];

    public Vector2 MapCenter { get; private set; }
    public bool UsingPaintedMap { get; private set; }

    public Vector2 MinBounds { get; private set; }
    public Vector2 MaxBounds { get; private set; }

    private Transform groundContainer;
    private Transform propsContainer;
    private Transform wallsContainer;
    private Transform playerTransform;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        BuildFixedMap();
    }

    private void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            playerTransform = p.transform;
            playerTransform.position = new Vector3(MapCenter.x, MapCenter.y, 0f);
            PlayerSpawnPoint spawnMark = FindFirstObjectByType<PlayerSpawnPoint>();
            if (spawnMark != null) playerTransform.position = new Vector3(spawnMark.transform.position.x, spawnMark.transform.position.y, 0f);
            if (p.GetComponent<PlayerOverheadHealthBar>() == null)
                p.AddComponent<PlayerOverheadHealthBar>();
        }
    }

    private void LateUpdate()
    {
        if (playerTransform == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null)
            {
                playerTransform = p.transform;
                if (p.GetComponent<PlayerOverheadHealthBar>() == null)
                    p.AddComponent<PlayerOverheadHealthBar>();
            }
        }

        // 1. Giữ trọn thân hình Player ngay sát mép map
        if (playerTransform != null)
        {
            float pad = Mathf.Max(0.55f, playerEdgePadding);
            Vector3 pos = playerTransform.position;
            float clampedX = Mathf.Clamp(pos.x, MinBounds.x + pad, MaxBounds.x - pad);
            float clampedY = Mathf.Clamp(pos.y, MinBounds.y + pad, MaxBounds.y - pad);
            if (!Mathf.Approximately(pos.x, clampedX) || !Mathf.Approximately(pos.y, clampedY))
            {
                playerTransform.position = new Vector3(clampedX, clampedY, pos.z);
                if (playerTransform.TryGetComponent(out Rigidbody2D rb))
                    rb.position = new Vector2(clampedX, clampedY);
            }
        }

        // 2. Kẹp Camera trong map chống lòi vùng xanh bên ngoài
        ClampMainCameraInsideMap();
    }

    private void SyncPlayerUnderfootHealthBar()
    {
        if (playerTransform == null || Camera.main == null) return;

        // Trường hợp thanh máu là World-Space con của Player
        for (int i = 0; i < playerTransform.childCount; i++)
        {
            Transform child = playerTransform.GetChild(i);
            string lower = child.name.ToLowerInvariant();
            if (lower.Contains("health") || lower.Contains("hpbar") || lower.Contains("hp_bar"))
            {
                float invScale = 1f / Mathf.Max(0.01f, Mathf.Abs(playerTransform.localScale.y));
                child.localScale = new Vector3(invScale, invScale, 1f);
                child.localPosition = new Vector3(0f, -0.62f * invScale, 0f);
                return;
            }
        }

        // Trường hợp thanh máu nằm trên Screen-Space Canvas bám theo WorldToScreenPoint
        if (PlayerHealth.Instance != null)
        {
            RectTransform barRt = PlayerHealth.Instance.GetComponentInChildren<RectTransform>();
            if (barRt != null && barRt.GetComponentInParent<Canvas>()?.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                Vector3 screenPos = Camera.main.WorldToScreenPoint(playerTransform.position + new Vector3(0f, -0.65f, 0f));
                if (screenPos.z > 0f)
                    barRt.position = screenPos;
            }
        }
    }

    private void ClampMainCameraInsideMap()
    {
        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic) return;

        float camHalfH = cam.orthographicSize;
        float camHalfW = camHalfH * cam.aspect;

        float minCamX = MinBounds.x + camHalfW;
        float maxCamX = MaxBounds.x - camHalfW;
        float minCamY = MinBounds.y + camHalfH;
        float maxCamY = MaxBounds.y - camHalfH;

        Vector3 camPos = cam.transform.position;
        camPos.x = (minCamX <= maxCamX) ? Mathf.Clamp(camPos.x, minCamX, maxCamX) : 0f;
        camPos.y = (minCamY <= maxCamY) ? Mathf.Clamp(camPos.y, minCamY, maxCamY) : 0f;
        cam.transform.position = camPos;
    }

    /// <summary>
    /// Tính vị trí spawn quái quanh rìa màn hình Player (cách 13m - 19m) và nằm gọn trong biên map.
    /// </summary>
    public Vector2 GetSpawnPositionAroundPlayer(Vector2 playerPos, float minRadius = 13.5f, float maxRadius = 19.5f)
    {
        float margin = 1.2f;
        float minX = MinBounds.x + margin;
        float maxX = MaxBounds.x - margin;
        float minY = MinBounds.y + margin;
        float maxY = MaxBounds.y - margin;

        for (int attempt = 0; attempt < 12; attempt++)
        {
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float dist = Random.Range(minRadius, maxRadius);
            Vector2 candidate = playerPos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * dist;

            if (candidate.x >= minX && candidate.x <= maxX && candidate.y >= minY && candidate.y <= maxY)
                return candidate;
        }

        // Nếu Player đang đứng sát góc map, đẩy góc spawn ngược vào phía trung tâm map
        Vector2 toCenter = (-playerPos).sqrMagnitude > 0.01f ? (-playerPos).normalized : Vector2.right;
        float baseAngle = Mathf.Atan2(toCenter.y, toCenter.x) * Mathf.Rad2Deg;
        float safeAngle = (baseAngle + Random.Range(-65f, 65f)) * Mathf.Deg2Rad;
        Vector2 fallback = playerPos + new Vector2(Mathf.Cos(safeAngle), Mathf.Sin(safeAngle)) * minRadius;

        fallback.x = Mathf.Clamp(fallback.x, minX, maxX);
        fallback.y = Mathf.Clamp(fallback.y, minY, maxY);
        return fallback;
    }

    public void BuildFixedMap()
    {
        int mapIdx = 0;
        if (mapConfigs != null && mapConfigs.Length > 0)
            mapIdx = Mathf.Clamp(PlayerProgressStore.SelectedMapIndex, 0, mapConfigs.Length - 1);

        MapThemeConfig theme = (mapConfigs != null && mapConfigs.Length > 0) ? mapConfigs[mapIdx] : null;

        if (Camera.main != null && theme != null)
            Camera.main.backgroundColor = theme.cameraBackgroundColor;

        // ── Map vẽ tay: có ô nào được vẽ trên Ground_Tilemap_Painted thì dùng nó ──
        bool painted = paintedGround != null && paintedGround.GetUsedTilesCount() > 0;
        UsingPaintedMap = painted;
        if (paintedGround != null)
        {
            Transform paintedGrid = paintedGround.transform.parent != null ? paintedGround.transform.parent : paintedGround.transform;
            paintedGrid.gameObject.SetActive(painted);
        }

        if (painted)
        {
            paintedGround.CompressBounds();
            paintedGround.gameObject.name = "Ground_Tilemap";   // CameraFollow / WaveDirector tìm theo tên này
            Bounds lb = paintedGround.localBounds;
            Vector3 wmin = paintedGround.transform.TransformPoint(lb.min);
            Vector3 wmax = paintedGround.transform.TransformPoint(lb.max);
            MinBounds = new Vector2(Mathf.Min(wmin.x, wmax.x), Mathf.Min(wmin.y, wmax.y));
            MaxBounds = new Vector2(Mathf.Max(wmin.x, wmax.x), Mathf.Max(wmin.y, wmax.y));
            MapCenter = (MinBounds + MaxBounds) * 0.5f;
            BuildBoundaryWalls((MaxBounds.x - MinBounds.x) * 0.5f, (MaxBounds.y - MinBounds.y) * 0.5f);
            if (scatterProps) ScatterDenseBalancedProps(theme, (MaxBounds.x - MinBounds.x) * 0.5f, (MaxBounds.y - MinBounds.y) * 0.5f);
            return;
        }

        float halfW = mapWidth * 0.5f;
        float halfH = mapHeight * 0.5f;
        MapCenter = Vector2.zero;
        MinBounds = new Vector2(-halfW, -halfH);
        MaxBounds = new Vector2(halfW, halfH);

        // Lát nền kín cả phần map chính lẫn phần lề mở rộng bên ngoài để triệt tiêu hoàn toàn nền xanh
        BuildTiledGroundFromSprite(theme != null ? theme.groundSprite : null, halfW + outerVisualMargin, halfH + outerVisualMargin);

        // Dựng tường chặn ngay sát mép map chính
        BuildBoundaryWalls(halfW, halfH);

        // Vật trang trí chỉ rải khi bật scatterProps (mặc định tắt = sàn dungeon trơn)
        if (scatterProps) ScatterDenseBalancedProps(theme, halfW, halfH);
    }

    private void BuildTiledGroundFromSprite(Sprite groundSp, float visualHalfW, float visualHalfH)
    {
        if (groundContainer != null)
            Destroy(groundContainer.gameObject);

        MapThemeConfig th = (mapConfigs != null && mapConfigs.Length > 0)
            ? mapConfigs[Mathf.Clamp(PlayerProgressStore.SelectedMapIndex, 0, mapConfigs.Length - 1)] : null;
        Sprite border = null;   // sàn trơn, không viền trang trí

        // Hệ thống Grid + Tilemap thật (xem TilemapGround.cs)
        groundContainer = TilemapGround.Build(transform, groundSp, border,
            MinBounds, MaxBounds, outerVisualMargin,
            th != null ? th.groundTint : Color.white,
            th != null ? th.groundAltTint : new Color(0.93f, 0.93f, 0.93f, 1f));
    }

    private void BuildBoundaryWalls(float halfW, float halfH)
    {
        if (wallsContainer != null)
            Destroy(wallsContainer.gameObject);

        GameObject root = new GameObject("Map_BoundaryWalls");
        root.transform.SetParent(transform, false);
        wallsContainer = root.transform;

        float thickness = 4f;
        float edgeOffset = 0.2f; // Cho phép Player áp sát mép map
        CreateWallBox("Wall_Top", MapCenter + new Vector2(0f, halfH + edgeOffset + thickness * 0.5f), new Vector2(halfW * 2f + thickness * 2f, thickness));
        CreateWallBox("Wall_Bottom", MapCenter + new Vector2(0f, -halfH - edgeOffset - thickness * 0.5f), new Vector2(halfW * 2f + thickness * 2f, thickness));
        CreateWallBox("Wall_Left", MapCenter + new Vector2(-halfW - edgeOffset - thickness * 0.5f, 0f), new Vector2(thickness, halfH * 2f + thickness * 2f));
        CreateWallBox("Wall_Right", MapCenter + new Vector2(halfW + edgeOffset + thickness * 0.5f, 0f), new Vector2(thickness, halfH * 2f + thickness * 2f));
    }

    private void CreateWallBox(string wallName, Vector2 center, Vector2 size)
    {
        GameObject w = new GameObject(wallName);
        w.transform.SetParent(wallsContainer, false);
        w.transform.position = center;
        BoxCollider2D col = w.AddComponent<BoxCollider2D>();
        col.size = size;
        col.isTrigger = false;
    }

    private void ScatterDenseBalancedProps(MapThemeConfig theme, float halfW, float halfH)
    {
        if (propsContainer != null)
            Destroy(propsContainer.gameObject);

        GameObject root = new GameObject("Map_Decorations");
        root.transform.SetParent(transform, false);
        propsContainer = root.transform;

        if (theme == null || theme.propSprites == null || theme.propSprites.Length == 0) return;

        List<Sprite> validSprites = new List<Sprite>();
        for (int i = 0; i < theme.propSprites.Length; i++)
        {
            if (theme.propSprites[i] != null)
                validSprites.Add(theme.propSprites[i]);
        }
        if (validSprites.Count == 0) return;

        float margin = 1.5f;
        float usableW = (halfW - margin) * 2f;
        float usableH = (halfH - margin) * 2f;

        int cols = Mathf.Max(4, Mathf.RoundToInt(Mathf.Sqrt(propCount * (usableW / usableH))));
        int rows = Mathf.Max(4, Mathf.CeilToInt((float)propCount / cols));
        float stepX = usableW / cols;
        float stepY = usableH / rows;

        List<Vector2> placedPositions = new List<Vector2>(propCount);
        float minDistSq = minSpacingBetweenProps * minSpacingBetweenProps;
        float centerClearSq = clearRadiusAroundCenter * clearRadiusAroundCenter;

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                if (placedPositions.Count >= propCount) break;

                float cellMinX = -halfW + margin + c * stepX;
                float cellMinY = -halfH + margin + r * stepY;

                Vector2 candidate = new Vector2(
                    cellMinX + Random.Range(stepX * 0.15f, stepX * 0.85f),
                    cellMinY + Random.Range(stepY * 0.15f, stepY * 0.85f)
                );

                if (candidate.sqrMagnitude < centerClearSq) continue;

                bool tooClose = false;
                for (int k = placedPositions.Count - 1; k >= Mathf.Max(0, placedPositions.Count - 24); k--)
                {
                    if ((placedPositions[k] - candidate).sqrMagnitude < minDistSq)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose) continue;

                placedPositions.Add(candidate);
                Sprite sp = validSprites[Random.Range(0, validSprites.Count)];
                SpawnSingleProp(sp, candidate);
            }
        }
    }

    private void SpawnSingleProp(Sprite sp, Vector2 pos)
    {
        GameObject prop = new GameObject("MapProp");
        prop.transform.SetParent(propsContainer, false);
        prop.transform.position = new Vector3(pos.x, pos.y, 0f);

        SpriteRenderer sr = prop.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.flipX = Random.value > 0.5f;
        sr.sortingOrder = -5;

        float spriteH = sp.rect.height / sp.pixelsPerUnit;
        float targetH = propWorldHeight * Random.Range(0.85f, 1.25f);
        if (spriteH > 0.001f)
        {
            float s = targetH / spriteH;
            prop.transform.localScale = new Vector3(s, s, 1f);
        }
    }
}