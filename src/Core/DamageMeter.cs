using System;
using System.Globalization;
using Assets.Scripts.Utility;
using BepInEx.Configuration;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GigaBonk;

internal sealed class DamageOptions
{
    public readonly ConfigEntry<int> Mode, Size, Opacity, Rows;
    public readonly ConfigEntry<bool> Results;
    public DamageOptions(Plugin owner)
    {
        Mode = owner.Config.Bind("Damage", "Mode", 1, "0 hide, 1 five-second DPS, 2 run damage.");
        Results = owner.Config.Bind("Damage", "Results", true, "Show a ranked recap after the run.");
        Rows = owner.Config.Bind("Damage", "Rows", 4, "Individual sources shown during play (3 to 5).");
        Size = owner.Config.Bind("Damage", "Scale", 100, "Damage panel scale in percent.");
        Opacity = owner.Config.Bind("Damage", "Opacity", 100, "Damage panel opacity in percent.");
    }
}

internal sealed class DamageMeter : Overlay
{
    const int Width = 276, PageSize = 8, RowHeight = 30;
    static readonly Color Aqua = new(.37f, .88f, .82f, 1);
    static readonly Color Muted = new(.70f, .77f, .82f, 1);
    static readonly Color Track = new(.21f, .27f, .32f, 1);
    static readonly string[] Units = { "", "K", "M", "B", "T" };
    readonly DamageHistory history = new();
    readonly DamageOptions options;
    readonly TimelineOptions timeline;
    readonly RunRules rules;
    readonly Row[] rows = new Row[PageSize];
    RectTransform anchor, background;
    CanvasGroup group;
    TextMeshProUGUI title, amount, peak, paging;
    GameObject crown;
    int run, mode, page, pages, top;
    float sampledAt = float.NegativeInfinity;
    bool finished, dockRight;
    int opacity;

    sealed class Row
    {
        public RectTransform Node, Bar;
        public Image Fill;
        public RawImage Icon;
        public TextMeshProUGUI Name, Value, Share;
    }

    public DamageMeter(Plugin owner)
    {
        options = new DamageOptions(owner);
        timeline = new TimelineOptions(owner);
        rules = owner.Rules;
    }

    public override void Tick(string scene)
    {
        if (scene != "GeneratedMap" && scene != "FinalBossMap")
        {
            if (Root) base.Dispose();
            if (scene == "MainMenu" && !float.IsNegativeInfinity(sampledAt)) Reset();
            return;
        }
        var game = GameManager.Instance;
        if (!game) { Hide(); return; }
        bool ended = game.isGameOver;
        if (run != rules.RunNumber || (finished && !ended && game.isPlaying)) Reset();

        float now = MyTime.time;
        bool sample = !finished && (ended || (game.isPlaying && !MyTime.paused && !game.cutscene &&
            (now < sampledAt || now >= sampledAt + .2f)));
        if (sample)
        {
            history.Sample(now);
            sampledAt = now;
            finished = ended;
        }

        var ui = game.uiManager;
        var screen = ended && ui ? ui.deathScreen : null;
        bool visible = ended
            ? options.Results.Value && (!screen || (!Active(screen.statsWindow) && !Active(screen.leaderboardsWindow)
                && (Active(screen.deadUiWindow) || Active(screen.victoryScreen))))
            : options.Mode.Value != 0 && game.isPlaying && !game.cutscene && (!ui || !ui.hud || Active(ui.hud));
        if (!visible || history.Total <= 0) { Hide(); return; }

        int view = ended ? 3 : options.Mode.Value;
        int limit = Math.Max(3, Math.Min(5, options.Rows.Value));
        bool redraw = sample || top != limit || !Root || !Root.activeInHierarchy || mode != view;
        if (Root && (mode == 3) != ended) base.Dispose();
        if (!Root) Build(ended);
        if (!Root.activeInHierarchy) Root.SetActive(true);
        if (ended && !MenuBar.IsOpen && pages > 1 && Input.GetKeyDown(KeyCode.Tab))
        {
            page = (page + 1) % pages;
            redraw = true;
        }
        top = limit;
        mode = view;
        if (redraw) Draw();
        if (!ended)
        {
            PlaceHud(anchor, Widget.Damage, Math.Max(60, Math.Min(100, options.Opacity.Value)), anchor.sizeDelta.y);
            return;
        }
        Resize(Math.Max(80, Math.Min(120, options.Size.Value)) / 100f);
        if (opacity != options.Opacity.Value)
        {
            opacity = options.Opacity.Value;
            group.alpha = Math.Max(60, Math.Min(100, opacity)) / 100f;
        }
        if (dockRight != timeline.Left.Value)
        {
            dockRight = timeline.Left.Value;
            anchor.anchorMin = anchor.anchorMax = new Vector2(dockRight ? 1 : 0, .5f);
            anchor.anchoredPosition = new Vector2(dockRight ? -Width - 16 : 16, 0);
        }
    }

    static bool Active(GameObject window) => window && window.activeInHierarchy;

    void Hide()
    {
        if (Root && Root.activeInHierarchy) Root.SetActive(false);
    }

    void Reset()
    {
        history.Clear();
        sampledAt = float.NegativeInfinity;
        finished = false;
        page = pages = 0;
        run = rules.RunNumber;
    }

    internal static string Number(double value)
    {
        if (value >= 1e15) return value.ToString("0.#E+0", CultureInfo.InvariantCulture);
        int unit = 0;
        while (value >= 999.5 && unit < Units.Length - 1) { value /= 1000; unit++; }
        if (value > 0 && value < .1) return "<0.1";
        return value.ToString(value < 100 ? "0.#" : "0", CultureInfo.InvariantCulture) + Units[unit];
    }

    void Draw()
    {
        bool live = mode == 1;
        history.Rank(live);
        double total = live ? history.Dps : history.Total;
        title.text = finished ? "RUN DAMAGE" : live ? "DPS   <size=12>5s</size>" : "DAMAGE";
        amount.text = Number(total);
        peak.text = "PEAK DPS   " + Number(history.Peak);
        pages = finished ? (history.Count + PageSize - 1) / PageSize : 1;
        int start = page * PageSize;
        int count = Math.Min(finished ? PageSize : top, history.Count - start);
        bool other = !finished && history.Count > top;
        int shown = count + (other ? 1 : 0);
        int height = 56 + shown * RowHeight;
        anchor.sizeDelta = background.sizeDelta = new Vector2(Width, height);
        paging.text = pages > 1 ? "Tab   " + (page + 1) + "/" + pages : "";
        crown.SetActive(finished && page == 0);
        for (int i = 0; i < rows.Length; i++)
        {
            var row = rows[i];
            row.Node.gameObject.SetActive(i < shown);
            if (i >= shown) continue;
            var source = i < count ? history[start + i] : null;
            double value = source?.Value(live) ?? 0;
            if (source == null)
                for (int j = top; j < history.Count; j++) value += history[j].Value(live);
            double share = value / total;
            var color = start + i == 0 ? Gold : source == null ? Muted : Aqua;
            row.Icon.texture = source?.Icon;
            row.Icon.gameObject.SetActive(source != null && source.Icon && !(finished && start + i == 0));
            row.Name.text = source?.Name ?? "Other";
            row.Name.color = start + i == 0 ? Gold : Cream;
            row.Value.text = Number(value);
            row.Share.color = row.Fill.color = color;
            row.Share.text = share < .005 ? "<1%" : Math.Round(share * 100, MidpointRounding.AwayFromZero) + "%";
            row.Bar.sizeDelta = new Vector2((float)Math.Max(1, (Width - 42) * share), 3);
        }
    }

    // The game uses several pixel fonts with very different glyph widths.
    // Fit each field independently so a wide number cannot push into the next row.
    TextMeshProUGUI Field(string name, float x, float y, float width, float height,
        float size, float minimum, Color color, bool right, RectTransform parent)
    {
        var field = Label(name, "", x, y, width, height, size, color, right, parent);
        field.alignment = right ? TextAlignmentOptions.Right : TextAlignmentOptions.Left;
        field.enableWordWrapping = false;
        field.fontSizeMin = minimum;
        field.fontSizeMax = size;
        field.enableAutoSizing = true;
        return field;
    }

    void Build(bool recap)
    {
        Create("GigaBonkDamage", false, !recap);
        if (recap) group = Root.AddComponent<CanvasGroup>();
        dockRight = !timeline.Left.Value;
        opacity = -1;
        anchor = Element("DamageAnchor", 0, 0, Width, 0).GetComponent<RectTransform>();
        anchor.pivot = new Vector2(0, .5f);
        background = Block("DamagePanel", 0, 0, Width, 0, new Color(.06f,.11f,.15f,.91f), anchor)
            .GetComponent<RectTransform>();
        Block("DamageHeader", 0, 0, Width, 31, Ink, anchor);
        Block("DamageAccent", 0, 0, 3, 31, Gold, anchor);
        title = Field("DamageTitle", 10, 0, 140, 31, 15, 10, Gold, false, anchor);
        amount = Field("DamageAmount", 10, 0, 110, 31, 18, 10, Cream, true, anchor);
        peak = Field("DamagePeak", 10, 31, recap ? 174 : Width - 20, 20, 11, 8, Muted, false, anchor);
        paging = Field("DamagePage", 10, 31, 76, 20, 11, 8, Gold, true, anchor);
        for (int i = 0; i < rows.Length; i++)
        {
            var node = Element("DamageRow" + i, 0, 51 + i * RowHeight, Width, RowHeight, false, anchor)
                .GetComponent<RectTransform>();
            var row = rows[i] = new Row { Node = node };
            row.Icon = Element("DamageIcon", 7, 2, 20, 20, false, node).AddComponent<RawImage>();
            row.Icon.raycastTarget = false;
            row.Name = Field("SourceName" + i, 32, 0, 100, 21, 13, 10, Cream, false, node);
            row.Name.overflowMode = TextOverflowModes.Ellipsis;
            row.Value = Field("SourceValue" + i, 72, 0, 66, 21, 13, 8, Cream, true, node);
            row.Share = Field("SourceShare" + i, 10, 0, 56, 21, 13, 10, Aqua, true, node);
            Block("ShareTrack", 32, 22, Width - 42, 3, Track, node);
            row.Fill = Block("ShareFill", 32, 22, 0, 3, Aqua, node);
            row.Bar = row.Fill.GetComponent<RectTransform>();
        }
        crown = Element("DamageCrown", 7, 4, 20, 16, false, rows[0].Node);
        var crest = crown.GetComponent<RectTransform>();
        Block("Band", 2, 7, 16, 7, Gold, crest);
        Block("LeftPoint", 0, 3, 4, 6, Gold, crest);
        Block("MiddlePoint", 8, 0, 4, 8, Gold, crest);
        Block("RightPoint", 16, 3, 4, 6, Gold, crest);
        Block("Highlight", 2, 12, 16, 2, Cream, crest);
    }
}
