using UnityEngine;

public enum ArcanaEffectType
{
    DoubleProjectile,   
    PiercingShots,    
    VampirismCrit,      
    SwiftFoot,          // +25% Tốc độ di chuyển
    RapidFire,          // +22% Tốc độ bắn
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