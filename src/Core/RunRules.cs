using System;
using System.Reflection;
using Assets.Scripts.Steam;
using Assets.Scripts.Utility;
using BepInEx.Configuration;
using HarmonyLib;

namespace GigaBonk;

// The score guard lives for the whole plugin session, independently of the HUD
// and chest hooks. Returning to the main menu must not release delayed scores.
internal sealed class RunRules
{
    static RunRules current;
    static bool installed;
    readonly ConfigEntry<bool> competitive;
    enum RunKind { Unknown, Competitive, Casual }
    volatile RunKind run;
    public bool WasCasual => Ready && (Casual || run == RunKind.Casual);
    public bool Ready => installed;
    public bool Casual => Ready && !competitive.Value;
    public bool ScoresAllowed => Ready && run == RunKind.Competitive && !Casual;

    public RunRules(Plugin owner)
    {
        competitive = owner.Config.Bind("General", "Competitive", false,
            "Disable gameplay changes. Score submission requires a fresh Competitive run.");
        competitive.SettingChanged += OnModeChange;
        current = this;
        if (installed) return;
        try
        {
            var guard = new Harmony(Release.Id + ".scores");
            void Before(Type type, string name, string callback)
            {
                const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                var target = type.GetMethod(name, flags) ?? throw new MissingMethodException(type.Name, name);
                guard.Patch(target, prefix: new HarmonyMethod(typeof(RunRules).GetMethod(callback, flags)));
            }
            Before(typeof(Leaderboards), nameof(Leaderboards.UploadScore), nameof(AllowScore));
            Before(typeof(SteamLeaderboardsManagerNew), nameof(SteamLeaderboardsManagerNew.QueueLeaderboardUpload), nameof(AllowScore));
            Before(typeof(SteamLeaderboardsManagerNew), nameof(SteamLeaderboardsManagerNew.UploadLeaderboardScore), nameof(AllowScore));
            Before(typeof(MyTime), nameof(MyTime.OnNewRunStarted), nameof(NewRun));
            installed = true;
            owner.Log.LogInfo("Leaderboard score guard ready");
        }
        catch (Exception ex)
        {
            // Keep any successful upload blocks in place. Never enable assists
            // if a game update makes the submission path uncertain.
            owner.Log.LogError("Score guard unavailable. Casual features disabled. " + ex);
        }
    }

    void OnModeChange(object sender, EventArgs args)
    {
        if (Casual) run = RunKind.Casual;
        else ChestModule.CancelForCompetitive();
    }

    public void Toggle()
    {
        if (!Ready) return;
        competitive.Value = !competitive.Value;
    }

    public int RunNumber { get; private set; }
    static void NewRun()
    {
        current.RunNumber++;
        current.run = current.Casual ? RunKind.Casual : RunKind.Competitive;
    }

    // Returning true leaves all of MegaBonk's own restrictions and opt-outs intact.
    static bool AllowScore()
    {
        if (current.ScoresAllowed) return true;
        Host.Owner.Log.LogInfo("Leaderboard submission blocked for this run");
        return false;
    }
}
