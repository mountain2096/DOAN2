using UnityEngine;

/// <summary>
/// Provides abstract gameplay input without exposing hardware devices.
/// </summary>
public interface IInputProvider
{
    Vector2 Move { get; }
    Vector2 Look { get; }
    bool JumpPressed { get; }
    bool GrapplePressed { get; }
    bool PrimaryFireHeld { get; }

    // Used by CameraController for cursor behavior while keeping device access
    // inside the input provider.
    bool EscapePressed { get; }

    // 0 = none, 1..3 = upgrade option chosen (true only on the frame pressed).
    int UpgradeChoice { get; }
}
