using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Provisional keyboard and mouse input for testing the first-person controller.
/// This is the only gameplay script that reads hardware devices directly.
/// </summary>
[DefaultExecutionOrder(-100)]
public sealed class KeyboardMouseInput : MonoBehaviour, IInputProvider
{
    public Vector2 Move { get; private set; }
    public Vector2 Look { get; private set; }
    public bool JumpPressed { get; private set; }
    public bool GrapplePressed { get; private set; }
    public bool PrimaryFireHeld { get; private set; }
    public bool EscapePressed { get; private set; }
    public int UpgradeChoice { get; private set; }

    private void Update()
    {
        Move = ReadMove();
        Look = Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
        JumpPressed = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        GrapplePressed = Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame;
        PrimaryFireHeld = Mouse.current != null && Mouse.current.leftButton.isPressed;
        EscapePressed = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        UpgradeChoice = ReadUpgradeChoice();
    }

    private static int ReadUpgradeChoice()
    {
        if (Keyboard.current == null)
        {
            return 0;
        }

        // PROVISIONAL test bindings for Milestone 4 upgrade selection.
        if (Keyboard.current.digit1Key.wasPressedThisFrame) return 1;
        if (Keyboard.current.digit2Key.wasPressedThisFrame) return 2;
        if (Keyboard.current.digit3Key.wasPressedThisFrame) return 3;
        return 0;
    }

    private static Vector2 ReadMove()
    {
        if (Keyboard.current == null)
        {
            return Vector2.zero;
        }

        Vector2 movement = Vector2.zero;

        if (Keyboard.current.wKey.isPressed) movement.y += 1f;
        if (Keyboard.current.sKey.isPressed) movement.y -= 1f;
        if (Keyboard.current.dKey.isPressed) movement.x += 1f;
        if (Keyboard.current.aKey.isPressed) movement.x -= 1f;

        return Vector2.ClampMagnitude(movement, 1f);
    }
}
