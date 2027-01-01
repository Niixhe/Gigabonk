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
        const string tint = "_OutlineColor", size = "_OutlineSize";
        var ink = new Color(0, 0, 0, 1);
        Material Toon(float width)
        {
            var material = new Material();
            material.SetColor(tint, ink);
            material.SetFloat(size, width);
            material.SetFloat("_RimPower", 7f);
            return material;
        }
        Enemy Spawn(uint id, Material material)
        {
            var body = new GameObject("Enemy" + id).AddComponent<Renderer>();
            body.sharedMaterial = material;
            return manager.enemies[id] = new Enemy { renderer = body };
        }
        void Step(string scene = "GeneratedMap")
        {
            Time.unscaledTime += .11f;
            outlines.Tick(scene);
        }

        var mummy = Toon(25);
        var golem = Toon(40);
        var normal = Spawn(1, mummy);
        var boss = Spawn(2, golem);
        var native = boss.outline = boss.renderer.gameObject.AddComponent<Outline>();
        native.enabled = false;
        var marked = Spawn(3, mummy);
        marked.outline = marked.renderer.gameObject.AddComponent<Outline>();
        var second = Spawn(4, mummy);
        var flash = new Material();
        var special = Spawn(5, flash);
        Step("MainMenu");
        check(normal.renderer.sharedMaterial == mummy, "no enemy outlines outside gameplay");
        Step();
        var thin = normal.renderer.sharedMaterial;
        var bossThin = boss.renderer.sharedMaterial;
        check(thin != mummy && bossThin != golem && thin.GetFloat(size) == 25 && bossThin.GetFloat(size) == 40,
            "thin uses the original per-model toon width");
        check(!normal.renderer.GetComponent<Outline>() && !native.enabled && marked.renderer.sharedMaterial == mummy &&
            marked.outline.enabled, "no second outline or changes to native highlights");
        check(thin == second.renderer.sharedMaterial && thin.GetFloat("_RimPower") == 7f && special.renderer.sharedMaterial == flash,
            "swarm shares one variant and non-toon materials stay intact");
        foreach (var color in Enum.GetValues<EHpBarColor>())
        {
            visuals.warning_color = (int)color;
            Step();
            check(normal.renderer.sharedMaterial == thin && thin.GetColor(tint).Equals(MyColorUtility.GetWarningColor(color)) &&
                bossThin.GetColor(tint).Equals(thin.GetColor(tint)), "toon borders track warning color " + color);
        }
        style.Value = 2;
        outlines.Tick("GeneratedMap");
        check(thin.GetFloat(size) == 40 && bossThin.GetFloat(size) == 64 && mummy.GetFloat(size) == 25 &&
            mummy.GetColor(tint).Equals(ink), "bold scales model widths without editing shared game assets");
        boss.renderer.isVisible = false;
        Step();
        boss.renderer.isVisible = true;
        Step();
        check(boss.renderer.sharedMaterial == bossThin, "turning the camera keeps the same toon material");
        normal.renderer.sharedMaterial = flash;
        native.enabled = true;
        Step();
        check(normal.renderer.sharedMaterial == flash && boss.renderer.sharedMaterial == golem && native.enabled,
            "hit flashes and new native marks take priority");
        check(bossThin.Destroyed && !thin.Destroyed, "discard unused variants while keeping shared swarm copies");
        normal.renderer.sharedMaterial = mummy;
        native.enabled = false;
        Step();
        bossThin = boss.renderer.sharedMaterial;
        check(normal.renderer.sharedMaterial == thin && bossThin != golem && !bossThin.Destroyed &&
            bossThin.GetFloat(size) == 64, "resume after flash and unmark");
        normal.Dying = true;
        Step();
        check(normal.renderer.sharedMaterial == mummy, "dying enemy returns to original material");
        normal.Dying = false;
        normal.renderer.sharedMaterial = golem;
        Step("FinalBossMap");
        check(normal.renderer.sharedMaterial == bossThin, "pooled enemy takes the new model's border");
        second.renderer.sharedMaterial = flash;
        style.Value = 0;
        outlines.Tick("FinalBossMap");
        check(normal.renderer.sharedMaterial == golem && second.renderer.sharedMaterial == flash &&
            thin.Destroyed && bossThin.Destroyed && !golem.Destroyed && !mummy.Destroyed, "off restores only owned materials and frees copies");
        style.Value = 1;
        Step();
        manager.enemies = new();
        Step();
        check(normal.renderer.sharedMaterial == golem, "despawn restores original material");
        var last = Spawn(6, mummy);
        Step();
        game.isGameOver = true;
        Step();
        check(last.renderer.sharedMaterial == mummy, "no outlines at game over");
        game.isGameOver = false;
        Step();
        outlines.Dispose();
        check(last.renderer.sharedMaterial == mummy, "unload restores original material");
    }
}
