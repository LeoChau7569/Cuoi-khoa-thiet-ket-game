using System.Collections.Generic;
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

    [Header("Chỉ số mở rộng (do Thẻ Chỉ Số tạo ra - xem StatCardLibrary)")]
    [Tooltip("Nhân sát thương của MỌI vũ khí (súng + vũ khí đặc biệt)")]
    public float damageMultiplier = 1f;
    [Tooltip("Nhân sát thương CHỈ của đạn súng thường")]
    public float projectileDamageMultiplier = 1f;
    [Tooltip("Số đạn cộng thêm mỗi loạt bắn. Vũ khí đặc biệt cũng được +số lượng tương ứng.")]
    public int extraProjectiles = 0;
    [Tooltip("Số quái xuyên thêm của đạn. Cứ 2 xuyên = +1 lần nảy Phi tiêu / +1 mục tiêu Sét.")]
    public int pierceBonus = 0;
    public float critChance = 0f;
    public float critDamageMultiplier = 1.75f;
    [Tooltip("Nhân vùng ảnh hưởng của vũ khí đặc biệt (bán kính, tầm bay, vụ nổ...)")]
    public float areaMultiplier = 1f;
    [Tooltip("Nhân sát thương Player nhận vào (0.8 = giảm 20%)")]
    public float damageTakenMultiplier = 1f;
    public float regenPerSecond = 0f;
    public float pickupRadiusMultiplier = 1f;
    [Tooltip("Nhân sát thương Cháy / độ mạnh làm Chậm của Băng")]
    public float burnPower = 1f;
    public float chillPower = 1f;
    [Tooltip("Quái Nhiễm Điện nhận thêm bao nhiêu % sát thương (0.2 = +20%)")]
    public float shockBonus = 0.2f;
    public int extraSpecialSlots = 0;

    [Header("Mức cộng mặc định khi nâng cấp Nội Tại / Level Up")]
    [SerializeField] private float defaultDamageBonus = 5f;
    [SerializeField] private float defaultFireRateBonus = 0.15f;
    [SerializeField] private float defaultMoveSpeedBonus = 0.10f;

    private readonly Dictionary<string, int> cardStacks = new Dictionary<string, int>();
    private Transform playerTf;
    private float lastAppliedMove = -1f;
    private float regenBuffer;
    private int findRetryFrame;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;

        if (playerTf == null && Time.frameCount - findRetryFrame > 60)
        {
            findRetryFrame = Time.frameCount;
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTf = p.transform;
        }

        // Tốc độ chạy: đẩy vào CharacterStatsHandler (TopDownCharacter2D) mỗi khi hệ số đổi
        if (playerTf != null && !Mathf.Approximately(lastAppliedMove, moveSpeedMultiplier))
        {
            TopDownPlayerBridge.ApplyMoveSpeedMultiplier(playerTf, moveSpeedMultiplier);
            lastAppliedMove = moveSpeedMultiplier;
        }

        // Hồi máu theo thời gian (gom lại rồi hồi 1 lần để không spam UI)
        if (regenPerSecond > 0f && PlayerHealth.Instance != null)
        {
            regenBuffer += regenPerSecond * Time.deltaTime;
            if (regenBuffer >= 0.5f)
            {
                PlayerHealth.Instance.HealSilent(regenBuffer);
                regenBuffer = 0f;
            }
        }
    }

    public int GetCardStacks(string id)
    {
        return cardStacks.TryGetValue(id, out int n) ? n : 0;
    }

    public void AddCardStack(string id)
    {
        cardStacks[id] = GetCardStacks(id) + 1;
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
