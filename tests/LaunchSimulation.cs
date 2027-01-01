using GigaBonk;

static class LaunchSimulation
{
    sealed class Bottle : WineSettings
    {
        public readonly Dictionary<(string,string),object> Values = new();
        protected override object Read(string key, string name) => Values.GetValueOrDefault((key,name));
        protected override void Write(string key, string name, string value) => Values[(key,name)] = value;
        protected override void Delete(string key, string name) => Values.Remove((key,name));
    }

    public static void Run(Game game, Action<bool,string> check)
    {
        var bottle = new Bottle();
        var key = (@"Software\Wine\AppDefaults\Megabonk.exe\DllOverrides", "winhttp");
        var global = (@"Software\Wine\DllOverrides", "winhttp");
        bottle.Values[global] = "builtin";
        bottle.Configure(game);
        bottle.Configure(game);
        check(Equals(bottle.Values[key], "native,builtin") && Equals(bottle.Values[global], "builtin"),
            "Wine Install and Repair set a MegaBonk-only native winhttp override");
        bottle.Values.Remove(key);
        bottle.Configure(game);
        check(Equals(bottle.Values[key], "native,builtin"), "Repair restores a missing Wine override");
        bottle.Remove(game);
        check(bottle.Values.Count == 1 && bottle.Values.ContainsKey(global), "full removal cleans up only Setup's override");
        bottle.Values[key] = "native,builtin";
        bottle.Configure(game);
        bottle.Remove(game);
        check(bottle.Values.ContainsKey(key), "keep preexisting compatible overrides on full removal");
        bottle.Values.Remove(key);
        bottle.Configure(game);
        bottle.Values[key] = "builtin,native";
        bool conflict = false;
        try { bottle.Configure(game); }
        catch (IOException) { conflict = true; }
        bottle.Remove(game);
        check(conflict && Equals(bottle.Values[key], "builtin,native"), "respect user edits on repair and removal");

        var native = LaunchCheck.StartInfo(game, false);
        var wine = LaunchCheck.StartInfo(game, true);
        check((native.Environment.TryGetValue("WINEDLLOVERRIDES", out string original) ? original : null) == Environment.GetEnvironmentVariable("WINEDLLOVERRIDES"),
            "Windows launch leaves Wine settings alone");
        check(wine.FileName == game.At("Megabonk.exe") && wine.WorkingDirectory == game.Root &&
            !wine.UseShellExecute && wine.EnvironmentVariables["WINEDLLOVERRIDES"].EndsWith("winhttp=n,b"),
            "Wine launch selects the installed game and passes native winhttp");
        var log = game.At("BepInEx/LogOutput.log");
        var started = "[Info   :  GigaBonk] GigaBonk " + Release.Version + " loaded\r\n";
        var first = new LaunchCheck(game);
        check(!first.Loaded() && !first.HasNewLog, "no startup claim without a new loader log");
        File.WriteAllText(log, started);
        check(first.Loaded(), "first launch confirms successful plugin initialization");
        var next = new LaunchCheck(game);
        check(!next.Loaded() && !next.HasNewLog, "stale BepInEx log cannot confirm launch");
        File.AppendAllText(log, "[Info : BepInEx] Loading [GigaBonk " + Release.Version + "]\n");
        check(!next.Loaded() && next.HasNewLog, "an appended loader line alone does not confirm plugin startup");
        File.AppendAllText(log, started);
        check(next.Loaded(), "new appended plugin confirmation recognized");
        var replaced = new LaunchCheck(game);
        File.WriteAllText(log, "[Info : BepInEx] Ready\n" + started);
        check(replaced.Loaded(), "normal overwritten log confirms startup");
    }
}
