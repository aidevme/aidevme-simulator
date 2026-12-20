using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>Reads keyboard, mouse and gamepad.</summary>
public static class Controls
{
    public static FlightInput Flight()
    {
        var input = new FlightInput();
        var keys = Keyboard.current;
        if (keys != null)
        {
            input.Pitch = Axis(keys.sKey, keys.wKey) + Axis(keys.downArrowKey, keys.upArrowKey);
            input.Roll = Axis(keys.dKey, keys.aKey) + Axis(keys.rightArrowKey, keys.leftArrowKey);
            input.Yaw = Axis(keys.eKey, keys.qKey);
            input.Throttle = Axis(keys.leftShiftKey, keys.leftCtrlKey);
            input.Boost = keys.spaceKey.isPressed;
        }
        var pad = Gamepad.current;
        if (pad != null)
        {
            var stick = pad.leftStick.ReadValue();
            input.Pitch -= stick.y;
            input.Roll += stick.x;
            input.Yaw += Axis(pad.rightShoulder, pad.leftShoulder);
            input.Throttle += pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
            input.Boost |= pad.buttonSouth.isPressed;
        }
        input.Pitch = Mathf.Clamp(input.Pitch, -1, 1);
        input.Roll = Mathf.Clamp(input.Roll, -1, 1);
        input.Yaw = Mathf.Clamp(input.Yaw, -1, 1);
        input.Throttle = Mathf.Clamp(input.Throttle, -1, 1);
        return input;
    }

    /// <summary>Head movement this frame in degrees: x = right, y = up.</summary>
    public static Vector2 Look()
    {
        var look = Vector2.zero;
        if (Mouse.current != null) look += Mouse.current.delta.ReadValue() * 0.08f;
        if (Gamepad.current != null) look += Gamepad.current.rightStick.ReadValue() * (120 * Time.unscaledDeltaTime);
        return look;
    }

    /// <summary>Turning the globe with keys or stick: x = east, y = north.</summary>
    public static Vector2 GlobeSpin()
    {
        var spin = Vector2.zero;
        var keys = Keyboard.current;
        if (keys != null)
            spin += new Vector2(
                Axis(keys.dKey, keys.aKey) + Axis(keys.rightArrowKey, keys.leftArrowKey),
                Axis(keys.wKey, keys.sKey) + Axis(keys.upArrowKey, keys.downArrowKey));
        if (Gamepad.current != null) spin += Gamepad.current.leftStick.ReadValue();
        return Vector2.ClampMagnitude(spin, 1);
    }

    /// <summary>Zooming the globe with keys or triggers: 1 = closer, -1 = away.</summary>
    public static float GlobeZoom()
    {
        float zoom = 0;
        var keys = Keyboard.current;
        if (keys != null) zoom += Axis(keys.pageUpKey, keys.pageDownKey) + Axis(keys.leftShiftKey, keys.leftCtrlKey);
        var pad = Gamepad.current;
        if (pad != null) zoom += pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
        return Mathf.Clamp(zoom, -1, 1);
    }

    /// <summary>Notches of the mouse wheel this frame, positive away from you. Mice differ in the size they report, so only the direction counts.</summary>
    public static float GlobeZoomSteps
    {
        get
        {
            float scroll = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0;
            return scroll > 0 ? 1 : scroll < 0 ? -1 : 0;
        }
    }

    /// <summary>One step to the left (-1) or right (1) in a row of choices, or 0.</summary>
    public static int MenuStep
    {
        get
        {
            var keys = Keyboard.current;
            var pad = Gamepad.current;
            bool left = keys != null && (keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame)
                || pad != null && pad.dpad.left.wasPressedThisFrame;
            bool right = keys != null && (keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame)
                || pad != null && pad.dpad.right.wasPressedThisFrame;
            return (right ? 1 : 0) - (left ? 1 : 0);
        }
    }

    public static Vector2 Pointer => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
    public static Vector2 PointerDelta => Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
    public static bool PointerPressed => Pressed(Mouse.current?.leftButton);
    public static bool PointerHeld => Mouse.current != null && Mouse.current.leftButton.isPressed;
    public static bool GlobeChoosePressed =>
        Pressed(Keyboard.current?.enterKey) || Pressed(Keyboard.current?.spaceKey) || Pressed(Gamepad.current?.buttonSouth);
    /// <summary>Leaves the map of a country for the globe.</summary>
    public static bool BackPressed =>
        Pressed(Keyboard.current?.escapeKey) || Pressed(Keyboard.current?.backspaceKey)
        || Pressed(Mouse.current?.rightButton) || Pressed(Gamepad.current?.buttonEast);
    public static bool GlobePressed => Pressed(Keyboard.current?.gKey);

    public static bool PausePressed => Pressed(Keyboard.current?.escapeKey) || Pressed(Gamepad.current?.startButton);
    public static bool HelpPressed => Pressed(Keyboard.current?.f1Key) || Pressed(Gamepad.current?.selectButton);
    public static bool HyperPressed => Pressed(Keyboard.current?.hKey);
    public static bool ViewPressed => Pressed(Keyboard.current?.vKey) || Pressed(Gamepad.current?.buttonWest);
    public static bool RestartPressed => Pressed(Keyboard.current?.rKey) || Pressed(Gamepad.current?.buttonNorth);
    public static bool DisplayPressed => Pressed(Keyboard.current?.uKey);
    public static bool WingmanPressed => Pressed(Keyboard.current?.iKey);
    public static bool QuitPressed => Pressed(Keyboard.current?.xKey) || Pressed(Gamepad.current?.buttonEast);

    /// <summary>Index of the start location chosen with the number keys, or -1.</summary>
    public static int StartPressed
    {
        get
        {
            var keys = Keyboard.current;
            if (keys == null) return -1;
            if (keys.digit1Key.wasPressedThisFrame) return 0;
            if (keys.digit2Key.wasPressedThisFrame) return 1;
            if (keys.digit3Key.wasPressedThisFrame) return 2;
            if (keys.digit4Key.wasPressedThisFrame) return 3;
            if (keys.digit5Key.wasPressedThisFrame) return 4;
            if (keys.digit6Key.wasPressedThisFrame) return 5;
            if (keys.digit7Key.wasPressedThisFrame) return 6;
            return -1;
        }
    }

    static float Axis(ButtonControl positive, ButtonControl negative) =>
        (positive.isPressed ? 1 : 0) - (negative.isPressed ? 1 : 0);

    static bool Pressed(ButtonControl button) => button != null && button.wasPressedThisFrame;
}
