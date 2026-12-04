using UnityEngine;

public class GameBalanceConfig : MonoBehaviour
{
    public static GameBalanceConfig Instance { get; private set; }

    [Header("1. Nâng Cấp Base Stats Bằng Vàng (Chỉnh qua Inspector)")]
    [SerializeField] private int maxUpgradeLevel = 10;
    [SerializeField] private int dmgBaseCost = 100;
    [SerializeField] private int aspdBaseCost = 120;
    [SerializeField] private int spdBaseCost = 100;
    [SerializeField] private int hpBaseCost = 100;

    [Tooltip("Tổng cộng tối đa hoặc mỗi cấp (mặc định 1 DMG / Lv -> max 10)")]
    [SerializeField] private float dmgPerLevel = 1f;
    [Tooltip("Mỗi cấp cộng thêm hệ số tốc bắn (0.01f = +1% / Lv -> max +10%)")]
    [SerializeField] private float aspdPerLevel = 0.01f;
    [Tooltip("Mỗi cấp cộng thêm hệ số tốc chạy (0.01f = +1% / Lv -> max +10%)")]
    [SerializeField] private float spdPerLevel = 0.01f;
    [Tooltip("Mỗi cấp cộng thêm máu tối đa vào maxHp=100 (5f / Lv -> max +50 HP)")]
    [SerializeField] private float hpPerLevel = 5f;

    [Header("2. Mốc Mở Khóa Nhân Vật / Thành Tựu (Chỉnh qua Inspector)")]
    [SerializeField] private int targetLevelForMilestone = 15;
    [SerializeField] private int lv15ReachCountGoal = 15;
    [SerializeField] private int chestOpenGoal = 60;
    [SerializeField] private int bossDefeatGoal = 15;

    [Header("3. Thưởng Chỉ Số Khi Mở Khóa Nhân Vật")]
    [SerializeField] private float char1BonusAspd = 0.15f;
    [SerializeField] private float char3BonusDmg = 15f;

    public int MaxUpgradeLevel => Mathf.Max(1, maxUpgradeLevel);
    public int DmgBaseCost => Mathf.Max(1, dmgBaseCost);
    public int AspdBaseCost => Mathf.Max(1, aspdBaseCost);
    public int SpdBaseCost => Mathf.Max(1, spdBaseCost);
    public int HpBaseCost => Mathf.Max(1, hpBaseCost);

    public float DmgPerLevel => dmgPerLevel;
    public float AspdPerLevel => aspdPerLevel;
    public float SpdPerLevel => spdPerLevel;
    public float HpPerLevel => hpPerLevel;

    public int TargetLevelForMilestone => Mathf.Max(1, targetLevelForMilestone);
    public int Lv15ReachCountGoal => Mathf.Max(1, lv15ReachCountGoal);
    public int ChestOpenGoal => Mathf.Max(1, chestOpenGoal);
    public int BossDefeatGoal => Mathf.Max(1, bossDefeatGoal);

    public float Char1BonusAspd => char1BonusAspd;
    public float Char3BonusDmg => char3BonusDmg;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}