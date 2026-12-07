using UnityEngine;
using UnityEngine.InputSystem;
[DefaultExecutionOrder(-100)]
public sealed class KeyboardMouseInput : MonoBehaviour, IInputProvider
{
    public Vector2 Move { get; private set; }
    public Vector2 Look { get; private set; }
    public bool JumpPressed { get; private set; }
    public bool GrappleHeld { get; private set; }
    public bool GrapplePressed { get; private set; }
    public bool LeftGrappleHeld { get; private set; }
    public bool RightGrappleHeld { get; private set; }
    public bool PullHeld { get; private set; }
    public bool PrimaryFireHeld { get; private set; }
    public bool EscapePressed { get; private set; }
    public int UpgradeChoice { get; private set; }
    private void Update()
    {
        Move = ReadMove();
        Look = Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
        JumpPressed = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        LeftGrappleHeld = Keyboard.current != null && Keyboard.current.qKey.isPressed || Gamepad.current != null && Gamepad.current.leftShoulder.isPressed;
        RightGrappleHeld = Keyboard.current != null && Keyboard.current.eKey.isPressed || Gamepad.current != null && Gamepad.current.rightShoulder.isPressed;
        GrappleHeld = LeftGrappleHeld || RightGrappleHeld;
        GrapplePressed = (Keyboard.current != null && (Keyboard.current.qKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame)) || (Gamepad.current != null && (Gamepad.current.leftShoulder.wasPressedThisFrame || Gamepad.current.rightShoulder.wasPressedThisFrame));
        PullHeld = Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
        PrimaryFireHeld = Mouse.current != null && Mouse.current.leftButton.isPressed;
        EscapePressed = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        UpgradeChoice = ReadUpgradeChoice();
    }
    private static int ReadUpgradeChoice()
    {
        if (Keyboard.current == null) return 0;
        if (Keyboard.current.digit1Key.wasPressedThisFrame) return 1;
        if (Keyboard.current.digit2Key.wasPressedThisFrame) return 2;
        if (Keyboard.current.digit3Key.wasPressedThisFrame) return 3;
        return 0;
    }
    private static Vector2 ReadMove()
    {
        if (Keyboard.current == null) return Vector2.zero;
        Vector2 m = Vector2.zero;
        if (Keyboard.current.wKey.isPressed) m.y++;
        if (Keyboard.current.sKey.isPressed) m.y--;
        if (Keyboard.current.dKey.isPressed) m.x++;
        if (Keyboard.current.aKey.isPressed) m.x--;
        return Vector2.ClampMagnitude(m, 1f);
    }
}
