using System;
using BepInEx.Configuration;
using Rewired;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Bindings = Il2CppSystem.Collections.Generic.List<Rewired.ActionElementMap>;

namespace GigaBonk;

internal sealed class InputOptions
{
    public readonly ConfigEntry<bool> Enabled, Mouse;
    public readonly ConfigEntry<int> Corner, Size, Opacity;
    public InputOptions(Plugin owner)
    {
        Enabled = owner.Config.Bind("Inputs", "Enabled", true, "Show movement and interaction keys during a run.");
        Mouse = owner.Config.Bind("Inputs", "Mouse", false, "Show left and right mouse buttons.");
        Corner = owner.Config.Bind("Inputs", "Corner", 0, "0 bottom left, 1 bottom right, 2 top right, 3 top left.");
        Size = owner.Config.Bind("Inputs", "Scale", 100, "Key display size in percent.");
        Opacity = owner.Config.Bind("Inputs", "Opacity", 100, "Key display opacity in percent.");
    }
}

internal sealed class InputDisplay : Overlay
{
    internal const int Width = 196, Height = 124;
    readonly InputOptions options;
    readonly Cap[] caps = new Cap[9];
    RectTransform anchor;
    Bindings bindings;
    float refreshAt, lastTime;
    bool warned, mouseVisible;

    sealed class Cap
    {
        public RectTransform Top;
        public Image Face;
        public TextMeshProUGUI Label, Action;
        public KeyCode Key;
        public float Depression;
        public bool Down;

        public void Draw(bool down, float step)
        {
            if (down != Down)
            {
                Down = down;
                Face.color = down ? Gold : Panel;
                Label.color = down ? Ink : Cream;
                if (Action) Action.color = down ? Ink : Gold;
            }
            float target = down ? 3 : 0;
            if (Depression == target) return;
            Depression = down ? Math.Min(target, Depression + step) : Math.Max(target, Depression - step);
            Top.anchoredPosition = new Vector2(0, -Depression);
        }
    }

    public InputDisplay(Plugin owner)
    {
        options = new InputOptions(owner);
    }

    public override void Tick(string scene)
    {
        var game = GameManager.Instance;
        if (!options.Enabled.Value || (scene != "GeneratedMap" && scene != "FinalBossMap") ||
            !game || game.isGameOver)
        {
            if (anchor != null) Dispose();
            return;
        }
        var ui = game.uiManager;
        if (!game.isPlaying || game.cutscene || (ui && ui.hud && !ui.hud.activeInHierarchy))
        {
            if (Root) Root.SetActive(false);
            return;
        }
        if (!Root) Build();
        if (!Root.activeInHierarchy) Root.SetActive(true);
        PlaceHud(anchor, Widget.Inputs, Math.Max(40, Math.Min(100, options.Opacity.Value)));
        if (mouseVisible != options.Mouse.Value)
        {
            mouseVisible = options.Mouse.Value;
            for (int i = 7; i < 9; i++) caps[i].Top.gameObject.SetActive(mouseVisible);
        }
        float now = Time.unscaledTime;
        if (now >= refreshAt) { ReadBindings(); refreshAt = now + 1; }
        float step = Math.Max(0, now - lastTime) * 60;
        lastTime = now;
        bool show = !MenuBar.IsOpen && !WindowManager.HasOpenWindow() && !Assets.Scripts.Utility.MyTime.paused;
        for (int i = 0; i < caps.Length; i++)
        {
            var cap = caps[i];
            cap.Draw(show && (i < 7 ? cap.Key != KeyCode.None && Input.GetKey(cap.Key) :
                mouseVisible && Input.GetMouseButton(i - 7)), step);
        }
    }

    void Build()
    {
        Create("GigaBonkInputs", false, true);
        anchor = Node(Root.transform, "InputAnchor", 0, 0, Width, Height);
        Add(0, 42, 0, 38, KeyCode.W);
        Add(1, 0, 42, 38, KeyCode.A);
        Add(2, 42, 42, 38, KeyCode.S);
        Add(3, 84, 42, 38, KeyCode.D);
        Add(4, 126, 42, 70, KeyCode.E, "INTERACT");
        Add(5, 0, 84, 80, KeyCode.LeftControl, "SLIDE");
        Add(6, 84, 84, 112, KeyCode.Space, "JUMP");
        Add(7, 126, 0, 33, KeyCode.Mouse0);
        Add(8, 163, 0, 33, KeyCode.Mouse1);
        mouseVisible = true;
        refreshAt = 0;
        lastTime = Time.unscaledTime - .05f;
    }

    static RectTransform Node(Transform parent, string name, int x, int y, int width, int height)
    {
        var rect = new GameObject(name).AddComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    void Add(int i, int x, int y, int width, KeyCode key, string action = null)
    {
        var holder = Node(anchor, "KeySlot" + i, x, y, width, 40);
        if (i < 7) Block("KeyBase", 1, 4, width - 2, 36, Ink, holder);
        var top = Node(holder, "KeyTop" + i, 0, 0, width, 37);
        var cap = caps[i] = new Cap { Top = top, Key = key };
        Block("KeyRim", 0, 0, width, 37, Ink, top);
        cap.Face = Block("KeyFace", 2, 2, width - 4, 33, Panel, top);
        Block("KeyLight", 3, 2, width - 6, 2, new Color(1,1,1,.24f), top);
        cap.Label = Label("KeyLabel" + i, "", 1, 2, width-2, action == null ? 33 : 20, 17, Cream, false, top);
        if (action != null) cap.Action = Label("KeyAction", action, 0, 20, width, 14, 10, Gold, false, top);
        SetKey(i, key);
    }

    void SetKey(int i, KeyCode key)
    {
        var cap = caps[i];
        if (cap.Key == key && !string.IsNullOrEmpty(cap.Label.text)) return;
        cap.Key = key;
        string name = key switch
        {
            KeyCode.LeftControl or KeyCode.RightControl => "CTRL",
            KeyCode.LeftShift or KeyCode.RightShift => "SHIFT",
            KeyCode.LeftAlt or KeyCode.RightAlt => "ALT",
            KeyCode.Mouse0 => "M1", KeyCode.Mouse1 => "M2",
            KeyCode.None => "-",
            _ => key.ToString().Replace("Arrow","").Replace("Alpha","").Replace("Mouse","M").ToUpperInvariant()
        };
        cap.Label.fontSize = Math.Min(17, (i < 4 ? 44f : 85f) / Math.Max(1, name.Length));
        cap.Label.text = name;
    }

    void ReadBindings()
    {
        try
        {
            var maps = MyInputManager.GetPlayer()?.controllers?.maps;
            if (maps == null) return;
            bindings ??= new Bindings();
            void Read(string action, int positive, int negative = -1)
            {
                if (string.IsNullOrEmpty(action)) return;
                bindings.Clear();
                maps.GetElementMapsWithAction(ControllerType.Keyboard, action, true, bindings);
                KeyCode plus = KeyCode.None, minus = KeyCode.None;
                for (int j = 0; j < bindings.Count; j++)
                {
                    var entry = bindings[j];
                    if (negative >= 0 && entry.axisContribution == Pole.Negative)
                    {
                        if (minus == KeyCode.None) minus = entry.keyCode;
                    }
                    else if (plus == KeyCode.None) plus = entry.keyCode;
                }
                SetKey(positive, plus);
                if (negative >= 0) SetKey(negative, minus);
            }
            Read(MyInputManager.MoveVertical, 0, 2);
            Read(MyInputManager.MoveHorizontal, 3, 1);
            Read(MyInputManager.Interact, 4);
            Read(MyInputManager.Slide, 5);
            Read(MyInputManager.Jump, 6);
        }
        catch (Exception ex)
        {
            if (!warned) Host.Owner.Log.LogInfo("Keeping last keyboard layout. " + ex.Message);
            warned = true;
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        anchor = null;
        bindings = null;
    }
}
