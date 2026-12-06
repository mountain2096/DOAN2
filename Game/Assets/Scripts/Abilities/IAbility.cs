using UnityEngine;

/// <summary>
/// Abstraction for an equippable player ability driven by AbilitySystem.
/// </summary>
public interface IAbility
{
    bool IsFiring { get; }
    bool HasHit { get; }
    Vector3 LastHitPoint { get; }
    Vector3 LastEndPoint { get; }

    void TickAbility(bool inputHeld, bool canFire, float deltaTime, Camera aimCamera, Transform ownerRoot);
    void ForceStop();
}
