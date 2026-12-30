using System;
using System.Collections.Generic;
using UnityEngine.Bindings;

namespace UnityEngine;

public class AudioSource : Behaviour
{
    public bool isPlaying { get; set; }
    public float time { get; set; }
    public float pitch { get; set; } = 1;
    public void Stop() => isPlaying = false;
}

public class AudioClip : Object
{
    static readonly Dictionary<IntPtr, AudioClip> Clips = new();
    internal float[] Data;
    internal bool Readable = true;
    public int channels { get; set; }
    public int frequency { get; set; }
    public int samples { get; set; }
    public float length => (float)samples / frequency;
    public static AudioClip Create(string name, int frames, int channels, int frequency, bool stream)
    {
        var clip = new AudioClip { channels = channels, samples = frames, frequency = frequency,
            Data = new float[frames * channels] };
        Clips.Add(clip.GetCachedPtr(), clip);
        return clip;
    }
    public static unsafe bool GetData_Injected(IntPtr clip, ref ManagedSpanWrapper data, int offset)
    {
        if (!Clips[clip].Readable) return false;
        for (int i = 0; i < data.Length; i++) ((float*)data.Pointer)[i] = Clips[clip].Data[i];
        return true;
    }
    public static unsafe bool SetData_Injected(IntPtr clip, ref ManagedSpanWrapper data, int offset)
    {
        for (int i = 0; i < data.Length; i++) Clips[clip].Data[i] = ((float*)data.Pointer)[i];
        return true;
    }
}
