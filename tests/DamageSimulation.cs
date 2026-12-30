using Assets.Scripts.Saves___Serialization.Progression.Stats;
using Assets.Scripts.Utility;
using GigaBonk;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

static class DamageSimulation
{
    static void Add(string name, float amount) =>
        RunStats.damageSources[name] = new DamageSource { damageSource = name, damage = amount };

    public static void Run(Action<bool,string> check)
    {
        var history = new DamageHistory();
        RunStats.damageSources = new();
        Add("Sword", 500);
        Add("Bolt", 300);
        Add("Fire", float.PositiveInfinity);
        Add("Invalid", float.NaN);
        Add("Unused", -1);
        history.Sample(1);
        history.Rank(true);
        check(history.Count == 2 && history.Dps == 160 && history.Total == 800 && history[0].Dps == 100,
            "five-second denominator during warmup, invalid damage ignored");
        history.Sample(2);
        check(history.Dps == 160 && history.Total == 800, "repeated counters add no damage");
        Add("Bolt", 400);
        history.Sample(3);
        history.Sample(5.99f);
        check(history.Dps == 180 && history.Peak == 180, "overlapping burst contributes to the peak");
        history.Sample(6);
        history.Rank(true);
        check(history.Dps == 20 && history.Count == 1 && history[0].Name == "Bolt",
            "five-second boundary expires the first hit of each source independently");
        history.Rank(false);
        check(history.Count == 2 && history[0].Name == "Sword" && history.Total == 900,
            "different leaders in live and total rankings");
        history.Sample(8);
        history.Rank(true);
        check(history.Count == 0 && history.Dps == 0 && history.Peak == 180, "quiet window retains peak");
        Add("Bolt", 500);
        history.Sample(9);
        history.Rank(true);
        check(history[0].Key == "Bolt" && history[1].Key == "Sword", "equal DPS uses stable source ordering");
        history.Sample(0);
        check(history.Dps == 0 && history.Total == 1000 && history.Peak == 180,
            "clock reset does not count earlier damage twice");
        Add("Bolt", 20);
        history.Sample(1);
        check(history.Dps == 4 && history.Total == 520, "lower counter never produces negative DPS");
        check(DamageMeter.Number(12500) == "12.5K" && DamageMeter.Number(2580000) == "2.6M",
            "high damage abbreviations");

        var owner = new Plugin();
        owner.Load();
        var host = new Host(IntPtr.Zero);
        var options = new DamageOptions(owner);
        var game = GameManager.Instance = new GameManager { isPlaying = true };
        Scene.TestName = "GeneratedMap";
        void Start()
        {
            RunStats.damageSources = new();
            MyTime.time = 0;
            Harmony.Prefixes[typeof(MyTime).GetMethod(nameof(MyTime.OnNewRunStarted))].Method.Invoke(null, null);
        }
        void Frame(int x = -1, int y = 24, KeyCode key = 0)
        {
            Time.unscaledTime += .25f;
            if (!MyTime.paused) MyTime.time += .25f;
            Input.TestKey = key;
            Input.TestMouse = new Vector3 { x = x * 1.5f, y = 1080 - y * 1.5f };
            host.Update();
        }
        T Find<T>(string name) where T : Component => GameObject.Components.OfType<T>().Last(c => c.gameObject.Name == name);
        string Text(string name) => Find<TextMeshProUGUI>(name).text;
        bool Active(string name) => Find<RectTransform>(name).gameObject.activeInHierarchy;
        bool Visible() => Find<Canvas>("GigaBonkDamage").gameObject.activeInHierarchy;
        bool SingleLine(string name)
        {
            var label = Find<TextMeshProUGUI>(name);
            return !label.enableWordWrapping && label.enableAutoSizing && label.fontSizeMin > 0 &&
                label.fontSizeMin < label.fontSizeMax && label.fontSizeMax <= label.GetComponent<RectTransform>().sizeDelta.y;
        }
        bool Fits(string name, string sample)
        {
            // Exercise a wide pixel font with one em per character at the smallest permitted size.
            var label = Find<TextMeshProUGUI>(name);
            return SingleLine(name) && sample.Length * label.fontSizeMin <= label.GetComponent<RectTransform>().sizeDelta.x;
        }
        bool Separated(string left, string right)
        {
            var a = Find<RectTransform>(left);
            var b = Find<RectTransform>(right);
            float width = Find<RectTransform>("DamageAnchor").sizeDelta.x;
            float Edge(RectTransform rect) => rect.anchorMin.x * width + rect.anchoredPosition.x - rect.pivot.x * rect.sizeDelta.x;
            return Edge(a) + a.sizeDelta.x + 6 <= Edge(b);
        }

        Start();
        Frame();
        check(!GameObject.Live.Contains("GigaBonkDamage"), "no damage HUD until the first hit");
        Add("Bone", 123.5f);
        Frame();
        MyTime.time += 6;
        Add("Bone", 213.5f);
        Frame();
        MyTime.time += 6;
        Add("Bone", 337);
        options.Mode.Value = 2;
        Frame();
        check(Text("SourceValue0") == "337" && Text("SourceShare0") == "100%" && Text("DamagePeak") == "PEAK DPS   24.7" &&
            Fits("SourceShare0", "100%") && Fits("DamagePeak", "PEAK DPS   24.7") &&
            Find<RectTransform>("SourceShare0").sizeDelta.x >= 4 * Find<TextMeshProUGUI>("SourceShare0").fontSizeMax,
            "single-source total has room for all four percentage glyphs at full size");
        check(Separated("DamageTitle", "DamageAmount") && Fits("DamageAmount", "1.2E+15") &&
            Fits("DamagePeak", "PEAK DPS   1.2E+15") && Enumerable.Range(0,8).All(i =>
                SingleLine("SourceName" + i) && Fits("SourceValue" + i, "1.2E+15") && Fits("SourceShare" + i, "100%") &&
                Separated("SourceName" + i,"SourceValue" + i) && Separated("SourceValue" + i,"SourceShare" + i)),
            "damage columns fit wide values with space between single-line fields");
        Start();
        options.Mode.Value = 1;
        Add("Sword", 500);
        Add("Bolt", 200);
        Add("Passive", 100);
        Add("Fire", 80);
        Add("Gloves", 70);
        Add("Spike", 50);
        Frame();
        check(Visible() && Text("DamageAmount") == "200" && Text("SourceName0") == "Sword" &&
            Text("SourceValue0") == "100" && Text("SourceShare0") == "50%", "DPS, name, value and percent");
        check(Text("SourceName4") == "Other" && Text("SourceValue4") == "24" && Text("SourceShare4") == "12%" &&
            !Active("DamageRow5") && !Active("DamageCrown"), "compact overflow preserves all damage");
        check(Find<RectTransform>("DamageAnchor").anchorMin.x == 0, "damage starts opposite the timeline");
        new TimelineOptions(owner).Left.Value = true;
        MyTime.paused = true;
        Time.unscaledTime += 8;
        Frame();
        check(Find<RectTransform>("DamageAnchor").anchorMin.x == 1 && Text("DamageAmount") == "200",
            "paused clock freezes DPS and timeline side swap moves the meter");
        MyTime.paused = false;
        MyTime.time += 6;
        Add("Bolt", 400);
        Frame();
        check(Text("SourceName0") == "Bolt" && Text("DamageAmount") == "40" &&
            Text("DamagePeak") == "PEAK DPS   200" && !Active("DamageRow1"), "fresh damage outranks old damage");
        Frame(key: KeyCode.F3);
        Frame(700);
        Frame(250,72);
        check(options.Mode.Value == 2 && Text("SourceName0") == "Sword" && Text("DamageAmount") == "1.2K",
            "F3 Damage switches to run totals without resetting");
        Frame(250,120);
        Frame(250,168);
        Frame(250,216);
        Frame(250,264);
        check(!options.Results.Value && Find<CanvasGroup>("GigaBonkDamage").alpha == .8f &&
            Math.Abs(Find<Canvas>("GigaBonkDamage").scaleFactor - 1.8f) < .001f &&
            Text("SourceName5") == "Other" && Text("SourceShare5") == "4%", "recap, scale, opacity and source count");
        Frame(250,72);
        check(!Visible(), "HUD off");
        Frame(250,120);
        Frame(250,72);
        Frame(925);
        Frame(key: KeyCode.F3);
        Scene.TestName = "FinalBossMap";
        Frame();
        check(Visible() && !owner.Rules.Casual && Text("DamagePeak") == "PEAK DPS   200",
            "Competitive and boss stage preserve the run peak");
        game.uiManager = new UiManager { hud = new GameObject("HUD") };
        game.uiManager.hud.SetActive(false);
        Frame();
        check(!Visible(), "meter obeys hidden game HUD");
        var screen = game.uiManager.deathScreen = new DeathScreen { victoryScreen = new GameObject("Victory") };
        Add("Gloves", 700);
        Add("Extra1", 10);
        Add("Extra2", 10);
        Add("Extra3", 10);
        game.isGameOver = true;
        game.isPlaying = false;
        MyTime.paused = true;
        Frame();
        check(Visible() && Active("DamageCrown") && Text("SourceName0") == "Gloves" && Text("SourceValue0") == "700" &&
            Text("DamagePage") == "Tab   1/2", "victory takes a final snapshot and crowns the top total");
        check(Fits("DamageTitle", "RUN DAMAGE") && Fits("DamagePeak", "PEAK DPS   1.2E+15") &&
            Fits("DamagePage", "Tab   1/2") && Separated("DamagePeak", "DamagePage") && Fits("SourceShare0","100%"),
            "results keep the peak, page counter and percentages on one line");
        RunStats.damageSources = null;
        Frame(key: KeyCode.Tab);
        check(Text("SourceName0") == "Extra3" && !Active("DamageCrown") && !Active("DamageRow1"),
            "second results page still works after native counters disappear");
        Frame(key: KeyCode.Tab);
        check(Text("DamageAmount") == "1.9K" && Active("DamageCrown"), "Tab wraps to first page");
        screen.victoryScreen.SetActive(false);
        screen.statsWindow = new GameObject("Stats");
        Frame();
        check(!Visible(), "leave native stats unobstructed");
        screen.deadUiWindow = new GameObject("Death");
        screen.statsWindow.SetActive(false);
        Frame();
        check(Visible(), "death recap");
        options.Results.Value = false;
        Frame();
        check(!Visible(), "independent recap toggle");
        MyTime.paused = false;
        game.isGameOver = false;
        game.isPlaying = true;
        game.uiManager = null;
        Start();
        Add("New", 5);
        Frame();
        check(Visible() && Text("SourceName0") == "New" && Text("DamagePeak") == "PEAK DPS   1" &&
            !Active("DamageCrown"), "retry clears old sources, crown and peak");
        Scene.TestName = "MainMenu";
        Frame();
        check(!GameObject.Live.Contains("GigaBonkDamage"), "menu removes damage canvas");
        host.OnDestroy();
        GameManager.Instance = null;
        RunStats.damageSources = null;
    }
}
