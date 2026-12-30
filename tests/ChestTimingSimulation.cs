using Assets.Scripts.Inventory__Items__Pickups.Items;
using GigaBonk;
using HarmonyLib;
using UnityEngine;

static class ChestTimingSimulation
{
    static void After(object instance, string method = "MoveNext") =>
        Harmony.Postfixes[instance.GetType().GetMethod(method)].Method.Invoke(null, new[] { instance });

    static AudioClip Tone(int hz, int channels)
    {
        var clip = AudioClip.Create("Test", hz * 2, channels, hz, false);
        for (int frame = 0; frame < clip.samples; frame++)
        {
            float value = .5f * (float)Math.Sin(2 * Math.PI * 440 * frame / hz);
            clip.Data[frame * channels] = value;
            if (channels == 2) clip.Data[frame * channels + 1] = -value;
        }
        return clip;
    }

    public static void Run(Action<bool, string> check, ChestOpening spin, Action offer, Action<EItemRarity> roll,
        Action reveal, ChestOptions settings, Action tick)
    {
        using var audio = new ChestAudio();
        var sample = Tone(48000, 2);
        var source = spin.sfxBuildup = new AudioSource();
        spin.buildupRare = sample;
        for (int rate = 2; rate <= 5; rate++)
        {
            audio.Prepare(spin, EItemRarity.Rare, rate);
            var cue = spin.buildupRare;
            int crossings = 0;
            bool stereo = true;
            for (int i = 2; i < cue.Data.Length; i += 2)
            {
                if (cue.Data[i-2] <= 0 && cue.Data[i] > 0) crossings++;
                stereo &= cue.Data[i] == -cue.Data[i+1];
            }
            double pitch = crossings / (double)cue.length;
            check(cue.samples == sample.samples / rate && Math.Abs(pitch - 440) <= 3 && stereo,
                $"{rate}x time compression, stereo aligned, measured {pitch:F1} Hz for a 440 Hz tone");
            audio.Restore(spin);
            check(spin.buildupRare == sample && source.pitch == 1, "restore original cue and preserve source pitch");
        }
        settings.Mode.Value = (int)ChestMode.Fast;
        settings.Speed.Value = 3;
        settings.KeepLegendary.Value = true;
        offer();
        roll(EItemRarity.Rare);
        var fast = spin.buildupRare;
        check(fast.samples == sample.samples / 3, "Fast substitutes the shortened rarity cue before playback");
        var initial = new WaitForSeconds { m_Seconds = .4f };
        var effects = new ChestOpening._AnimateEffects_d__54 { __4__this = spin, __1__state = 1, __2__current = initial };
        After(effects);
        check(initial.m_Seconds == .4f / 3, "scale the fixed delay before the glow");
        effects.__1__state = 2;
        var tier = new WaitForSeconds { m_Seconds = spin.timeBetweenTiers };
        effects.__2__current = tier;
        After(effects);
        check(tier.m_Seconds == .25f, "tier delays are only scaled once");
        var loop = new ChestOpening._AnimateOpening_d__48 { __4__this = new ChestOpening(),
            __1__state = 2, _waitTime_5__3 = 2.26f };
        After(loop);
        check(loop._waitTime_5__3 == 2.26f, "ignore unrelated coroutine instances");
        loop.__4__this = spin;
        for (int i = 0; i < 30; i++) After(loop);
        check(loop._waitTime_5__3 == 2.26f / 3, "rarity wait divided once across repeated spin frames");
        spin.spinning = true;
        Time.time = 1;
        spin.nextIconUpdate = Time.time + .06f;
        After(spin, nameof(spin.Update));
        float next = spin.nextIconUpdate;
        Time.time += .01f;
        After(spin, nameof(spin.Update));
        check(Math.Abs(next - 1.02f) < .00001f && next == spin.nextIconUpdate, "60 ms icon period becomes 20 ms once");
        loop.__1__state = 3;
        var final = new WaitForSeconds { m_Seconds = .1f };
        loop.__2__current = final;
        After(loop);
        check(final.m_Seconds == .1f / 3, "shorten final pause before reveal");
        reveal();
        check(spin.buildupRare == sample, "reveal restores the game's clip");
        offer();
        roll(EItemRarity.Rare);
        check(spin.buildupRare == fast, "reuse cached cue on the next roll");
        reveal();

        spin.buildupLegendary = sample;
        offer();
        roll(EItemRarity.Legendary);
        loop.__1__state = 2;
        loop._waitTime_5__3 = 3.02f;
        After(loop);
        check(loop._waitTime_5__3 == 3.02f && spin.buildupLegendary == sample, "full legendary bypass includes roll and audio");
        reveal();

        var stream = spin.buildupCommon = Tone(44100, 1);
        stream.Readable = false;
        offer();
        roll(EItemRarity.Common);
        effects.__1__state = 5;
        After(effects);
        source.isPlaying = true;
        Time.time += .1f;
        tick();
        check(Math.Abs(source.time - .3f) < .0001f && source.pitch == 1, "unreadable clip advances at native pitch");
        spin.skipped = true;
        Time.time += .1f;
        tick();
        reveal();
        check(source.isPlaying && source.time < .31f, "manual skip leaves the game's replacement cue alone");
        spin.spinning = false;
        source.isPlaying = false;
        spin.buildupCommon = null;
    }
}
