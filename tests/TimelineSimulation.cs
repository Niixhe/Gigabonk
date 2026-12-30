using Actors.Enemies;
using Assets.Scripts.Game.Spawning.New;
using Assets.Scripts.Game.Spawning.New.Timelines;
using Assets.Scripts.Managers;
using Assets.Scripts.Utility;
using GigaBonk;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

static class TimelineSimulation
{
    public static void Run(Action<bool,string> check)
    {
        var game = GameManager.Instance = new GameManager();
        var enemies = EnemyManager.Instance = new EnemyManager();
        var summoner = enemies.summonerController = new SummonerController();
        var schedule = new StageSchedule();
        var stage = new StageTimeline();
        void Add(float at, ETimelineEvent kind, EEnemy? enemy = null)
        {
            var item = new TimelineEvent { TestSeconds = at, eTimelineEvent = kind };
            if (enemy.HasValue) item.enemies.Add(enemy.Value);
            stage.events.Add(item);
        }

        check(!schedule.Read(), "wait for stage initialization");
        summoner.timeline = stage;
        Add(240, ETimelineEvent.ESwarm, EEnemy.Goblin);
        Add(180, ETimelineEvent.EMiniBoss);
        Add(60, ETimelineEvent.EAddEnemyCard);
        Add(420, ETimelineEvent.ESwarm);
        Add(480, ETimelineEvent.EMiniBoss);
        Add(600, ETimelineEvent.ESwarm);
        Add(float.NaN, ETimelineEvent.ESwarm);
        check(schedule.Read() && schedule.Events.Select(e => e.At).SequenceEqual(new float[] {180,240,420,480,600}),
            "sort without mutating source, skip enemy cards and invalid events, include deadline once");
        check(stage.events[0].TestSeconds == 240 && schedule.Events[1].Name == "Goblin swarm" &&
            schedule.Events[2].Name == "Swarm", "name known swarms and fall back for unknown types");
        check(schedule.Events[0].Caption(0) == "Miniboss" && schedule.Events[0].Caption(2) == "Miniboss x3",
            "show curse count without predicting the random boss");
        MyTime.stageTimer = 180;
        check(schedule.Read() && schedule.Next == 1, "remove encounter exactly when due");
        MyTime.stageTimer = 600;
        check(!schedule.Read(), "hide after time expires");
        MyTime.stageTimer = 10;
        game.TestEnd = 450;
        check(schedule.Read() && schedule.Next == 0 && schedule.Events.Last().At == 450 &&
            schedule.Events.Count == 4, "restart stage with a new time limit");
        game.isCrypt = true;
        check(!schedule.Read(), "skip crypt clock");
        game.isCrypt = false;
        summoner.TestDisabled = true;
        check(!schedule.Read(), "skip stages with disabled events");
        summoner.TestDisabled = false;
        game.isGameOver = true;
        check(!schedule.Read(), "no events after game over");
        game.isGameOver = false;
        game.uiManager = new UiManager { hud = new GameObject("Hud") };
        game.uiManager.hud.SetActive(false);
        check(!schedule.Read(), "respect hidden vanilla HUD");
        game.uiManager.hud.SetActive(true);
        check(EventTimeline.Clock(5) == "0:05" && EventTimeline.Clock(960) == "16:00", "countdown formatting");
        check(EventTimeline.Offset(0,60) > EventTimeline.Offset(0,10) &&
              EventTimeline.Offset(1,10) - EventTimeline.Offset(0,10) >= 37.99f, "icons converge with a minimum row gap");

        // Exercise actual module lifecycles with a longer timeline and a paused clock.
        stage = summoner.timeline = new StageTimeline();
        game.TestEnd = 960;
        foreach (float time in new float[] {180,240,420,480,600,660,780,840})
            Add(time, time % 120 == 0 ? ETimelineEvent.ESwarm : ETimelineEvent.EMiniBoss, EEnemy.Ghost);
        var plugin = new Plugin();
        plugin.Load();
        plugin.Rules.Toggle();
        var host = new Host(IntPtr.Zero);
        var options = new TimelineOptions(plugin);
        Scene.TestName = "GeneratedMap";

        void Tick(float elapsed, KeyCode key = 0, int x = -1, int y = 0)
        {
            MyTime.stageTimer = elapsed;
            Time.unscaledTime += .1f;
            Input.TestMouse = new Vector3 { x = x * 1.5f, y = 1080 - y * 1.5f };
            Input.TestKey = key;
            host.Update();
        }

        T[] Find<T>(string name) where T : Component => GameObject.Components.OfType<T>()
            .Where(c => c.gameObject.Name.StartsWith(name)).TakeLast(5).ToArray();
        Tick(175.5f);
        var timers = Find<TextMeshProUGUI>("Countdown");
        var slots = GameObject.Components.OfType<RectTransform>()
            .Where(c => c.gameObject.Name.Length == 10 && c.gameObject.Name.StartsWith("Encounter")).TakeLast(5).ToArray();
        check(timers.Length == 5 && timers[0].text == "0:05" && timers[1].text == "1:05", "Competitive keeps five live timeline rows, rounded up");
        check(slots.SequenceEqual(slots.OrderByDescending(r => r.anchoredPosition.y)),
            "nearest countdown is at the top, with later events below it");
        float pausedY = slots[0].anchoredPosition.y;
        game.bossCurses = 1;
        Tick(175.5f);
        check(timers[0].text == "0:05" && slots[0].anchoredPosition.y == pausedY &&
            Find<TextMeshProUGUI>("EncounterName")[0].text == "Miniboss x2", "pause freezes motion, curse updates in place");
        Tick(179.99f);
        check(slots[0].anchoredPosition.y > pausedY, "the next event approaches the marker above");
        Tick(180.01f);
        check(timers[0].text == "8:00" && timers[1].text == "1:00" &&
            slots[4].anchoredPosition.y - slots[0].anchoredPosition.y > 36, "recycle bottom slot without overlapping the sliding rail");
        Tick(601);
        var last = slots.Where(r => r.gameObject.activeInHierarchy).OrderBy(r => r.anchoredPosition.y).First();
        check(last == slots[3] && Find<TextMeshProUGUI>("EncounterName")[3].text == "Final swarm",
            "final swarm is the bottom row when multiple events remain");
        Tick(841);
        check(slots.Count(r => r.gameObject.activeInHierarchy) == 1 && timers[3].text == "1:59",
            "only final swarm remains after last wave");
        Tick(841,KeyCode.F3);
        Tick(841,x:345,y:24);
        Tick(841,x:260,y:75);
        check(options.Mode.Value == 2, "F3 timeline tab switches to compact");
        Tick(841,x:260,y:120);
        Tick(841,x:260,y:170);
        Tick(841,x:260,y:215);
        check(options.Left.Value && options.Size.Value == 120 && options.Opacity.Value == 80, "side, size and opacity controls");
        Tick(841,x:260,y:75);
        check(!GameObject.Live.Contains("GigaBonkTimeline"), "disable from menu");
        Tick(841,x:260,y:75);
        check(GameObject.Live.Contains("GigaBonkTimeline"), "re-enable in current stage");
        enemies.stageBossIsDead = true;
        Tick(842);
        check(!GameObject.Live.Contains("GigaBonkTimeline"), "early stage boss kill clears scheduled events");
        enemies.stageBossIsDead = false;
        summoner.isFinalSwarmStarted = true;
        Tick(845);
        check(!GameObject.Live.Contains("GigaBonkTimeline"), "hide once final swarm starts");
        summoner.isFinalSwarmStarted = false;
        Tick(0);
        Scene.TestName = "MainMenu";
        Tick(0);
        check(!GameObject.Live.Contains("GigaBonkTimeline"), "cleanup on return to menu");
        host.OnDestroy();
    }
}
