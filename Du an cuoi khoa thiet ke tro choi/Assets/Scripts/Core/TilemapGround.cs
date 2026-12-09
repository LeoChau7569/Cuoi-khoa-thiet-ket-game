using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Dựng nền map bằng hệ thống Grid + Tilemap thật (thay cho hàng nghìn SpriteRenderer lẻ).
/// - Grid cell = đúng kích thước 1 ô sprite nền.
/// - "Ground_Tilemap" (CameraFollow / WaveDirector tìm theo tên này) lát kín vùng nhìn thấy,
///   xen kẽ 2 biến thể màu (bàn cờ nhẹ) để thấy rõ lưới.
/// - "Border_Tilemap" lát viền tường bao quanh vùng chơi bằng sprite tường.
/// </summary>
public static class TilemapGround
{
    public static Transform Build(Transform parent, Sprite groundSprite, Sprite borderSprite,
                                  Vector2 playMin, Vector2 playMax, float visualMargin, Color tint, Color altTint)
    {
        var gridGo = new GameObject("Map_Grid");
        gridGo.transform.SetParent(parent, false);
        var grid = gridGo.AddComponent<Grid>();

        if (groundSprite == null) return gridGo.transform;

        float cellW = groundSprite.rect.width / groundSprite.pixelsPerUnit;
        float cellH = groundSprite.rect.height / groundSprite.pixelsPerUnit;
        if (cellW < 0.1f || cellH < 0.1f) { cellW = cellH = 2.56f; }
        grid.cellSize = new Vector3(cellW, cellH, 0f);

        // ---------- Ground ----------
        var groundGo = new GameObject("Ground_Tilemap");
        groundGo.transform.SetParent(gridGo.transform, false);
        var ground = groundGo.AddComponent<Tilemap>();
        var gr = groundGo.AddComponent<TilemapRenderer>();
        gr.sortingOrder = -20;
        gr.mode = TilemapRenderer.Mode.Chunk;

        var tileA = MakeTile(groundSprite, tint);
        var tileB = MakeTile(groundSprite, altTint);

        int minX = Mathf.FloorToInt((playMin.x - visualMargin) / cellW);
        int maxX = Mathf.CeilToInt((playMax.x + visualMargin) / cellW);
        int minY = Mathf.FloorToInt((playMin.y - visualMargin) / cellH);
        int maxY = Mathf.CeilToInt((playMax.y + visualMargin) / cellH);

        int w = maxX - minX, h = maxY - minY;
        var positions = new Vector3Int[w * h];
        var tiles = new TileBase[w * h];
        int n = 0;
        for (int y = minY; y < maxY; y++)
            for (int x = minX; x < maxX; x++)
            {
                positions[n] = new Vector3Int(x, y, 0);
                tiles[n] = (((x + y) & 1) == 0) ? tileA : tileB;
                n++;
            }
        ground.SetTiles(positions, tiles);
        ground.CompressBounds();

        // ---------- Border (viền tường) ----------
        if (borderSprite != null)
        {
            var borderGo = new GameObject("Border_Tilemap");
            borderGo.transform.SetParent(gridGo.transform, false);
            var border = borderGo.AddComponent<Tilemap>();
            var br = borderGo.AddComponent<TilemapRenderer>();
            br.sortingOrder = -15;
            var bt = MakeTile(borderSprite, new Color(0.85f, 0.85f, 0.95f, 1f));
            // Sprite tường lớn hơn ô nền -> đặt cách ô nền, thu nhỏ bằng ma trận để vừa 1 ô
            float sx = cellW / (borderSprite.rect.width / borderSprite.pixelsPerUnit);
            float sy = cellH / (borderSprite.rect.height / borderSprite.pixelsPerUnit);
            int bMinX = Mathf.FloorToInt(playMin.x / cellW) - 1, bMaxX = Mathf.CeilToInt(playMax.x / cellW);
            int bMinY = Mathf.FloorToInt(playMin.y / cellH) - 1, bMaxY = Mathf.CeilToInt(playMax.y / cellH);
            for (int x = bMinX; x <= bMaxX; x++)
            {
                SetBorder(border, bt, x, bMinY, sx, sy);
                SetBorder(border, bt, x, bMaxY, sx, sy);
            }
            for (int y = bMinY + 1; y < bMaxY; y++)
            {
                SetBorder(border, bt, bMinX, y, sx, sy);
                SetBorder(border, bt, bMaxX, y, sx, sy);
            }
        }
        return gridGo.transform;
    }

    private static void SetBorder(Tilemap map, Tile t, int x, int y, float sx, float sy)
    {
        var p = new Vector3Int(x, y, 0);
        map.SetTile(p, t);
        map.SetTransformMatrix(p, Matrix4x4.Scale(new Vector3(sx, sy, 1f)));
    }

    private static Tile MakeTile(Sprite s, Color c)
    {
        var t = ScriptableObject.CreateInstance<Tile>();
        t.sprite = s;
        t.color = c;
        t.colliderType = Tile.ColliderType.None;
        return t;
    }
}
