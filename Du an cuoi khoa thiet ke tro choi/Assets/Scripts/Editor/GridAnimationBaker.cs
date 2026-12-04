using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public class GridAnimationBaker : EditorWindow
{
    private Texture2D sourceSheet;
    private int columns = 4;
    private int rows = 4;
    private int pixelsPerUnit = 32;
    private float frameRate = 8f;
    private string outputFolder = "Assets/_Project/Animations/AutoBaked";
    private string clipPrefix = "Boss_Map1";
    private string rowNamesCsv = "Idle,Move,CastSkill,Defeat";
    private bool generateAnimatorController = true;

    [MenuItem("Tools/Survivor2D/Bake Grid Sheet To Animations")]
    public static void OpenWindow()
    {
        GetWindow<GridAnimationBaker>("Grid Anim Baker");
    }

    private void OnGUI()
    {
        GUILayout.Label("Tự Cắt Lưới Sprite Sheet & Sinh Animation (.anim)", EditorStyles.boldLabel);
        EditorGUILayout.Space(4);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Preset: Player (4 Hướng)"))
        {
            columns = 4;
            rows = 4;
            frameRate = 9f;
            clipPrefix = "Player1";
            rowNamesCsv = "Move_Down,Move_Right,Move_Left,Move_Up";
            outputFolder = "Assets/_Project/Animations/Players";
        }
        if (GUILayout.Button("Preset: Quái / Elite"))
        {
            columns = 4;
            rows = 4;
            frameRate = 8f;
            clipPrefix = "Enemy_Map1";
            rowNamesCsv = "Idle,Move,Attack,Defeat";
            outputFolder = "Assets/_Project/Animations/Enemies";
        }
        if (GUILayout.Button("Preset: Boss (5 Map)"))
        {
            columns = 4;
            rows = 4;
            frameRate = 8f;
            clipPrefix = "Boss_Map1";
            rowNamesCsv = "Idle,Move,CastSkill,Defeat";
            outputFolder = "Assets/_Project/Animations/Bosses";
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(6);

        sourceSheet = (Texture2D)EditorGUILayout.ObjectField("Sprite Sheet (đã tách nền)", sourceSheet, typeof(Texture2D), false);
        columns = EditorGUILayout.IntSlider("Số cột (Columns)", columns, 1, 16);
        rows = EditorGUILayout.IntSlider("Số hàng (Rows)", rows, 1, 16);
        pixelsPerUnit = EditorGUILayout.IntField("Pixels Per Unit", pixelsPerUnit);
        frameRate = EditorGUILayout.FloatField("FPS mỗi clip", frameRate);

        clipPrefix = EditorGUILayout.TextField("Tiền tố tên file", clipPrefix);
        rowNamesCsv = EditorGUILayout.TextField("Tên từng hàng (cách nhau dấu ,)", rowNamesCsv);
        outputFolder = EditorGUILayout.TextField("Thư mục lưu (.anim)", outputFolder);
        generateAnimatorController = EditorGUILayout.Toggle("Tạo AnimatorController tự nối State", generateAnimatorController);

        EditorGUILayout.Space(8);

        GUI.enabled = sourceSheet != null;
        if (GUILayout.Button("Cắt Sprite & Sinh Animation Ngay", GUILayout.Height(36)))
        {
            BakeSheet();
        }
        GUI.enabled = true;
    }

    private void BakeSheet()
    {
        string assetPath = AssetDatabase.GetAssetPath(sourceSheet);
        if (string.IsNullOrEmpty(assetPath)) return;

        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.spritePixelsPerUnit = Mathf.Max(1, pixelsPerUnit);

        int texW = sourceSheet.width;
        int texH = sourceSheet.height;
        float cellW = (float)texW / columns;
        float cellH = (float)texH / rows;

        List<SpriteMetaData> metas = new List<SpriteMetaData>();
        for (int r = 0; r < rows; r++)
        {
            float yTop = texH - (r * cellH);
            float yBottom = texH - ((r + 1) * cellH);

            for (int c = 0; c < columns; c++)
            {
                float xLeft = c * cellW;
                float xRight = (c + 1) * cellW;

                metas.Add(new SpriteMetaData
                {
                    name = $"{clipPrefix}_R{r}_C{c}",
                    rect = new Rect(xLeft, yBottom, xRight - xLeft, yTop - yBottom),
                    pivot = new Vector2(0.5f, 0.5f),
                    alignment = (int)SpriteAlignment.Center
                });
            }
        }

#pragma warning disable CS0618
        importer.spritesheet = metas.ToArray();
#pragma warning restore CS0618
        EditorUtility.SetDirty(importer);
        importer.SaveAndReimport();

        UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        Dictionary<string, Sprite> spriteMap = new Dictionary<string, Sprite>();
        foreach (var obj in subAssets)
        {
            if (obj is Sprite sp)
                spriteMap[sp.name] = sp;
        }

        if (!Directory.Exists(outputFolder))
            Directory.CreateDirectory(outputFolder);
        AssetDatabase.Refresh();

        string[] customRowNames = rowNamesCsv.Split(',');
        Dictionary<string, AnimationClip> clipsByRowLabel = new Dictionary<string, AnimationClip>(StringComparer.OrdinalIgnoreCase);
        List<AnimationClip> createdClips = new List<AnimationClip>();

        for (int r = 0; r < rows; r++)
        {
            string rowLabel = (r < customRowNames.Length && !string.IsNullOrWhiteSpace(customRowNames[r]))
                ? customRowNames[r].Trim()
                : $"Row_{r + 1}";

            List<Sprite> frames = new List<Sprite>();
            for (int c = 0; c < columns; c++)
            {
                string key = $"{clipPrefix}_R{r}_C{c}";
                if (spriteMap.TryGetValue(key, out Sprite sp) && sp != null)
                    frames.Add(sp);
            }

            if (frames.Count == 0) continue;

            AnimationClip clip = new AnimationClip();
            clip.frameRate = Mathf.Max(1f, frameRate);

            EditorCurveBinding binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[frames.Count];
            float step = 1f / clip.frameRate;
            for (int i = 0; i < frames.Count; i++)
            {
                keyframes[i] = new ObjectReferenceKeyframe { time = i * step, value = frames[i] };
            }

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

            bool isOneShot = rowLabel.IndexOf("Defeat", StringComparison.OrdinalIgnoreCase) >= 0
                          || rowLabel.IndexOf("Die", StringComparison.OrdinalIgnoreCase) >= 0;

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = !isOneShot;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            string clipPath = AssetDatabase.GenerateUniqueAssetPath($"{outputFolder}/{clipPrefix}_{rowLabel}.anim");
            AssetDatabase.CreateAsset(clip, clipPath);
            createdClips.Add(clip);
            clipsByRowLabel[rowLabel] = clip;
        }

        if (generateAnimatorController && createdClips.Count > 0)
        {
            string ctrlPath = AssetDatabase.GenerateUniqueAssetPath($"{outputFolder}/{clipPrefix}_Controller.controller");
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            AnimatorStateMachine rootSm = controller.layers[0].stateMachine;

            controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            controller.AddParameter("CastSkill", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);

            AnimatorState idleState = null;
            AnimatorState moveState = null;
            AnimatorState skillState = null;
            AnimatorState defeatState = null;

            for (int i = 0; i < createdClips.Count; i++)
            {
                AnimationClip c = createdClips[i];
                AnimatorState st = rootSm.AddState(c.name);
                st.motion = c;
                if (i == 0) rootSm.defaultState = st;

                if (c.name.EndsWith("_Idle", StringComparison.OrdinalIgnoreCase)) idleState = st;
                else if (c.name.EndsWith("_Move", StringComparison.OrdinalIgnoreCase)) moveState = st;
                else if (c.name.EndsWith("_CastSkill", StringComparison.OrdinalIgnoreCase) || c.name.EndsWith("_Attack", StringComparison.OrdinalIgnoreCase)) skillState = st;
                else if (c.name.EndsWith("_Defeat", StringComparison.OrdinalIgnoreCase) || c.name.EndsWith("_Die", StringComparison.OrdinalIgnoreCase)) defeatState = st;
            }

            if (idleState != null && moveState != null)
            {
                rootSm.defaultState = idleState;
                var toMove = idleState.AddTransition(moveState);
                toMove.hasExitTime = false;
                toMove.duration = 0.05f;
                toMove.AddCondition(AnimatorConditionMode.If, 0, "IsMoving");

                var toIdle = moveState.AddTransition(idleState);
                toIdle.hasExitTime = false;
                toIdle.duration = 0.05f;
                toIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsMoving");
            }

            if (skillState != null)
            {
                var anyToSkill = rootSm.AddAnyStateTransition(skillState);
                anyToSkill.hasExitTime = false;
                anyToSkill.duration = 0.05f;
                anyToSkill.AddCondition(AnimatorConditionMode.If, 0, "CastSkill");

                AnimatorState returnTarget = moveState != null ? moveState : idleState;
                if (returnTarget != null)
                {
                    var skillDone = skillState.AddTransition(returnTarget);
                    skillDone.hasExitTime = true;
                    skillDone.exitTime = 0.95f;
                    skillDone.duration = 0.05f;
                }
            }

            if (defeatState != null)
            {
                var anyToDie = rootSm.AddAnyStateTransition(defeatState);
                anyToDie.hasExitTime = false;
                anyToDie.duration = 0.05f;
                anyToDie.AddCondition(AnimatorConditionMode.If, 0, "Die");
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[GridAnimationBaker] Đã sinh {createdClips.Count} clip + Controller từ '{sourceSheet.name}' tại '{outputFolder}'.");
    }
}