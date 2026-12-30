using Assets.Scripts.Utility;
using Assets.Scripts.Actors.Player;
using Assets.Scripts.Inventory__Items__Pickups.AbilitiesPassive.Implementations;
using GigaBonk;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

static class SpeedSimulation
{
    public static void Run(Action<bool,string> check)
    {
        var history = new SpeedHistory();
        history.Record(0, 8);
        history.Record(.01f, 22);
        history.Record(.02f, 8);
        history.Record(.07f, 9);
        check(history.Peak == 22 && history[58] == 22 && history[59] == 9, "graph captures a one-frame slide boost");
        history.Record(3.99f, 5);
        check(history[0] == 22 && history.Peak == 22, "oldest graph column retains the peak for four seconds");
        history.Record(4, 6);
        check(history.Peak == 9 && history[59] == 6, "expired peak leaves the history");
        history.Record(1, 2);
        check(history.Peak == 2 && history[58] == 0, "clock reset clears stale samples");

        var owner = new Plugin();
        owner.Load();
        var host = new Host(IntPtr.Zero);
        var options = new SpeedOptions(owner);
        var keys = new InputOptions(owner);
        var game = GameManager.Instance = new GameManager { isPlaying = true };
        var movement = new PlayerMovement { Velocity = new Vector3 { x = 3, y = -12, z = 4 } };
        Scene.TestName = "GeneratedMap";
        MyTime.time = 0;
        void Frame(int x = -1, int y = 24, KeyCode key = 0)
        {
            Time.unscaledTime += .1f;
            if (!MyTime.paused) MyTime.time += .1f;
            Input.TestKey = key;
            Input.TestMouse = new Vector3 { x = x * 1.5f, y = 1080 - y * 1.5f };
            host.Update();
        }
        T Find<T>(string name) where T : Component => GameObject.Components.OfType<T>().Last(c => c.gameObject.Name == name);
        RectTransform Rect(string name) => Find<RectTransform>(name);
        string Text(string name) => Find<TextMeshProUGUI>(name).text;
        bool Live() => GameObject.Live.Contains("GigaBonkSpeed");
        Frame();
        check(!Live(), "wait for the player to spawn");
        PlayerMovement.Instance = movement;
        Frame();
        check(Live() && Text("SpeedValue") == "5.0" && Text("SpeedPeak") == "5.0", "horizontal speed excludes falling velocity");
        check(Rect("SpeedBar59").sizeDelta.y > 0 && Rect("SpeedBar58").sizeDelta.y == 0, "newest movement sample starts on the right");
        check(Rect("InputAnchor").anchoredPosition.y - InputDisplay.Height > Rect("SpeedAnchor").anchoredPosition.y,
            "default meter fits below keyboard");
        MyTime.paused = true;
        movement.Velocity = new Vector3 { y = -12 };
        Frame();
        check(Text("SpeedValue") == "5.0" && Rect("SpeedBar58").sizeDelta.y == 0, "pause freezes speed and graph");
        MyTime.paused = false;
        Frame();
        check(Text("SpeedValue") == "0.0" && Text("SpeedPeak") == "5.0", "vertical-only movement leaves horizontal speed at zero");
        owner.Rules.Toggle();
        Frame(key:KeyCode.F3);
        Frame(612);
        Frame(230, 72);
        check(!owner.Rules.Casual && Text("SpeedValue") == "12.0" && Text("SpeedPeak") == "12.0",
            "F3 Speed selects 3D and works in Competitive");
        Frame(220, 120);
        check(!options.Graph.Value && Rect("SpeedAnchor").sizeDelta.y == 42, "compact readout hides graph");
        Frame(220, 168);
        Frame(220, 216);
        Frame(220, 264);
        check(options.Position.Value == 1 && Rect("SpeedAnchor").anchorMin.x == .5f &&
            Rect("InputAnchor").anchoredPosition.y == InputDisplay.Height + 22 &&
            Math.Abs(Find<Canvas>("GigaBonkSpeed").scaleFactor - 1.8f) < .001f &&
            Find<CanvasGroup>("GigaBonkSpeed").alpha == .8f, "bottom center releases keyboard space, independent scale and opacity");
        Frame(220, 168);
        check(Rect("SpeedAnchor").anchorMin.y == 1, "top center option");
        Frame(220, 72);
        check(!Live(), "F3 disables speedometer");
        Frame(220, 72);
        Frame(220, 168);
        Frame(key:KeyCode.F3);
        keys.Corner.Value = 2;
        keys.Size.Value = 140;
        options.Size.Value = 60;
        Frame();
        check(Rect("SpeedAnchor").anchorMin.x == 1 && -Rect("SpeedAnchor").anchoredPosition.y * .6f >
            (InputDisplay.Height + 22) * 1.4f, "top docking accounts for different widget scales");
        keys.Enabled.Value = false;
        Frame();
        check(Live() && Rect("SpeedAnchor").anchoredPosition.y == -22, "meter stands alone when keyboard is off");
        movement.Velocity = new Vector3 { x = 20 };
        Frame();
        movement.Velocity = new Vector3 { x = float.NaN };
        Frame();
        check(Text("SpeedValue") == "20.0", "ignore invalid velocity");
        Scene.TestName = "FinalBossMap";
        movement.Velocity = new Vector3 { z = 2.25f };
        Frame();
        check(Text("SpeedPeak") == "2.3", "boss stage resets peak, displays tenths");
        game.uiManager = new UiManager { hud = new GameObject("FakeHUD") };
        game.uiManager.hud.SetActive(false);
        Frame();
        check(!Find<Canvas>("GigaBonkSpeed").gameObject.activeInHierarchy, "speed honors hidden game HUD");
        game.uiManager.hud.SetActive(true);
        PlayerMovement.Instance = new PlayerMovement();
        Frame();
        check(Text("SpeedPeak") == "0.0", "new player starts with empty speed history");
        var passive = new PassiveAbilitySpeedDemon { cap = 1.5f, speedIncrease = .75f };
        game.player = new MyPlayer { character = ECharacter.Fox, inventory = new PlayerInventory { passiveAbility = passive } };
        Frame();
        check(!GameObject.Live.Contains("SpeedDemon"), "hide passive panel on non-Calcium characters");
        game.player.character = ECharacter.Calcium;
        Frame();
        check(Text("DemonPercent") == "50%" && Rect("SpeedDemon").anchoredPosition.x < 0 &&
            Rect("DemonDigits").anchoredPosition.x == 0, "Calcium reads actual charge at rest and docks inward on the right");
        passive.speedIncrease = 1.35f;
        Frame();
        Vector2 near = Rect("DemonDigits").anchoredPosition;
        check(Text("DemonPercent") == "90%" && (near.x != 0 || near.y != 0), "gentle shake begins at 90 percent");
        passive.speedIncrease = 1.4999f;
        Frame();
        check(Text("DemonPercent") == "99%", "never round a partial charge up to full");
        passive.speedIncrease = passive.cap;
        Frame();
        Vector2 full = Rect("DemonDigits").anchoredPosition;
        Frame();
        Vector2 next = Rect("DemonDigits").anchoredPosition;
        check(Text("DemonPercent") == "100%" && (full.x != next.x || full.y != next.y),
            "full charge keeps shaking even as the number holds steady");
        check(Math.Abs(Speedometer.Shake(100, .02f).x) > 2 * Math.Abs(Speedometer.Shake(99, .02f).x),
            "maximum shake is distinct from near-full shake");
        MyTime.paused = true;
        Frame();
        check(Rect("DemonDigits").anchoredPosition.x == 0 && Rect("DemonDigits").anchoredPosition.y == 0,
            "pausing settles the percentage");
        MyTime.paused = false;
        passive.speedIncrease = .375f;
        options.Graph.Value = true;
        options.Position.Value = 1;
        Frame();
        check(Text("DemonPercent") == "25%" && Rect("DemonDigits").anchoredPosition.x == 0 &&
            Rect("SpeedDemon").sizeDelta.y == 72 && Rect("SpeedAnchor").anchoredPosition.x == -152,
            "damage stops shaking and expanded mode centers the pair");
        passive.cap = 0;
        Frame();
        check(!Rect("SpeedDemon").gameObject.activeInHierarchy && Rect("SpeedAnchor").anchoredPosition.x == -98,
            "invalid passive hides panel and restores the normal centered meter");
        passive.cap = .5f;
        Frame();
        check(Text("DemonPercent") == "75%" && Rect("SpeedDemon").gameObject.activeInHierarchy,
            "percentage uses live cap changes");
        game.player.inventory = null;
        Frame();
        check(!Rect("SpeedDemon").gameObject.activeInHierarchy && Live(), "missing inventory leaves speedometer intact");
        game.isGameOver = true;
        Frame();
        check(!Live(), "speedometer removed at game over");
        host.OnDestroy();
        GameManager.Instance = null;
        PlayerMovement.Instance = null;
    }
}
