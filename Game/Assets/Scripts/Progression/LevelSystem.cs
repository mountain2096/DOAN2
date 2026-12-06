using System;
using UnityEngine;

[RequireComponent(typeof(ExperienceSystem))]
public sealed class LevelSystem : MonoBehaviour
{
    // PROVISIONAL placeholder values; the GDD leaves the real EXP curve TBD.
    [SerializeField] private float baseExpToLevel = 20f;
    [SerializeField] private float expIncrementPerLevel = 10f;

    private ExperienceSystem experienceSystem;
    private int level = 1;
    private float expToNext;

    public int Level => level;
    public float ExpToNext => expToNext;

    public event Action<int> OnLevelUp;

    private void Awake()
    {
        experienceSystem = GetComponent<ExperienceSystem>();
        expToNext = CalculateExpToNext(level);
    }

    private void OnEnable()
    {
        experienceSystem.OnExpChanged += HandleExpChanged;
    }

    private void OnDisable()
    {
        experienceSystem.OnExpChanged -= HandleExpChanged;
    }

    private void HandleExpChanged(float _)
    {
        while (experienceSystem.TrySpendExp(expToNext))
        {
            level++;
            expToNext = CalculateExpToNext(level);
            OnLevelUp?.Invoke(level);
        }
    }

    private float CalculateExpToNext(int currentLevel)
    {
        return Mathf.Max(1f, baseExpToLevel + (currentLevel - 1) * expIncrementPerLevel);
    }
}
