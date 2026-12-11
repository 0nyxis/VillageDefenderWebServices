using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

/// <summary>Lecture souris/clavier compatible ancien et nouveau Input System (même logique que CreateEventSystem).</summary>
public static class InputHelper
{
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
    public static Vector2 PointerPosition { get { return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero; } }
    public static bool PrimaryDown { get { return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame; } }
    public static bool SecondaryDown { get { return Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame; } }
    public static bool CancelDown { get { return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame; } }
#else
    public static Vector2 PointerPosition { get { return Input.mousePosition; } }
    public static bool PrimaryDown { get { return Input.GetMouseButtonDown(0); } }
    public static bool SecondaryDown { get { return Input.GetMouseButtonDown(1); } }
    public static bool CancelDown { get { return Input.GetKeyDown(KeyCode.Escape); } }
#endif
}
