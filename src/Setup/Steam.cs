using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace GigaBonk;

internal static class Steam
{
    public static string Locate()
    {
        try
        {
            var home = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string
                ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam");
            var vdf = Path.Combine(home, @"steamapps\libraryfolders.vdf");
            var libraries = new[] { home }.AsEnumerable();
            if (File.Exists(vdf))
                libraries = libraries.Concat(Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\"")
                    .Cast<Match>().Select(m => m.Groups[1].Value.Replace(@"\\", @"\")));
            return libraries.Select(p => Path.Combine(p, @"steamapps\common\Megabonk"))
                .FirstOrDefault(p => File.Exists(Path.Combine(p, "Megabonk.exe"))) ?? "";
        }
        catch (Exception) { return ""; } // Manual selection still works without Steam.
    }
}
