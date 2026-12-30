using Assets.Scripts.Inventory__Items__Pickups.Items;
using GigaBonk;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

static class ChestSimulation
{
    // Dispatch the registered callbacks against the same components the host ticks.
    static bool Before(object target, string name, params object[] args)
    {
        var hook = Harmony.Prefixes[target.GetType().GetMethod(name)];
        return hook.Method.Invoke(null, new[] { target }.Concat(args).ToArray()) is not false;
    }

    public static void Run(Action<bool, string> check)
    {
        var owner = new Plugin();
        owner.Load();
        var settings = new ChestOptions(owner);
        using var module = new ChestModule(owner);
        var ui = new GameObject("Chest").AddComponent<ChestWindowUi>();
        ui.window = new Window { isFocused = true };
        var stats = ui.levelupScreen = new LevelupScreen();
        MyButton ButtonFor(string name)
        {
            var go = new GameObject(name);
            var control = go.AddComponent<MyButton>();
            control.button = go.AddComponent<Button>();
            return control;
        }
        ui.b_open = ButtonFor("Open");
        ui.b_take = ButtonFor("Take");
        var animator = new Animator { speed = 1.5f };
        var spin = ui.chestOpening = new ChestOpening { chestAnimator = animator, timeBetweenTiers = .75f };
        bool Original() => animator.speed == 1.5f && spin.timeBetweenTiers == .75f;
        void Tick() => module.Tick("GeneratedMap");
        void Offer()
        {
            spin.skipped = spin.canSkip = false;
            Before(ui, nameof(ui.Open));
        }
        void Roll(EItemRarity rarity = EItemRarity.Common)
            => Before(spin, nameof(spin.OpenChest), new ItemData { rarity = rarity });
        void Reveal() => Harmony.Postfixes[typeof(ChestWindowUi).GetMethod(nameof(ui.OpeningFinished))]
            .Method.Invoke(null, new object[] { ui });
        bool Banish() => Before(ui, nameof(ui.BanishButton));
        Tick();
        check(ChestModule.Available && settings.Current == ChestMode.Fast && !settings.AutoOpen.Value,
            "Fast defaults to manual purchase");
        Offer();
        Tick();
        Roll();
        check(ui.Opens == 0 && spin.timeBetweenTiers == .25f && animator.speed == 4.5f, "Fast uses 3x");
        Reveal();
        check(Original() && !Banish(), "restore timing and suppress immediate banish");
        Time.unscaledTime += .36f;
        check(Banish(), "banish available after guard");
        settings.Speed.Value = 5;
        Offer();
        Roll();
        check(animator.speed == 7.5f, "custom fast speed");
        Before(ui, nameof(ui.OnClose));
        check(Original(), "interrupted reveal restores timing");
        settings.Speed.Value = 100;
        check(settings.Multiplier == 3, "invalid speeds fall back to 3x");
        settings.AutoOpen.Value = true;
        settings.Mode.Value = (int)ChestMode.Vanilla;
        Offer();
        Tick();
        Roll();
        Reveal();
        check(Original() && ui.Opens == 0 && Banish(), "Vanilla ignores all automation and guards");

        settings.Mode.Value = (int)ChestMode.Instant;
        Offer();
        ui.window.isFocused = false;
        Tick();
        ui.window.isFocused = true;
        ui.b_open.button.interactable = false;
        Tick();
        ui.b_open.button.interactable = true;
        ui.b_open.state = MyButton.EButtonState.InactiveWithSelection;
        Tick();
        ui.b_open.state = MyButton.EButtonState.Active;
        ui.b_open.gameObject.SetActive(false);
        Tick();
        check(ui.Opens == 0, "never request opening unfocused, disabled or hidden buttons");
        ui.b_open.gameObject.SetActive(true);
        using var menu = new MenuBar(owner);
        Input.TestMouse = new Vector3 { x = -1 };
        Input.TestKey = KeyCode.F3;
        menu.Tick("GeneratedMap");
        Tick();
        check(ui.Opens == 0, "F3 suspends auto-open");
        menu.Tick("GeneratedMap");
        Input.TestKey = 0;
        Tick();
        Tick();
        check(ui.Opens == 1, "auto-open requests payment once per offer");
        Roll();
        Tick();
        check(!spin.skipped, "wait for native skip eligibility");
        spin.canSkip = true;
        Tick();
        check(spin.skipped, "Instant requests native skip");
        Reveal();
        Tick();
        check(Original() && ui.Takes == 0, "Instant keeps a manual choice even at zero banishes");
        Offer();
        Before(ui, nameof(ui.OpenButton));
        Tick();
        check(ui.Opens == 1, "manually pressed Open suppresses automation");
        Roll(EItemRarity.Legendary);
        spin.canSkip = true;
        Tick();
        check(Original() && !spin.skipped, "keep the full legendary reveal");
        settings.KeepLegendary.Value = false;
        Offer();
        Roll(EItemRarity.Legendary);
        spin.canSkip = true;
        Tick();
        check(spin.skipped, "legendary override is optional");
        module.Tick("MainMenu");
        check(Original(), "scene changes restore interrupted animation");
        Tick();

        settings.Mode.Value = (int)ChestMode.Smart;
        settings.AutoOpen.Value = false;
        settings.Guard.Value = false;
        Offer();
        Roll();
        Reveal();
        ui.levelupScreen = null;
        Tick();
        ui.levelupScreen = stats;
        stats.Banishes = -1;
        Tick();
        stats.Banishes = 1;
        Tick();
        check(ui.Takes == 0 && Banish(), "Smart leaves unknown and positive banish counts manual");
        stats.Banishes = 0;
        Tick();
        check(ui.Takes == 0, "spending the last banish does not take the rejected item");
        Offer();
        Roll();
        Reveal();
        ui.b_take.button.interactable = false;
        Tick();
        check(ui.Takes == 0, "wait for Take to be active");
        ui.b_take.button.interactable = true;
        Tick();
        Tick();
        check(ui.Takes == 1, "Smart takes exactly once at zero banishes");
        Offer();
        Roll();
        Reveal();
        Before(ui, nameof(ui.TakeButton));
        Tick();
        check(ui.Takes == 1, "manual Take prevents duplicate collection");
        SaveManager.Instance = new SaveManager { config = new() { cfGameSettings = new() { skip_chest_animation = 1 } } };
        settings.AutoOpen.Value = true;
        Offer();
        Tick();
        Roll();
        Reveal();
        Tick();
        check(Original() && ui.Takes == 1 && ui.Opens == 1, "respect built-in skip setting");
        SaveManager.Instance = null;
        settings.AutoOpen.Value = false;
        ChestTimingSimulation.Run(check, spin, Offer, Roll, Reveal, settings, Tick);
        Offer();
        Roll();
        owner.Rules.Toggle();
        check(Original(), "Competitive cancels an active Fast reveal immediately");
        settings.Mode.Value = (int)ChestMode.Smart;
        settings.Guard.Value = settings.AutoOpen.Value = true;
        Offer();
        Tick();
        Roll();
        spin.canSkip = true;
        Tick();
        Reveal();
        Tick();
        check(Original() && !spin.skipped && ui.Opens == 1 && ui.Takes == 1 && Banish(),
            "Competitive bypasses speed, Smart, auto-open and banish guard");
        owner.Rules.Toggle();
        Offer();
        Tick();
        check(ui.Opens == 2 && settings.Current == ChestMode.Smart, "return to Casual reuses saved Smart and auto-open");
        Roll();
        module.Dispose();
        check(Original() && !ChestModule.Available && Harmony.Prefixes.Keys.All(m => m.IsStatic) && Harmony.Postfixes.Count == 0,
            "dispose restores speeds and removes chest hooks");
    }
}
