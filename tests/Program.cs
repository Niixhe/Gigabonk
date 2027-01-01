using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;
using GigaBonk;
using UnityEngine;

var checks = 0;
void Check(bool value, string name)
{
    if (!value) throw new Exception(name);
    Console.WriteLine("PASS " + name);
    checks++;
}
void Blocked(Action action, string test)
{
    try { action(); }
    catch (IOException) { Check(true, test); return; }
    catch (InvalidDataException) { Check(true, test); return; }
    throw new Exception("Expected refusal: " + test);
}

var dll = File.ReadAllBytes(Path.Combine(args[0], "GigaBonk.dll"));
using var plugin = new PEReader(new MemoryStream(dll));
using var setup = new PEReader(File.OpenRead(Path.Combine(args[0], "GigaBonkSetup.exe")));
var metadata = setup.GetMetadataReader();
byte[] SetupResource(string name)
{
    var resource = metadata.ManifestResources.Select(metadata.GetManifestResource)
        .Single(r => metadata.GetString(r.Name) == name);
    var reader = setup.GetSectionData(setup.PEHeaders.CorHeader.ResourcesDirectory.RelativeVirtualAddress + (int)resource.Offset).GetReader();
    return reader.ReadBytes(reader.ReadInt32());
}
Check(SetupResource("GigaBonk.dll").SequenceEqual(dll), "installer embeds exact plugin binary");
foreach (var file in new[] { "alagard.ttf", "Alagard.txt" })
    Check(SetupResource(file).SequenceEqual(File.ReadAllBytes(Path.Combine(args[0], "..", "assets", "fonts", file))),
        "installer includes original " + file);
var mod = plugin.GetMetadataReader();
Check(mod.GetAssemblyDefinition().Version.ToString(3) == Release.Version &&
    metadata.GetAssemblyDefinition().Version.ToString(3) == Release.Version, "release versions agree");
foreach (var binary in new[] { plugin, setup })
    Check(!binary.ReadDebugDirectory().Any(entry =>
        entry.Type == DebugDirectoryEntryType.EmbeddedPortablePdb || entry.Type == DebugDirectoryEntryType.CodeView),
        "release has no embedded debug symbols or PDB path");
var references = mod.AssemblyReferences.Select(mod.GetAssemblyReference).Select(r => mod.GetString(r.Name)).ToArray();
Check(references.Contains("BepInEx.Unity.IL2CPP") && references.Contains("Unity.TextMeshPro") && references.Contains("Assembly-CSharp") &&
    references.Contains("0Harmony") && references.Contains("UnityEngine.AnimationModule") &&
    references.Contains("Rewired_Core") && references.Contains("UnityEngine.AudioModule") && references.Contains("Il2CppInterop.Runtime") &&
    !references.Any(a => a.Contains("Tests")), "plugin references runtime APIs only");

byte[] WindowsBinary()
{
    var exe = new byte[128];
    exe[0] = 77; exe[1] = 90; exe[60] = 64; exe[64] = 80; exe[65] = 69;
    exe[68] = 100; exe[69] = 134;
    return exe;
}
byte[] Pack(string extra = null, bool badBinary = false)
{
    using var stream = new MemoryStream();
    using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, true))
    {
        void Entry(string name, string value)
        {
            using var entry = zip.CreateEntry(name).Open();
            if (!badBinary && (name == "BepInExPack/" + Loader.Proxy || name == "BepInExPack/" + Loader.Runtime))
            {
                entry.Write(WindowsBinary());
                return;
            }
            using var output = new StreamWriter(entry);
            output.Write(value);
        }
        foreach (var path in Loader.Required)
            Entry("BepInExPack/" + path, path == Loader.Config
                ? "[General]\r\nenabled = true\r\ntarget_assembly = BepInEx\\core\\BepInEx.Unity.IL2CPP.dll\r\n" : "test");
        Entry("BepInExPack/.doorstop_version", "fixture");
        Entry("BepInExPack/changelog.txt", "ignore");
        Entry("README.md", "ignore");
        if (extra != null) Entry("BepInExPack/" + extra, "bad");
    }
    return stream.ToArray();
}

foreach (var path in new[] { "../Megabonk.exe", "dotnet/../GameAssembly.dll", "dotnet\\..\\..\\outside",
                              "BepInEx/core/CON.txt", "dotnet/bad:stream", "dotnet/CoreCLR.dll" })
    Blocked(() => Loader.Unpack(Pack(path)), "reject archive entry " + path);
Blocked(() => Loader.Unpack(Pack(badBinary: true)), "reject wrong-architecture runtime");
var root = Directory.CreateTempSubdirectory("GigaBonk tests ").FullName;
try
{
    string At(string name) => Path.Combine(root, name);
    void Put(string name, string value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(At(name)));
        File.WriteAllText(At(name), value);
    }
    Blocked(() => new Game(root), "reject wrong folder");
    Put("Megabonk_Data/il2cpp_data/Metadata/global-metadata.dat", "fixture");
    Put("UnityPlayer.dll", "fixture");
    Put("GameAssembly.dll", "fixture");
    Put("save.sav", "progress");
    var exe = new byte[128];
    exe[0] = 77; exe[1] = 90; exe[60] = 64; exe[64] = 80; exe[65] = 69;
    File.WriteAllBytes(At("Megabonk.exe"), exe);
    Blocked(() => new Game(root), "reject non-x64 executable");
    exe[68] = 100; exe[69] = 134;
    File.WriteAllBytes(At("Megabonk.exe"), exe);
    var game = new Game(root);
    Put("version.dll", "other loader");
    Blocked(() => game.Install(dll, Pack()), "avoid loader conflict");
    File.Delete(At("version.dll"));
    Put("winhttp.dll", "unknown");
    Blocked(() => game.Install(dll, Pack()), "preserve unknown proxy");
    File.Delete(At("winhttp.dll"));
    game.Install(dll, Pack());
    Check(game.Installed && game.HasLoader && game.Managed && !game.NeedsPack &&
        !File.Exists(At("README.md")) && !File.Exists(At("changelog.txt")), "clean installation and receipt");
    LaunchSimulation.Run(game, Check);
    File.AppendAllText(At(Loader.Proxy), "changed");
    Blocked(() => game.Removal(true, false), "refuse full removal of an externally replaced loader");
    File.WriteAllBytes(At(Loader.Proxy), WindowsBinary());
    Put("BepInEx/plugins/Other/Other.dll", "third party");
    Put(Release.Preferences, "my preferences");
    Put(Release.Plugin, "old");
    game.Install(dll, null);
    Check(File.ReadAllBytes(At(Release.Plugin)).SequenceEqual(dll), "offline repair restores plugin");
    File.Delete(At("BepInEx/core/0Harmony.dll"));
    Check(game.NeedsPack, "detect missing chest hook dependency");
    game.Install(dll, Pack());
    Check(game.HasLoader, "repair Harmony");
    File.Delete(At(Loader.Runtime));
    Check(game.NeedsPack, "detect missing runtime");
    game.Install(dll, Pack());
    Check(game.HasLoader && File.ReadAllText(At(Release.Preferences)) == "my preferences", "repair missing runtime without resetting settings");
    var backup = game.Remove(false, true, null);
    Check(!game.Installed && game.HasLoader && File.Exists(Path.Combine(backup, Release.Plugin))
        && File.Exists(At(Release.Preferences)) && game.Plugins().Length == 1, "detach preserves other mods and preferences");
    game.Install(dll, null);
    game.Remove(false, false, null);
    Check(!File.Exists(At(Release.Preferences)) && game.HasLoader, "detach can remove preferences");
    File.Delete(At("BepInEx/GigaBonk.files"));
    game.Install(dll, null);
    Check(game.Installed && game.HasLoader, "reuse preexisting BepInEx");
    var approved = game.Plugins();
    Put("BepInEx/plugins/Late.dll", "new");
    Blocked(() => game.Remove(true, false, approved), "reconfirm if mods changed");
    var archive = game.Remove(true, false, game.Plugins());
    Check(!game.HasLoader && !game.Installed && !Directory.Exists(At("dotnet"))
        && File.Exists(Path.Combine(archive, "BepInEx/plugins/Other/Other.dll"))
        && File.ReadAllText(At("save.sav")) == "progress" && File.ReadAllBytes(At("Megabonk.exe")).SequenceEqual(exe),
        "full removal backs up mods, preserves game and save");
    if (!OperatingSystem.IsWindows())
    {
        Directory.CreateSymbolicLink(At("BepInEx"), archive);
        Blocked(() => game.Install(dll, Pack()), "refuse linked mod trees");
        Directory.Delete(At("BepInEx"));
    }
    // Force a collision on the last write after the new plugin has replaced the old one.
    game.Install(dll, Pack());
    Put(Release.Plugin, "prior DLL");
    File.Delete(At("BepInEx/GigaBonk.files"));
    Directory.CreateDirectory(At("BepInEx/GigaBonk.files"));
    Blocked(() => game.Install(dll, null), "late write failure");
    Check(File.ReadAllText(At(Release.Plugin)) == "prior DLL" && !Directory.EnumerateDirectories(root, ".gigabonk-*").Any(),
        "rollback restores the previous DLL");
}
finally { Directory.Delete(root, true); }

Check(MenuBadge.Frames.All(f => Regex.Replace(f, "<[^>]+>", "") == "GigaBonk") &&
      MenuBadge.Frames.Distinct().Count() > 20, "all shine frames keep the requested word intact");
Check(MenuBadge.Frame(.55f, true) != 0 && MenuBadge.Frame(.55f, false) == 0, "animation toggle");
UiSimulation.Run(Check);
TimelineSimulation.Run(Check);
ChestSimulation.Run(Check);
ModeSimulation.Run(Check);
SpeedSimulation.Run(Check);
PickerSimulation.Run(Check);
DamageSimulation.Run(Check);
HudSimulation.Run(Check);
JumpSimulation.Run(Check);
OutlineSimulation.Run(Check);
Console.WriteLine(checks + " checks passed.");
