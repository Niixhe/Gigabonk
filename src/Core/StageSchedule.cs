using System;
using System.Collections.Generic;
using Assets.Scripts.Game.Spawning.New.Timelines;
using Assets.Scripts.Managers;
using Assets.Scripts.Utility;

namespace GigaBonk;

internal enum Encounter { Miniboss, Swarm, FinalSwarm }

internal readonly struct StageEvent
{
    public readonly Encounter Kind;
    public readonly float At;
    public readonly string Name;
    public StageEvent(Encounter kind, float at, string name) { Kind = kind; At = at; Name = name; }

    public string Caption(int curses) =>
        Kind == Encounter.Miniboss && curses > 0 ? "Miniboss x" + (1 + curses) : Name;
}

internal sealed class StageSchedule
{
    public readonly List<StageEvent> Events = new();
    public float Elapsed { get; private set; }
    public int Curses { get; private set; }
    public int Next { get; private set; }
    public int Revision { get; private set; }
    int stageInstance, sourceCount;
    float deadline;

    public void Clear()
    {
        Events.Clear();
        Next = 0;
    }

    // Read only the live stage clock. Run time, wall time and crypt time can all diverge.
    public bool Read()
    {
        var game = GameManager.Instance;
        var enemies = EnemyManager.Instance;
        if (!game || !enemies || game.isGameOver || game.isCrypt || enemies.stageBossIsDead)
            return false;
        var summoner = enemies.summonerController;
        if (summoner == null || summoner.isFinalSwarmStarted || summoner.areSummonersDestroyed ||
            summoner.AreEventsDisabled()) return false;
        var timeline = summoner.timeline;
        var source = timeline?.events;
        if (source == null || source.Count == 0) return false;
        var ui = game.uiManager;
        if (ui && ui.hud && !ui.hud.activeInHierarchy) return false;

        float now = MyTime.stageTimer;
        float end = game.GetStageTimeMax();
        if (!(end > 0)) end = timeline.GetStageTime();
        if (!(now >= 0 && now < end) || float.IsInfinity(end)) return false;
        int instance = enemies.GetInstanceID();
        int count = source.Count;
        if (Events.Count == 0 || stageInstance != instance || now < Elapsed ||
            deadline != end || sourceCount != count)
        {
            Clear();
            for (int i = 0; i < count; i++)
            {
                var entry = source[i];
                if (entry == null) continue;
                float at = entry.GetTimeSeconds();
                if (!(at > 0 && at < end)) continue;
                switch (entry.eTimelineEvent)
                {
                    case ETimelineEvent.EMiniBoss:
                        Events.Add(new StageEvent(Encounter.Miniboss, at, "Miniboss"));
                        break;
                    case ETimelineEvent.ESwarm:
                        Events.Add(new StageEvent(Encounter.Swarm, at, SwarmName(entry)));
                        break;
                }
            }
            Events.Sort((a,b) => a.At.CompareTo(b.At));
            Events.Add(new StageEvent(Encounter.FinalSwarm, end, "Final swarm"));
            stageInstance = instance;
            sourceCount = count;
            deadline = end;
            Revision++;
        }
        Elapsed = now;
        Curses = Math.Max(0, game.bossCurses);
        while (Next < Events.Count && Events[Next].At <= now) Next++;
        return Next < Events.Count;
    }

    static string SwarmName(TimelineEvent entry)
    {
        var group = entry.enemies;
        if (group == null || group.Count == 0) return "Swarm";
        var enemy = group[0];
        for (int i = 1; i < group.Count; i++)
            if (group[i] != enemy) return "Swarm";
        return enemy.ToString() switch
        {
            "Goblin" => "Goblin swarm",
            "GoblinStrong" => "Strong goblins",
            "Mummy" => "Mummy swarm",
            "Scorpion" => "Scorpion swarm",
            "Ghost" => "Ghost swarm",
            "GreaterGhost" => "Greater ghosts",
            "GhostPurple" => "Purple ghosts",
            "GhostRed" => "Red ghosts",
            _ => "Swarm"
        };
    }
}
