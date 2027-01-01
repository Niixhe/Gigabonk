using Assets.Scripts.Actors.Enemies;
using Assets.Scripts.Managers;
using Assets.Scripts.Utility;
using GigaBonk;
using UnityEngine;

static class OutlineSimulation
{
    public static void Run(Action<bool,string> check)
    {
        var owner = new Plugin();
        owner.Load();
        var outlines = new EnemyOutlines(owner);
        var style = EnemyOutlines.Preference(owner);
        var game = GameManager.Instance = new GameManager { isPlaying = true };
        var manager = EnemyManager.Instance = new EnemyManager { enemies = new() };
        SaveManager.Instance = new SaveManager { config = new() { cfVisualsSettings = new() } };
        var visuals = SaveManager.Instance.config.cfVisualsSettings;
        Enemy Spawn(uint id)
        {
            var body = new GameObject("Enemy" + id).AddComponent<Renderer>();
            return manager.enemies[id] = new Enemy { renderer = body };
        }
        void Step(string scene = "GeneratedMap")
        {
            Time.unscaledTime += .11f;
            outlines.Tick(scene);
        }
        Outline Effect(Enemy enemy) => enemy.renderer.GetComponent<Outline>();
        var normal = Spawn(1);
        var boss = Spawn(2);
        var borrowed = boss.outline = boss.renderer.gameObject.AddComponent<Outline>();
        borrowed.enabled = false;
        borrowed.OutlineMode = Outline.Mode.OutlineHidden;
        borrowed.OutlineWidth = 7f;
        var saved = borrowed.OutlineColor = new Color(.1f,.8f,.1f,1);
        var marked = Spawn(3);
        var native = marked.outline = marked.renderer.gameObject.AddComponent<Outline>();
        native.OutlineWidth = 5f;
        var culled = Spawn(4);
        culled.renderer.isVisible = false;
        Step("MainMenu");
        check(!Effect(normal) && !borrowed.enabled, "no enemy outlines outside gameplay");
        Step();
        var effect = Effect(normal);
        check(effect.enabled && effect.OutlineMode == Outline.Mode.OutlineVisible && effect.OutlineWidth == 2f &&
            borrowed.enabled && borrowed.OutlineMode == Outline.Mode.OutlineVisible, "thin visible-only outlines cover regular enemies and bosses");
        check(!Effect(culled) && native.OutlineWidth == 5 && native.enabled, "culled enemies and active native highlights are untouched");
        foreach (var color in Enum.GetValues<EHpBarColor>())
        {
            visuals.warning_color = (int)color;
            Step();
            check(Effect(normal) == effect && effect.OutlineColor.Equals(MyColorUtility.GetWarningColor(color))
                && borrowed.OutlineColor.Equals(effect.OutlineColor), "existing outlines track game warning color " + color);
        }
        style.Value = 2;
        outlines.Tick("GeneratedMap");
        check(effect.OutlineWidth == 4 && borrowed.OutlineWidth == 4, "bold applies immediately");
        normal.Dying = true;
        boss.renderer.isVisible = false;
        Step();
        check(!Effect(normal) && !borrowed.enabled && borrowed.OutlineColor.Equals(saved) &&
            borrowed.OutlineMode == Outline.Mode.OutlineHidden && borrowed.OutlineWidth == 7,
            "dying and culled enemies release outlines and restore native properties");
        normal.Dying = false;
        boss.renderer.isVisible = true;
        Step("FinalBossMap");
        check(Effect(normal) && borrowed.enabled, "pooled enemies and boss stage regain outlines");
        borrowed.OutlineColor = saved;
        Step("FinalBossMap");
        style.Value = 0;
        outlines.Tick("FinalBossMap");
        check(!Effect(normal) && borrowed.enabled && borrowed.OutlineColor.Equals(saved) && native.enabled,
            "turning outlines off respects native highlight takeover");
        style.Value = 1;
        Step();
        manager.enemies = new();
        Step();
        check(!Effect(normal), "enemy removed from roster loses outline");
        var last = Spawn(5);
        Step();
        game.isGameOver = true;
        Step();
        check(!Effect(last), "no outlines at game over");
        game.isGameOver = false;
        Step();
        outlines.Dispose();
        check(!Effect(last), "unloading clears owned components");
    }
}
