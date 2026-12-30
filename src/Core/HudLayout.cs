using System;
using BepInEx.Configuration;

namespace GigaBonk;

internal enum Widget { Timeline, Damage, Inputs, Speed }

// Fractions of the available travel, so both edges stay reachable at every
// aspect ratio. Negative coordinates select the original automatic docking.
internal struct HudPosition
{
    public float X, Y;
    public int Size;
    public bool Custom => X >= 0 && Y >= 0;
    public float Scale => Size / 100f;
    public void Undock(float x, float y, float freeWidth, float freeHeight)
    {
        X = Math.Max(0, Math.Min(1, x / Math.Max(1, freeWidth)));
        Y = Math.Max(0, Math.Min(1, y / Math.Max(1, freeHeight)));
    }
}

// Anchor fractions and offsets use a top-left origin. Offsets and dimensions
// are in widget units, before applying its own scale.
internal readonly struct HudBox
{
    public readonly float X, Y, Left, Top, Width, Height;
    public HudBox(float x, float y, float left, float top, float width, float height)
    {
        X = x; Y = y; Left = left; Top = top; Width = width; Height = height;
    }
}

internal sealed class HudLayout
{
    readonly TimelineOptions timeline;
    readonly DamageOptions damage;
    readonly InputOptions inputs;
    readonly SpeedOptions speed;
    readonly ConfigEntry<int>[] sizes;
    readonly ConfigEntry<float>[] x = new ConfigEntry<float>[4], y = new ConfigEntry<float>[4];
    public readonly HudPosition[] Saved = new HudPosition[4];
    public bool Editing;
    public bool Demon;

    public HudLayout(Plugin plugin)
    {
        timeline = new TimelineOptions(plugin);
        damage = new DamageOptions(plugin);
        inputs = new InputOptions(plugin);
        speed = new SpeedOptions(plugin);
        sizes = new[] { timeline.Size, damage.Size, inputs.Size, speed.Size };
        for (int i = 0; i < Saved.Length; i++)
        {
            var slot = (Widget)i;
            x[i] = plugin.Config.Bind("Layout", slot + "X", -1f, "Horizontal position from 0 to 1, -1 for preset.");
            y[i] = plugin.Config.Bind("Layout", slot + "Y", -1f, "Vertical position from 0 to 1, -1 for preset.");
            void Read(object sender, EventArgs args)
            {
                int index = (int)slot;
                float a = x[index].Value, b = y[index].Value;
                bool valid = a >= 0 && a <= 1 && b >= 0 && b <= 1;
                Saved[index] = new HudPosition { X = valid ? a : -1, Y = valid ? b : -1,
                    Size = Limit(slot, sizes[index].Value) };
            }
            x[i].SettingChanged += Read;
            y[i].SettingChanged += Read;
            sizes[i].SettingChanged += Read;
            Read(null, null);
        }
    }

    public static int Limit(Widget widget, int size) =>
        widget == Widget.Inputs || widget == Widget.Speed
            ? Math.Max(60, Math.Min(140, size)) : Math.Max(80, Math.Min(120, size));

    public void CycleSize(Widget widget)
    {
        int index = (int)widget;
        int size = Saved[index].Size;
        int next = Limit(widget, size + 20);
        sizes[index].Value = next > size ? next : Limit(widget, 0);
    }

    public bool Custom(Widget widget) => Saved[(int)widget].Custom;

    public void UsePreset(Widget widget)
    {
        x[(int)widget].Value = y[(int)widget].Value = -1;
    }

    public void Save(HudPosition[] draft)
    {
        for (int i = 0; i < Saved.Length; i++)
        {
            if (x[i].Value != draft[i].X) x[i].Value = draft[i].X;
            if (y[i].Value != draft[i].Y) y[i].Value = draft[i].Y;
            if (sizes[i].Value != draft[i].Size) sizes[i].Value = draft[i].Size;
        }
    }

    public bool Enabled(Widget widget) => widget switch
    {
        Widget.Inputs => inputs.Enabled.Value,
        Widget.Speed => speed.Mode.Value != 0,
        Widget.Timeline => timeline.Mode.Value != 0,
        _ => damage.Mode.Value != 0
    };

    public bool Compact => timeline.Mode.Value == 2;

    public HudBox Box(Widget widget, HudPosition[] positions, float damageHeight = 0)
    {
        HudPosition pos = positions[(int)widget];
        HudBox Place(float w, float h, float ax, float ay, float dx, float dy) =>
            pos.Custom ? new HudBox(pos.X, pos.Y, -pos.X * w, -pos.Y * h, w, h)
                : new HudBox(ax, ay, dx, dy, w, h);

        if (widget == Widget.Timeline)
            return Place(202, Compact ? 32 : 312, timeline.Left.Value ? 0 : 1, .5f,
                timeline.Left.Value ? 16 : -218, Compact ? -16 : -153);
        if (widget == Widget.Damage)
        {
            float h = damageHeight > 0 ? damageHeight : 56 + 30 * (LimitRows() + 1);
            return Place(276, h, timeline.Left.Value ? 1 : 0, .5f, timeline.Left.Value ? -292 : 16, -h / 2);
        }

        var keys = positions[(int)Widget.Inputs];
        var meter = positions[(int)Widget.Speed];
        int corner = inputs.Corner.Value;
        bool right = corner == 1 || corner == 2, top = corner == 2 || corner == 3;
        bool dock = speed.Position.Value == 0 && !keys.Custom && !meter.Custom &&
            inputs.Enabled.Value && speed.Mode.Value != 0;
        float height = speed.Graph.Value ? 72 : 42;
        if (widget == Widget.Inputs)
        {
            float lift = dock && !top ? (height + 6) * meter.Scale / keys.Scale : 0;
            return Place(196, 124, right ? 1 : 0, top ? 0 : 1, right ? -218 : 22, top ? 22 : -146 - lift);
        }
        float width = Demon ? 304 : 196;
        if (speed.Position.Value != 0)
            return Place(width, height, .5f, speed.Position.Value == 2 ? 0 : 1, -width / 2,
                speed.Position.Value == 2 ? 22 : -height - 22);
        float ratio = dock ? keys.Scale / meter.Scale : 1;
        return Place(width, height, right ? 1 : 0, top ? 0 : 1,
            right ? -width - 22 * ratio : 22 * ratio, top ? (dock ? 146 * ratio + 6 : 22) : -height - 22 * ratio);
    }

    int LimitRows() => Math.Max(3, Math.Min(5, damage.Rows.Value));
}
