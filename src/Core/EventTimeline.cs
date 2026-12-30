using System;
using BepInEx.Configuration;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GigaBonk;

internal sealed class TimelineOptions
{
    public readonly ConfigEntry<int> Mode, Size, Opacity;
    public readonly ConfigEntry<bool> Left;
    public TimelineOptions(Plugin plugin)
    {
        Mode = plugin.Config.Bind("Timeline", "Mode", 1, "0 off, 1 full timeline, 2 next event only.");
        Size = plugin.Config.Bind("Timeline", "Size", 100, "Display scale in percent (80, 100 or 120).");
        Opacity = plugin.Config.Bind("Timeline", "Opacity", 100, "Opacity in percent (60, 80 or 100).");
        Left = plugin.Config.Bind("Timeline", "Left", false, "Anchor the timeline to the left.");
    }
}

internal sealed class EventTimeline : Overlay
{
    const int Slots = 5;
    const float Width = 202, Height = 32;
    static readonly Color Frame = new(.04f,.035f,.07f,.89f);
    static readonly Color Fill = new(.11f,.17f,.20f,.92f);
    readonly TimelineOptions options;
    readonly StageSchedule schedule = new();
    readonly Row[] rows = new Row[Slots];
    readonly Texture2D[] icons = new Texture2D[3];
    RectTransform anchor, rail;
    int mode, revision;
    float refreshAt, lastTime;

    sealed class Row
    {
        public RectTransform Node;
        public CanvasGroup Group;
        public RawImage Icon;
        public Image Accent;
        public TextMeshProUGUI Name, Timer;
        public int Index = -1, Seconds = -1, Curses = -1;
        public float Y;
        public bool Visible;
    }

    public EventTimeline(Plugin plugin) => options = new TimelineOptions(plugin);

    // Fixed minimum gap keeps long stages readable. Remaining time controls the
    // additional spacing, with the most movement in the last minute.
    internal static float Offset(int rank, float remaining) =>
        rank * 38 + 102 * remaining / (100 + remaining);

    internal static string Clock(int seconds) => (seconds / 60) + ":" + (seconds % 60).ToString("00");

    public override void Tick(string scene)
    {
        if (scene != "GeneratedMap" || options.Mode.Value == 0)
        {
            if (anchor != null || schedule.Events.Count != 0) Dispose();
            return;
        }
        float now = Time.unscaledTime;
        if (now < refreshAt) return;
        refreshAt = now + .04f;
        if (!schedule.Read())
        {
            if (anchor != null || schedule.Events.Count != 0) Dispose();
            return;
        }
        if (!Root || mode != options.Mode.Value)
        {
            ReleaseView();
            Build();
        }
        PlaceHud(anchor, Widget.Timeline, Math.Max(60, Math.Min(100, options.Opacity.Value)));

        bool reset = revision != schedule.Revision;
        if (reset)
        {
            revision = schedule.Revision;
            Host.Owner.Log.LogInfo("Timeline ready. " + schedule.Events.Count + " scheduled encounters.");
        }
        float dt = schedule.Elapsed - lastTime;
        lastTime = schedule.Elapsed;
        int first = schedule.Next;
        int count = Math.Min(mode == 2 ? 1 : Slots, schedule.Events.Count - first);
        float bottom = 0;
        for (int rank = 0; rank < Slots; rank++)
        {
            int index = first + rank;
            var row = rows[index % Slots];
            bool show = rank < count;
            if (row.Visible != show)
            {
                row.Node.gameObject.SetActive(show);
                row.Visible = show;
            }
            if (!show) continue;
            StageEvent item = schedule.Events[index];
            float remaining = item.At - schedule.Elapsed;
            bool changed = reset || row.Index != index;
            if (changed || row.Curses != schedule.Curses)
            {
                row.Index = index;
                row.Curses = schedule.Curses;
                row.Name.text = item.Caption(row.Curses);
                row.Icon.texture = icons[(int)item.Kind];
                row.Accent.color = TimelineIcons.Tint[(int)item.Kind];
            }
            int seconds = (int)Math.Ceiling(remaining);
            if (row.Seconds != seconds)
            {
                row.Timer.text = Clock(seconds);
                row.Seconds = seconds;
            }
            float y = mode == 2 ? 0 : Offset(rank, remaining);
            row.Y = changed || dt < 0 ? y : row.Y + (y - row.Y) * Math.Min(1, dt * 10);
            // Distances grow downwards from the top marker. Keep a gap even
            // when the first slot is recycled while the other rows slide up.
            if (rank > 0) row.Y = Math.Max(row.Y, bottom + 38);
            row.Node.anchoredPosition = new Vector2(0, -row.Y);
            row.Group.alpha = rank == 0 ? 1 : .83f - rank * .055f;
            row.Name.color = rank == 0 ? Gold : Cream;
            row.Timer.color = remaining <= 5
                ? new Color(1f, .58f + .31f * (float)Math.Cos(remaining * Math.PI * 3), .24f, 1)
                : Cream;
            bottom = row.Y;
        }
        rail.sizeDelta = new Vector2(3, bottom + 35);
    }

    void Build()
    {
        mode = options.Mode.Value;
        Create("GigaBonkTimeline", false, true);
        anchor = Node(Root.transform, "TimelineAnchor");
        for (int i = 0; i < icons.Length; i++) icons[i] = TimelineIcons.Make(i);
        rail = Node(anchor, "EventRail");
        rail.anchoredPosition = new Vector2(Width - 18, 19);
        var line = rail.gameObject.AddComponent<Image>();
        line.raycastTarget = false;
        line.color = mode == 2 ? new Color(0,0,0,0) : new Color(.97f,.86f,.60f,.70f);
        if (mode != 2)
        {
            Block("NowShadow", Width-30,-23,27,6,Frame,anchor);
            Block("Now", Width-28,-21,23,3,Gold,anchor);
        }
        for (int i = 0; i < Slots; i++)
        {
            var node = Node(anchor, "Encounter" + i);
            var row = rows[i] = new Row { Node = node, Group = node.gameObject.AddComponent<CanvasGroup>() };
            Block("Border", 0,1,Width-2,Height-2,Frame,node);
            Block("Inside", 2,3,Width-6,Height-6,Fill,node);
            row.Accent = Block("Stripe", 2,3,3,Height-6,Gold,node);
            row.Name = Label("EncounterName","",5,0,111,Height,14,Cream,false,node);
            row.Timer = Label("Countdown","",116,0,49,Height,16,Cream,false,node);
            row.Icon = Element("Symbol",Width-29,4,24,24,false,node).AddComponent<RawImage>();
            row.Icon.raycastTarget = false;
            node.gameObject.SetActive(false);
        }
    }

    static RectTransform Node(Transform parent, string name)
    {
        var node = new GameObject(name).AddComponent<RectTransform>();
        node.SetParent(parent,false);
        node.anchorMin = node.anchorMax = node.pivot = new Vector2(0,1);
        node.sizeDelta = new Vector2(Width,Height);
        return node;
    }

    void ReleaseView()
    {
        base.Dispose();
        for (int i = 0; i < icons.Length; i++)
        {
            if (icons[i]) UnityEngine.Object.Destroy(icons[i]);
            icons[i] = null;
        }
        anchor = rail = null;
        Array.Clear(rows,0,rows.Length);
    }

    public override void Dispose()
    {
        ReleaseView();
        schedule.Clear();
        refreshAt = 0;
    }
}
