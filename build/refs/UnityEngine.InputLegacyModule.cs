namespace UnityEngine;
public static class Input
{
    internal static KeyCode TestKey = 0;
    internal static Vector3 TestMouse = default;
    internal static readonly System.Collections.Generic.HashSet<KeyCode> Held = new();
    public static bool GetKey(KeyCode key) => Held.Contains(key);
    public static bool GetMouseButton(int index) => Held.Contains((KeyCode)((int)KeyCode.Mouse0 + index));
    public static bool GetKeyDown(KeyCode key) => key == TestKey;
    public static bool GetMouseButtonDown(int button) => TestMouse.x >= 0;
    public static Vector3 mousePosition => TestMouse;
}
