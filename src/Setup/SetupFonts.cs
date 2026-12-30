using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace GigaBonk;

// Keep the private font and its backing bytes alive until all dialogs close.
internal sealed class SetupFonts : IDisposable
{
    PrivateFontCollection collection;
    FontFamily family;
    GCHandle pinned;
    readonly List<Font> fonts = new();
    public Font Title { get; private set; }
    public Font Heading { get; private set; }
    public Font Status { get; private set; }
    public Font Button { get; private set; }
    public bool UseGdiPlus => collection != null;

    public SetupFonts()
    {
        try
        {
            using var data = Assembly.GetExecutingAssembly().GetManifestResourceStream("alagard.ttf");
            using var reader = new BinaryReader(data);
            var bytes = reader.ReadBytes(checked((int)data.Length));
            pinned = GCHandle.Alloc(bytes, GCHandleType.Pinned);
            collection = new PrivateFontCollection();
            collection.AddMemoryFont(pinned.AddrOfPinnedObject(), bytes.Length);
            family = collection.Families[0];
            Title = Make(36);
            Heading = Make(12);
            Status = Make(18);
            Button = Make(15);
        }
        catch (Exception error)
        {
            // Some Wine installations do not support private GDI+ fonts.
            System.Diagnostics.Trace.WriteLine(error.Message);
            Dispose();
            family = FontFamily.GenericSansSerif;
            Title = Make(32, FontStyle.Bold);
            Heading = Make(10, FontStyle.Bold);
            Status = Make(14, FontStyle.Bold);
            Button = Make(11, FontStyle.Bold);
        }
    }

    Font Make(float points, FontStyle style = FontStyle.Regular)
    {
        var font = new Font(family, points, style);
        fonts.Add(font);
        return font;
    }

    public void Dispose()
    {
        foreach (var font in fonts) font.Dispose();
        fonts.Clear();
        family?.Dispose();
        family = null;
        collection?.Dispose();
        collection = null;
        if (pinned.IsAllocated) pinned.Free();
    }
}
