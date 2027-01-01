using System;
using System.IO;

namespace GigaBonk;

// Wine consults AppDefaults during process startup. Scope the override to
// MegaBonk and keep the ownership record outside Wine's DLL lookup table.
internal abstract class WineSettings
{
    internal const string Overrides = @"Software\Wine\AppDefaults\Megabonk.exe\DllOverrides";
    const string Owner = @"Software\GigaBonk";
    const string Marker = "MegabonkWinhttp";
    const string Order = "native,builtin";

    protected abstract object Read(string key, string name);
    protected abstract void Write(string key, string name, string value);
    protected abstract void Delete(string key, string name);

    public void Configure(Game game)
    {
        var existing = Read(Overrides, "winhttp");
        if (existing != null)
        {
            string first = (existing as string)?.Split(',')[0].Trim();
            if (string.Equals(first, "native", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(first, "n", StringComparison.OrdinalIgnoreCase)) return;
            throw new IOException("A custom MegaBonk winhttp override is active. In Wine Configuration, select Megabonk.exe and set winhttp to Native then Builtin under Libraries.");
        }
        Write(Overrides, "winhttp", Order);
        try
        {
            if (!Equals(Read(Overrides, "winhttp"), Order)) throw new IOException("Wine did not save the MegaBonk winhttp override.");
            Write(Owner, Marker, game.Root);
        }
        catch
        {
            if (Equals(Read(Overrides, "winhttp"), Order)) Delete(Overrides, "winhttp");
            throw;
        }
    }

    public void Remove(Game game)
    {
        if (!string.Equals(Read(Owner, Marker) as string, game.Root, StringComparison.OrdinalIgnoreCase)) return;
        if (Equals(Read(Overrides, "winhttp"), Order)) Delete(Overrides, "winhttp");
        Delete(Owner, Marker);
    }
}
