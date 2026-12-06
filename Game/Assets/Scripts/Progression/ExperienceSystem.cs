using System;
using UnityEngine;

public sealed class ExperienceSystem : MonoBehaviour
{
    private float currentExp;

    public float CurrentExp => currentExp;

    public event Action<float> OnExpChanged;

    public void AddExp(float amount)
    {
        if (amount <= 0f)
        {
            return;
        }

        currentExp += amount;
        OnExpChanged?.Invoke(currentExp);
    }

    public bool TrySpendExp(float amount)
    {
        if (amount <= 0f || currentExp < amount)
        {
            return false;
        }

        currentExp -= amount;
        OnExpChanged?.Invoke(currentExp);
        return true;
    }
}
