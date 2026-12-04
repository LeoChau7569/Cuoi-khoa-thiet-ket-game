using UnityEngine;

public enum ArcanaEffectType
{
    DoubleProjectile,   // Song Tia (+1 tia đạn)
    PiercingShots,      // Đạn Xuyên
    VampirismCrit,      // Huyết Khế (Hút máu & Chí mạng)
    SwiftFoot,          // Thần Tốc (+25% Tốc độ di chuyển)
    RapidFire,          // Liên Xạ (+22% Tốc độ bắn)
    UnlockTier2Evo      // Mở khóa tiến hóa cấp 2
}

[CreateAssetMenu(fileName = "NewArcana", menuName = "Survivor2D/Arcana Data")]
public class ArcanaData : ScriptableObject
{
    public string arcanaId;
    public string arcanaName;
    [TextArea] public string description;
    public Sprite icon;
    public ArcanaEffectType effectType;
}