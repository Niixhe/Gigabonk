namespace UnityEngine
{
    public struct Color
    {
        readonly float r,g,b,a;
        public Color(float r, float g, float b, float a) { this.r=r; this.g=g; this.b=b; this.a=a; }
        public bool Equals(Color other) => r == other.r && g == other.g && b == other.b && a == other.a;
    }
    public struct Vector2 { public float x,y; public Vector2(float x, float y) { this.x=x; this.y=y; } }
    public struct Rect
    {
        public float width { get; set; }
        public float height { get; set; }
    }
    public struct Vector3 { public float x,y,z; }
    public enum KeyCode { None = 0, Tab = 9, Space = 32, W = 119, A = 97, S = 115, D = 100, E = 101, F = 102,
        LeftControl = 306, RightControl = 305, LeftShift = 304, RightShift = 303, LeftAlt = 308, RightAlt = 307,
        Mouse0 = 323, Mouse1 = 324, Escape = 27, F1 = 282, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12 }
    public enum CursorLockMode { None, Locked, Confined }
    public static class Cursor { public static CursorLockMode lockState { get; set; } public static bool visible { get; set; } }
    public static class Screen { public static int width => 1920; public static int height => 1080; }
    public static class Time { public static float time { get; set; } public static float unscaledTime { get; set; } }
    public class Object
#if LOADER
        : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase
#endif
    {
#if LOADER
        protected Object() : base(System.IntPtr.Zero) {}
#endif
        public System.IntPtr GetCachedPtr() => new System.IntPtr(GetInstanceID());
        public int GetInstanceID() => GetHashCode();
        public static void Destroy(Object obj)
        {
            if (obj is GameObject g) GameObject.Live.Remove(g.Name);
            if (obj is Component c) GameObject.Components.Remove(c);
            if (obj is Material m) m.Destroyed = true;
        }
        public static T FindObjectOfType<T>() => default;
        public static T FindObjectOfType<T>(bool includeInactive)
        {
            foreach (var item in GameObject.Components)
                if (item is T match && (includeInactive || item.gameObject.activeInHierarchy)) return match;
            return default;
        }
        public static T Instantiate<T>(T original, Transform parent, bool worldPositionStays) where T : Component
        {
            var clone = new GameObject(original.gameObject.Name + "(Clone)");
            clone.AddComponent<RectTransform>().sizeDelta = original.GetComponent<RectTransform>().sizeDelta;
            return clone.AddComponent<T>();
        }
        public static implicit operator bool(Object obj) => obj is not null;
    }
    public enum FilterMode { Point }
    public class Texture : Object { public FilterMode filterMode { get; set; } }
    public class Texture2D : Texture
    {
        public Texture2D(int w, int h) {}
        public void SetPixel(int x, int y, Color color) {}
        public void Apply(bool updateMipmaps, bool makeNoLongerReadable) {}
    }
    public class GameObject : Object
    {
        internal static System.Collections.Generic.HashSet<string> Live = new();
        internal string Name;
        public GameObject(string name) { Name = name; Live.Add(name); }
        internal static readonly System.Collections.Generic.List<Component> Components = new();
        public T GetComponent<T>()
        {
            foreach (var item in GameObject.Components)
                if (item is T match && item.gameObject == this) return match;
            return default;
        }
        public T AddComponent<T>()
        {
            var value = System.Activator.CreateInstance<T>();
            if (value is Component component)
            {
                component.gameObject = this;
                Components.Add(component);
            }
            return value;
        }
        public Transform transform => null;
        public bool activeInHierarchy { get; set; } = true;
        public void SetActive(bool active) { activeInHierarchy = active; }
    }
    public class Component : Object
    {
        public GameObject gameObject { get; internal set; }
        public T GetComponent<T>() => gameObject.GetComponent<T>();
    }
    public class Behaviour : Component { public bool enabled { get; set; } = true; }
    public class Material : Object
    {
        readonly System.Collections.Generic.Dictionary<string,object> properties;
        internal bool Destroyed;
        internal Material() { properties = new(); }
        public Material(Material source) { properties = new(source.properties); }
        public bool HasProperty(string name) => properties.ContainsKey(name);
        public float GetFloat(string name) => (float)properties[name];
        public void SetFloat(string name, float value) => properties[name] = value;
        public void SetColor(string name, Color value) => properties[name] = value;
        internal Color GetColor(string name) => (Color)properties[name];
    }
    public class Renderer : Component
    {
        public Material sharedMaterial { get; set; }
        public bool enabled { get; set; } = true;
        public bool isVisible { get; set; } = true;
    }
    public class Camera : Behaviour
    {
        public static Camera main { get; set; }
        public Vector3 WorldToScreenPoint(Vector3 point) => point;
    }
    public class MonoBehaviour : Behaviour { public MonoBehaviour(System.IntPtr pointer) {} }
    public class Transform : Component
    {
        public Vector3 localScale { get; set; }
        internal Transform Parent;
        internal bool First;
        public void SetParent(Transform parent, bool worldPositionStays) => Parent = parent;
        public void SetAsFirstSibling() => First = true;
        public void SetAsLastSibling() => First = false;
    }
    public class RectTransform : Transform
    {
        public Vector2 anchorMin { get; set; }
        public Vector2 anchorMax { get; set; }
        public Vector2 pivot { get; set; }
        public Vector2 anchoredPosition { get; set; }
        public Vector2 sizeDelta { get; set; }
        public Rect rect => new Rect { width = sizeDelta.x, height = sizeDelta.y };
    }
}
namespace UnityEngine.SceneManagement
{
    public struct Scene { internal static string TestName = ""; public string name => TestName; }
    public static class SceneManager { public static Scene GetActiveScene() => default; }
}

namespace UnityEngine
{
    public class WaitForSeconds : Il2CppSystem.Object
    {
        public float m_Seconds { get; set; }
    }
}
namespace UnityEngine.Bindings
{
    public unsafe struct ManagedSpanWrapper
    {
        public readonly void* Pointer;
        public readonly int Length;
        public ManagedSpanWrapper(void* begin, int length) { Pointer = begin; Length = length; }
    }
}
