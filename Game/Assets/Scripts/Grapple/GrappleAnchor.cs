using UnityEngine;
/// <summary>Legacy marker kept for existing assets. Terrain swing grappling does not use anchors.</summary>
[System.Obsolete("Swing grapple attaches to any static surface; GrappleAnchor is no longer required.")]
public sealed class GrappleAnchor : MonoBehaviour
{
    [SerializeField] private bool allowGrapple = true;
    [SerializeField] private Transform attachPoint;
    public bool AllowGrapple => allowGrapple;
    public Transform AttachPoint => attachPoint != null ? attachPoint : transform;
    public void ConfigureForTest(bool allowed) => allowGrapple = allowed;
}
