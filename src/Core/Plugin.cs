using System;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GigaBonk;

[BepInPlugin(Release.Id, "GigaBonk", Release.Version)]
public sealed class Plugin : BasePlugin
{
    internal RunRules Rules { get; private set; }

    internal HudLayout Layout { get; private set; }

    public override void Load()
    {
        Host.Owner = this;
        Rules = new RunRules(this);
        ChestOptions.MigrateLegacyMode(this);
        Layout = new HudLayout(this);
        AddComponent<Host>();
        Log.LogInfo("GigaBonk " + Release.Version + " loaded");
    }
}

// Only the host crosses the IL2CPP boundary. Feature state stays in managed modules.
internal interface IModule : IDisposable
{
    void Tick(string scene);
}

public sealed class Host : MonoBehaviour
{
    internal static Plugin Owner;
    private IModule[] modules;
    private JumpIndicator jumps;
    private string scene;
    public Host(IntPtr pointer) : base(pointer) {}

    public void Update()
    {
        if (modules == null)
        {
            jumps = new JumpIndicator(Owner);
            modules = new IModule[]
            {
                new MenuBadge(Owner), new RunNotice(Owner.Rules), new MenuBar(Owner), new PickerStats(Owner),
                new EventTimeline(Owner), new DamageMeter(Owner), new ChestModule(Owner), new Speedometer(Owner), new InputDisplay(Owner),
                new EnemyOutlines(Owner)
            };
        }
        scene = SceneManager.GetActiveScene().name;
        for (int i = 0; i < modules.Length; i++)
        {
            try { modules[i]?.Tick(scene); }
            catch (Exception error)
            {
                var failed = modules[i];
                modules[i] = null;
                Owner.Log.LogError(failed.GetType().Name + " disabled for this session. " + error);
                failed.Dispose();
            }
        }
    }

    // Project the character after the movement and camera updates for this frame.
    public void LateUpdate()
    {
        if (jumps == null) return;
        try { jumps.Tick(scene); }
        catch (Exception error)
        {
            Owner.Log.LogError("Jump indicator disabled for this session. " + error);
            jumps.Dispose();
            jumps = null;
        }
    }

    public void OnDestroy()
    {
        if (modules == null) return;
        jumps?.Dispose();
        jumps = null;
        foreach (var module in modules) module?.Dispose();
        modules = null;
    }
}
