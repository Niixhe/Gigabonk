using System.Reflection;
using System.Collections.Generic;

namespace HarmonyLib;

public class HarmonyMethod
{
    internal readonly MethodInfo Method;
    public HarmonyMethod(MethodInfo method) { Method = method; }
}

public class Harmony
{
    internal static readonly Dictionary<MethodBase, HarmonyMethod> Prefixes = new(), Postfixes = new();
    readonly List<MethodBase> owned = new();
    public Harmony(string id) {}
    public MethodInfo Patch(MethodBase original, HarmonyMethod prefix = null, HarmonyMethod postfix = null,
        HarmonyMethod transpiler = null, HarmonyMethod finalizer = null, HarmonyMethod ilmanipulator = null)
    {
        owned.Add(original);
        if (prefix != null) Prefixes.Add(original, prefix);
        if (postfix != null) Postfixes.Add(original, postfix);
        return null;
    }
    public void UnpatchSelf()
    {
        foreach (var method in owned) { Prefixes.Remove(method); Postfixes.Remove(method); }
        owned.Clear();
    }
}
