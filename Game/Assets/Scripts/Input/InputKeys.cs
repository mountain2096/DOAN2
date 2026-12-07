using System;
using UnityEngine.InputSystem;

/// <summary>Null-safe access to configurable Input System keyboard keys.</summary>
public static class InputKeys
{
    private static bool IsAssigned(Key key) => key != Key.None && Enum.IsDefined(typeof(Key), key);

    private static UnityEngine.InputSystem.Controls.KeyControl GetControl(Key key)
    {
        Keyboard keyboard = Keyboard.current;
        if (!IsAssigned(key) || keyboard == null) return null;
        try { return keyboard[key]; }
        catch (ArgumentOutOfRangeException) { return null; }
    }

    public static bool IsPressed(Key key)
    {
        UnityEngine.InputSystem.Controls.KeyControl control = GetControl(key);
        return control != null && control.isPressed;
    }

    public static bool WasPressedThisFrame(Key key)
    {
        UnityEngine.InputSystem.Controls.KeyControl control = GetControl(key);
        return control != null && control.wasPressedThisFrame;
    }

    public static bool WasReleasedThisFrame(Key key)
    {
        UnityEngine.InputSystem.Controls.KeyControl control = GetControl(key);
        return control != null && control.wasReleasedThisFrame;
    }
}
