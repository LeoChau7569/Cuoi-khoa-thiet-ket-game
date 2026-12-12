#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Cửa sổ làm map: tạo scene map mới từ mẫu, đổ sàn + tường viền mẫu, mở Tile Palette, đặt điểm rương / điểm xuất hiện Player.
/// Menu: Survivor2D > Map > Cửa sổ làm map.
/// </summary>
public class MapTemplateWindow : EditorWindow
{
    const string GameRootPath = "Assets/Prefab/GameRoot.prefab";
    const string MapsDir = "Assets/Scenes/Maps";
    const string GroundName = "Ground_Tilemap_Painted";
    const string WallsName = "Walls_Tilemap";

    int width = 40, height = 40;
    bool addWalls = true;
    string newMapName = "Map_Moi";
    Vector2 scroll;

    [MenuItem("Survivor2D/Map/Cửa sổ làm map")]
    public static void Open()
    {
        var w = GetWindow<MapTemplateWindow>("Làm Map");
        w.minSize = new Vector2(380, 520);
    }

    void OnGUI()
    {
        scroll = EditorGUILayout.BeginScrollView(scroll);

        EditorGUILayout.HelpBox(
            "CÁCH VẼ MAP:\n" +
            "1. Bấm 'Tạo scene map mới từ mẫu' (hoặc mở scene có GameRoot rồi bấm 'Đổ sàn mẫu').\n" +
            "2. Bấm 'Mở Tile Palette', chọn palette 'Palette_Dungeon'.\n" +
            "3. Chọn ô trong palette, vẽ lên '" + GroundName + "' (sàn) hoặc '" + WallsName + "' (tường, có va chạm).\n" +
            "4. Bấm Play: biên map = vùng sàn bạn đã vẽ.", MessageType.Info);

        EditorGUILayout.LabelField("Kích thước sàn mẫu (ô)", EditorStyles.boldLabel);
        width = Mathf.Clamp(EditorGUILayout.IntField("Rộng", width), 8, 300);
        height = Mathf.Clamp(EditorGUILayout.IntField("Cao", height), 8, 300);
        addWalls = EditorGUILayout.Toggle("Thêm tường viền", addWalls);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("1. Scene", EditorStyles.boldLabel);
        newMapName = EditorGUILayout.TextField("Tên map mới", newMapName);
        if (GUILayout.Button("Tạo scene map mới từ mẫu", GUILayout.Height(28))) { CreateNewMapScene(); GUIUtility.ExitGUI(); }
        if (GUILayout.Button("Đổ sàn mẫu lên scene đang mở")) FillTemplate();
        if (GUILayout.Button("Xóa toàn bộ ô đã vẽ (sàn + tường)")) ClearTiles();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("2. Vẽ", EditorStyles.boldLabel);
        if (GUILayout.Button("Mở Tile Palette + chọn tilemap sàn", GUILayout.Height(28))) OpenPalette();
        if (GUILayout.Button("Chọn tilemap tường")) SelectTilemap(WallsName);
        if (GUILayout.Button("Tạo lại tileset khối màu / palette")) TilesetBuilder.Build();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("3. Đặt vị trí", EditorStyles.boldLabel);
        if (GUILayout.Button("Thêm điểm spawn RƯƠNG tại giữa Scene view")) AddPoint<ChestSpawnPoint>("ChestPoint", "ChestSpawnPoints");
        if (GUILayout.Button("Đặt điểm xuất hiện PLAYER tại giữa Scene view")) PlacePlayerSpawn();
        EditorGUILayout.HelpBox("Chỉnh vị trí: chọn object ChestPoint_x / PlayerSpawn trong Hierarchy rồi kéo trong Scene view. 'weight' trên ChestSpawnPoint = độ ưu tiên (0 = tắt điểm).", MessageType.None);

        EditorGUILayout.EndScrollView();
    }

    // ---------------- Scene ----------------
    void CreateNewMapScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var rootPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameRootPath);
        if (rootPrefab == null)
        {
            EditorUtility.DisplayDialog("Survivor2D", "Chưa có " + GameRootPath + ".\nHãy chạy Survivor2D > Build Game (chạy 1 lần) trước.", "OK");
            return;
        }

        Directory.CreateDirectory(MapsDir);
        string safe = string.IsNullOrWhiteSpace(newMapName) ? "Map_Moi" : newMapName.Trim().Replace(' ', '_');
        string path = AssetDatabase.GenerateUniqueAssetPath(MapsDir + "/" + safe + ".unity");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        PrefabUtility.InstantiatePrefab(rootPrefab, scene);
        FillTemplate();
        EditorSceneManager.SaveScene(scene, path);
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("Survivor2D",
            "Đã tạo " + path + "\n\nĐể chơi thử: mở scene này rồi bấm Play (hoặc Survivor2D > Test Mode).\nĐể game nạp map này từ menu, cần thêm scene vào Build Settings và trỏ nút chơi tới nó.", "OK");
    }

    static Tilemap FindTilemap(string name)
    {
        foreach (var tm in Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (tm.gameObject.name == name) return tm;
        return null;
    }

    void FillTemplate()
    {
        TilesetBuilder.Build();
        Tilemap ground = FindTilemap(GroundName), walls = FindTilemap(WallsName);
        if (ground == null)
        {
            EditorUtility.DisplayDialog("Survivor2D", "Scene này không có '" + GroundName + "'.\nMở scene có GameRoot (vd GameTest) hoặc dùng 'Tạo scene map mới từ mẫu'.", "OK");
            return;
        }

        var floor = AssetDatabase.LoadAssetAtPath<TileBase>(TilesetBuilder.TileDir + "/Tile_Floor_Dungeon.asset")
                    ?? AssetDatabase.LoadAssetAtPath<TileBase>(TilesetBuilder.TileDir + "/Tile_Stone.asset");
        var wall = AssetDatabase.LoadAssetAtPath<TileBase>(TilesetBuilder.TileDir + "/Tile_Wall.asset");
        if (floor == null) { EditorUtility.DisplayDialog("Survivor2D", "Chưa có tile sàn. Bấm 'Tạo lại tileset'.", "OK"); return; }

        Undo.RegisterCompleteObjectUndo(ground, "Đổ sàn mẫu");
        if (walls != null) Undo.RegisterCompleteObjectUndo(walls, "Đổ tường mẫu");
        ground.ClearAllTiles();
        if (walls != null) walls.ClearAllTiles();

        int x0 = -width / 2, y0 = -height / 2;
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                ground.SetTile(new Vector3Int(x0 + x, y0 + y, 0), floor);

        if (addWalls && walls != null && wall != null)
        {
            for (int x = -1; x <= width; x++)
            {
                walls.SetTile(new Vector3Int(x0 + x, y0 - 1, 0), wall);
                walls.SetTile(new Vector3Int(x0 + x, y0 + height, 0), wall);
            }
            for (int y = 0; y < height; y++)
            {
                walls.SetTile(new Vector3Int(x0 - 1, y0 + y, 0), wall);
                walls.SetTile(new Vector3Int(x0 + width, y0 + y, 0), wall);
            }
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = ground.gameObject;
    }

    void ClearTiles()
    {
        Tilemap ground = FindTilemap(GroundName), walls = FindTilemap(WallsName);
        if (ground != null) { Undo.RegisterCompleteObjectUndo(ground, "Xóa sàn"); ground.ClearAllTiles(); }
        if (walls != null) { Undo.RegisterCompleteObjectUndo(walls, "Xóa tường"); walls.ClearAllTiles(); }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    // ---------------- Vẽ ----------------
    static void SelectTilemap(string name)
    {
        var tm = FindTilemap(name);
        if (tm == null) { EditorUtility.DisplayDialog("Survivor2D", "Không thấy '" + name + "' trong scene đang mở.", "OK"); return; }
        Selection.activeGameObject = tm.gameObject;
        EditorGUIUtility.PingObject(tm.gameObject);
    }

    static void OpenPalette()
    {
        SelectTilemap(GroundName);
        EditorApplication.ExecuteMenuItem("Window/2D/Tile Palette");
        var pal = AssetDatabase.LoadAssetAtPath<GameObject>(TilesetBuilder.PalettePath);
        if (pal != null) EditorGUIUtility.PingObject(pal);
    }

    // ---------------- Vị trí ----------------
    static Vector3 SceneCenter()
    {
        var sv = SceneView.lastActiveSceneView;
        Vector3 p = sv != null ? sv.pivot : Vector3.zero;
        return new Vector3(Mathf.Round(p.x * 2f) / 2f, Mathf.Round(p.y * 2f) / 2f, 0f);
    }

    static void AddPoint<T>(string prefix, string parentName) where T : Component
    {
        GameObject parent = GameObject.Find(parentName);
        if (parent == null) parent = new GameObject(parentName);

        var go = new GameObject(prefix + "_" + (parent.transform.childCount + 1));
        go.transform.SetParent(parent.transform, true);
        go.transform.position = SceneCenter();
        go.AddComponent<T>();
        Undo.RegisterCreatedObjectUndo(go, "Thêm điểm");
        Selection.activeGameObject = go;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    static void PlacePlayerSpawn()
    {
        var existing = Object.FindFirstObjectByType<PlayerSpawnPoint>();
        GameObject go = existing != null ? existing.gameObject : new GameObject("PlayerSpawn");
        if (existing == null) { go.AddComponent<PlayerSpawnPoint>(); Undo.RegisterCreatedObjectUndo(go, "Điểm Player"); }
        else Undo.RecordObject(go.transform, "Đổi điểm Player");
        go.transform.position = SceneCenter();
        Selection.activeGameObject = go;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }
}
#endif
