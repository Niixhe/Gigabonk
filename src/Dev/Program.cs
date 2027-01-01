using System;
using System.IO;
using GigaBonk;

try
{
    var game = new Game(args[0]);
    game.CheckInstall();
    Console.WriteLine($"MegaBonk x64 found. BepInEx {(game.HasLoader ? "present" : "missing")}. GigaBonk {(game.Installed ? "present" : "missing")}.");
    if (args.Length == 1) return 0;
    var plugin = File.ReadAllBytes(args[1]);
    byte[] pack = null;
    if (game.NeedsPack)
    {
        Console.WriteLine($"Installing BepInEx {Release.Pack} ...");
        pack = args.Length > 2 ? File.ReadAllBytes(args[2]) : await Loader.Download();
    }
    game.Install(plugin, pack);
    Console.WriteLine($"GigaBonk {Release.Version} files installed. Turn off Upload to Leaderboards in MegaBonk settings before playing.");
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex.GetBaseException().Message);
    return 1;
}
