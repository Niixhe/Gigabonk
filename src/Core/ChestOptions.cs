using BepInEx.Configuration;

namespace GigaBonk;

internal enum ChestMode { Vanilla, Fast, Instant, Smart }

internal sealed class ChestOptions
{
    public readonly ConfigEntry<int> Mode, Speed;
    public readonly ConfigEntry<bool> KeepLegendary, AutoOpen, Guard;

    // In 0.1.0 Competitive suppressed even saved Smart/auto-open preferences.
    // Consume the old switch once so updates cannot turn automation on unexpectedly.
    public static void MigrateLegacyMode(Plugin owner)
    {
        var legacy = owner.Config.Bind("General", "Competitive", false, "Legacy 0.1.0 preference.");
        if (legacy.Value) new ChestOptions(owner).Mode.Value = (int)ChestMode.Vanilla;
        owner.Config.Remove(new ConfigDefinition("General", "Competitive"));
    }

    public ChestOptions(Plugin owner)
    {
        Mode = owner.Config.Bind("Chests", "Mode", 1, "0 Vanilla, 1 Fast, 2 Instant, 3 Smart.");
        Speed = owner.Config.Bind("Chests", "Speed", 3, "Fast animation multiplier (2, 3, 4 or 5).");
        KeepLegendary = owner.Config.Bind("Chests", "KeepLegendary", true, "Play the full legendary reveal.");
        AutoOpen = owner.Config.Bind("Chests", "AutoOpen", false, "Press Open when the chest window offers it.");
        Guard = owner.Config.Bind("Chests", "BanishGuard", true, "Ignore banish inputs for 350 ms after the reveal.");
    }

    public ChestMode Current => Mode.Value >= 0 && Mode.Value <= 3 ? (ChestMode)Mode.Value : ChestMode.Vanilla;
    public int Multiplier => Speed.Value >= 2 && Speed.Value <= 5 ? Speed.Value : 3;
}
