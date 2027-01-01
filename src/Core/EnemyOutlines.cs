using System.Collections.Generic;
using Assets.Scripts.Managers;
using Assets.Scripts.Utility;
using BepInEx.Configuration;
using UnityEngine;

namespace GigaBonk;

internal sealed class EnemyOutlines : IModule
{
    public static ConfigEntry<int> Preference(Plugin owner) =>
        owner.Config.Bind("Visuals", "EnemyOutlines", 1, "Enemy outlines in the attack warning color. 0 off, 1 thin, 2 bold.");

    const string Tint = "_OutlineColor", Size = "_OutlineSize";
    readonly ConfigEntry<int> style;
    readonly Dictionary<int, ToonMaterial> variants = new();
    readonly Dictionary<int, Binding> active = new();
    readonly List<int> expired = new();
    float nextScan;
    int previousStyle, scan;
    Color previousColor;

    public EnemyOutlines(Plugin owner) => style = Preference(owner);

    public void Tick(string scene)
    {
        int setting = style.Value;
        var game = GameManager.Instance;
        if ((setting != 1 && setting != 2) || (scene != "GeneratedMap" && scene != "FinalBossMap") ||
            !game || game.isGameOver || game.cutscene || !game.isPlaying)
        {
            Clear();
            return;
        }

        float now = Time.unscaledTime;
        if (setting == previousStyle && now < nextScan) return;
        nextScan = now + .1f;
        var manager = EnemyManager.Instance;
        var enemies = manager ? manager.enemies : null;
        var save = SaveManager.Instance;
        var visuals = save ? save.config?.cfVisualsSettings : null;
        if (enemies == null || visuals == null) { Clear(); return; }

        var color = MyColorUtility.GetWarningColor((EHpBarColor)visuals.warning_color);
        if (setting != previousStyle || !previousColor.Equals(color))
        {
            previousStyle = setting;
            previousColor = color;
            foreach (var variant in variants.Values) variant.Style(color, setting);
        }

        scan++;
        var entries = enemies.GetEnumerator();
        while (entries.MoveNext())
        {
            var enemy = entries.Current.Value;
            if (!enemy) continue;
            var body = enemy.renderer;
            if (!body || !body.enabled || enemy.IsDeadOrDyingNextFrame()) continue;
            var mark = enemy.outline;
            if (mark && mark.enabled) continue;

            // The toon shader handles occlusion. Keep the material bound across
            // camera turns so visibility changes don't wait for a roster scan.
            var current = body.sharedMaterial;
            if (!current) continue;
            int id = body.GetInstanceID();
            if (active.TryGetValue(id, out var binding) && binding.Matches(current))
            {
                binding.Touch(scan);
                continue;
            }

            int source = current.GetInstanceID();
            if (!variants.TryGetValue(source, out var variant))
            {
                // Hit flashes and special materials may not have a toon pass.
                if (!current.HasProperty(Tint) || !current.HasProperty(Size) || current.GetFloat(Size) <= 0) continue;
                variant = new ToonMaterial(current);
                variants.Add(source, variant);
                variant.Style(color, setting);
            }
            active[id] = new Binding(body, variant, scan);
            body.sharedMaterial = variant.Styled;
        }

        expired.Clear();
        foreach (var pair in active)
            if (pair.Value.Seen != scan) expired.Add(pair.Key);
        foreach (int id in expired)
        {
            active[id].Restore();
            active.Remove(id);
        }

        // Some models use instance-specific materials. Drop unused copies
        // during a long run, after all their renderers have been restored.
        expired.Clear();
        foreach (var pair in variants)
            if (pair.Value.Seen != scan) expired.Add(pair.Key);
        foreach (int id in expired)
        {
            UnityEngine.Object.Destroy(variants[id].Styled);
            variants.Remove(id);
        }
    }

    void Clear()
    {
        previousStyle = 0;
        foreach (var binding in active.Values) binding.Restore();
        active.Clear();
        foreach (var variant in variants.Values) UnityEngine.Object.Destroy(variant.Styled);
        variants.Clear();
    }

    public void Dispose() => Clear();

    // Share one copy per original material. The shader, mesh, depth state and
    // per-renderer status effects stay with the game's normal rendering path.
    sealed class ToonMaterial
    {
        public readonly Material Original, Styled;
        public readonly int Id;
        public int Seen;
        readonly float baseSize;

        public ToonMaterial(Material original)
        {
            Original = original;
            baseSize = original.GetFloat(Size);
            Styled = new Material(original);
            Id = Styled.GetInstanceID();
        }

        public void Style(Color color, int setting)
        {
            Styled.SetColor(Tint, color);
            Styled.SetFloat(Size, baseSize * (setting == 2 ? 1.6f : 1f));
        }
    }

    sealed class Binding
    {
        readonly Renderer body;
        readonly ToonMaterial variant;
        public int Seen;

        public Binding(Renderer body, ToonMaterial variant, int scan)
        {
            this.body = body;
            this.variant = variant;
            Touch(scan);
        }

        public void Touch(int scan) => Seen = variant.Seen = scan;

        public bool Matches(Material current) => current && current.GetInstanceID() == variant.Id;

        public void Restore()
        {
            // A flash, skin change or pool reset may already have replaced it.
            if (body && Matches(body.sharedMaterial)) body.sharedMaterial = variant.Original;
        }
    }
}
