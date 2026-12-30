using Assets.Scripts.Game.Spawning.New;
using Assets.Scripts.Game.Spawning.New.Timelines;
using Assets.Scripts.Managers;
using Assets.Scripts.Saves___Serialization.Progression.Stats;
using Assets.Scripts.Utility;
using GigaBonk;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

static class HudSimulation
{
    public static void Run(Action<bool,string> check)
    {
        var owner = new Plugin();
        owner.Load();
        var host = new Host(IntPtr.Zero);
        var hud = new GameObject("NativeHud").AddComponent<RectTransform>();
        hud.sizeDelta = new Vector2(1600, 900);
        var game = GameManager.Instance = new GameManager { isPlaying = true,
            uiManager = new UiManager { hud = hud.gameObject } };
        PlayerMovement.Instance = new PlayerMovement();
        RunStats.damageSources = new();
        RunStats.damageSources["test"] = new DamageSource { damageSource = "Sword", damage = 50 };
        var stage = new StageTimeline();
        stage.events.Add(new() { TestSeconds = 70, eTimelineEvent = ETimelineEvent.EMiniBoss });
        EnemyManager.Instance = new EnemyManager { summonerController = new SummonerController { timeline = stage } };
        MyTime.stageTimer = 0;
        Scene.TestName = "GeneratedMap";
        void Frame(int x = -1, int y = 24, KeyCode key = 0, bool held = false)
        {
            Time.unscaledTime += .25f;
            MyTime.time += .25f;
            Input.TestKey = key;
            if (held) Input.Held.Add(KeyCode.Mouse0);
            else Input.Held.Remove(KeyCode.Mouse0);
            Input.TestMouse = new Vector3 { x = x * 1.5f, y = 1080 - y * 1.5f };
            host.Update();
        }
        void Edit()
        {
            Frame(key: KeyCode.F3);
            Frame(800);
        }
        T Find<T>(string name) where T : Component => GameObject.Components.OfType<T>().Last(c => c.gameObject.Name == name);
        RectTransform Rect(string name) => Find<RectTransform>(name);
        string Text(string name) => Find<TextMeshProUGUI>(name).text;
        bool Near(float a, float b) => Math.Abs(a - b) < .01f;
        Frame();
        string[] widgets = { "GigaBonkInputs", "GigaBonkTimeline", "GigaBonkDamage", "GigaBonkSpeed" };
        check(widgets.All(n => Rect(n).Parent == hud && Rect(n).First &&
            Find<Canvas>(n).sortingOrder <= 0 && Rect(n).gameObject.GetComponent<GraphicRaycaster>() == null),
            "all four gameplay canvases are under native HUD graphics, with no input capture");
        check(Near(Rect("GigaBonkSpeed").localScale.x, 1.25f) && Near(Rect("GigaBonkInputs").sizeDelta.x,1280),
            "nested viewports compensate for native canvas scale");
        hud.sizeDelta = new Vector2(1920,1080);
        Frame();
        check(Near(Rect("GigaBonkDamage").localScale.x, 1.5f), "native scale changes propagate");
        Edit();
        check(owner.Layout.Editing && MenuBar.IsOpen && Cursor.visible &&
            widgets.All(n => Find<CanvasGroup>(n).alpha == 0) &&
            Find<Canvas>("GigaBonkHudEditor").sortingOrder > 0 && GameObject.Live.Contains("PreviewTimeline"),
            "editor previews replace the live widgets and stay over the game");
        check(Near(Rect("PreviewInputs").anchoredPosition.y, -496) &&
            Near(Rect("PreviewSpeed").anchoredPosition.y, -626), "previews respect automatic docking");
        Frame(32,506,held:true);
        Frame(554,310,held:true);
        check(Text("Selection").Contains("Inputs") && Rect("VerticalGuide").gameObject.activeInHierarchy &&
            Rect("HorizontalGuide").gameObject.activeInHierarchy &&
            Near(Rect("PreviewInputs").anchoredPosition.x,542) && Near(Rect("PreviewInputs").anchoredPosition.y,-298),
            "drag snaps both axes to center and shows alignment guides");
        Frame();
        Frame(550,32);
        check(!Rect("VerticalGuide").gameObject.activeInHierarchy && Text("HudScale") == "110%" &&
            new InputOptions(owner).Size.Value == 100 && !owner.Layout.Custom(Widget.Inputs),
            "release clears guides and scaling only changes the draft");
        Frame(1100,32);
        check(!MenuBar.IsOpen && !owner.Layout.Editing && !Cursor.visible &&
            Cursor.lockState == CursorLockMode.Locked && widgets.All(n => Find<CanvasGroup>(n).alpha == 1),
            "save restores gameplay layers and camera");
        var reloaded = new HudLayout(owner);
        check(reloaded.Custom(Widget.Inputs) && Near(reloaded.Saved[2].X,.5f) && Near(reloaded.Saved[2].Y,.5f) &&
            new InputOptions(owner).Size.Value == 110 && Near(Rect("InputAnchor").anchorMin.x, .5f) &&
            Near(Rect("GigaBonkInputs").localScale.x,1.65f), "saved position and scale applied and reloadable");
        Edit();
        Frame(740,32);
        Frame(1000,32);
        check(owner.Layout.Custom(Widget.Inputs) && new InputOptions(owner).Size.Value == 110, "cancel discards reset");
        Edit();
        Frame(620,32);
        Frame(1100,300,held:true);
        Frame(1500,820,held:true);
        check(!Rect("VerticalGuide").gameObject.activeInHierarchy && Text("Snap") == "Snap  OFF" &&
            Near(Rect("PreviewTimeline").anchoredPosition.x,1078) && Near(Rect("PreviewTimeline").anchoredPosition.y,-408),
            "snap off still clamps the full timeline to the screen");
        Frame();
        Frame(850,32);
        check(Rect("HudToolbar").anchoredPosition.y == -660, "move toolbar to access the top edge");
        Frame(1100,680);
        check(Near(Rect("TimelineAnchor").anchorMin.x,1) && Near(Rect("TimelineAnchor").anchorMin.y,0) &&
            Near(Rect("TimelineAnchor").anchoredPosition.y,289), "timeline reserves its marker and all five rows");
        Edit();
        Frame(740,32);
        Frame(1100,32);
        check(!owner.Layout.Custom(Widget.Timeline) && !owner.Layout.Custom(Widget.Inputs) &&
            new InputOptions(owner).Size.Value == 100 && Near(Rect("InputAnchor").anchoredPosition.y,224),
            "reset restores presets, scales and keyboard docking");
        Edit();
        check(Enum.GetNames<Widget>().All(name => Enumerable.Range(0,4).All(c =>
                Rect("ResizeGrip" + name + c).sizeDelta.x == 12)), "four resize grips per preview");
        for (int c = 0; c < 4; c++)
        {
            bool left = (c & 1) == 0, top = (c & 2) == 0;
            int x = left ? 24 : 216, y = top ? 498 : 618;
            Frame(x,y,held:true);
            Frame(x + (left ? 20 : -20), y + (top ? 12 : -12),held:true);
            var panel = Rect("PreviewInputs");
            check(Text("HudScale") == "90%" && Near(panel.localScale.x,.9f) && Near(panel.localScale.y,.9f) &&
                Near(panel.anchoredPosition.x, left ? 41.6f : 22) &&
                Near(-panel.anchoredPosition.y, top ? 508.4f : 496) &&
                Near(Rect("ResizeGripInputs" + c).localScale.x * panel.localScale.x,1),
                "corner " + c + " scales proportionally around the opposite corner with fixed-size grips");
            Frame(x,y,held:true);
            Frame();
            check(Text("HudScale") == "100%" && Near(panel.anchoredPosition.x,22) &&
                Near(panel.anchoredPosition.y,-496), "return to original grip restores the dock without drift");
        }
        Frame(22,626,held:true);
        Frame(42,633,held:true);
        check(Text("Selection").Contains("Speed") && Text("HudScale") == "90%" &&
            Near(Rect("PreviewInputs").anchoredPosition.y,-496), "adjacent grips select the right panel and leave the neighbor in place");
        Frame(500,710,held:true);
        check(Text("HudScale") == "60%" && new SpeedOptions(owner).Size.Value == 100,
            "corner resize stops at minimum and stays in the draft");
        Frame();
        Frame(1000,32);
        check(!owner.Layout.Custom(Widget.Speed) && !owner.Layout.Custom(Widget.Inputs), "cancel restores both docked widgets");
        Edit();
        Frame(218,698,held:true);
        Frame(600,900,held:true);
        check(Text("HudScale") == "130%" && Near(Rect("PreviewSpeed").anchoredPosition.y,-626),
            "screen edge caps growth before the opposite corner could shift");
        Frame();
        Frame(1100,32);
        check(new SpeedOptions(owner).Size.Value == 130 && Near(Rect("GigaBonkSpeed").localScale.x,1.95f) &&
            Near(Rect("InputAnchor").anchorMin.y * 720 + Rect("InputAnchor").anchoredPosition.y,224),
            "saved corner resize applies to the HUD without moving the keyboard");
        Edit();
        Frame(740,32);
        Frame(1100,32);
        Edit();
        Frame(40,300,held:true);
        Frame(410,350,held:true);
        Frame(key:KeyCode.Escape);
        check(!owner.Layout.Editing && !owner.Layout.Custom(Widget.Damage), "Escape discards an active drag");
        game.uiManager.hud = null;
        Scene.TestName = "MainMenu";
        Frame();
        new DamageOptions(owner).Mode.Value = 0;
        Edit();
        check(GameObject.Live.Contains("GigaBonkHudEditor") && GameObject.Live.Contains("PreviewDamage"),
            "main menu supports previews without a run");
        Frame(310,32);
        check(Text("Selection").Contains("Damage"), "cycle selection for overlapping panels");
        Scene.TestName = "GeneratedMap";
        Frame();
        check(!MenuBar.IsOpen && !owner.Layout.Editing && !GameObject.Live.Contains("GigaBonkHudEditor"),
            "scene transition discards editor state");
        WindowManager.WindowOpen = true;
        Frame();
        check(Find<CanvasGroup>("GigaBonkInputs").alpha == 0, "fallback canvas yields to game windows");
        WindowManager.WindowOpen = false;
        Frame();
        check(Find<CanvasGroup>("GigaBonkInputs").alpha == 1, "fallback recovers when the window closes");
        owner.Layout.CycleSize(Widget.Inputs);
        owner.Layout.CycleSize(Widget.Inputs);
        owner.Layout.CycleSize(Widget.Inputs);
        check(new InputOptions(owner).Size.Value == 60, "size presets wrap at the editor limit");
        var saved = (HudPosition[])owner.Layout.Saved.Clone();
        saved[3].Undock(700, 300, 700, 300);
        owner.Layout.Save(saved);
        owner.Layout.Demon = true;
        var calcium = owner.Layout.Box(Widget.Speed, owner.Layout.Saved);
        check(calcium.X == 1 && calcium.Y == 1 && calcium.Left == -304 && calcium.Top == -72,
            "custom bottom right keeps both Calcium panels on screen");
        saved[1].Undock(100,100,100,100);
        owner.Layout.Save(saved);
        var compact = owner.Layout.Box(Widget.Damage, owner.Layout.Saved, 86);
        var full = owner.Layout.Box(Widget.Damage, owner.Layout.Saved, 206);
        check(compact.Top == -86 && full.Top == -206, "dynamic damage rows grow upward at the bottom edge");
        host.OnDestroy();
        GameManager.Instance = null;
        PlayerMovement.Instance = null;
        EnemyManager.Instance = null;
        RunStats.damageSources = null;
    }
}
