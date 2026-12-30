using UnityEngine;

namespace GigaBonk;

internal sealed class RunNotice : Overlay
{
    readonly RunRules rules;
    bool? endedCasual;

    public RunNotice(RunRules rules) => this.rules = rules;

    public override void Tick(string scene)
    {
        var game = GameManager.Instance;
        if (!game || !game.isGameOver || (scene != "GeneratedMap" && scene != "FinalBossMap"))
        {
            endedCasual = null;
            if (Root) Dispose();
            return;
        }

        // Changing the mode on the results screen cannot change the completed run.
        endedCasual ??= rules.WasCasual;
        if (endedCasual != true) return;

        var ui = game.uiManager;
        var screen = ui ? ui.deathScreen : null;
        bool visible = !screen || Active(screen.deadUiWindow) || Active(screen.victoryScreen) ||
            Active(screen.statsWindow) || Active(screen.leaderboardsWindow);
        if (!visible)
        {
            if (Root) Root.SetActive(false);
            return;
        }

        if (!Root)
        {
            Create("GigaBonkRunNotice", false);
            var footer = new GameObject("ResultsFooter").AddComponent<RectTransform>();
            footer.SetParent(Root.transform, false);
            footer.anchorMin = footer.anchorMax = footer.pivot = new Vector2(.5f, 0);
            footer.anchoredPosition = new Vector2(0, 10);
            footer.sizeDelta = new Vector2(510, 26);
            Block("NoticeBackground", 0, 0, 510, 26, new Color(.06f, .05f, .09f, .8f), footer);
            Label("CasualNotice", "Casual mode, score not shown on the leaderboards",
                5, 0, 500, 26, 15, Gold, false, footer);
        }
        if (!Root.activeInHierarchy) Root.SetActive(true);
        Resize();
    }

    static bool Active(GameObject panel) => panel && panel.activeInHierarchy;
}
