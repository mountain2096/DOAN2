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

    // Used by CameraController for cursor behavior while keeping device access
    // inside the input provider.
    bool EscapePressed { get; }
}
