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

    static bool Scores(bool allowed) =>
        (bool)Prefix(typeof(Leaderboards), nameof(Leaderboards.UploadScore)) == allowed &&
        (bool)Prefix(typeof(SteamLeaderboardsManagerNew), nameof(SteamLeaderboardsManagerNew.QueueLeaderboardUpload)) == allowed &&
        (bool)Prefix(typeof(SteamLeaderboardsManagerNew), nameof(SteamLeaderboardsManagerNew.UploadLeaderboardScore)) == allowed;

    public static void Run(Action<bool,string> check)
    {
        var plugin = new Plugin();
        plugin.Load();
        var host = new Host(IntPtr.Zero);
        var saved = new ChestOptions(plugin);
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
        check(plugin.Rules.Casual && Scores(false), "Casual blocks score creation, queue and upload");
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
        Frame(x:440);
        Frame(x:925);
        check(!plugin.Rules.Casual && Scores(false) && Label("Mode").Contains("Fresh run"),
            "switching to Competitive cannot release a Casual run");
        check(Enumerable.Range(0,5).All(i => Label("Option" + i).Contains("INACTIVE")) &&
            Label("Option4").Contains("ON"), "all stored chest values marked inactive");
        Frame(x:200,y:215);
        check(saved.AutoOpen.Value && Label("Option3").Contains("INACTIVE"), "edit stored Casual values while inactive");
        Scene.TestName = "FinalBossMap";
        Frame();
        check(Scores(false) && Mounted(), "stage changes do not restore uploads and inputs work in boss scene");
        check(!Notice(), "hide Casual notice during gameplay");
        var results = new DeathScreen { victoryScreen = new GameObject("Victory") };
        game.uiManager = new UiManager { deathScreen = results };
        results.victoryScreen.SetActive(false);
        game.isGameOver = true;
        Frame();
        check(!Notice(), "wait for the results panel during the end transition");
        results.victoryScreen.SetActive(true);
        Frame();
        check(Notice() && Label("CasualNotice") == "Casual mode, score not shown on the leaderboards" &&
            !Find<TextMeshProUGUI>("CasualNotice").raycastTarget, "show a non-interactive Casual footer on victory");
        Scene.TestName = "MainMenu";
        Frame();
        check(!Notice(), "clear the footer on return to menu");
        game.isGameOver = false;
        check(Label("ModeBadge") == "Competitive", "main menu badge identifies the selected mode");
        check(Scores(false) && !Mounted(), "delayed Casual scores stay blocked at the menu");
        Start();
        Scene.TestName = "GeneratedMap";
        Frame();
        check(Scores(true) && !plugin.Rules.Casual && Mounted(), "fresh Competitive run delegates scores to MegaBonk");
        Frame(KeyCode.F3);
        Frame(x:925);
        check(plugin.Rules.Casual && !Label("Option3").Contains("INACTIVE") && saved.AutoOpen.Value &&
            Scores(false), "Casual immediately blocks submissions and restores saved settings");
        Frame(x:925);
        check(Scores(false), "brief mid-run Casual toggle cannot be reversed for scoring");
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
        check(Notice(), "Casual notice survives a mid-run switch back to Competitive");
        results.deadUiWindow.SetActive(false);
        results.statsWindow = new GameObject("Stats");
        Frame();
        check(Notice(), "keep notice on stats screen");
        check(!Mounted(), "remove input display at game over");
        game.isGameOver = false;
        Start();
        Frame();
        check(!Notice() && Scores(true), "new Competitive run clears the previous result");
        game.isGameOver = true;
        Frame();
        check(!Notice(), "Competitive results have no Casual notice");
        plugin.Rules.Toggle();
        Frame();
        check(!Notice(), "changing mode after game over cannot relabel Competitive results");
        plugin.Rules.Toggle();
        game.isGameOver = false;
        Start();
        plugin.Config.Bind("General","Competitive",false,"").Value = false;
        plugin.Config.Bind("General","Competitive",false,"").Value = true;
        check(Scores(false), "config edits respect the same run restriction");
        host.OnDestroy();
        check(Scores(false), "score protection survives HUD cleanup");
        GameManager.Instance = null;
        MyInputManager.Player = null;
        Input.Held.Clear();
    }
}
