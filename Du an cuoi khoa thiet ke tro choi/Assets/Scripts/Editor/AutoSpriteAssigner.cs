using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class AutoSpriteAssigner
{
    private const string PrefabRoot = "Assets/Prefab";
    private static readonly string[] SpriteRoots = { "Assets/Sprite", "Assets/Resources/Sprites" };
    private const string ReportFileName = "SpriteAssignReport.txt";

    // Bảng ánh xạ cứng 1-1: "Tên Prefab" -> "Tên Sprite chính xác"
    // Chỉ những Prefab có trong bảng này mới được thay đổi.
    private static readonly Dictionary<string, string> ExactPrefabMap = new(StringComparer.OrdinalIgnoreCase)
    {
        { "EXP_Gem", "gem_exp_small_0" },
        { "Health_Orb", "item_heal_0" },
        { "TreasureChest", "chest_closed_0" },
        { "Enemy_Normal", "enemy_swarmer_0" },
        // Bỏ comment dòng dưới nếu muốn đổi đạn cơ bản từ projectile_bolt_0 sang bullet_basic_0:
        // { "Bullet_Basic", "bullet_basic_0" },
    };

    [MenuItem("Tools/Auto Assign Sprites/1. Dry Run - Xem toàn bộ Prefab & Kế hoạch gắn")]
    public static void DryRunPrefabs() => ProcessPrefabs(applyChanges: false);

    [MenuItem("Tools/Auto Assign Sprites/2. Thực thi gắn theo bảng ánh xạ 1-1")]
    public static void AssignToPrefabs() => ProcessPrefabs(applyChanges: true);

    private static void ProcessPrefabs(bool applyChanges)
    {
        var sprites = LoadAllSpritesByName();
        var report = new StringBuilder();

        report.AppendLine($"=== BÁO CÁO PREFAB ({(applyChanges ? "ĐÃ GHI ĐÈ" : "DRY RUN - CHỈ QUÉT")}) ===\n");

        int updatedPrefabs = 0;
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabRoot });

        foreach (string guid in prefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string prefabName = Path.GetFileNameWithoutExtension(path);
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(path);
            bool modified = false;

            try
            {
                SpriteRenderer[] renderers = prefabRoot.GetComponentsInChildren<SpriteRenderer>(true);
                if (renderers.Length == 0)
                {
                    report.AppendLine($"[KHÔNG CÓ SR] {path}");
                    continue;
                }

                bool hasRule = ExactPrefabMap.TryGetValue(prefabName, out string targetSpriteName);
                Sprite targetSprite = (hasRule && sprites.TryGetValue(targetSpriteName, out Sprite s)) ? s : null;

                foreach (SpriteRenderer sr in renderers)
                {
                    string oldName = sr.sprite != null ? sr.sprite.name : "NULL";

                    if (hasRule && targetSprite != null)
                    {
                        if (sr.sprite != targetSprite)
                        {
                            string line = $"[SẼ GẮN] {path} :: {sr.gameObject.name} | {oldName} -> {targetSprite.name}";
                            report.AppendLine(line);
                            Debug.Log(line);

                            if (applyChanges)
                            {
                                sr.sprite = targetSprite;
                                modified = true;
                            }
                        }
                        else
                        {
                            report.AppendLine($"[ĐÃ KHỚP] {path} :: {sr.gameObject.name} | {oldName}");
                        }
                    }
                    else
                    {
                        string status = (sr.sprite == null || oldName.StartsWith("ph_", StringComparison.OrdinalIgnoreCase))
                            ? "[CẦN CHÚ Ý - NULL/PH]"
                            : "[GIỮ NGUYÊN]";
                        report.AppendLine($"{status} {path} :: {sr.gameObject.name} | Hiện tại: {oldName}");
                    }
                }

                if (applyChanges && modified)
                {
                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, path);
                    updatedPrefabs++;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        if (applyChanges) AssetDatabase.SaveAssets();

        report.AppendLine($"\n=== TỔNG KẾT: Đã lưu {updatedPrefabs} Prefab ===");
        string fullPath = Path.Combine(Directory.GetCurrentDirectory(), ReportFileName);
        File.WriteAllText(fullPath, report.ToString(), Encoding.UTF8);
        Debug.Log($"[AutoSpriteAssigner] Đã xuất báo cáo tại: {fullPath}");
    }

    private static Dictionary<string, Sprite> LoadAllSpritesByName()
    {
        var map = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        foreach (string root in SpriteRoots)
        {
            if (!AssetDatabase.IsValidFolder(root)) continue;
            foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { root }))
            {
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid));
                if (sprite != null && !map.ContainsKey(sprite.name))
                    map[sprite.name] = sprite;
            }
        }
        return map;
    }
}
