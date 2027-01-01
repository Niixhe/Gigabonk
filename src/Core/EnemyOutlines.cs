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

    readonly ConfigEntry<int> style;
    readonly Dictionary<int, Highlight> active = new();
    readonly List<int> expired = new();
    float nextScan;
    int previousStyle, scan;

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

        // Unity animates and depth-tests the outlines between roster checks.
        float now = Time.unscaledTime;
        if (setting == previousStyle && now < nextScan) return;
        previousStyle = setting;
        nextScan = now + .1f;
        var manager = EnemyManager.Instance;
        var enemies = manager ? manager.enemies : null;
        var save = SaveManager.Instance;
        var visuals = save ? save.config?.cfVisualsSettings : null;
        if (enemies == null || visuals == null) { Clear(); return; }

        var color = MyColorUtility.GetWarningColor((EHpBarColor)visuals.warning_color);
        float width = setting == 1 ? 2f : 4f;
        scan++;
        var entries = enemies.GetEnumerator();
        while (entries.MoveNext())
        {
            var enemy = entries.Current.Value;
            if (!enemy) continue;
            var body = enemy.renderer;
            if (!body || !body.enabled || !body.isVisible || enemy.IsDeadOrDyingNextFrame()) continue;
            int id = body.GetInstanceID();
            if (!active.TryGetValue(id, out var highlight))
            {
                // Leave an active native highlight (e.g. a marked target) in control.
                var effect = enemy.outline;
                if (!effect) effect = body.GetComponent<Outline>();
                if (effect && effect.enabled) continue;
                bool added = !effect;
                if (added) effect = body.gameObject.AddComponent<Outline>();
                if (!effect) continue;
                active[id] = highlight = new Highlight(effect, added);
            }
            if (highlight.Apply(color, width)) highlight.Seen = scan;
        }

        // Covers pooled enemies, despawns and a camera turning away mid-run.
        expired.Clear();
        foreach (var pair in active)
            if (pair.Value.Seen != scan) expired.Add(pair.Key);
        foreach (int id in expired)
        {
            active[id].Release();
            active.Remove(id);
        }
    }

    void Clear()
    {
        previousStyle = 0;
        foreach (var highlight in active.Values) highlight.Release();
        active.Clear();
    }

    public void Dispose() => Clear();

    sealed class Highlight
    {
        readonly Outline effect;
        readonly bool added;
        readonly Outline.Mode originalMode;
        readonly Color originalColor;
        readonly float originalWidth;
        Color lastColor;
        float lastWidth;
        public int Seen;

        public Highlight(Outline effect, bool added)
        {
            this.effect = effect;
            this.added = added;
            originalMode = effect.OutlineMode;
            originalColor = effect.OutlineColor;
            originalWidth = effect.OutlineWidth;
        }

        // If MegaBonk takes over a borrowed component, leave its new settings intact.
        bool Owned => added || lastWidth == 0 || (effect.OutlineMode == Outline.Mode.OutlineVisible &&
            effect.OutlineWidth == lastWidth && effect.OutlineColor.Equals(lastColor));

        public bool Apply(Color color, float width)
        {
            if (!effect || !Owned) return false;
            if (lastWidth != width || !lastColor.Equals(color))
            {
                effect.OutlineMode = Outline.Mode.OutlineVisible;
                effect.OutlineColor = lastColor = color;
                effect.OutlineWidth = lastWidth = width;
            }
            if (!effect.enabled) effect.enabled = true;
            return true;
        }

        public void Release()
        {
            if (!effect || !Owned) return;
            effect.enabled = false;
            if (added) UnityEngine.Object.Destroy(effect);
            else
            {
                effect.OutlineMode = originalMode;
                effect.OutlineColor = originalColor;
                effect.OutlineWidth = originalWidth;
            }
        }
    }
}
