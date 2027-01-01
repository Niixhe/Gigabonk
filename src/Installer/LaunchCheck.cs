using System;
using System.Diagnostics;
using System.IO;

namespace GigaBonk;

internal sealed class LaunchCheck
{
    readonly string log;
    readonly DateTime previousWrite;
    readonly long previousLength;
    readonly byte[] previousEnd;
    public bool HasNewLog { get; private set; }

    public LaunchCheck(Game game)
    {
        log = game.At("BepInEx/LogOutput.log");
        var old = new FileInfo(log);
        if (!old.Exists) return;
        previousWrite = old.LastWriteTimeUtc;
        previousLength = old.Length;
        if (previousLength == 0) return;
        using var stream = OpenLog();
        stream.Position = previousLength - Math.Min(previousLength, 256);
        using var reader = new BinaryReader(stream);
        previousEnd = reader.ReadBytes((int)Math.Min(previousLength, 256));
    }

    public static ProcessStartInfo StartInfo(Game game, bool wine)
    {
        var start = new ProcessStartInfo(game.At("Megabonk.exe")) { WorkingDirectory = game.Root, UseShellExecute = false };
        if (wine)
        {
            string inherited = Environment.GetEnvironmentVariable("WINEDLLOVERRIDES");
            start.EnvironmentVariables["WINEDLLOVERRIDES"] =
                (string.IsNullOrEmpty(inherited) ? "" : inherited + ";") + "winhttp=n,b";
        }
        return start;
    }

    FileStream OpenLog() => new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    // Disk logging can append instead of truncating. Never accept the previous
    // run's loaded line as confirmation just because a new line was appended.
    bool Appending(Stream stream)
    {
        if (previousEnd == null || stream.Length <= previousLength) return false;
        stream.Position = previousLength - previousEnd.Length;
        foreach (byte b in previousEnd)
            if (stream.ReadByte() != b) return false;
        return true;
    }

    public bool Loaded()
    {
        try
        {
            var current = new FileInfo(log);
            if (!current.Exists || current.Length == 0) return false;
            if (current.LastWriteTimeUtc == previousWrite && current.Length == previousLength) return false;
            using var stream = OpenLog();
            stream.Position = Appending(stream) ? previousLength : 0;
            using var reader = new StreamReader(stream);
            HasNewLog = true;
            string line;
            while ((line = reader.ReadLine()) != null)
                if (line.EndsWith("GigaBonk " + Release.Version + " loaded", StringComparison.Ordinal)) return true;
        }
        catch (IOException) { } // The preloader can rotate or lock the log during startup.
        return false;
    }
}
