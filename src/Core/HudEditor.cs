using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GigaBonk;

// The editor owns a draft. Only Save writes preferences, even if a scene
// change destroys the canvases halfway through a drag.
internal sealed class HudEditor : Overlay
{
    const int BarWidth = 1042;
    static readonly Color Aqua = new(.37f, .88f, .82f, 1);
    static readonly Color Line = new(.58f, .8f, .88f, .56f);
    readonly HudPosition[] draft = new HudPosition[4];
    readonly Preview[] previews = new Preview[4];
    RectTransform toolbar, shade, vertical, horizontal, hint;
    TextMeshProUGUI selection, percent, snapLabel, barLabel;
    int selected;
    bool dragging, moved, bottom, snap = true;
    float grabX, grabY, width, height;
    int corner = -1;
    float pressX, pressY, fixedX, fixedY;
    readonly HudPosition[] beforeDrag = new HudPosition[4];
    public bool Closed { get; private set; }

    sealed class Preview
    {
        public RectTransform Node;
        public readonly Image[] Border = new Image[4];
        public readonly RectTransform[] Grips = new RectTransform[4];
        public readonly Image[] Faces = new Image[4];
        public float X, Y, W, H;
        // Corner bits are right (1) and bottom (2). Keep the grab area
        // constant in editor units even at the smallest widget scale.
        public int Corner(float x, float y)
        {
            int column = Math.Abs(x - X - 3) <= 6 ? 0 : Math.Abs(x - X - W + 3) <= 6 ? 1 : -1;
            int row = Math.Abs(y - Y - 3) <= 6 ? 0 : Math.Abs(y - Y - H + 3) <= 6 ? 2 : -1;
            return column < 0 || row < 0 ? -1 : row + column;
        }

        public bool Hit(float x, float y) => (x >= X && x <= X + W && y >= Y && y <= Y + H) || Corner(x, y) >= 0;
    }

    public void Open()
    {
        Array.Copy(Layout.Saved, draft, draft.Length);
        Layout.Editing = true;
        Create("GigaBonkHudEditor", true);
        shade = Block("EditorShade", 0, 0, 1, 1, new Color(.018f,.026f,.06f,.57f)).GetComponent<RectTransform>();
        for (int i = 0; i < previews.Length; i++) BuildPreview((Widget)i);
        vertical = Block("VerticalGuide", 0, 0, 1, 1, Aqua).GetComponent<RectTransform>();
        horizontal = Block("HorizontalGuide", 0, 0, 1, 1, Aqua).GetComponent<RectTransform>();
        Guides(-1, -1);
        BuildToolbar();
        Select(0);
        Refresh();
    }

    void BuildToolbar()
    {
        toolbar = Element("HudToolbar", 0, 0, BarWidth, 48).GetComponent<RectTransform>();
        Block("Toolbar", 0, 0, BarWidth, 48, Ink, toolbar);
        Block("GoldEdge", 0, 0, 4, 48, Gold, toolbar);
        Label("EditorTitle", "EDIT HUD", 4, 0, 124, 48, 18, Gold, false, toolbar);
        TextMeshProUGUI Button(string name, string caption, int x, int end, bool primary = false)
        {
            Block(name + "Face", x + 2, 4, end - x - 4, 40, primary ? Gold : Panel, toolbar);
            return Label(name, caption, x, 0, end - x, 48, 16, primary ? Ink : Cream, false, toolbar);
        }
        selection = Button("Selection", "", 128, 290);
        selection.color = Aqua;
        Button("Shrink", "-", 290, 334);
        percent = Label("HudScale", "", 334, 0, 78, 48, 16, Gold, false, toolbar);
        Button("Grow", "+", 412, 456);
        snapLabel = Button("Snap", "", 456, 574);
        Button("ResetLayout", "Reset all", 574, 680);
        barLabel = Button("MoveToolbar", "", 680, 816);
        Button("CancelLayout", "Cancel", 816, 932);
        Button("SaveLayout", "Save", 932, BarWidth, true);
        var tip = Label("EditorHint", "Drag previews to move   /   Drag corners to resize   /   Click the name to cycle",
            0, 0, BarWidth, 24, 14, Cream, false, toolbar);
        hint = tip.GetComponent<RectTransform>();
    }

    void BuildPreview(Widget widget)
    {
        var box = Layout.Box(widget, draft);
        float w = box.Width, h = box.Height;
        var node = Element("Preview" + widget, 0, 0, w, h).GetComponent<RectTransform>();
        var p = previews[(int)widget] = new Preview { Node = node };
        Block("PreviewPanel", 0, 0, w, h, new Color(.06f,.1f,.14f,.88f), node);
        if (widget == Widget.Inputs)
        {
            void Key(string key, int x, int y, int width)
            {
                Block("Cap", x + 2, y + 2, width - 4, 36, Panel, node);
                Label("Key", key, x, y, width, 38, 14, Cream, false, node);
            }
            Key("W", 42, 0, 40);
            Key("A", 0, 42, 40);
            Key("S", 42, 42, 40);
            Key("D", 84, 42, 40);
            Key("E", 126, 42, 70);
            Key("SLIDE", 0, 84, 80);
            Key("JUMP", 84, 84, 112);
        }
        else if (widget == Widget.Speed)
        {
            Label("SampleSpeed", "12.8  u/s", 100, 0, 96, 42, 15, Cream, false, node);
            if (h > 42)
                for (int i = 0; i < 30; i++)
                {
                    float bar = 12 + 8 * (float)Math.Sin(i * .46) + i % 4;
                    Block("SampleBar", 9 + i * 6, h - 7 - bar, 4, bar, Aqua, node);
                }
            if (w > 196) Label("SampleDemon", "SPEED DEMON\n94%", 202, 0, 102, h, 12, Gold, false, node);
        }
        else if (widget == Widget.Damage)
        {
            Label("SampleDamage", "12.4K DPS", 16, 0, 145, 42, 17, Gold, true, node);
            string[] names = { "Sword", "Lightning", "Fire", "Poison", "Spikes" };
            int count = (int)(h - 56) / 30;
            for (int i = 0; i < count; i++)
            {
                int y = 51 + 30 * i;
                string name = i == count - 1 ? "Other" : names[i];
                Label("SampleSource", name, 16, y, 160, 20, 14, Cream, false, node).alignment = TextAlignmentOptions.Left;
                Block("SampleShare", 16, y + 21, 175f / (1 + i), 3, i == 0 ? Gold : Aqua, node);
            }
        }
        else
        {
            int count = Layout.Compact ? 1 : 5;
            string[] events = { count == 1 ? "0:15" : "Miniboss       0:15", "Swarm          0:42", "Miniboss       1:10",
                "Swarm          2:30", "Final swarm   4:00" };
            for (int i = 0; i < count; i++)
            {
                float y = count == 1 ? 0 : 34 + i * 59;
                Block("EncounterCard", 4, y, w - 8, 32, Panel, node);
                Label("SampleEvent", events[i], count == 1 ? 96 : 0, y, count == 1 ? w - 96 : w, 32, 15, i == 0 ? Gold : Cream, false, node);
            }
        }
        p.Border[0] = Block("Top", 0, 0, w, 2, Line, node);
        p.Border[1] = Block("Bottom", 0, h - 2, w, 2, Line, node);
        p.Border[2] = Block("Left", 0, 0, 2, h, Line, node);
        p.Border[3] = Block("Right", w - 2, 0, 2, h, Line, node);
        string caption = widget + (Layout.Enabled(widget) ? "" : "  OFF");
        float tagX = widget == Widget.Inputs ? 96 : 2;
        Block("Handle", tagX, 2, 98, 19, Ink, node);
        Label("WidgetName", caption, tagX, 2, 98, 19, 12, Aqua, false, node);
        for (int i = 0; i < 4; i++)
        {
            var grip = Block("ResizeGrip" + widget + i, 0, 0, 12, 12, Ink, node).GetComponent<RectTransform>();
            grip.anchorMin = grip.anchorMax = new Vector2(i & 1, 1 - (i >> 1));
            grip.pivot = new Vector2(.5f, .5f);
            p.Grips[i] = grip;
            p.Faces[i] = Block("GripFace", 2, 2, 8, 8, Aqua, grip);
        }
    }

    void Select(int index)
    {
        selected = index;
        foreach (var preview in previews)
        {
            foreach (var border in preview.Border) border.color = preview == previews[index] ? Gold : Line;
            foreach (var face in preview.Faces) face.color = preview == previews[index] ? Gold : Aqua;
        }
        previews[index].Node.SetAsLastSibling();
        vertical.SetAsLastSibling();
        horizontal.SetAsLastSibling();
        toolbar.SetAsLastSibling();
        selection.text = ((Widget)index).ToString() + "   >";
    }

    void Refresh()
    {
        width = Screen.width / Scale;
        height = Screen.height / Scale;
        shade.sizeDelta = new Vector2(width, height);
        toolbar.anchoredPosition = new Vector2((width - BarWidth) / 2, bottom ? 60 - height : -12);
        hint.anchoredPosition = new Vector2(0, bottom ? 24 : -48);
        barLabel.text = bottom ? "Bar to top" : "Bar to bottom";
        snapLabel.text = snap ? "Snap  ON" : "Snap  OFF";
        percent.text = draft[selected].Size + "%";
        for (int i = 0; i < previews.Length; i++)
        {
            var p = previews[i];
            var box = Layout.Box((Widget)i, draft);
            float factor = draft[i].Scale;
            p.X = width * box.X + box.Left * factor;
            p.Y = height * box.Y + box.Top * factor;
            p.W = box.Width * factor;
            p.H = box.Height * factor;
            p.Node.localScale = new Vector3 { x = factor, y = factor, z = 1 };
            p.Node.anchoredPosition = new Vector2(p.X, -p.Y);
            // Inset each handle halfway into the six-unit gap between docked widgets.
            for (int c = 0; c < p.Grips.Length; c++)
            {
                var grip = p.Grips[c];
                grip.localScale = new Vector3 { x = 1 / factor, y = 1 / factor, z = 1 };
                grip.anchoredPosition = new Vector2((c & 1) == 0 ? 3 / factor : -3 / factor,
                    (c & 2) == 0 ? -3 / factor : 3 / factor);
            }
        }
    }

    public override void Tick(string scene)
    {
        Resize();
        if (width != Screen.width / Scale || height != Screen.height / Scale)
        {
            EndDrag();
            Refresh();
        }
        var mouse = Input.mousePosition;
        float x = mouse.x / Scale, y = (Screen.height - mouse.y) / Scale;
        if (dragging)
        {
            if (!Input.GetMouseButton(0)) EndDrag();
            else if (moved || Math.Abs(x - pressX) > 2 || Math.Abs(y - pressY) > 2)
            {
                moved = true;
                if (corner >= 0) ScaleFromCorner(x - pressX, y - pressY);
                else Move(x - grabX, y - grabY);
            }
            return;
        }
        if (!Input.GetMouseButtonDown(0)) return;
        float bx = x - (width - BarWidth) / 2, by = y - (bottom ? height - 60 : 12);
        if (bx >= 0 && bx < BarWidth && by >= 0 && by < 48)
        {
            if (bx < 128) return;
            if (bx < 290) Select((selected + 1) % previews.Length);
            else if (bx < 456)
            {
                int delta = bx < 334 ? -10 : bx >= 412 ? 10 : 0;
                draft[selected].Size = HudLayout.Limit((Widget)selected, draft[selected].Size + delta);
            }
            else if (bx < 574) snap = !snap;
            else if (bx < 680)
            {
                for (int i = 0; i < draft.Length; i++)
                    draft[i] = new HudPosition { X = -1, Y = -1, Size = 100 };
            }
            else if (bx < 816) bottom = !bottom;
            else
            {
                if (bx >= 932) Layout.Save(draft);
                Closed = true;
                return;
            }
            Refresh();
            return;
        }

        int hit = selected;
        if (!previews[hit].Hit(x, y))
        {
            hit = previews.Length - 1;
            while (hit >= 0 && !previews[hit].Hit(x, y)) hit--;
            if (hit < 0) return;
        }
        Select(hit);
        var target = previews[hit];
        pressX = x;
        pressY = y;
        grabX = x - target.X;
        grabY = y - target.Y;
        corner = target.Corner(x, y);
        if (corner >= 0)
        {
            Array.Copy(draft, beforeDrag, draft.Length);
            fixedX = target.X + ((corner & 1) == 0 ? target.W : 0);
            fixedY = target.Y + ((corner & 2) == 0 ? target.H : 0);
            target.Faces[corner].color = Cream;
        }
        moved = false;
        dragging = true;
        Refresh();
    }

    void EndDrag()
    {
        if (corner >= 0) previews[selected].Faces[corner].color = Gold;
        corner = -1;
        dragging = false;
        Guides(-1, -1);
    }

    void ScaleFromCorner(float dx, float dy)
    {
        var widget = (Widget)selected;
        var box = Layout.Box(widget, beforeDrag);
        float w = box.Width, h = box.Height;
        bool left = (corner & 1) == 0, top = (corner & 2) == 0;
        // Project pointer travel onto the diagonal, always from the initial
        // press so rounding to whole percentages cannot accumulate drift.
        float delta = ((left ? -dx : dx) * w + (top ? -dy : dy) * h) / (w * w + h * h);
        float room = Math.Min((left ? fixedX : width - fixedX) / w, (top ? fixedY : height - fixedY) / h);
        int limit = (int)Math.Floor(room * 100 + .001f);
        int original = beforeDrag[selected].Size;
        int size = HudLayout.Limit(widget, Math.Min(limit, original + (int)Math.Round(delta * 100)));
        if (size == draft[selected].Size) return;
        Array.Copy(beforeDrag, draft, draft.Length);
        if (size != original)
        {
            draft[selected].Size = size;
            w *= draft[selected].Scale;
            h *= draft[selected].Scale;
            draft[selected].Undock(left ? fixedX - w : fixedX, top ? fixedY - h : fixedY, width - w, height - h);
            // Undocking one member of the keyboard/speed pair can drop the
            // other into its space. Keep that neighbor where it started.
            if (widget == Widget.Inputs || widget == Widget.Speed)
            {
                var other = widget == Widget.Inputs ? Widget.Speed : Widget.Inputs;
                var old = Layout.Box(other, beforeDrag);
                if (old.Top != Layout.Box(other, draft).Top)
                {
                    float scale = beforeDrag[(int)other].Scale;
                    draft[(int)other].Undock(old.X * width + old.Left * scale, old.Y * height + old.Top * scale,
                        width - old.Width * scale, height - old.Height * scale);
                }
            }
        }
        Refresh();
    }

    void Move(float x, float y)
    {
        var p = previews[selected];
        float gx = -1, gy = -1;
        if (snap)
        {
            x = Align(x, p.W, width, true, out gx);
            y = Align(y, p.H, height, false, out gy);
        }
        draft[selected].Undock(x, y, width - p.W, height - p.H);
        Guides(gx, gy);
        Refresh();
    }

    float Align(float start, float size, float extent, bool across, out float guide)
    {
        float delta = 8, line = -1;
        void Try(float edge, float target)
        {
            float distance = target - edge;
            if (Math.Abs(distance) >= Math.Abs(delta) || start + distance < 0 || start + size + distance > extent) return;
            delta = distance;
            line = target;
        }
        Try(start, 16);
        Try(start + size, extent - 16);
        Try(start + size / 2, extent / 2);
        // Prefer the screen center over a slightly offset neighboring widget.
        if (line >= 0) { guide = line; return start + delta; }
        for (int i = 0; i < previews.Length; i++)
        {
            if (i == selected) continue;
            var other = previews[i];
            float near = across ? other.X : other.Y, length = across ? other.W : other.H;
            Try(start, near);
            Try(start + size, near + length);
            Try(start + size / 2, near + length / 2);
            Try(start, near + length + 6);
            Try(start + size, near - 6);
        }
        guide = line;
        return line < 0 ? start : start + delta;
    }

    void Guides(float x, float y)
    {
        vertical.gameObject.SetActive(x >= 0);
        horizontal.gameObject.SetActive(y >= 0);
        if (x >= 0)
        {
            vertical.anchoredPosition = new Vector2(x, 0);
            vertical.sizeDelta = new Vector2(1, height);
        }
        if (y >= 0)
        {
            horizontal.anchoredPosition = new Vector2(0, -y);
            horizontal.sizeDelta = new Vector2(width, 1);
        }
    }

    public override void Dispose()
    {
        Layout.Editing = false;
        base.Dispose();
    }
}
