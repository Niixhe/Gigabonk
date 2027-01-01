using Assets.Scripts.Steam;
using Assets.Scripts.Utility;
using GigaBonk;
using HarmonyLib;
using Rewired;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

static class ModeSimulation
{
    static object Prefix(Type type, string method) =>
        Harmony.Prefixes[type.GetMethod(method)].Method.Invoke(null, null);

    static void Start() => Prefix(typeof(MyTime), nameof(MyTime.OnNewRunStarted));

    static bool ScoresBlocked() =>
        !(bool)Prefix(typeof(Leaderboards), nameof(Leaderboards.UploadScore)) &&
        !(bool)Prefix(typeof(SteamLeaderboardsManagerNew), nameof(SteamLeaderboardsManagerNew.QueueLeaderboardUpload)) &&
        !(bool)Prefix(typeof(SteamLeaderboardsManagerNew), nameof(SteamLeaderboardsManagerNew.UploadLeaderboardScore));

    public static void Run(Action<bool,string> check)
    {
        var upgraded = new Plugin();
        upgraded.Config.Bind("General", "Competitive", false, "").Value = true;
        var previous = new ChestOptions(upgraded);
        previous.Mode.Value = (int)ChestMode.Smart;
        previous.AutoOpen.Value = true;
        upgraded.Load();
        check(upgraded.Rules.Ready && previous.Current == ChestMode.Vanilla && ScoresBlocked(),
            "Competitive upgrades keep all chest changes off and block scores before any run");
        previous.Mode.Value = (int)ChestMode.Fast;
        ChestOptions.MigrateLegacyMode(upgraded);
        check(previous.Current == ChestMode.Fast, "legacy migration only applies once");
        Start();
        check(ScoresBlocked(), "upgrades block fresh-run uploads");

        var plugin = new Plugin();
        var saved = new ChestOptions(plugin);
        saved.Mode.Value = (int)ChestMode.Smart;
        plugin.Load();
        check(saved.Current == ChestMode.Smart, "upgrades preserve active chest settings");
        var host = new Host(IntPtr.Zero);
        var settings = new InputOptions(plugin);
        var game = GameManager.Instance = new GameManager { isPlaying = true };
        var player = MyInputManager.Player = new Player();
        var keys = player.controllers.maps.Keys;
        ActionElementMap Key(KeyCode key, Pole pole = Pole.Positive) => new() { keyCode = key, axisContribution = pole };
        keys["Horizontal"] = new[] { Key(KeyCode.A, Pole.Negative), Key(KeyCode.D) };
        keys["Vertical"] = new[] { Key(KeyCode.W), Key(KeyCode.S, Pole.Negative) };
        keys["Slide"] = new[] { Key(KeyCode.LeftShift) };
        keys["Jump"] = new[] { Key(KeyCode.Space) };
        keys["Interact"] = new[] { Key(KeyCode.F) };
        Scene.TestName = "GeneratedMap";
        void Frame(KeyCode key = 0, int x = -1, int y = 22)
        {
            Input.TestKey = key;
            Input.TestMouse = new Vector3 { x = x * 1.5f, y = 1080 - y * 1.5f };
            Time.unscaledTime += .1f;
            host.Update();
        }
        T Find<T>(string name) where T : Component => GameObject.Components.OfType<T>().Last(c => c.gameObject.Name == name);
        string Label(string name) => Find<TextMeshProUGUI>(name).text;
        bool Pressed(int i) => Find<RectTransform>("KeyTop" + i).anchoredPosition.y < 0;
        bool Notice() => GameObject.Live.Contains("GigaBonkRunNotice");
        bool Mounted() => GameObject.Live.Contains("GigaBonkInputs");
        Start();
        Frame();
        check(plugin.Rules.Ready && ScoresBlocked(), "Guard blocks score creation, queue and upload");
        check(!Harmony.Prefixes.ContainsKey(typeof(SteamLeaderboardsManagerNew).GetMethod("DownloadLeaderboardEntries")),
            "leaderboard reads untouched");
        check(Mounted() && Enumerable.Range(0,7).Select(i => Label("KeyLabel" + i))
            .SequenceEqual(new[] { "W","A","S","D","F","SHIFT","SPACE" }), "inputs use live primary bindings and axis direction");
        Input.Held.UnionWith(new[] { KeyCode.W, KeyCode.D, KeyCode.LeftShift, KeyCode.F, KeyCode.Space });
        Frame();
        check(Pressed(0) && !Pressed(1) && !Pressed(2) && Pressed(3) && Pressed(4) && Pressed(5) && Pressed(6),
            "simultaneous movement, slide, interaction and jump");
        Frame(KeyCode.F3);
        check(!Pressed(0) && !Pressed(6), "menu suppresses key presses");
        check(Label("Version").Contains("Turn off Upload to Leaderboards") && Label("ScoreStatus") == "Scores blocked",
            "F3 reminds players to disable the game setting");
        Frame(x:440);
        Frame(x:925);
        check(ScoresBlocked() && !GameObject.Live.Contains("ModeSwitch") && saved.Current == ChestMode.Smart,
            "score indicator replaces the mode switch and ignores clicks");
        Frame(x:200,y:72);
        check(saved.Current == ChestMode.Vanilla && !Label("Option0").Contains("INACTIVE") &&
            Enumerable.Range(1,4).All(i => Label("Option" + i).Contains("INACTIVE")) && ScoresBlocked(),
            "Vanilla leaves only the chest mode active and still blocks scores");
        Frame(x:200,y:215);
        check(saved.AutoOpen.Value && Label("Option3").Contains("INACTIVE"), "Vanilla retains inactive preferences");
        Scene.TestName = "FinalBossMap";
        Frame();
        check(ScoresBlocked() && Mounted(), "stage changes do not restore uploads and inputs work in boss scene");
        check(!Notice(), "hide score notice during gameplay");
        var results = new DeathScreen { victoryScreen = new GameObject("Victory") };
        game.uiManager = new UiManager { deathScreen = results };
        results.victoryScreen.SetActive(false);
        game.isGameOver = true;
        Frame();
        check(!Notice(), "wait for the results panel during the end transition");
        results.victoryScreen.SetActive(true);
        Frame();
        check(Notice() && Label("ScoreNotice") == "GigaBonk  /  Leaderboard uploads blocked" &&
            !Find<TextMeshProUGUI>("ScoreNotice").raycastTarget, "show a non-interactive score footer on victory");
        Scene.TestName = "MainMenu";
        Frame();
        check(!Notice(), "clear the footer on return to menu");
        game.isGameOver = false;
        check(Label("ScoreBadge") == "Leaderboard uploads blocked", "main menu badge reports blocked submissions");
        check(ScoresBlocked() && !Mounted(), "delayed scores stay blocked at the menu");
        Start();
        Scene.TestName = "GeneratedMap";
        Frame();
        check(ScoresBlocked() && Mounted(), "fresh run with Vanilla chests blocks all three upload methods");
        Frame(KeyCode.F3);
        Frame(x:200,y:72);
        check(saved.Current == ChestMode.Fast && !Label("Option3").Contains("INACTIVE") && saved.AutoOpen.Value &&
            ScoresBlocked(), "Fast restores saved preferences and leaves upload block in place");
        Frame(x:525);
        for (int i = 1; i <= 4; i++) Frame(x:220, y:72 + 48*i);
        check(settings.Corner.Value == 1 && settings.Size.Value == 120 && settings.Opacity.Value == 80 &&
            settings.Mouse.Value, "Inputs tab adjusts corner, size, opacity and mouse display");
        Frame(KeyCode.F3);
        Input.Held.Clear();
        Input.Held.Add(KeyCode.Mouse1);
        keys["Interact"] = new[] { Key(KeyCode.E) };
        Time.unscaledTime += 1;
        Frame();
        check(Pressed(8) && !Pressed(7) && !Pressed(4) && Label("KeyLabel4") == "E", "refresh bindings and show right mouse");
        results.victoryScreen.SetActive(false);
        results.deadUiWindow = new GameObject("Death");
        game.isGameOver = true;
        Frame();
        check(Notice(), "score notice after changing chest settings");
        results.deadUiWindow.SetActive(false);
        results.statsWindow = new GameObject("Stats");
        Frame();
        check(Notice(), "keep notice on stats screen");
        check(!Mounted(), "remove input display at game over");
        game.isGameOver = false;
        Start();
        Frame();
        check(!Notice() && ScoresBlocked(), "new run clears the previous result and keeps uploads blocked");
        game.isGameOver = true;
        Frame();
        check(Notice() && Label("ScoreNotice").Contains("blocked") && ScoresBlocked(),
            "results show the upload block");
        foreach (var mode in Enum.GetValues<ChestMode>())
        {
            saved.Mode.Value = (int)mode;
            Frame();
            check(Notice() && ScoresBlocked(), mode + " never releases a score after game over");
        }
        game.isGameOver = false;
        Start();
        plugin.Config.Bind("General", "Competitive", false, "").Value = true;
        check(ScoresBlocked(), "changing the obsolete preference cannot enable uploads");
        host.OnDestroy();
        check(ScoresBlocked(), "score protection survives HUD cleanup");
        GameManager.Instance = null;
        MyInputManager.Player = null;
        Input.Held.Clear();
    }
}
