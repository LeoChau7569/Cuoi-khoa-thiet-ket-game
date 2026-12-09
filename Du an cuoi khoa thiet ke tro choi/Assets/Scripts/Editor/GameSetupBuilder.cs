#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MyPooler;
using TMPro;
using TopDownCharacter2D;
using TopDownCharacter2D.Attacks.Melee;
using TopDownCharacter2D.Attacks.Range;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Tilemaps;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu: Survivor2D > Build Game (chạy 1 lần).
/// Tự tạo: layer Enemy, config tấn công, dữ liệu vũ khí/nội tại/arcana, prefab pool, prefab GameRoot
/// (Player + Camera + GameManager + ObjectPooler + Map + UI + EventSystem), scene MainMenu, SampleScene, Settings
/// và Build Settings. Chạy lại an toàn: asset/prefab đã có sẽ được dựng lại, scene đã có sẽ hỏi ghi đè.
/// </summary>
public static class GameSetupBuilder
{
    const string DataDir = "Assets/Data";
    const string PoolDir = "Assets/Prefab/Pool";
    const string GameRootPath = "Assets/Prefab/GameRoot.prefab";
    const string PlayerPrefabPath = "Assets/Prefab/Player 1.prefab";
    const string SamplePath = "Assets/Scenes/SampleScene.unity";
    const string MenuPath = "Assets/Scenes/MainMenu.unity";
    const string SettingsPath = "Assets/Scenes/Settings.unity";

    [MenuItem("Survivor2D/Build Game (chạy 1 lần)")]
    public static void BuildGame()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Hãy thoát Play Mode trước."); return; }
        try
        {
            Folder("Assets/Data"); Folder(PoolDir); Folder("Assets/Scenes");
            EnsureLayer("Enemy");
            AssetDatabase.Refresh();

            TilesetBuilder.Build();   // ô khối màu + ô sàn + Palette_Dungeon để vẽ map tay
            PlaceholderSpriteBuilder.Generate();   // sprite hình khối giữ chỗ cho đạn / hiệu ứng
            FillAttackConfigs();
            var data = BuildData();
            var pool = BuildPoolPrefabs();
            PreparePlayerPrefab(data);
            BuildGameRoot(data, pool);
            BuildScenes();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Survivor2D", "Đã dựng xong!\n\n- Menu Survivor2D > Test Mode > Play GameTest để thử ngay.\n- GameTest chứa prefab GameRoot (SampleScene của bạn không bị đụng tới).\n- Xem Console nếu có cảnh báo.", "OK");
        }
        catch (System.Exception e) { Debug.LogException(e); }
        finally { EditorUtility.ClearProgressBar(); }
    }

    // ───────────────────────── helpers ─────────────────────────
    static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        if (!AssetDatabase.IsValidFolder(parent)) Folder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static void EnsureLayer(string layerName)
    {
        if (LayerMask.NameToLayer(layerName) >= 0) return;
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tm.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++)
        {
            var p = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(p.stringValue)) { p.stringValue = layerName; tm.ApplyModifiedProperties(); return; }
        }
        Debug.LogWarning("Không còn layer trống cho 'Enemy'.");
    }

    static Sprite LoadSprite(string path)
    {
        var all = AssetDatabase.LoadAllAssetRepresentationsAtPath(path).OfType<Sprite>().ToArray();
        if (all.Length > 0) return all[0];
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s != null) return s;
        Debug.LogWarning("Không tìm thấy sprite: " + path);
        return null;
    }

    static T Asset<T>(string path, System.Action<T> init) where T : ScriptableObject
    {
        var a = AssetDatabase.LoadAssetAtPath<T>(path);
        if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); }
        init(a);
        EditorUtility.SetDirty(a);
        return a;
    }

    // ───────────────────────── attack configs ─────────────────────────
    static void FillAttackConfigs()
    {
        var r = AssetDatabase.LoadAssetAtPath<RangedAttackConfig>("Assets/Config/RangedAttackConfig.asset");
        if (r != null && r.power <= 0f)
        {
            r.size = 0.65f; r.delay = 0.8f; r.power = 10f; r.speed = 16f; r.duration = 1.35f; r.spread = 0f;
            r.numberOfProjectilesPerShot = 1; r.multipleProjectilesAngle = 15f; r.projectileColor = Color.white;
            EditorUtility.SetDirty(r);
        }
        var m = AssetDatabase.LoadAssetAtPath<MeleeAttackConfig>("Assets/Config/MeleeConfig.asset");
        if (m != null && m.power <= 0f)
        {
            m.size = 1.4f; m.delay = 1.1f; m.power = 16f; m.speed = 1f; m.swingAngle = 140f; m.thrustDistance = 0.5f;
            m.swingCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
            m.thrustCurve = new AnimationCurve(new Keyframe(0, 0), new Keyframe(0.5f, 1), new Keyframe(1, 0));
            EditorUtility.SetDirty(m);
        }
    }

    // ───────────────────────── data assets ─────────────────────────
    class GameData
    {
        public WeaponData basicGun, machineGun, cannon, sword;
        public PassiveData windShoes, silverBarrel;
        public ArcanaData songTia, huyetKhe, thanToc, lienXa;
        public List<SpecialWeaponData> specials = new List<SpecialWeaponData>();
    }

    static GameData BuildData()
    {
        var d = new GameData();
        d.windShoes = Asset<PassiveData>(DataDir + "/Passive_GiayGio.asset", a => { a.passiveId = "GiayGio"; a.passiveName = "Giày Gió"; a.statEffect = UpgradeType.MoveSpeedUp; a.maxLevel = 5; });
        d.silverBarrel = Asset<PassiveData>(DataDir + "/Passive_NongSungBac.asset", a => { a.passiveId = "NongSungBac"; a.passiveName = "Nòng Súng Bạc"; a.statEffect = UpgradeType.FireRateUp; a.maxLevel = 5; });

        d.songTia = Asset<ArcanaData>(DataDir + "/Arcana_SongTia.asset", a => { a.arcanaId = "SongTia"; a.arcanaName = "Song Tia Tối Thượng"; a.description = "Thêm 1 tia đạn. Nguyên liệu tiến hóa Đại Pháo."; a.effectType = ArcanaEffectType.DoubleProjectile; a.icon = LoadSprite("Assets/Sprite/UI/icon_attack.png"); });
        d.huyetKhe = Asset<ArcanaData>(DataDir + "/Arcana_HuyetKhe.asset", a => { a.arcanaId = "HuyetKhe"; a.arcanaName = "Huyết Khế"; a.description = "Chí mạng và hút máu khi hạ quái."; a.effectType = ArcanaEffectType.VampirismCrit; a.icon = LoadSprite("Assets/Sprite/UI/icon_maxhp.png"); });
        d.thanToc = Asset<ArcanaData>(DataDir + "/Arcana_ThanToc.asset", a => { a.arcanaId = "ThanToc"; a.arcanaName = "Thần Tốc"; a.description = "+25% tốc độ di chuyển."; a.effectType = ArcanaEffectType.SwiftFoot; a.icon = LoadSprite("Assets/Sprite/UI/icon_speed.png"); });
        d.lienXa = Asset<ArcanaData>(DataDir + "/Arcana_LienXa.asset", a => { a.arcanaId = "LienXa"; a.arcanaName = "Liên Xạ"; a.description = "+22% tốc độ bắn."; a.effectType = ArcanaEffectType.RapidFire; a.icon = LoadSprite("Assets/Sprite/UI/icon_magnet.png"); });

        var ranged = AssetDatabase.LoadAssetAtPath<RangedAttackConfig>("Assets/Config/RangedAttackConfig.asset");
        var melee = AssetDatabase.LoadAssetAtPath<MeleeAttackConfig>("Assets/Config/MeleeConfig.asset");

        // Tạo từ cuối chuỗi tiến hóa về đầu để gán tham chiếu được ngay.
        d.cannon = Asset<WeaponData>(DataDir + "/Weapon_DaiBacVoCuc.asset", a =>
        { a.weaponId = "DaiBacVoCuc"; a.weaponName = "Đại Bác Vô Cực"; a.bulletPoolTag = "Bullet_Evolved2"; a.baseDamage = 14f; a.baseCooldown = 0.22f; a.baseProjectileCount = 3; a.spreadAngle = 18f; a.maxLevel = 5; a.requiredPassive = null; a.requiredArcana = null; a.evolvedWeaponResult = null; });
        d.machineGun = Asset<WeaponData>(DataDir + "/Weapon_LienThanh.asset", a =>
        { a.weaponId = "LienThanh"; a.weaponName = "Súng Liên Thanh"; a.bulletPoolTag = "Bullet_Evolved1"; a.baseDamage = 8f; a.baseCooldown = 0.3f; a.baseProjectileCount = 3; a.spreadAngle = 14f; a.maxLevel = 5; a.requiredPassive = null; a.requiredArcana = d.songTia; a.evolvedWeaponResult = d.cannon; });
        d.basicGun = Asset<WeaponData>(DataDir + "/Weapon_SungCoBan.asset", a =>
        { a.weaponId = "SungCoBan"; a.weaponName = "Súng Cơ Bản"; a.bulletPoolTag = "Bullet_Basic"; a.maxLevel = 5; a.rangedConfig = ranged; a.applyConfigProjectileStats = true; a.requiredPassive = d.silverBarrel; a.requiredArcana = null; a.evolvedWeaponResult = d.machineGun; });
        d.sword = Asset<WeaponData>(DataDir + "/Weapon_KiemQuet.asset", a =>
        { a.weaponId = "KiemQuet"; a.weaponName = "Kiếm Quét"; a.bulletPoolTag = ""; a.maxLevel = 5; a.meleeConfig = melee; a.requiredPassive = null; a.requiredArcana = null; a.evolvedWeaponResult = null; });

        SpecialWeaponAssetCreator.CreateDefaults();
        d.specials = AssetDatabase.FindAssets("t:SpecialWeaponData", new[] { "Assets/Data/SpecialWeapons" })
            .Select(g => AssetDatabase.LoadAssetAtPath<SpecialWeaponData>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(s => s != null).ToList();

        AssetDatabase.SaveAssets();
        return d;
    }

    // ───────────────────────── pool prefabs ─────────────────────────
    class PoolPrefabs { public GameObject enemy, bullet1, bullet2, bullet3, gem, orb, chest; }

    static GameObject SavePrefab(GameObject go, string path)
    {
        var p = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return p;
    }

    static GameObject NewSprite(string name, Sprite s, int order, float scale)
    {
        var go = new GameObject(name);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s; sr.sortingOrder = order;
        go.transform.localScale = Vector3.one * scale;
        return go;
    }

    static PoolPrefabs BuildPoolPrefabs()
    {
        var pp = new PoolPrefabs();
        int enemyLayer = Mathf.Max(0, LayerMask.NameToLayer("Enemy"));

        // Quái
        var enemySprite = LoadSprite("Assets/Sprite/Enemies/enemy_swarmer.png");
        var e = NewSprite("Enemy_Normal", enemySprite, 10, 1f);
        e.layer = enemyLayer;
        var ec = e.AddComponent<CircleCollider2D>(); ec.radius = 0.4f; ec.isTrigger = true;
        var ectrl = e.AddComponent<EnemyController>();
        var so = new SerializedObject(ectrl);
        var vis = so.FindProperty("mapEnemyVisuals");
        for (int i = 0; i < vis.arraySize; i++)
        {
            var el = vis.GetArrayElementAtIndex(i);
            el.FindPropertyRelative("mapName").stringValue = "Map " + (i + 1);
            el.FindPropertyRelative("normalSprite").objectReferenceValue = enemySprite;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        pp.enemy = SavePrefab(e, PoolDir + "/Enemy_Normal.prefab");

        // Đạn (3 màu)
        var bolt = LoadSprite("Assets/Sprite/Weapons/projectile_bolt.png");
        pp.bullet1 = MakeBullet("Bullet_Basic", bolt, Color.white, 1f);
        pp.bullet2 = MakeBullet("Bullet_Evolved1", bolt, new Color(1f, 0.85f, 0.3f), 1.2f);
        pp.bullet3 = MakeBullet("Bullet_Evolved2", bolt, new Color(1f, 0.4f, 0.9f), 1.5f);

        // Vật phẩm
        var gem = NewSprite("EXP_Gem", LoadSprite("Assets/Sprite/Items/gem_exp_small.png"), 2, 1f);
        var gc = gem.AddComponent<CircleCollider2D>(); gc.radius = 0.3f; gc.isTrigger = true;
        gem.AddComponent<ExpGem>();
        pp.gem = SavePrefab(gem, PoolDir + "/EXP_Gem.prefab");

        var orb = NewSprite("Health_Orb", LoadSprite("Assets/Sprite/Items/item_heal.png"), 2, 1f);
        var oc = orb.AddComponent<CircleCollider2D>(); oc.radius = 0.35f; oc.isTrigger = true;
        orb.AddComponent<HealthPickup>();
        pp.orb = SavePrefab(orb, PoolDir + "/Health_Orb.prefab");

        var chest = NewSprite("TreasureChest", LoadSprite("Assets/Sprite/Items/chest_closed.png"), 3, 1f);
        var cc = chest.AddComponent<CircleCollider2D>(); cc.radius = 0.6f; cc.isTrigger = true;
        chest.AddComponent<TreasureChest>();
        pp.chest = SavePrefab(chest, PoolDir + "/TreasureChest.prefab");
        return pp;
    }

    static GameObject MakeBullet(string name, Sprite s, Color tint, float scale)
    {
        var b = NewSprite(name, s, 12, scale);
        b.GetComponent<SpriteRenderer>().color = tint;
        var col = b.AddComponent<CircleCollider2D>(); col.radius = 0.2f; col.isTrigger = true;
        var rb = b.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic; rb.gravityScale = 0f;
        b.AddComponent<Bullet>();
        return SavePrefab(b, PoolDir + "/" + name + ".prefab");
    }

    // ───────────────────────── player prefab (chỉ THÊM component) ─────────────────────────
    static void PreparePlayerPrefab(GameData d)
    {
        var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            root.tag = "Player";
            Add<PlayerHealth>(root);
            Add<PlayerStats>(root);
            var wm = Add<WeaponManager>(root);
            var so = new SerializedObject(wm);
            so.FindProperty("startingWeapon").objectReferenceValue = d.basicGun;
            so.FindProperty("enemyLayer").intValue = 1 << Mathf.Max(0, LayerMask.NameToLayer("Enemy"));
            so.ApplyModifiedPropertiesWithoutUndo();
            Add<SpecialWeaponManager>(root);
            Add<PlayerWeaponVisuals>(root);
            Add<TopDownKnockBack>(root);

            // 2 nhân vật chọn ở Main Menu: Pháp Sư Áo Xanh (hero) và Sát Thủ Bóng Đêm (rogue)
            var skin = Add<CharacterSkin>(root);
            var sso = new SerializedObject(skin);
            var skins = sso.FindProperty("skins");
            skins.arraySize = 2;
            string[] names = { "Pháp Sư Áo Xanh", "Sát Thủ Bóng Đêm" };
            string[] body = { "Assets/Sprite/Characters/hero_body.png", "Assets/Sprite/Characters/rogue_body.png" };
            string[] head = { "Assets/Sprite/Characters/hero_head.png", "Assets/Sprite/Characters/rogue_head.png" };
            for (int i = 0; i < 2; i++)
            {
                var el = skins.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("skinName").stringValue = names[i];
                el.FindPropertyRelative("body").objectReferenceValue = LoadSprite(body[i]);
                el.FindPropertyRelative("head").objectReferenceValue = LoadSprite(head[i]);
                el.FindPropertyRelative("tint").colorValue = Color.white;
                el.FindPropertyRelative("worldHeight").floatValue = 1.7f;
            }
            sso.ApplyModifiedPropertiesWithoutUndo();

            // Cận chiến (dùng cho vũ khí "Kiếm Quét"): TopDownMelee + AttackPivot + prefab kiếm mẫu
            var melee = Add<TopDownMelee>(root);
            Transform pivot = root.transform.Find("AttackPivot");
            if (pivot == null) { var pg = new GameObject("AttackPivot"); pg.transform.SetParent(root.transform, false); pivot = pg.transform; }
            var mso = new SerializedObject(melee);
            mso.FindProperty("attackPivot").objectReferenceValue = pivot;
            var sword = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TopDownController2D/Samples/Sample_1/Prefabs/Sword.prefab");
            if (sword != null) mso.FindProperty("attackObject").objectReferenceValue = sword;
            mso.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static T Add<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    // ───────────────────────── GameRoot ─────────────────────────
    static TextMeshProUGUI MakeText(Transform parent, string name, string text, int size, TextAlignmentOptions align, Vector2 anchor, Vector2 pos, Vector2 sz)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) { t.font = TMP_Settings.defaultFontAsset; t.fontSharedMaterial = TMP_Settings.defaultFontAsset.material; }
        t.text = text; t.fontSize = Mathf.RoundToInt(size * 1.15f); t.alignment = align; t.color = Color.white;
        t.fontStyle = FontStyles.Normal;   // không in đậm giả (làm nhòe); dùng cỡ chữ lớn hơn thay thế
        t.extraPadding = true;
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = anchor; rt.anchoredPosition = pos; rt.sizeDelta = sz;
        return t;
    }

    static Image MakeBar(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 sz, Color bg, Color fill)
    {
        var back = new GameObject(name + "_Back", typeof(RectTransform));
        back.transform.SetParent(parent, false);
        var bi = back.AddComponent<Image>(); bi.color = bg;
        var rt = (RectTransform)back.transform;
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = anchor; rt.anchoredPosition = pos; rt.sizeDelta = sz;
        var f = new GameObject(name + "_Fill", typeof(RectTransform));
        f.transform.SetParent(back.transform, false);
        var fi = f.AddComponent<Image>(); fi.color = fill;
        fi.type = Image.Type.Filled; fi.fillMethod = Image.FillMethod.Horizontal; fi.fillOrigin = 0; fi.fillAmount = 1f;
        var frt = (RectTransform)f.transform;
        frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = frt.offsetMax = Vector2.zero;
        return fi;
    }

    static Button MakeButton(Transform parent, string name, string label, Vector2 sz)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>(); img.color = new Color(0.16f, 0.17f, 0.22f, 0.96f);
        var btn = go.AddComponent<Button>(); btn.targetGraphic = img;
        ((RectTransform)go.transform).sizeDelta = sz;
        var le = go.AddComponent<LayoutElement>(); le.preferredWidth = sz.x; le.preferredHeight = sz.y;
        var t = MakeText(go.transform, "Label", label, 26, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, sz);
        var trt = (RectTransform)t.transform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = new Vector2(10, 4); trt.offsetMax = new Vector2(-10, -4);
        return btn;
    }

    static GameObject MakePanel(Transform parent, string name, Vector2 sz, Color c)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.AddComponent<Image>().color = c;
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.sizeDelta = sz; rt.anchoredPosition = Vector2.zero;
        return go;
    }

    static void SetObj(Object target, string prop, Object value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(prop);
        if (p == null) { Debug.LogWarning($"Không có trường '{prop}' trên {target.GetType().Name}"); return; }
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetList<T>(Object target, string prop, IList<T> items) where T : Object
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(prop);
        if (p == null) { Debug.LogWarning($"Không có trường '{prop}' trên {target.GetType().Name}"); return; }
        p.arraySize = items.Count;
        for (int i = 0; i < items.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void BuildGameRoot(GameData d, PoolPrefabs pp)
    {
        var root = new GameObject("GameRoot");

        // ── Player (instance của prefab có sẵn) ──
        var playerAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        var player = (GameObject)PrefabUtility.InstantiatePrefab(playerAsset, root.transform);
        player.name = "Player";
        player.transform.position = Vector3.zero;

        // Camera: prefab Player 1 đã có sẵn Main Camera (con của Player) nên GameRoot không tạo thêm camera thứ hai.

        // ── GameManager ──
        var gm = new GameObject("GameManager");
        gm.transform.SetParent(root.transform, false);
        var wave = gm.AddComponent<WaveDirector>();
        // Menu tạm dừng (phím Esc) - đặt trên object riêng vì PauseMenuController tự huỷ object chứa nó nếu bị trùng
        var pauseGo = new GameObject("PauseMenu");
        pauseGo.transform.SetParent(gm.transform, false);
        pauseGo.AddComponent<PauseMenuController>();
        var timer = gm.AddComponent<GameTimer>();
        gm.AddComponent<ChestSpawner>();

        // Điểm spawn rương (kéo từng object trong Scene view để đổi chỗ) + điểm xuất hiện của Player
        var chestPts = new GameObject("ChestSpawnPoints");
        chestPts.transform.SetParent(root.transform, false);
        Vector2[] chestPos = { new Vector2(-18, -18), new Vector2(18, -18), new Vector2(-18, 18), new Vector2(18, 18),
                               new Vector2(0, 26), new Vector2(0, -26), new Vector2(26, 0), new Vector2(-26, 0) };
        for (int ci = 0; ci < chestPos.Length; ci++)
        {
            var cp = new GameObject("ChestPoint_" + (ci + 1));
            cp.transform.SetParent(chestPts.transform, false);
            cp.transform.localPosition = chestPos[ci];
            cp.AddComponent<ChestSpawnPoint>();
        }

        // ObjectPooler (kèm các pool)
        var poolerGo = new GameObject("ObjectPooler");
        poolerGo.transform.SetParent(gm.transform, false);
        poolerGo.SetActive(false); // tránh Awake chạy trước khi gán pools
        var pooler = poolerGo.AddComponent<ObjectPooler>();
        var pso = new SerializedObject(pooler);
        var pools = pso.FindProperty("pools");
        var defs = new (string tag, GameObject prefab, int amount)[]
        {
            ("Enemy_Normal", pp.enemy, 420), ("Bullet_Basic", pp.bullet1, 100), ("Bullet_Evolved1", pp.bullet2, 100),
            ("Bullet_Evolved2", pp.bullet3, 100), ("EXP_Gem", pp.gem, 300), ("Health_Orb", pp.orb, 100), ("TreasureChest", pp.chest, 4)
        };
        pools.arraySize = defs.Length;
        for (int i = 0; i < defs.Length; i++)
        {
            var el = pools.GetArrayElementAtIndex(i);
            el.FindPropertyRelative("tag").stringValue = defs[i].tag;
            el.FindPropertyRelative("prefab").objectReferenceValue = defs[i].prefab;
            el.FindPropertyRelative("amount").intValue = defs[i].amount;
            el.FindPropertyRelative("shouldExpandPool").boolValue = true;
            el.FindPropertyRelative("extensionLimit").intValue = 0;
        }
        pso.ApplyModifiedPropertiesWithoutUndo();
        poolerGo.SetActive(true);

        // ── Map (FixedMapManager) ──
        var map = new GameObject("Map");
        map.transform.SetParent(root.transform, false);
        var fmm = map.AddComponent<FixedMapManager>();
        var mso = new SerializedObject(fmm);
        var cfgs = mso.FindProperty("mapConfigs");
        var ground = LoadSprite("Assets/Sprite/Environment/tile_dungeon_floor.png");
        var props = new[] { LoadSprite("Assets/Sprite/Environment/prop_pillar.png"), LoadSprite("Assets/Sprite/Environment/prop_wall_block.png") };
        cfgs.arraySize = 2; // 2 map: Hầm Ngục Cổ, Hang Dung Nham (mặc định chỉ là sàn dungeon trơn)
        string[] mapNames = { "Hầm Ngục Cổ", "Hang Dung Nham" };
        Color[] bg = { new Color(0.08f, 0.07f, 0.12f), new Color(0.16f, 0.05f, 0.04f) };
        Color[] tintA = { Color.white, new Color(1f, 0.55f, 0.42f) };
        Color[] tintB = { new Color(0.86f, 0.86f, 0.92f), new Color(0.85f, 0.42f, 0.32f) };
        for (int i = 0; i < cfgs.arraySize; i++)
        {
            var el = cfgs.GetArrayElementAtIndex(i);
            el.FindPropertyRelative("mapName").stringValue = mapNames[i];
            el.FindPropertyRelative("cameraBackgroundColor").colorValue = bg[i];
            el.FindPropertyRelative("groundSprite").objectReferenceValue = ground;
            el.FindPropertyRelative("groundTint").colorValue = tintA[i];
            el.FindPropertyRelative("groundAltTint").colorValue = tintB[i];
            el.FindPropertyRelative("propSprites").arraySize = 0;   // không trang trí
        }
        mso.FindProperty("scatterProps").boolValue = false;

        // ── Map vẽ tay: Grid 1x1 + Ground_Tilemap_Painted + Walls_Tilemap (có collider) ──
        var paintedGrid = new GameObject("Painted_Map");
        paintedGrid.transform.SetParent(map.transform, false);
        var pgrid = paintedGrid.AddComponent<Grid>(); pgrid.cellSize = Vector3.one;
        var pg = new GameObject("Ground_Tilemap_Painted");
        pg.transform.SetParent(paintedGrid.transform, false);
        var pgMap = pg.AddComponent<Tilemap>();
        pg.AddComponent<TilemapRenderer>().sortingOrder = -20;
        var wl = new GameObject("Walls_Tilemap");
        wl.transform.SetParent(paintedGrid.transform, false);
        wl.AddComponent<Tilemap>();
        wl.AddComponent<TilemapRenderer>().sortingOrder = -15;
        wl.AddComponent<TilemapCollider2D>();
        mso.FindProperty("paintedGround").objectReferenceValue = pgMap;
        mso.ApplyModifiedPropertiesWithoutUndo();

        // ── UI ──
        var canvasGo = new GameObject("UI_Canvas", typeof(RectTransform));
        canvasGo.transform.SetParent(root.transform, false);
        var canvas = canvasGo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 50;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        var ct = canvasGo.transform;

        var expFill = MakeBar(ct, "ExpBar", new Vector2(0.5f, 1f), new Vector2(0, -8), new Vector2(1500, 22), new Color(0, 0, 0, 0.55f), new Color(0.3f, 0.8f, 1f));
        ((RectTransform)expFill.transform.parent).anchorMin = new Vector2(0.5f, 1f);
        var levelText = MakeText(ct, "LevelText", "LV 1", 30, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(24, -30), new Vector2(220, 40));
        var timerText = MakeText(ct, "TimerText", "03:00", 44, TextAlignmentOptions.Top, new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(300, 60));
        var hpFill = MakeBar(ct, "HpBar", new Vector2(0f, 0f), new Vector2(24, 24), new Vector2(420, 34), new Color(0, 0, 0, 0.55f), new Color(0.85f, 0.15f, 0.15f));
        var hpText = MakeText(hpFill.transform.parent, "HpText", "100/100", 22, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420, 34));
        var statsText = MakeText(ct, "StatsHUD_Text", "", 20, TextAlignmentOptions.TopRight, new Vector2(1f, 1f), new Vector2(-20, -70), new Vector2(420, 400));

        // Level-up panel
        var lvPanel = MakePanel(ct, "LevelUpPanel", new Vector2(760, 760), new Color(0.05f, 0.06f, 0.1f, 0.94f));
        var vl = lvPanel.AddComponent<VerticalLayoutGroup>();
        vl.padding = new RectOffset(30, 30, 30, 30); vl.spacing = 12; vl.childAlignment = TextAnchor.UpperCenter;
        vl.childControlWidth = true; vl.childControlHeight = false; vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;
        var title = MakeText(lvPanel.transform, "Title", "LÊN CẤP! CHỌN 1 NÂNG CẤP", 34, TextAlignmentOptions.Center, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(600, 50));
        title.gameObject.AddComponent<LayoutElement>().preferredHeight = 56;
        var upBtns = new List<Button>();
        for (int i = 0; i < 6; i++) upBtns.Add(MakeButton(lvPanel.transform, "UpgradeButton_" + (i + 1), "Nâng cấp " + (i + 1), new Vector2(660, 96)));

        // Chest panel
        var chPanel = MakePanel(ct, "ChestPanel", new Vector2(900, 520), new Color(0.05f, 0.06f, 0.1f, 0.94f));
        var roulette = MakeText(chPanel.transform, "RouletteText", "", 40, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(820, 220));
        var summary = MakeText(chPanel.transform, "ResultSummaryText", "", 28, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(820, 140));
        var closeChest = MakeButton(chPanel.transform, "CloseChestButton", "NHẬN", new Vector2(260, 70));
        var crt = (RectTransform)closeChest.transform; crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0f); crt.pivot = new Vector2(0.5f, 0f); crt.anchoredPosition = new Vector2(0, 24);

        // Game over
        var goPanel = MakePanel(ct, "GameOverPanel", new Vector2(700, 420), new Color(0.1f, 0.02f, 0.02f, 0.95f));
        MakeText(goPanel.transform, "Title", "THẤT BẠI", 56, TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(600, 80));
        var retry = MakeButton(goPanel.transform, "RetryButton", "CHƠI LẠI", new Vector2(300, 80));
        var toMenu = MakeButton(goPanel.transform, "MenuButton", "MENU CHÍNH", new Vector2(300, 80));
        var rr = (RectTransform)retry.transform; rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 0.5f); rr.anchoredPosition = new Vector2(-170, -60);
        var mr = (RectTransform)toMenu.transform; mr.anchorMin = mr.anchorMax = new Vector2(0.5f, 0.5f); mr.anchoredPosition = new Vector2(170, -60);

        // Hệ thống UI
        var lvl = canvasGo.AddComponent<LevelSystem>();
        var chest = canvasGo.AddComponent<ChestSystem>();
        var hud = canvasGo.AddComponent<StatsHUD>();

        SetObj(lvl, "expFillBar", expFill);
        SetObj(lvl, "levelText", levelText);
        SetObj(lvl, "levelUpPanel", lvPanel);
        SetList(lvl, "upgradeButtons", upBtns);
        SetList(lvl, "availableWeapons", new List<WeaponData> { d.basicGun, d.machineGun, d.cannon, d.sword });
        SetList(lvl, "availablePassives", new List<PassiveData> { d.windShoes, d.silverBarrel });
        SetList(lvl, "availableArcanas", new List<ArcanaData>());   // arcana chỉ có từ rương / chọn đầu màn
        SetList(lvl, "availableSpecialWeapons", d.specials);
        SetObj(lvl, "bonusDamageIcon", LoadSprite("Assets/Sprite/UI/icon_attack.png"));
        SetObj(lvl, "bonusFireRateIcon", LoadSprite("Assets/Sprite/UI/icon_speed.png"));
        SetObj(lvl, "bonusHealIcon", LoadSprite("Assets/Sprite/UI/icon_maxhp.png"));

        SetObj(chest, "chestPanel", chPanel);
        SetObj(chest, "rouletteText", roulette);
        SetObj(chest, "resultSummaryText", summary);
        SetObj(chest, "closeChestButton", closeChest);
        SetObj(chest, "defaultItemIcon", LoadSprite("Assets/Sprite/Items/chest_open.png"));
        // Dàn arcana trong rương gắn với ArcanaData để kiểm tra tiến hóa nhận ra
        var cso = new SerializedObject(chest);
        var deck = cso.FindProperty("arcanaDeck");
        var arcs = new[] { d.songTia, d.huyetKhe, d.thanToc, d.lienXa };
        var cards = new (string id, string title, string desc)[]
        {
            ("SongTia", "Song Tia Tối Thượng", "Thêm tia đạn. Nguyên liệu tiến hóa Đại Bác."),
            ("HuyetKhe", "Huyết Khế", "Chí mạng và hút máu khi hạ quái."),
            ("ThanToc", "Thần Tốc", "+25% tốc độ di chuyển."),
            ("LienXa", "Liên Xạ", "+22% tốc độ bắn.")
        };
        deck.arraySize = arcs.Length;
        for (int i = 0; i < arcs.Length; i++)
        {
            var el = deck.GetArrayElementAtIndex(i);
            el.FindPropertyRelative("arcanaId").stringValue = cards[i].id;
            el.FindPropertyRelative("title").stringValue = cards[i].title;
            el.FindPropertyRelative("description").stringValue = cards[i].desc;
            el.FindPropertyRelative("cardIcon").objectReferenceValue = arcs[i].icon;
            el.FindPropertyRelative("arcanaDataAsset").objectReferenceValue = arcs[i];
        }
        cso.ApplyModifiedPropertiesWithoutUndo();

        SetObj(hud, "hudText", statsText);
        SetObj(timer, "timerText", timerText);

        // PlayerHealth nằm trên instance Player (nested prefab) → ghi override trong GameRoot
        var ph = player.GetComponent<PlayerHealth>();
        SetObj(ph, "hpFillBar", hpFill);
        SetObj(ph, "hpText", hpText);
        SetObj(ph, "gameOverPanel", goPanel);
        UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(retry.onClick, ph.RestartGame);
        UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(toMenu.onClick, ph.ReturnToMainMenu);

        // Ẩn các panel lúc bắt đầu
        lvPanel.SetActive(false); chPanel.SetActive(false); goPanel.SetActive(false);

        // EventSystem
        var es = new GameObject("EventSystem");
        es.transform.SetParent(root.transform, false);
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();

        PrefabUtility.SaveAsPrefabAsset(root, GameRootPath);
        Object.DestroyImmediate(root);
    }

    // ───────────────────────── scenes + build settings ─────────────────────────
    const string TestPath = "Assets/Scenes/GameTest.unity";

    static void BuildScenes()
    {
        // KHÔNG bao giờ ghi đè scene có sẵn của bạn (SampleScene, MainMenu...). Chỉ tạo scene mới nếu chưa có.
        // GameTest = scene thử nhanh chỉ chứa prefab GameRoot.
        var gr = AssetDatabase.LoadAssetAtPath<GameObject>(GameRootPath);
        var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        PrefabUtility.InstantiatePrefab(gr);
        EditorSceneManager.SaveScene(sc, TestPath);

        if (!File.Exists(MenuPath))
        {
            var ms = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>(); cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            camGo.AddComponent<AudioListener>();
            new GameObject("MainMenu_Controller").AddComponent<MainMenuController>();
            EditorSceneManager.SaveScene(ms, MenuPath);
        }
        if (!File.Exists(SettingsPath))
            EditorApplication.ExecuteMenuItem("Survivor2D/Settings/Create Settings Scene");

        var list = new List<EditorBuildSettingsScene>();
        foreach (var p in new[] { MenuPath, SamplePath, TestPath, SettingsPath })
            if (File.Exists(p)) list.Add(new EditorBuildSettingsScene(p, true));
        EditorBuildSettings.scenes = list.ToArray();
        EditorSceneManager.OpenScene(File.Exists(MenuPath) ? MenuPath : TestPath);   // mở MainMenu: bấm Play là bắt đầu từ menu
    }
}
#endif
