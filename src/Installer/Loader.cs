using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace GigaBonk;

internal static class Loader
{
    public const string Core = "BepInEx/core/BepInEx.Unity.IL2CPP.dll";
    public const string Runtime = "dotnet/coreclr.dll";
    public const string Config = "doorstop_config.ini";
    public const string Proxy = "winhttp.dll";
    public static readonly string[] Required = {
        Core, "BepInEx/core/BepInEx.Core.dll", "BepInEx/core/0Harmony.dll",
        "BepInEx/core/Il2CppInterop.HarmonySupport.dll", Runtime, Config, Proxy
    };
    public static readonly string[] Roots = { "BepInEx", "dotnet", Config, Proxy, ".doorstop_version" };

    public static async Task<byte[]> Download()
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(3), MaxResponseContentBufferSize = 96 * 1024 * 1024 };
        using var response = await client.GetAsync(Release.Url);
        response.EnsureSuccessStatusCode();
        if (response.RequestMessage.RequestUri.Scheme != "https")
            throw new IOException("The loader download requires HTTPS.");
        return await response.Content.ReadAsByteArrayAsync();
    }

    public static bool Windows64(Stream stream)
    {
        using var file = new BinaryReader(stream);
        if (stream.Length < 64 || file.ReadUInt16() != 0x5A4D) return false;
        stream.Position = 60;
        uint offset = file.ReadUInt32();
        if (offset > stream.Length - 6) return false;
        stream.Position = offset;
        return file.ReadUInt32() == 0x4550 && file.ReadUInt16() == 0x8664;
    }

    public static bool TargetsBepInEx(string ini) =>
        Regex.IsMatch(ini.Replace('\\','/'), @"(?im)^\s*target_assembly\s*=\s*\.?/?BepInEx/core/BepInEx\.Unity\.IL2CPP\.dll\s*$");

    public static bool IsLoaderFile(string path) =>
        path == Proxy || path == Config || path == ".doorstop_version" ||
        path.StartsWith("dotnet/", StringComparison.Ordinal) ||
        path.StartsWith("BepInEx/core/", StringComparison.Ordinal) ||
        path == "BepInEx/config/BepInEx.cfg";

    // Package paths must be portable between macOS, Windows and Wine.
    public static bool Safe(string path) => path.Split('/').All(s =>
        Regex.IsMatch(s, @"\A[a-zA-Z0-9_.+ @-]+\z") && !s.EndsWith(".") && !s.EndsWith(" ") &&
        !Regex.IsMatch(s, @"(?i)^(con|prn|aux|nul|com\d|lpt\d)(\.|$)"));

    public static Dictionary<string, byte[]> Unpack(byte[] data)
    {
        const string prefix = "BepInExPack/";
        using var archive = new ZipArchive(new MemoryStream(data), ZipArchiveMode.Read);
        var files = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        long remaining = 320 * 1024 * 1024;
        foreach (var entry in archive.Entries)
        {
            string name = entry.FullName.Replace('\\','/');
            if (!name.StartsWith(prefix, StringComparison.Ordinal) || name.EndsWith("/")) continue;
            string path = name.Substring(prefix.Length);
            if (!Safe(path)) throw new InvalidDataException("Unsafe loader archive path.");
            if (!IsLoaderFile(path)) continue;
            if (files.ContainsKey(path) || files.Count >= 3000 || entry.Length > remaining)
                throw new InvalidDataException("Invalid loader archive.");
            remaining -= entry.Length;
            using var stream = entry.Open();
            var bytes = new byte[(int)entry.Length];
            for (int pos = 0, n; pos < bytes.Length; pos += n)
            {
                n = stream.Read(bytes, pos, bytes.Length - pos);
                if (n == 0) throw new EndOfStreamException();
            }
            if (stream.ReadByte() != -1) throw new InvalidDataException("Loader size mismatch.");
            files.Add(path, bytes);
        }
        if (Required.Any(p => !files.ContainsKey(p) || files[p].Length == 0) ||
            !Windows64(new MemoryStream(files[Proxy])) || !Windows64(new MemoryStream(files[Runtime])) ||
            !TargetsBepInEx(System.Text.Encoding.UTF8.GetString(files[Config])))
            throw new InvalidDataException("Expected the Windows x64 BepInEx IL2CPP pack " + Release.Pack + ".");
        return files;
    }
}
