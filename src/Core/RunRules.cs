using System;
using System.Reflection;
using Assets.Scripts.Steam;
using Assets.Scripts.Utility;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace GigaBonk;

internal sealed class RunRules
{
    static RunRules current;
    static bool guardReady;
    public bool Ready => guardReady;
    public int RunNumber { get; private set; }

    public RunRules(Plugin owner)
    {
        bool initialized = current != null;
        current = this;
        if (initialized) return;

        var guard = new Harmony(Release.Id + ".scores");
        bool Before(Type type, string name, Type[] parameters, string callback)
        {
            try
            {
                const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                var target = type.GetMethod(name, flags, null, parameters, null)
                    ?? throw new MissingMethodException(type.Name, name);
                guard.Patch(target, prefix: new HarmonyMethod(typeof(RunRules).GetMethod(callback, flags)));
                return true;
            }
            catch (Exception ex)
            {
                owner.Log.LogError("Could not patch " + type.Name + "." + name + ". " + ex);
                return false;
            }
        }

        // Install each block independently. A changed queue API must never prevent
        // the final Steam upload block from being installed, or vice versa.
        var steamArgs = new[] { typeof(string), typeof(int), typeof(Il2CppStructArray<int>), typeof(bool) };
        var steam = typeof(SteamLeaderboardsManagerNew);
        bool upload = Before(steam, nameof(SteamLeaderboardsManagerNew.UploadLeaderboardScore), steamArgs, nameof(BlockScore));
        bool queue = Before(steam, nameof(SteamLeaderboardsManagerNew.QueueLeaderboardUpload), steamArgs, nameof(BlockScore));
        bool submit = Before(typeof(Leaderboards), nameof(Leaderboards.UploadScore), new[] { typeof(int) }, nameof(BlockScore));
        guardReady = upload && queue && submit;
        if (Ready) owner.Log.LogInfo("Leaderboard score guard ready. Uploads blocked for all runs.");
        else owner.Log.LogError("Score guard incomplete. Chest changes disabled. Turn off Upload to Leaderboards in MegaBonk.");

        // Run boundaries only reset the damage meter. They never affect uploads.
        Before(typeof(MyTime), nameof(MyTime.OnNewRunStarted), Type.EmptyTypes, nameof(NewRun));
    }

    static void NewRun() => current.RunNumber++;

    static bool BlockScore() => false;
}
