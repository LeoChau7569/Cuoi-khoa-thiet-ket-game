using UnityEngine;

public enum UpgradeType
{
    DamageUp,
    FireRateUp,
    MoveSpeedUp
}

public class PlayerStats : MonoBehaviour
{
    public static PlayerStats Instance { get; private set; }

    [Header("Chỉ số khởi đầu của Player")]
    public float bonusDamage = 0f;
    public float moveSpeedMultiplier = 1f;
    public float fireRateMultiplier = 1f;

    [Header("Mức cộng mặc định khi nâng cấp Nội Tại / Level Up")]
    [SerializeField] private float defaultDamageBonus = 5f;
    [SerializeField] private float defaultFireRateBonus = 0.15f;
    [SerializeField] private float defaultMoveSpeedBonus = 0.10f;

    private void Awake()
    {
        Instance = this;
    }

    // Gọi từ Nội tại / Level Up (dùng mức cộng mặc định ngoài Inspector)
    public void ApplyUpgrade(UpgradeType type)
    {
        ApplyUpgrade(type, 0f);
    }

    // Gọi từ Rương báu (nếu customValue > 0 thì cộng đúng số nhập trên từng thẻ rương)
    public void ApplyUpgrade(UpgradeType type, float customValue)
    {
        switch (type)
        {
            case UpgradeType.DamageUp:
                bonusDamage += customValue > 0f ? customValue : defaultDamageBonus;
                break;
            case UpgradeType.FireRateUp:
                fireRateMultiplier += customValue > 0f ? customValue : defaultFireRateBonus;
                break;
            case UpgradeType.MoveSpeedUp:
                moveSpeedMultiplier += customValue > 0f ? customValue : defaultMoveSpeedBonus;
                break;
        }
    }
}