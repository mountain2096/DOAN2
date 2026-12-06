using UnityEngine;

public struct DamageInfo
{
    public float amount;
    public GameObject source;

    public DamageInfo(float amount, GameObject source)
    {
        this.amount = amount;
        this.source = source;
    }
}
