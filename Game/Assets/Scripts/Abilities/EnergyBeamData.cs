using UnityEngine;

/// <summary>
/// Provisional configuration for the Energy Hand basic attack: Energy Beam.
/// </summary>
[CreateAssetMenu(fileName = "EnergyBeam", menuName = "DoAn2/Abilities/Energy Beam Data")]
public sealed class EnergyBeamData : ScriptableObject
{
    [Header("Damage (PROVISIONAL)")]
    [SerializeField] private float damagePerTick = 2.5f;
    [SerializeField] private float tickInterval = 0.1f;

    [Header("Targeting (PROVISIONAL)")]
    [SerializeField] private float range = 12f;
    [SerializeField] private float sphereCastRadius = 0.2f;

    [Header("Overheat (PROVISIONAL)")]
    [SerializeField] private float maxFireSeconds = 5f;
    [SerializeField] private float overheatLockSeconds = 1f;
    [SerializeField] private float cooldownSecondsWhenReleased = 2f;

    public float DamagePerTick => damagePerTick;
    public float TickInterval => tickInterval;
    public float Range => range;
    public float SphereCastRadius => sphereCastRadius;
    public float MaxFireSeconds => maxFireSeconds;
    public float OverheatLockSeconds => overheatLockSeconds;
    public float CooldownSecondsWhenReleased => cooldownSecondsWhenReleased;
}
