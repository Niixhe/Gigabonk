using System;
using Assets.Scripts.Inventory__Items__Pickups.Items;
using UnityEngine;
using UnityEngine.Bindings;

namespace GigaBonk;

// Keep the game's own source, mixer routing, volume and playback pitch.
internal sealed class ChestAudio : IDisposable
{
    readonly AudioClip[] originals = new AudioClip[4], compressed = new AudioClip[4];
    readonly int[] speeds = new int[4];
    int slot = -1;
    bool seeking;
    float started, lastSeek;

    static AudioClip Get(ChestOpening chest, int index) => index switch
    {
        0 => chest.buildupCommon, 1 => chest.buildupRare,
        2 => chest.buildupEpic, _ => chest.buildupLegendary
    };

    static void Set(ChestOpening chest, int index, AudioClip clip)
    {
        switch (index)
        {
            case 0: chest.buildupCommon = clip; break;
            case 1: chest.buildupRare = clip; break;
            case 2: chest.buildupEpic = clip; break;
            default: chest.buildupLegendary = clip; break;
        }
    }

    public void Prepare(ChestOpening chest, EItemRarity rarity, int rate)
    {
        // AnimateEffects uses the legendary cue for corrupted and other special rolls.
        int index = (int)rarity is >= 0 and < 3 ? (int)rarity : 3;
        var clip = Get(chest, index);
        if (!clip) return;
        slot = index;
        if (speeds[index] != rate || !originals[index] || originals[index].GetInstanceID() != clip.GetInstanceID())
        {
            if (compressed[index]) UnityEngine.Object.Destroy(compressed[index]);
            originals[index] = clip;
            speeds[index] = rate;
            compressed[index] = null;
            try { compressed[index] = Shorten(clip, rate); }
            catch (Exception ex) { Host.Owner.Log.LogInfo("Chest audio using timed seeks. " + ex.Message); }
        }
        if (compressed[index]) Set(chest, index, compressed[index]);
    }

    // Streamed or compressed-in-memory clips may deny PCM reads. Advance only
    // the buildup playhead in short steps rather than changing playback pitch.
    public void StartClock()
    {
        if (slot < 0 || compressed[slot]) return;
        seeking = true;
        started = lastSeek = Time.time;
    }

    public void Sync(ChestOpening chest)
    {
        if (!seeking) return;
        if (chest.skipped || !chest.spinning) { seeking = false; return; }
        float now = Time.time;
        if (now - lastSeek < .04f) return;
        lastSeek = now;
        var source = chest.sfxBuildup;
        if (!source || !source.isPlaying) return;
        float position = (now - started) * speeds[slot];
        try
        {
            if (position >= originals[slot].length) { seeking = false; source.Stop(); }
            else source.time = position;
        }
        catch (Exception ex)
        {
            seeking = false;
            Host.Owner.Log.LogInfo("Chest audio seek unavailable. " + ex.Message);
        }
    }

    public void Restore(ChestOpening chest)
    {
        if (slot < 0) return;
        int index = slot;
        slot = -1;
        seeking = false;
        if (!chest) return;
        if (compressed[index])
        {
            var current = Get(chest, index);
            if (current && current.GetInstanceID() == compressed[index].GetInstanceID())
                Set(chest, index, originals[index]);
        }
        else if (!chest.skipped && chest.sfxBuildup && chest.sfxBuildup.isPlaying) chest.sfxBuildup.Stop();
    }

    public void Dispose()
    {
        foreach (var clip in compressed) if (clip) UnityEngine.Object.Destroy(clip);
    }

    // Use Unity's span bindings directly so no IL2CPP generic Span<float>
    // instantiation is needed in a stripped player. Buffers are pinned only for the call.
    static unsafe AudioClip Shorten(AudioClip clip, int speed)
    {
        int channels = clip.channels, frames = clip.samples, hz = clip.frequency;
        if (channels < 1 || channels > 2 || hz < 8000 || hz > 192000 || frames < hz / 4 || frames > hz * 10)
            return null;
        var pcm = new float[frames * channels];
        fixed (float* ptr = pcm)
        {
            var span = new ManagedSpanWrapper(ptr, pcm.Length);
            if (!AudioClip.GetData_Injected(clip.GetCachedPtr(), ref span, 0)) return null;
        }
        // Some import modes return silence instead of reporting a failed read.
        if (!Array.Exists(pcm, x => Math.Abs(x) > 1e-6f)) return null;
        var output = TimeCompression.Process(pcm, channels, hz, speed);
        var result = AudioClip.Create("", output.Length / channels, channels, hz, false);
        if (!result) return null;
        try
        {
            fixed (float* ptr = output)
            {
                var span = new ManagedSpanWrapper(ptr, output.Length);
                if (AudioClip.SetData_Injected(result.GetCachedPtr(), ref span, 0)) return result;
            }
        }
        catch { UnityEngine.Object.Destroy(result); throw; }
        UnityEngine.Object.Destroy(result);
        return null;
    }
}
