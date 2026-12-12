using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

public enum K { Left, Right, Up, Down, A, D, Space, Enter, R, G, N, Esc, Num1, Num2, Num3, Num4, Num5, Num6 }

/// Pembungkus input: jalan di Input Manager lama maupun Input System baru (default Unity 6).
public static class GameInput
{
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
    static Key Map(K k)
    {
        switch (k)
        {
            case K.Left: return Key.LeftArrow;
            case K.Right: return Key.RightArrow;
            case K.Up: return Key.UpArrow;
            case K.Down: return Key.DownArrow;
            case K.A: return Key.A;
            case K.D: return Key.D;
            case K.Space: return Key.Space;
            case K.Enter: return Key.Enter;
            case K.R: return Key.R;
            case K.G: return Key.G;
            case K.N: return Key.N;
            case K.Esc: return Key.Escape;
            case K.Num1: return Key.Digit1;
            case K.Num2: return Key.Digit2;
            case K.Num3: return Key.Digit3;
            case K.Num4: return Key.Digit4;
            case K.Num5: return Key.Digit5;
            default: return Key.Digit6;
        }
    }

    public static bool Held(K k)
    {
        var kb = Keyboard.current;
        return kb != null && kb[Map(k)].isPressed;
    }

    public static bool Pressed(K k)
    {
        var kb = Keyboard.current;
        return kb != null && kb[Map(k)].wasPressedThisFrame;
    }
#else
    static KeyCode Map(K k)
    {
        switch (k)
        {
            case K.Left: return KeyCode.LeftArrow;
            case K.Right: return KeyCode.RightArrow;
            case K.Up: return KeyCode.UpArrow;
            case K.Down: return KeyCode.DownArrow;
            case K.A: return KeyCode.A;
            case K.D: return KeyCode.D;
            case K.Space: return KeyCode.Space;
            case K.Enter: return KeyCode.Return;
            case K.R: return KeyCode.R;
            case K.G: return KeyCode.G;
            case K.N: return KeyCode.N;
            case K.Esc: return KeyCode.Escape;
            case K.Num1: return KeyCode.Alpha1;
            case K.Num2: return KeyCode.Alpha2;
            case K.Num3: return KeyCode.Alpha3;
            case K.Num4: return KeyCode.Alpha4;
            case K.Num5: return KeyCode.Alpha5;
            default: return KeyCode.Alpha6;
        }
    }

    public static bool Held(K k) { return Input.GetKey(Map(k)); }
    public static bool Pressed(K k) { return Input.GetKeyDown(Map(k)); }
#endif

    public static bool Gas { get { return Held(K.Right) || Held(K.D); } }
    public static bool Brake { get { return Held(K.Left) || Held(K.A); } }
    public static bool Boost { get { return Held(K.Space); } }
    public static bool Confirm { get { return Pressed(K.Enter); } }

    // Tembak: klik kiri / tap jari. Space sengaja tidak dipakai karena dipakai boost.
    public static bool FirePressed
    {
        get
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;
            var touch = Touchscreen.current;
            return touch != null && touch.primaryTouch.press.wasPressedThisFrame;
#else
            if (Input.GetMouseButtonDown(0)) return true;
            return Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began;
#endif
        }
    }
}
