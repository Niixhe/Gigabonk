using System;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace GigaBonk;

internal sealed class Wine : WineSettings
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr GetModuleHandle(string moduleName);
    [DllImport("kernel32.dll", ExactSpelling = true)]
    static extern IntPtr GetProcAddress(IntPtr module, string name);

    public static readonly Wine Current = Detect();

    static Wine Detect()
    {
        if (Environment.OSVersion.Platform != PlatformID.Win32NT) return null;
        try
        {
            if (GetProcAddress(GetModuleHandle("ntdll.dll"), "wine_get_version") != IntPtr.Zero) return new Wine();
        }
        catch (EntryPointNotFoundException) { }
        catch (DllNotFoundException) { }
        return null;
    }

    protected override object Read(string key, string name) =>
        Registry.GetValue(@"HKEY_CURRENT_USER\" + key, name, null);

    protected override void Write(string key, string name, string value) =>
        Registry.SetValue(@"HKEY_CURRENT_USER\" + key, name, value);

    protected override void Delete(string key, string name)
    {
        using var target = Registry.CurrentUser.OpenSubKey(key, true);
        target?.DeleteValue(name, false);
    }
}
