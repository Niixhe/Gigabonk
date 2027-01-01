using System;
using System.Reflection;
using Assets.Scripts.Inventory__Items__Pickups.Items;
using HarmonyLib;
using UnityEngine;
using OpeningRoll = ChestOpening._AnimateOpening_d__48;
using EffectsRoll = ChestOpening._AnimateEffects_d__54;

namespace GigaBonk;

// Only the chest UI owns this interaction. The game still handles payment, rolls,
// rewards, banishes and advancing its encounter queue.
internal sealed class ChestModule : IModule
{
    const float GuardSeconds = .35f;
    enum Phase { Closed, Offered, Opening, Revealed, Resolved }

    static ChestModule active;
    readonly ChestOptions options;
    readonly RunRules rules;
    readonly Harmony hooks;
    ChestWindowUi window;
    ChestOpening opening;
    Animator animator;
    float originalSpeed, originalInterval, revealedAt;
    readonly ChestAudio audio = new();
    int fastRate;
    bool instant, requestedOpen, scaledWait;
    float nextIcon;
    Phase phase;
    ChestMode mode;
    string scene;

    public static bool Available => active != null;
    public static bool NativeSkip => SaveManager.Instance &&
        SaveManager.Instance.config?.cfGameSettings?.skip_chest_animation > 0;

    public ChestModule(Plugin owner)
    {
        options = new ChestOptions(owner);
        rules = owner.Rules;
        try
        {
            hooks = new Harmony(Release.Id + ".chests");
            Hook<ChestWindowUi>(nameof(ChestWindowUi.Open), nameof(OnOffer));
            Hook<ChestWindowUi>(nameof(ChestWindowUi.OpenButton), nameof(OnOpenPressed));
            Hook<ChestOpening>(nameof(ChestOpening.OpenChest), nameof(OnRoll));
            Hook<ChestWindowUi>(nameof(ChestWindowUi.OpeningFinished), nameof(OnReveal), after: true);
            Hook<ChestWindowUi>(nameof(ChestWindowUi.BanishButton), nameof(AllowBanish));
            Hook<ChestWindowUi>(nameof(ChestWindowUi.TakeButton), nameof(OnChoice));
            Hook<ChestWindowUi>(nameof(ChestWindowUi.DiscardButton), nameof(OnChoice));
            Hook<ChestWindowUi>(nameof(ChestWindowUi.OnClose), nameof(OnClosed));
            Hook<OpeningRoll>(nameof(OpeningRoll.MoveNext), nameof(AfterOpeningStep), after: true);
            Hook<EffectsRoll>(nameof(EffectsRoll.MoveNext), nameof(AfterEffectsStep), after: true);
            Hook<ChestOpening>(nameof(ChestOpening.Update), nameof(AfterIconUpdate), after: true);
            active = this;
            options.Mode.SettingChanged += OnModeChange;
            owner.Log.LogInfo("Chest controls ready");
        }
        catch (Exception error)
        {
            RemoveHooks();
            owner.Log.LogError("Chest controls unavailable. " + error);
        }
    }

    void Hook<T>(string target, string callback, bool after = false)
    {
        var method = typeof(T).GetMethod(target, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?? throw new MissingMethodException(typeof(T).Name, target);
        var patch = new HarmonyMethod(typeof(ChestModule).GetMethod(callback, BindingFlags.Static | BindingFlags.NonPublic));
        if (after) hooks.Patch(method, postfix: patch);
        else hooks.Patch(method, prefix: patch);
    }

    void OnModeChange(object sender, EventArgs args)
    {
        if (options.Current != ChestMode.Vanilla) return;
        try { Reset(); }
        catch (Exception ex) { Fail(ex); }
    }

    bool Owns(ChestWindowUi ui) => window && ui && window.GetInstanceID() == ui.GetInstanceID();

    // Do not let an exception in a callback interrupt the native chest method.
    static void OnOffer(ChestWindowUi __instance)
    {
        if (active == null) return;
        try { active.Begin(__instance); }
        catch (Exception ex) { active.Fail(ex); }
    }

    static void OnOpenPressed(ChestWindowUi __instance)
    {
        if (active == null) return;
        try { if (active.Owns(__instance)) active.requestedOpen = true; }
        catch (Exception ex) { active.Fail(ex); }
    }

    static void OnRoll(ChestOpening __instance, ItemData __0)
    {
        if (active == null) return;
        try { active.StartAnimation(__instance, __0); }
        catch (Exception ex) { active.Fail(ex); }
    }

    bool FastFor(ChestOpening source) => rules.Ready && fastRate > 1 && phase == Phase.Opening &&
        opening && source && source.GetInstanceID() == opening.GetInstanceID();

    // MegaBonk yields a separate effects coroutine, then runs a per-frame
    // rarity timer (state 2), then waits briefly before revealing (state 3).
    static void AfterOpeningStep(OpeningRoll __instance)
    {
        if (active == null || active.fastRate == 0) return;
        try
        {
            if (!active.FastFor(__instance.__4__this)) return;
            if (__instance.__1__state == 2 && !active.scaledWait)
            {
                __instance._waitTime_5__3 /= active.fastRate;
                active.scaledWait = true;
            }
            else if (__instance.__1__state == 3)
                active.ScaleDelay(__instance.__2__current);
        }
        catch (Exception ex) { active.Fail(ex); }
    }

    static void AfterEffectsStep(EffectsRoll __instance)
    {
        if (active == null || active.fastRate == 0) return;
        try
        {
            if (!active.FastFor(__instance.__4__this)) return;
            // Only the initial delay is fixed. Later tiers already use timeBetweenTiers.
            if (__instance.__1__state == 1) active.ScaleDelay(__instance.__2__current);
            if (__instance.__1__state == 5) active.audio.StartClock();
        }
        catch (Exception ex) { active.Fail(ex); }
    }

    void ScaleDelay(Il2CppSystem.Object instruction)
    {
        var delay = instruction?.TryCast<WaitForSeconds>();
        if (delay != null) delay.m_Seconds /= fastRate;
    }

    static void AfterIconUpdate(ChestOpening __instance)
    {
        if (active == null || active.fastRate == 0) return;
        try
        {
            if (!active.FastFor(__instance) || !__instance.spinning) return;
            float scheduled = __instance.nextIconUpdate;
            if (scheduled == active.nextIcon) return;
            float now = Time.time;
            if (scheduled <= now) return;
            // Rescale only newly scheduled icon changes, never the same deadline twice.
            active.nextIcon = now + (scheduled - now) / active.fastRate;
            __instance.nextIconUpdate = active.nextIcon;
        }
        catch (Exception ex) { active.Fail(ex); }
    }

    static void OnReveal(ChestWindowUi __instance)
    {
        if (active == null) return;
        try
        {
            if (!active.Owns(__instance) || active.phase != Phase.Opening) return;
            active.RestoreAnimation();
            active.revealedAt = Time.unscaledTime;
            active.phase = Phase.Revealed;
        }
        catch (Exception ex) { active.Fail(ex); }
    }

    static bool AllowBanish(ChestWindowUi __instance)
    {
        if (active == null || !active.rules.Ready) return true;
        try
        {
            if (!active.Owns(__instance) || active.phase != Phase.Revealed) return true;
            if (active.options.Guard.Value && Time.unscaledTime - active.revealedAt < GuardSeconds) return false;
            // Spending the last banish must never trigger a subsequent auto-take.
            active.phase = Phase.Resolved;
            return true;
        }
        catch (Exception ex) { active.Fail(ex); return true; }
    }

    static void OnChoice(ChestWindowUi __instance)
    {
        if (active == null) return;
        try { if (active.Owns(__instance)) active.phase = Phase.Resolved; }
        catch (Exception ex) { active.Fail(ex); }
    }

    static void OnClosed(ChestWindowUi __instance)
    {
        if (active == null) return;
        try { if (active.Owns(__instance)) active.Reset(); }
        catch (Exception ex) { active.Fail(ex); }
    }

    void Begin(ChestWindowUi ui)
    {
        Reset();
        mode = options.Current;
        if (!rules.Ready || mode == ChestMode.Vanilla || NativeSkip) return;
        window = ui;
        phase = Phase.Offered;
    }

    void StartAnimation(ChestOpening source, ItemData item)
    {
        if (!rules.Ready || phase != Phase.Offered || !window || !source || !window.chestOpening ||
            window.chestOpening.GetInstanceID() != source.GetInstanceID()) return;
        phase = Phase.Opening;
        if (!item || (item.rarity == EItemRarity.Legendary && options.KeepLegendary.Value)) return;

        opening = source;
        instant = mode == ChestMode.Instant || mode == ChestMode.Smart;
        originalInterval = source.timeBetweenTiers;
        int rate = instant ? 20 : options.Multiplier;
        if (!instant)
        {
            fastRate = rate;
            audio.Prepare(source, item.rarity, rate);
        }
        source.timeBetweenTiers = originalInterval / rate;
        animator = source.chestAnimator;
        if (animator)
        {
            originalSpeed = animator.speed;
            animator.speed = originalSpeed * rate;
        }
    }

    static bool Ready(MyButton control) => control && control.gameObject.activeInHierarchy &&
        control.state == MyButton.EButtonState.Active && control.button && control.button.IsInteractable();

    public void Tick(string currentScene)
    {
        if (scene != currentScene)
        {
            if (scene != null) Reset();
            scene = currentScene;
        }
        if (phase == Phase.Closed) return;
        if (!rules.Ready || !window || options.Current == ChestMode.Vanilla)
        {
            Reset();
            return;
        }
        if (phase == Phase.Opening)
        {
            if (fastRate > 1 && opening) audio.Sync(opening);
            // Use the same native skip request as a click. Never invoke the
            // completion callback ourselves, even if the animation is slow.
            if (instant && opening && opening.canSkip && !opening.skipped) opening.skipped = true;
            return;
        }
        if (phase == Phase.Resolved || MenuBar.IsOpen || !window.window || !window.window.isFocused ||
            !window.gameObject.activeInHierarchy) return;
        if (phase == Phase.Offered && options.AutoOpen.Value && !requestedOpen && Ready(window.b_open))
        {
            requestedOpen = true;
            window.OpenButton();
        }
        else if (phase == Phase.Revealed && mode == ChestMode.Smart &&
                 options.Current == ChestMode.Smart && window.levelupScreen && Ready(window.b_take) &&
                 window.levelupScreen.GetBanishes() == 0)
        {
            // Latch first. TakeButton can synchronously close this window and open another.
            phase = Phase.Resolved;
            window.TakeButton();
        }
    }

    void RestoreAnimation()
    {
        fastRate = 0;
        scaledWait = false;
        nextIcon = 0;
        try { audio.Restore(opening); }
        catch (Exception ex) { Host.Owner.Log.LogError("Could not restore chest audio. " + ex); }
        if (opening) opening.timeBetweenTiers = originalInterval;
        if (animator) animator.speed = originalSpeed;
        animator = null;
        opening = null;
        instant = false;
    }

    void Reset()
    {
        phase = Phase.Closed;
        requestedOpen = false;
        window = null;
        RestoreAnimation();
    }

    void Fail(Exception error)
    {
        try { Reset(); }
        catch (Exception cleanup) { Host.Owner.Log.LogError(cleanup); }
        Host.Owner.Log.LogError("Chest automation stopped for this encounter. " + error);
    }

    public void Dispose()
    {
        if (active != this) return;
        active = null;
        options.Mode.SettingChanged -= OnModeChange;
        try { Reset(); audio.Dispose(); }
        finally { RemoveHooks(); }
    }

    void RemoveHooks()
    {
        try { hooks?.UnpatchSelf(); }
        catch (Exception ex) { Host.Owner.Log.LogError("Could not detach chest controls. " + ex); }
    }
}
