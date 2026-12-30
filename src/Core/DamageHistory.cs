using System;
using System.Collections.Generic;
using Assets.Scripts.Saves___Serialization.Progression.Stats;
using Assets.Scripts.UI.Localization;
using UnityEngine;

namespace GigaBonk;

// Sample cumulative counters, never patch the enemy hit path. Each queue holds
// only changes in the last five seconds, at most one entry per sample.
internal sealed class DamageHistory
{
    const int Window = 5;

    internal sealed class Source
    {
        readonly Queue<(float time, double total)> changes = new();
        double baseline;
        public readonly string Key, Name;
        public readonly Texture Icon;
        public double Total { get; private set; }
        public double Dps => (Total - baseline) / Window;

        public Source(string key, DamageSource source)
        {
            Key = key;
            string id = source.damageSource ?? key;
            string localized = null;
            try { localized = LocalizationUtility.GetLocalizedDamageSource(id); }
            catch (Exception) { } // Unknown modded sources may have no lookup entry.
            Name = string.IsNullOrWhiteSpace(localized) ? id : localized;
            try { Icon = source.GetIcon(); }
            catch (Exception) { } // The source can still be ranked without artwork.
        }

        public void Record(float now, double total)
        {
            if (total == Total) return;
            if (total < Total)
            {
                changes.Clear();
                baseline = 0;
            }
            Total = total;
            changes.Enqueue((now, total));
        }

        public void Expire(float now)
        {
            while (changes.Count > 0 && changes.Peek().time <= now - Window)
                baseline = changes.Dequeue().total;
        }

        public void ClearWindow()
        {
            changes.Clear();
            baseline = Total;
        }

        public double Value(bool live) => live ? Dps : Total;
    }

    readonly Dictionary<string, Source> byKey = new();
    readonly List<Source> sources = new();
    public double Total { get; private set; }
    public double Dps { get; private set; }
    public double Peak { get; private set; }
    public int Count { get; private set; }
    public Source this[int rank] => sources[rank];
    float lastTime;

    public void Clear()
    {
        byKey.Clear();
        sources.Clear();
        Count = 0;
        Total = Peak = Dps = lastTime = 0;
    }

    public void Sample(float now)
    {
        if (now < lastTime)
            foreach (var item in sources) item.ClearWindow();
        lastTime = now;
        var counters = RunStats.damageSources;
        if (counters != null)
        {
            var entries = counters.GetEnumerator();
            while (entries.MoveNext())
            {
                var pair = entries.Current;
                var counter = pair.Value;
                if (counter == null) continue;
                float damage = counter.damage;
                if (!(damage > 0) || float.IsInfinity(damage)) continue;
                string key = pair.Key;
                if (!byKey.TryGetValue(key, out var source))
                {
                    source = new Source(key, counter);
                    byKey.Add(key, source);
                    sources.Add(source);
                }
                source.Record(now, damage);
            }
        }

        Total = Dps = 0;
        foreach (var source in sources)
        {
            source.Expire(now);
            Total += source.Total;
            Dps += source.Dps;
        }
        Peak = Math.Max(Peak, Dps);
    }

    static int ByTotal(Source a, Source b) => a.Total != b.Total
        ? b.Total.CompareTo(a.Total) : string.CompareOrdinal(a.Key, b.Key);

    public void Rank(bool live)
    {
        if (live)
            sources.Sort((a,b) => a.Dps != b.Dps ? b.Dps.CompareTo(a.Dps) : ByTotal(a,b));
        else sources.Sort(ByTotal);
        Count = sources.Count;
        while (Count > 0 && sources[Count - 1].Value(live) == 0) Count--;
    }
}
