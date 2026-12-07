using UnityEngine;

[DisallowMultipleComponent]
public sealed class GasTank : MonoBehaviour
{
    [Header("Gas")]
    [Min(0.01f)][SerializeField] private float maxGas = 100f;
    [Min(0f)][SerializeField] private float gas = 100f;
    [Min(0f)][SerializeField] private float regenPerSecond = 12f;
    [Min(0f)][SerializeField] private float regenDelay = 1f;
    [Min(0f)][SerializeField] private float groundRegenMultiplier = 3f;
    [Min(0f)][SerializeField] private float zeroGasLockout = 0.6f;
    private float regenWait, lockoutRemaining;
    public float MaxGas => maxGas;
    public float Gas => gas;
    public float Normalized => maxGas > 0f ? Mathf.Clamp01(gas / maxGas) : 0f;
    public float LockoutRemaining => lockoutRemaining;
    public bool LockedOut => lockoutRemaining > 0f;
    private void Update()
    {
        float dt = Time.deltaTime;
        lockoutRemaining = Mathf.Max(0f, lockoutRemaining - dt);
        if (regenWait > 0f) { regenWait = Mathf.Max(0f, regenWait - dt); return; }
        PlayerMovement movement = GetComponent<PlayerMovement>();
        float multiplier = movement != null && movement.GroundedState ? groundRegenMultiplier : 1f;
        gas = Mathf.Min(maxGas, gas + regenPerSecond * multiplier * dt);
    }
    public bool CanSpend(float amount) => !LockedOut && gas >= amount;
    public bool Spend(float amount)
    {
        if (!CanSpend(amount)) return false;
        gas = Mathf.Max(0f, gas - amount); regenWait = regenDelay;
        if (gas <= 0f) lockoutRemaining = zeroGasLockout;
        return true;
    }
    public bool Drain(float amount)
    {
        if (LockedOut || gas <= 0f) return false;
        gas = Mathf.Max(0f, gas - Mathf.Max(0f, amount));
        regenWait = regenDelay;
        if (gas <= 0f) lockoutRemaining = zeroGasLockout;
        return true;
    }
    public void ResetGas() { gas = maxGas; regenWait = 0f; lockoutRemaining = 0f; }
}
