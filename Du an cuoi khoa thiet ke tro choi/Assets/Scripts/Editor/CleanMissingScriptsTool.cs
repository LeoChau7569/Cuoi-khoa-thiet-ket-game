#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class CleanMissingScriptsTool
{
    [MenuItem("Tools/Survivor2D/Compress All Heavy Textures (Fix 3.2GB VRAM)")]
    public static void CompressAllTextures()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" });
        int count = 0;

        try
        {
            AssetDatabase.StartAssetEditing();
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;

                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex == null) continue;

                // Bỏ qua font atlas của TextMeshPro
                if (path.Contains("TextMesh Pro") || path.EndsWith(".ttf") || path.EndsWith(".otf"))
                    continue;

                if (tex.width > 512 || tex.height > 512 || imp.maxTextureSize > 512 || imp.textureCompression == TextureImporterCompression.Uncompressed)
                {
                    imp.maxTextureSize = 512;
                    imp.textureCompression = TextureImporterCompression.Compressed;
                    imp.crunchedCompression = true;
                    imp.compressionQuality = 75;
                    imp.mipmapEnabled = false;
                    imp.SaveAndReimport();
                    count++;
                }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[CompressTextures] Hoàn tất! Đã nén và hạ MaxSize xuống 512 cho {count} tấm ảnh nặng.");
    }
}
#endif