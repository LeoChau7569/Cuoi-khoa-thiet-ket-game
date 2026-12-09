#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Tạo bộ TILESET để vẽ map bằng tay:
///  - Các ô KHỐI MÀU (PNG 16x16 sinh tự động) trong Assets/Sprite/Tiles
///  - Tile asset cho từng khối + 1 ô sàn dungeon dùng sprite có sẵn (tile_dungeon_floor) trong Assets/Tiles
///  - Palette 'Palette_Dungeon' để vẽ trong Window > 2D > Tile Palette
/// Menu: Survivor2D > Tạo Tileset khối màu.  Chạy lại an toàn (không ghi đè file có sẵn).
/// </summary>
public static class TilesetBuilder
{
    public const string SpriteDir = "Assets/Sprite/Tiles";
    public const string TileDir = "Assets/Tiles";
    public const string FloorSpritePath = "Assets/Sprite/Environment/tile_dungeon_floor.png";
    public const string PalettePath = "Assets/Tiles/Palette_Dungeon.prefab";

    private struct Block
    {
        public string name; public Color color; public bool solid;
        public Block(string n, Color c, bool s) { name = n; color = c; solid = s; }
    }

    // solid = true -> có Collider (tường, nước sâu, dung nham chặn đường...)
    private static readonly Block[] Blocks =
    {
        new Block("Stone",   new Color32(86, 88, 100, 255),  false),
        new Block("DarkStone", new Color32(46, 48, 60, 255), false),
        new Block("Wall",    new Color32(70, 62, 84, 255),   true),
        new Block("Brick",   new Color32(120, 70, 52, 255),  true),
        new Block("Grass",   new Color32(70, 130, 62, 255),  false),
        new Block("Sand",    new Color32(196, 174, 108, 255),false),
        new Block("Water",   new Color32(52, 104, 190, 255), true),
        new Block("Ice",     new Color32(150, 210, 236, 255),false),
        new Block("Lava",    new Color32(220, 92, 36, 255),  true),
        new Block("Void",    new Color32(16, 14, 24, 255),   true),
        new Block("Red",     new Color32(200, 56, 60, 255),  false),
        new Block("Blue",    new Color32(60, 90, 200, 255),  false),
        new Block("Green",   new Color32(60, 170, 90, 255),  false),
        new Block("Yellow",  new Color32(226, 196, 60, 255), false),
        new Block("Purple",  new Color32(140, 80, 190, 255), false),
        new Block("White",   new Color32(230, 230, 236, 255),false),
    };

    [MenuItem("Survivor2D/Tạo Tileset khối màu")]
    public static void BuildFromMenu()
    {
        int n = Build();
        EditorUtility.DisplayDialog("Survivor2D", "Đã tạo tileset (" + n + " ô).\n\nMở Window > 2D > Tile Palette, chọn 'Palette_Dungeon', rồi vẽ lên Ground_Tilemap_Painted (và Walls_Tilemap cho tường).", "OK");
    }

    /// <summary>Trả về số Tile asset trong bộ. Không ném lỗi nếu 1 bước phụ thất bại.</summary>
    public static int Build()
    {
        EnsureFolder("Assets/Sprite", "Tiles");
        EnsureFolder("Assets", "Tiles");

        var tiles = new List<Tile>();

        // 1) Ô sàn dungeon dùng sprite có sẵn
        Sprite floor = AssetDatabase.LoadAssetAtPath<Sprite>(FloorSpritePath);
        if (floor != null)
            tiles.Add(GetOrCreateTile("Floor_Dungeon", floor, false));

        // 2) Các khối màu
        foreach (Block b in Blocks)
        {
            string png = SpriteDir + "/Block_" + b.name + ".png";
            if (!File.Exists(png)) WriteBlockPng(png, b.color);
        }
        AssetDatabase.Refresh();
        foreach (Block b in Blocks)
        {
            string png = SpriteDir + "/Block_" + b.name + ".png";
            ConfigureSpriteImport(png);
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(png);
            if (sp != null) tiles.Add(GetOrCreateTile("Block_" + b.name, sp, b.solid));
        }
        AssetDatabase.SaveAssets();

        try { BuildPalette(tiles); }
        catch (Exception ex) { Debug.LogWarning("[Tileset] Không tạo được palette tự động: " + ex.Message + "\nBạn có thể tạo palette thủ công trong Tile Palette rồi kéo các Tile trong " + TileDir + " vào."); }

        return tiles.Count;
    }

    // ───────── helpers ─────────
    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            AssetDatabase.CreateFolder(parent, name);
    }

    private static void WriteBlockPng(string path, Color c)
    {
        const int N = 16;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        Color light = Color.Lerp(c, Color.white, 0.22f);
        Color dark = Color.Lerp(c, Color.black, 0.30f);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                Color px = c;
                if (x == 0 || y == N - 1) px = light;        // viền sáng trái + trên
                if (x == N - 1 || y == 0) px = dark;         // viền tối phải + dưới
                tex.SetPixel(x, y, px);
            }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    private static void ConfigureSpriteImport(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;
        bool dirty = false;
        if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
        if (imp.spritePixelsToUnits != 16f) { imp.spritePixelsToUnits = 16f; dirty = true; }   // 16px = 1 đơn vị = đúng 1 ô lưới
        if (imp.filterMode != FilterMode.Point) { imp.filterMode = FilterMode.Point; dirty = true; }
        if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
        if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
        if (dirty) imp.SaveAndReimport();
    }

    private static Tile GetOrCreateTile(string name, Sprite sprite, bool solid)
    {
        string path = TileDir + "/Tile_" + name + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (existing != null) return existing;

        var t = ScriptableObject.CreateInstance<Tile>();
        t.sprite = sprite;
        t.colliderType = solid ? Tile.ColliderType.Grid : Tile.ColliderType.None;
        // Sprite sàn 256px (ppu 256) đã đúng 1 đơn vị; sprite khác lớn hơn thì thu về 1 ô
        float w = sprite.rect.width / sprite.pixelsPerUnit, h = sprite.rect.height / sprite.pixelsPerUnit;
        if (w > 0.01f && h > 0.01f && (Mathf.Abs(w - 1f) > 0.01f || Mathf.Abs(h - 1f) > 0.01f))
            t.transform = Matrix4x4.Scale(new Vector3(1f / w, 1f / h, 1f));
        AssetDatabase.CreateAsset(t, path);
        return t;
    }

    private static void BuildPalette(List<Tile> tiles)
    {
        if (File.Exists(PalettePath)) return;

        var grid = new GameObject("Palette_Dungeon");
        grid.AddComponent<Grid>().cellSize = Vector3.one;
        var layer = new GameObject("Layer1");
        layer.transform.SetParent(grid.transform, false);
        var map = layer.AddComponent<Tilemap>();
        layer.AddComponent<TilemapRenderer>();

        int cols = 6;
        for (int i = 0; i < tiles.Count; i++)
            map.SetTile(new Vector3Int(i % cols, -(i / cols), 0), tiles[i]);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(grid, PalettePath);
        UnityEngine.Object.DestroyImmediate(grid);

        // Đánh dấu là palette (GridPalette) - dùng reflection để không phụ thuộc phiên bản package
        Type gpType = null;
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            gpType = asm.GetType("UnityEditor.GridPalette");
            if (gpType != null) break;
        }
        if (gpType != null && prefab != null)
        {
            var gp = ScriptableObject.CreateInstance(gpType);
            gp.name = "Palette Settings";
            AssetDatabase.AddObjectToAsset(gp, prefab);
            AssetDatabase.SaveAssets();
        }
    }
}
#endif
