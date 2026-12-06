using UnityEngine;

public enum UpgradeEffectType
{
    AddMaxHealth,
    MultiplyMoveSpeed,
    LogOnly
}

[CreateAssetMenu(fileName = "UpgradeData", menuName = "DoAn2/Test Upgrade Data")]
public sealed class UpgradeData : ScriptableObject
{
    public string id;
    public string displayName;
    [TextArea] public string description;
    public UpgradeEffectType effectType;
    public float value;
}
