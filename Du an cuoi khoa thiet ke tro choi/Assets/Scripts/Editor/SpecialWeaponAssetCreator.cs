#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>Menu: Survivor2D > Create Default Special Weapons. Tạo sẵn 11 asset với chỉ số mẫu (không ghi đè nếu đã có).</summary>
public static class SpecialWeaponAssetCreator
{
    private const string Folder = "Assets/Data/SpecialWeapons";

    [MenuItem("Survivor2D/Create Default Special Weapons")]
    public static void CreateDefaults()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Data")) AssetDatabase.CreateFolder("Assets", "Data");
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Data", "SpecialWeapons");

        Make("OrbitShield", d =>
        {
            d.weaponName = "Khiên Xoay";
            d.description = "Khiên xoay quanh người, chạm quái gây sát thương và đẩy lùi.";
            d.kind = SpecialWeaponKind.OrbitShield;
            d.color = new Color(0.4f, 0.8f, 1f);
            d.baseDamage = 9f; d.baseRadius = 2f; d.baseCount = 2; d.baseSpeed = 200f;
            d.damagePerLevel = 0.3f; d.radiusPerLevel = 0.06f; d.countEveryNLevels = 2;
        });
        Make("Boomerang", d =>
        {
            d.weaponName = "Lưỡi Boomerang";
            d.description = "Phóng lưỡi dao xuyên quái, bay ra rồi quay về.";
            d.kind = SpecialWeaponKind.Boomerang;
            d.color = new Color(1f, 0.75f, 0.2f);
            d.baseDamage = 16f; d.baseCooldown = 1.8f; d.baseRadius = 6.5f; d.baseCount = 1; d.baseSpeed = 11f;
            d.countEveryNLevels = 3;
        });
        Make("ChainLightning", d =>
        {
            d.weaponName = "Sét Lan";
            d.description = "Sét đánh quái gần nhất rồi nhảy sang các quái kế bên.";
            d.kind = SpecialWeaponKind.ChainLightning;
            d.color = new Color(0.7f, 0.5f, 1f);
            d.baseDamage = 20f; d.baseCooldown = 1.5f; d.baseRadius = 3.5f; d.baseCount = 3;
            d.countEveryNLevels = 2;
        });
        Make("DamageAura", d =>
        {
            d.weaponName = "Hào Quang Thiêu Đốt";
            d.description = "Mọi quái trong vòng quanh người chịu sát thương đều đặn.";
            d.kind = SpecialWeaponKind.DamageAura;
            d.color = new Color(1f, 0.4f, 0.2f);
            d.baseDamage = 5f; d.baseRadius = 2.2f;
            d.radiusPerLevel = 0.1f; d.countEveryNLevels = 0;
        });
        Make("Meteor", d =>
        {
            d.weaponName = "Mưa Thiên Thạch";
            d.description = "Đánh dấu vị trí quái, sau chốc lát thiên thạch rơi nổ diện rộng.";
            d.kind = SpecialWeaponKind.Meteor;
            d.color = new Color(1f, 0.3f, 0.25f);
            d.baseDamage = 38f; d.baseCooldown = 3.2f; d.baseRadius = 1.9f; d.baseCount = 1;
            d.countEveryNLevels = 2;
        });

        Make("FrostNova", d =>
        {
            d.weaponName = "Băng Nổ";
            d.description = "Vòng băng nổ quanh người, làm chậm quái (nguyên tố Băng).";
            d.kind = SpecialWeaponKind.FrostNova;
            d.color = new Color(0.5f, 0.85f, 1f);
            d.baseDamage = 8f; d.baseCooldown = 4.5f; d.baseRadius = 3.6f;
            d.radiusPerLevel = 0.08f; d.countEveryNLevels = 0; d.cooldownReductionPerLevel = 0.07f;
        });
        Make("Shuriken", d =>
        {
            d.weaponName = "Phi Tiêu Nảy";
            d.description = "Phi tiêu nảy từ quái này sang quái khác.";
            d.kind = SpecialWeaponKind.Shuriken;
            d.color = new Color(0.85f, 0.85f, 0.9f);
            d.baseDamage = 14f; d.baseCooldown = 1.3f; d.baseRadius = 6f; d.baseCount = 3; d.baseSpeed = 15f;
            d.countEveryNLevels = 2;
        });
        Make("Mine", d =>
        {
            d.weaponName = "Mìn Nổ";
            d.description = "Rải mìn tại chỗ đứng, nổ diện rộng khi quái đến gần.";
            d.kind = SpecialWeaponKind.Mine;
            d.color = new Color(0.95f, 0.75f, 0.3f);
            d.baseDamage = 40f; d.baseCooldown = 2.2f; d.baseRadius = 2f; d.baseCount = 3;
            d.countEveryNLevels = 2;
        });
        Make("Lance", d =>
        {
            d.weaponName = "Giáo Xuyên";
            d.description = "Phóng giáo xuyên thẳng một đường dài, trúng mọi quái trên đường.";
            d.kind = SpecialWeaponKind.Lance;
            d.color = new Color(1f, 1f, 0.7f);
            d.baseDamage = 30f; d.baseCooldown = 2.2f; d.baseRadius = 8f; d.baseCount = 1;
            d.radiusPerLevel = 0.06f; d.countEveryNLevels = 3;
        });
        Make("FireTrail", d =>
        {
            d.weaponName = "Vệt Lửa";
            d.description = "Để lại vệt lửa cháy phía sau lưng khi di chuyển.";
            d.kind = SpecialWeaponKind.FireTrail;
            d.color = new Color(1f, 0.45f, 0.1f);
            d.baseDamage = 6f; d.baseCooldown = 0.25f; d.baseRadius = 0.9f;
            d.radiusPerLevel = 0.08f; d.countEveryNLevels = 0; d.cooldownReductionPerLevel = 0f;
        });

        Make("Slash", d =>
        {
            d.weaponName = "Chém Quét";
            d.description = "Chém cận chiến hình quạt về phía quái gần nhất, đẩy lùi quái.";
            d.kind = SpecialWeaponKind.Slash;
            d.color = new Color(0.9f, 0.95f, 1f);
            d.baseDamage = 24f; d.baseCooldown = 1.1f; d.baseRadius = 2.6f; d.baseCount = 1;
            d.damagePerLevel = 0.25f; d.radiusPerLevel = 0.07f; d.countEveryNLevels = 3;
        });

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorUtility.FocusProjectWindow();
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<Object>(Folder);
        Debug.Log("[Survivor2D] Đã tạo Special Weapon mẫu tại " + Folder);
    }

    private static void Make(string fileName, System.Action<SpecialWeaponData> setup)
    {
        string path = $"{Folder}/{fileName}.asset";
        if (AssetDatabase.LoadAssetAtPath<SpecialWeaponData>(path) != null) return;

        var data = ScriptableObject.CreateInstance<SpecialWeaponData>();
        setup(data);
        AssetDatabase.CreateAsset(data, path);
    }
}
#endif
