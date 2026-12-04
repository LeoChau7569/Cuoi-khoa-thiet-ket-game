using UnityEngine;
using UnityEngine.Tilemaps;

public class ProceduralMapBuilder : MonoBehaviour
{
    public static Bounds WorldMapBounds { get; private set; }
    public static bool HasWorldBounds { get; private set; }

    [Header("Nhân bản Map hiện tại lên 4x4")]
    [SerializeField] private int scaleMultiplier = 4;
    [SerializeField] private Tilemap groundTilemap;
    [SerializeField] private TileBase[] grassTiles;
    [SerializeField] private TileBase[] decorTiles;

    [Header("Khoảng cách lùi vào so với mép cỏ (chống lộ viền xanh)")]
    [SerializeField] private float innerBorderPadding = 3.0f;

    private void Awake()
    {
        if (groundTilemap == null)
        {
            GameObject mapObj = GameObject.Find("Ground_Tilemap");
            if (mapObj != null) groundTilemap = mapObj.GetComponent<Tilemap>();
        }

        ExpandExistingMapTo4x4();
        BuildBoundaryWalls();
    }

    private void ExpandExistingMapTo4x4()
    {
        if (groundTilemap == null) return;

        groundTilemap.CompressBounds();
        BoundsInt origBounds = groundTilemap.cellBounds;

        // 1. Dùng GetTilesBlock + SetTilesBlock nạp 1 lần duy nhất (nhanh gấp 500 lần SetTile từng ô)
        if (origBounds.size.x > 2 && origBounds.size.y > 2)
        {
            int w = origBounds.size.x;
            int h = origBounds.size.y;
            TileBase[] origTiles = groundTilemap.GetTilesBlock(origBounds);

            int newW = w * scaleMultiplier;
            int newH = h * scaleMultiplier;
            int startX = -newW / 2;
            int startY = -newH / 2;

            TileBase[] newTiles = new TileBase[newW * newH];
            for (int y = 0; y < newH; y++)
            {
                int srcY = y % h;
                int dstRow = y * newW;
                int srcRow = srcY * w;
                for (int x = 0; x < newW; x++)
                {
                    newTiles[dstRow + x] = origTiles[srcRow + (x % w)];
                }
            }

            groundTilemap.ClearAllTiles();
            BoundsInt targetArea = new BoundsInt(startX, startY, 0, newW, newH, 1);
            groundTilemap.SetTilesBlock(targetArea, newTiles);
        }
        // 2. Dự phòng nếu Tilemap ban đầu trống và có kéo Grass Tiles
        else if (grassTiles != null && grassTiles.Length > 0)
        {
            int size = 24 * scaleMultiplier;
            int half = size / 2;
            TileBase[] newTiles = new TileBase[size * size];

            for (int i = 0; i < newTiles.Length; i++)
            {
                TileBase chosen = grassTiles[Random.Range(0, grassTiles.Length)];
                if (decorTiles != null && decorTiles.Length > 0 && Random.value < 0.06f)
                    chosen = decorTiles[Random.Range(0, decorTiles.Length)];
                newTiles[i] = chosen;
            }

            BoundsInt targetArea = new BoundsInt(-half, -half, 0, size, size, 1);
            groundTilemap.SetTilesBlock(targetArea, newTiles);
        }

        groundTilemap.CompressBounds();
        if (groundTilemap.TryGetComponent(out TilemapRenderer tr))
        {
            Bounds rawBounds = tr.bounds;
            Vector3 safeSize = new Vector3(
                Mathf.Max(12f, rawBounds.size.x - innerBorderPadding * 2f),
                Mathf.Max(12f, rawBounds.size.y - innerBorderPadding * 2f),
                rawBounds.size.z
            );
            WorldMapBounds = new Bounds(rawBounds.center, safeSize);
            HasWorldBounds = true;
        }
    }

    private void BuildBoundaryWalls()
    {
        if (!HasWorldBounds) return;

        Transform oldWalls = transform.Find("Map_BoundaryWalls_4x4");
        if (oldWalls != null) Destroy(oldWalls.gameObject);

        GameObject wallRoot = new GameObject("Map_BoundaryWalls_4x4");
        wallRoot.transform.SetParent(transform, false);

        float thickness = 6f;
        float w = WorldMapBounds.size.x + thickness * 2f;
        float h = WorldMapBounds.size.y + thickness * 2f;
        Vector2 c = WorldMapBounds.center;

        CreateWallSegment(wallRoot.transform, "Wall_Top", new Vector2(c.x, WorldMapBounds.max.y + thickness * 0.5f), new Vector2(w, thickness));
        CreateWallSegment(wallRoot.transform, "Wall_Bottom", new Vector2(c.x, WorldMapBounds.min.y - thickness * 0.5f), new Vector2(w, thickness));
        CreateWallSegment(wallRoot.transform, "Wall_Left", new Vector2(WorldMapBounds.min.x - thickness * 0.5f, c.y), new Vector2(thickness, h));
        CreateWallSegment(wallRoot.transform, "Wall_Right", new Vector2(WorldMapBounds.max.x + thickness * 0.5f, c.y), new Vector2(thickness, h));
    }

    private void CreateWallSegment(Transform parent, string wallName, Vector2 pos, Vector2 size)
    {
        GameObject obj = new GameObject(wallName);
        obj.transform.SetParent(parent, false);
        obj.transform.position = pos;
        BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
        col.size = size;
    }
}