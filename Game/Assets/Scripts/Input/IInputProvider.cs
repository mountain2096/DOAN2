using UnityEngine;

public interface IInputProvider
{
    Vector2 Move { get; }
    Vector2 Look { get; }
    bool JumpPressed { get; }
    bool GrappleHeld { get; }
    bool GrapplePressed { get; }
    bool LeftGrappleHeld { get; }
    bool RightGrappleHeld { get; }
    bool PullHeld { get; }
    bool PrimaryFireHeld { get; }
    bool EscapePressed { get; }
    int UpgradeChoice { get; }
}
