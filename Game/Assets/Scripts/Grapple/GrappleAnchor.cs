using UnityEngine;

/// <summary>Marks a stationary object as a possible grapple point.</summary>
public sealed class GrappleAnchor : MonoBehaviour
{
    [SerializeField] private bool allowGrapple = true;
    [SerializeField] private Transform attachPoint;

    public bool AllowGrapple => allowGrapple;
    public Transform AttachPoint => attachPoint != null ? attachPoint : transform;

    public void ConfigureForTest(bool isAllowed)
    {
        allowGrapple = isAllowed;
    }
}
