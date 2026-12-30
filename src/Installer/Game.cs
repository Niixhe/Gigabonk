using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace GigaBonk;

internal sealed class Game
{
    const string Receipt = "BepInEx/GigaBonk.files";
    public readonly string Root;
    public Game(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder)) throw new IOException("Choose your MegaBonk folder.");
        Root = Path.GetFullPath(folder);
        Validate();
    }

    public string At(string path) => Path.Combine(Root, path.Replace('/', Path.DirectorySeparatorChar));
    bool Exists(string path) => File.Exists(At(path)) || Directory.Exists(At(path));

    void Validate()
    {
        foreach (var path in new[] { "Megabonk.exe", "GameAssembly.dll", "UnityPlayer.dll",
                 "Megabonk_Data/il2cpp_data/Metadata/global-metadata.dat" })
            if (!File.Exists(At(path))) throw new IOException("Choose the Windows game folder containing Megabonk.exe and Megabonk_Data.");
        if (!Loader.Windows64(File.OpenRead(At("Megabonk.exe"))))
            throw new IOException("This release supports Windows x64 only.");
        RejectLinks(Root, false);
        foreach (string path in Loader.Roots) RejectLinks(At(path), true);
    }

    static void RejectLinks(string path, bool recursive)
    {
        FileAttributes attr;
        try { attr = File.GetAttributes(path); }
        catch (FileNotFoundException) { return; }
        catch (DirectoryNotFoundException) { return; }
        if ((attr & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Linked mod files require manual review. " + path);
        if (recursive && (attr & FileAttributes.Directory) != 0)
            foreach (var child in Directory.EnumerateFileSystemEntries(path)) RejectLinks(child, true);
    }

    void CheckClosed()
    {
        Validate();
        if (Process.GetProcessesByName("Megabonk").Length != 0)
            throw new IOException("Close MegaBonk before changing its files.");
    }

    public bool Installed => File.Exists(At(Release.Plugin));
    public bool HasLoader => Loader.Required.All(p => File.Exists(At(p)) && new FileInfo(At(p)).Length > 0)
        && Loader.Windows64(File.OpenRead(At(Loader.Proxy))) && Loader.Windows64(File.OpenRead(At(Loader.Runtime)))
        && Loader.TargetsBepInEx(File.ReadAllText(At(Loader.Config)));
    public bool Managed => File.Exists(At(Receipt));
    public bool NeedsPack => !HasLoader || (Managed && ReadReceipt().Keys.Any(p => p != Release.Plugin && !File.Exists(At(p))));

    public void CheckInstall()
    {
        if (Exists("MelonLoader") || Exists("version.dll") || Exists("doorstop.dll"))
            throw new IOException("Another loader may be active. Resolve the conflict before installing.");
        if (!Managed && !HasLoader && Loader.Roots.Any(Exists))
            throw new IOException("Unrecognized or incomplete loader. Existing files will be left untouched.");
        if (Managed && Exists(Loader.Config) && !Loader.TargetsBepInEx(File.ReadAllText(At(Loader.Config))))
            throw new IOException("Doorstop now points to another loader.");
    }

    static string Hash(byte[] data)
    {
        using var sha = SHA256.Create();
        return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "");
    }

    Dictionary<string, string> ReadReceipt()
    {
        var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in File.ReadLines(At(Receipt)))
        {
            if (line.StartsWith("#")) continue;
            if (line.Length < 66 || line[64] != ' ') throw new IOException("Damaged GigaBonk file list.");
            string path = line.Substring(65);
            if (!Loader.Safe(path) || !(Loader.IsLoaderFile(path) || path == Release.Plugin))
                throw new IOException("Unexpected path in the GigaBonk file list.");
            files.Add(path, line.Substring(0,64));
        }
        return files;
    }

    public void Install(byte[] plugin, byte[] pack)
    {
        CheckClosed();
        CheckInstall();
        if (plugin.Length == 0) throw new IOException("Missing GigaBonk plugin.");
        var files = NeedsPack ? Loader.Unpack(pack ?? throw new IOException("Missing loader package."))
                              : new Dictionary<string, byte[]>();
        var receipt = Managed ? ReadReceipt() : new Dictionary<string, string>();
        foreach (var item in files.ToArray())
        {
            if (Exists(item.Key))
            {
                if (!receipt.ContainsKey(item.Key)) throw new IOException("File already exists. " + item.Key);
                // Never replace a user's existing loader configuration or another version.
                files.Remove(item.Key);
            }
            else receipt[item.Key] = Hash(item.Value);
        }
        files.Add(Release.Plugin, plugin);
        receipt[Release.Plugin] = Hash(plugin);
        var lines = receipt.Select(item => item.Value + " " + item.Key);
        files.Add(Receipt, Encoding.UTF8.GetBytes("# GigaBonk " + Release.Version + "\n" + string.Join("\n", lines)));
        var journal = new Stack<Action>();
        var staging = At(".gigabonk-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        try
        {
            foreach (var item in files)
            {
                string path = At(item.Key);
                string temp = Path.Combine(staging, Guid.NewGuid().ToString("N"));
                File.WriteAllBytes(temp, item.Value);
                EnsureParent(Path.GetDirectoryName(path), journal);
                if (File.Exists(path))
                {
                    string old = temp + ".old";
                    File.Move(path, old);
                    journal.Push(() => File.Move(old, path));
                }
                File.Move(temp, path);
                journal.Push(() => File.Delete(path));
                if (Hash(File.ReadAllBytes(path)) != Hash(item.Value))
                    throw new IOException("Write failed. " + item.Key);
            }
            if (!HasLoader || !Installed) throw new IOException("Installation did not verify.");
        }
        catch
        {
            while (journal.Count > 0) journal.Pop()();
            Directory.Delete(staging, true);
            throw;
        }
        Directory.Delete(staging, true);
    }

    static void EnsureParent(string folder, Stack<Action> journal)
    {
        if (Directory.Exists(folder)) return;
        EnsureParent(Path.GetDirectoryName(folder), journal);
        Directory.CreateDirectory(folder);
        journal.Push(() => Directory.Delete(folder));
    }

    public string[] Removal(bool full, bool keepPreferences)
    {
        Validate();
        if (!full)
            return new[] { Release.Plugin, keepPreferences ? null : Release.Preferences }
                .Where(p => p != null && File.Exists(At(p))).ToArray();
        if (!HasLoader) throw new IOException("Cannot identify a complete BepInEx IL2CPP installation.");
        if (Managed && ReadReceipt().TryGetValue(Loader.Proxy, out string proxyHash) &&
            Hash(File.ReadAllBytes(At(Loader.Proxy))) != proxyHash)
            throw new IOException("winhttp.dll has changed since installation. Review the loader manually before full removal.");
        return Loader.Roots.Where(Exists).ToArray();
    }

    public string[] Plugins() => new[] { "BepInEx/plugins", "BepInEx/patchers" }
        .Where(p => Directory.Exists(At(p)))
        .SelectMany(p => Directory.GetFiles(At(p), "*", SearchOption.AllDirectories))
        .Where(p => p.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
        .Select(p => p.Substring(Root.TrimEnd(Path.DirectorySeparatorChar).Length + 1)).ToArray();

    // Move whole recognized trees instead of recursively deleting a user's mods.
    public string Remove(bool full, bool keepPreferences, string[] approvedPlugins)
    {
        CheckClosed();
        var paths = Removal(full, keepPreferences);
        if (full && !Plugins().OrderBy(p => p).SequenceEqual(approvedPlugins.OrderBy(p => p)))
            throw new IOException("The mod list changed. Review it again.");
        if (paths.Length == 0) throw new IOException("No matching files found.");
        var backup = At("GigaBonk-backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-") + Guid.NewGuid().ToString("N").Substring(0,6));
        var journal = new Stack<Action>();
        try
        {
            foreach (var path in paths)
            {
                string from = At(path), to = Path.Combine(backup, path);
                Directory.CreateDirectory(Path.GetDirectoryName(to));
                if (Directory.Exists(from))
                {
                    Directory.Move(from, to);
                    journal.Push(() => Directory.Move(to, from));
                }
                else
                {
                    File.Move(from, to);
                    journal.Push(() => File.Move(to, from));
                }
            }
        }
        catch
        {
            while (journal.Count > 0) journal.Pop()();
            throw;
        }
        return backup;
    }
}
