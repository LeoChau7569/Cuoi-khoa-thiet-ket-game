#if UNITY_EDITOR
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

public static class AudioMixerSetupEditor
{
    [MenuItem("Tools/Survivor2D/Generate & Bind GameAudioMixer")]
    public static void GenerateAndBindMixer()
    {
        string folderPath = "Assets/_Project/Audio";
        if (!AssetDatabase.IsValidFolder("Assets/_Project"))
            AssetDatabase.CreateFolder("Assets", "_Project");
        if (!AssetDatabase.IsValidFolder(folderPath))
            AssetDatabase.CreateFolder("Assets/_Project", "Audio");

        string assetPath = folderPath + "/GameAudioMixer.mixer";

        System.Type controllerType = typeof(Editor).Assembly.GetType("UnityEditor.Audio.AudioMixerController");
        if (controllerType == null)
        {
            Debug.LogError("Không tìm thấy AudioMixerController trong phiên bản Unity hiện tại.");
            return;
        }

        MethodInfo createMethod = controllerType.GetMethod("CreateMixerControllerAtPath", BindingFlags.Public | BindingFlags.Static);
        AudioMixer mixer = createMethod.Invoke(null, new object[] { assetPath }) as AudioMixer;
        if (mixer == null)
        {
            Debug.LogError("Không thể khởi tạo GameAudioMixer.");
            return;
        }

        AudioMixerGroup master = mixer.FindMatchingGroups("Master")[0];

        AudioMixerGroup music = CreateSubGroup(controllerType, mixer, master, "Music");
        AudioMixerGroup menuMusic = CreateSubGroup(controllerType, mixer, music, "MenuMusic");
        AudioMixerGroup gameplayMusic = CreateSubGroup(controllerType, mixer, music, "GameplayMusic");
        AudioMixerGroup bossMusic = CreateSubGroup(controllerType, mixer, music, "BossMusic");

        AudioMixerGroup gameplaySfx = CreateSubGroup(controllerType, mixer, master, "GameplaySFX");
        AudioMixerGroup weapons = CreateSubGroup(controllerType, mixer, gameplaySfx, "Weapons");
        AudioMixerGroup enemies = CreateSubGroup(controllerType, mixer, gameplaySfx, "Enemies");
        AudioMixerGroup player = CreateSubGroup(controllerType, mixer, gameplaySfx, "Player");
        AudioMixerGroup exp = CreateSubGroup(controllerType, mixer, gameplaySfx, "EXP");
        AudioMixerGroup items = CreateSubGroup(controllerType, mixer, gameplaySfx, "ItemsRewards");
        AudioMixerGroup roulette = CreateSubGroup(controllerType, mixer, gameplaySfx, "Roulette");
        AudioMixerGroup boss = CreateSubGroup(controllerType, mixer, gameplaySfx, "Boss");

        AudioMixerGroup ui = CreateSubGroup(controllerType, mixer, master, "UI");
        AudioMixerGroup uiButton = CreateSubGroup(controllerType, mixer, ui, "Button");
        AudioMixerGroup uiHover = CreateSubGroup(controllerType, mixer, ui, "Hover");
        AudioMixerGroup uiConfirm = CreateSubGroup(controllerType, mixer, ui, "Confirm");
        AudioMixerGroup uiTransition = CreateSubGroup(controllerType, mixer, ui, "Transition");

        ExposeGroupVolume(controllerType, mixer, master, "MasterVol");
        ExposeGroupVolume(controllerType, mixer, music, "MusicVol");
        ExposeGroupVolume(controllerType, mixer, weapons, "WeaponsVol");
        ExposeGroupVolume(controllerType, mixer, enemies, "EnemiesVol");
        ExposeGroupVolume(controllerType, mixer, player, "PlayerVol");
        ExposeGroupVolume(controllerType, mixer, exp, "ExpVol");
        ExposeGroupVolume(controllerType, mixer, items, "ItemsVol");
        ExposeGroupVolume(controllerType, mixer, roulette, "RouletteVol");
        ExposeGroupVolume(controllerType, mixer, boss, "BossVol");
        ExposeGroupVolume(controllerType, mixer, ui, "UiVol");

        AudioManager am = Object.FindAnyObjectByType<AudioManager>();
        if (am != null)
        {
            Undo.RecordObject(am, "Bind GameAudioMixer");
            am.masterMixer = mixer;
            am.menuMusicGroup = menuMusic;
            am.gameplayMusicGroup = gameplayMusic;
            am.bossMusicGroup = bossMusic;
            am.weaponsGroup = weapons;
            am.enemiesGroup = enemies;
            am.playerGroup = player;
            am.expGroup = exp;
            am.itemsRewardsGroup = items;
            am.rouletteGroup = roulette;
            am.bossGroup = boss;
            am.uiButtonGroup = uiButton;
            am.uiHoverGroup = uiHover;
            am.uiConfirmGroup = uiConfirm;
            am.uiTransitionGroup = uiTransition;
            EditorUtility.SetDirty(am);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorGUIUtility.PingObject(mixer);
        Debug.Log("Đã tạo thành công GameAudioMixer với đủ 10 nhóm độc lập và gán vào AudioManager!");
    }

    private static AudioMixerGroup CreateSubGroup(System.Type controllerType, AudioMixer mixer, AudioMixerGroup parent, string groupName)
    {
        AudioMixerGroup grp = null;
        foreach (MethodInfo m in controllerType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
        {
            if (m.Name != "CreateNewGroup") continue;
            ParameterInfo[] p = m.GetParameters();
            if (p.Length == 2 && p[0].ParameterType == typeof(string) && p[1].ParameterType == typeof(bool))
            {
                grp = m.Invoke(mixer, new object[] { groupName, true }) as AudioMixerGroup;
                break;
            }
            if (p.Length == 1 && p[0].ParameterType == typeof(string))
            {
                grp = m.Invoke(mixer, new object[] { groupName }) as AudioMixerGroup;
                break;
            }
        }

        if (grp != null)
        {
            MethodInfo addChild = controllerType.GetMethod("AddChildToParent", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            addChild?.Invoke(mixer, new object[] { grp, parent });
        }
        return grp;
    }

    private static void ExposeGroupVolume(System.Type controllerType, AudioMixer mixer, AudioMixerGroup group, string exposedName)
    {
        if (group == null) return;

        MethodInfo getGuid = group.GetType().GetMethod("GetGUIDForVolume", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (getGuid == null) return;
        GUID guid = (GUID)getGuid.Invoke(group, null);

        foreach (MethodInfo m in controllerType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
        {
            if (m.Name != "AddExposedParameter") continue;
            ParameterInfo[] p = m.GetParameters();
            if (p.Length == 1 && p[0].ParameterType == typeof(GUID))
            {
                m.Invoke(mixer, new object[] { guid });
                break;
            }
            if (p.Length == 2 && p[0].ParameterType == typeof(AudioMixerGroup) && p[1].ParameterType == typeof(GUID))
            {
                m.Invoke(mixer, new object[] { group, guid });
                break;
            }
        }

        PropertyInfo exposedParamsProp = controllerType.GetProperty("exposedParameters", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        System.Array arr = exposedParamsProp?.GetValue(mixer) as System.Array;
        if (arr != null && arr.Length > 0)
        {
            object lastParam = arr.GetValue(arr.Length - 1);
            FieldInfo nameField = lastParam.GetType().GetField("name", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (nameField != null)
            {
                nameField.SetValue(lastParam, exposedName);
                arr.SetValue(lastParam, arr.Length - 1);
                exposedParamsProp.SetValue(mixer, arr);
            }
        }
    }
}
#endif