using UnityEngine;

namespace Rewired;
public enum ControllerType { Keyboard, Mouse }
public enum Pole { Positive, Negative }
public class ActionElementMap
{
    public Pole axisContribution { get; set; }
    public KeyCode keyCode { get; set; }
}
public class Player
{
    public ControllerHelper controllers { get; } = new();
    public class ControllerHelper
    {
        public MapHelper maps { get; } = new();
        public class MapHelper
        {
            internal readonly System.Collections.Generic.Dictionary<string, ActionElementMap[]> Keys = new();
            public int GetElementMapsWithAction(ControllerType type, string action, bool skipDisabled,
                Il2CppSystem.Collections.Generic.List<ActionElementMap> results)
            {
                if (Keys.TryGetValue(action, out var matches))
                    foreach (var entry in matches) results.Add(entry);
                return results.Count;
            }
        }
    }
}
