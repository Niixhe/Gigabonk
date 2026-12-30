using BepInEx.Configuration;
using Assets.Scripts.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GigaBonk;

internal sealed class MenuBar : Overlay
{
    enum Tab { About, Settings, Timeline, Chests, Inputs, Speed, Damage }
    static readonly int[] TabEdges = { 118, 198, 294, 394, 484, 570, 654, 748 };
    readonly ConfigEntry<bool> badge, shine;
    readonly ConfigEntry<int> key, pickerStats;
    readonly TimelineOptions timeline;
    readonly ChestOptions chests;
    readonly InputOptions inputs;
    readonly SpeedOptions speed;
    readonly DamageOptions damage;
    readonly RunRules rules;
    HudEditor editor;
    const int Width = 1086;
    bool Extended => selected == Tab.Chests || selected == Tab.Inputs || selected == Tab.Speed || selected == Tab.Damage;
    bool lastAllowed, lastCasual;
    bool open, previousVisible, refreshNextFrame;
    internal static bool IsOpen { get; private set; }
    CursorLockMode previousLock;
    string currentScene;
    Tab selected;
    readonly Image[] tabs = new Image[TabEdges.Length - 1];
    readonly TextMeshProUGUI[] lines = new TextMeshProUGUI[5];
    TextMeshProUGUI about, hint, mode;
    Image extra, edge, chestEdge;

    public MenuBar(Plugin plugin)
    {
        badge = plugin.Config.Bind("Menu", "ShowBadge", true, "Show GigaBonk on the main menu.");
        shine = plugin.Config.Bind("Menu", "Shimmer", true, "Animate the yellow lettering.");
        key = plugin.Config.Bind("Menu", "FunctionKey", 3, "Function key to open GigaBonk (1-12).");
        if (key.Value < 1 || key.Value > 12) key.Value = 3;
        pickerStats = PickerStats.Preference(plugin);
        timeline = new TimelineOptions(plugin);
        chests = new ChestOptions(plugin);
        inputs = new InputOptions(plugin);
        speed = new SpeedOptions(plugin);
        damage = new DamageOptions(plugin);
        rules = plugin.Rules;
    }

    public override void Tick(string scene)
    {
        if (refreshNextFrame)
        {
            refreshNextFrame = false;
            if (scene == currentScene) RestoreGameCursor();
        }
        if (open && (currentScene != scene || !Root)) Dispose();
        if (Input.GetKeyDown((KeyCode)((int)KeyCode.F1 + key.Value - 1)))
        {
            if (open) { Close(); return; }
            currentScene = scene;
            previousLock = Cursor.lockState;
            previousVisible = Cursor.visible;
            IsOpen = open = true;
            Build();
        }
        if (!open) return;
        if (Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (editor != null)
        {
            editor.Tick(scene);
            if (editor.Closed) Close();
            return;
        }
        Resize();
        if (lastAllowed != rules.ScoresAllowed || lastCasual != rules.Casual) Refresh();
        if (!Input.GetMouseButtonDown(0)) return;
        var pos = Input.mousePosition;
        float x = pos.x / Scale, y = (Screen.height - pos.y) / Scale;
        if (y < 0 || x < 0 || x >= Width || y >= (Extended ? 288 : 240)) return;
        int line = (int)(y / 48) - 1;
        if (line < 0)
        {
            if (x >= Width - 72) { Close(); return; }
            if (x >= Width - 230) rules.Toggle();
            else if (x >= TabEdges[TabEdges.Length - 1])
            {
                editor = new HudEditor();
                editor.Open();
                Root.SetActive(false);
                return;
            }
            else
            {
                int index = 0;
                while (x >= TabEdges[index + 1]) index++;
                selected = (Tab)index;
            }
        }
        else if (selected == Tab.Settings)
        {
            if (line == 0) badge.Value = !badge.Value;
            if (line == 1) shine.Value = !shine.Value;
            if (line == 2) key.Value = key.Value % 12 + 1;
            if (line == 3) pickerStats.Value = (pickerStats.Value + 1) % 3;
        }
        else if (selected == Tab.Timeline)
        {
            if (line == 0) timeline.Mode.Value = (timeline.Mode.Value + 1) % 3;
            if (line == 1)
            {
                if (Layout.Custom(Widget.Timeline)) Layout.UsePreset(Widget.Timeline);
                else timeline.Left.Value = !timeline.Left.Value;
            }
            if (line == 2) Layout.CycleSize(Widget.Timeline);
            if (line == 3) timeline.Opacity.Value = timeline.Opacity.Value <= 60 ? 100 : timeline.Opacity.Value - 20;
        }
        else if (selected == Tab.Damage)
        {
            if (line == 0) damage.Mode.Value = (damage.Mode.Value + 1) % 3;
            if (line == 1) damage.Results.Value = !damage.Results.Value;
            if (line == 2) Layout.CycleSize(Widget.Damage);
            if (line == 3) damage.Opacity.Value = damage.Opacity.Value <= 60 ? 100 : damage.Opacity.Value - 20;
            if (line == 4) damage.Rows.Value = damage.Rows.Value >= 5 ? 3 : damage.Rows.Value + 1;
        }
        else if (selected == Tab.Speed)
        {
            if (line == 0) speed.Mode.Value = (speed.Mode.Value + 1) % 3;
            if (line == 1) speed.Graph.Value = !speed.Graph.Value;
            if (line == 2)
            {
                if (Layout.Custom(Widget.Speed)) Layout.UsePreset(Widget.Speed);
                else speed.Position.Value = (speed.Position.Value + 1) % 3;
            }
            if (line == 3) Layout.CycleSize(Widget.Speed);
            if (line == 4) speed.Opacity.Value = speed.Opacity.Value <= 40 ? 100 : speed.Opacity.Value - 20;
        }
        else if (selected == Tab.Inputs)
        {
            if (line == 0) inputs.Enabled.Value = !inputs.Enabled.Value;
            if (line == 1)
            {
                if (Layout.Custom(Widget.Inputs)) Layout.UsePreset(Widget.Inputs);
                else inputs.Corner.Value = (inputs.Corner.Value + 1) % 4;
            }
            if (line == 2) Layout.CycleSize(Widget.Inputs);
            if (line == 3) inputs.Opacity.Value = inputs.Opacity.Value <= 40 ? 100 : inputs.Opacity.Value - 20;
            if (line == 4) inputs.Mouse.Value = !inputs.Mouse.Value;
        }
        else if (selected == Tab.Chests)
        {
            if (line == 0) chests.Mode.Value = ((int)chests.Current + 1) % 4;
            if (line == 1) chests.Speed.Value = chests.Multiplier == 5 ? 2 : chests.Multiplier + 1;
            if (line == 2) chests.KeepLegendary.Value = !chests.KeepLegendary.Value;
            if (line == 3) chests.AutoOpen.Value = !chests.AutoOpen.Value;
            if (line == 4) chests.Guard.Value = !chests.Guard.Value;
        }
        Refresh();
    }

    void Build()
    {
        Create("GigaBonkMenu", true);
        Block("Bar", 0, 0, Width, 48, Ink);
        Label("Brand", "<b>GigaBonk</b>", 0, 0, TabEdges[0], 48, 21, Gold);
        for (int i = 0; i < tabs.Length; i++)
        {
            string title = ((Tab)i).ToString();
            int x = TabEdges[i], width = TabEdges[i + 1] - x;
            tabs[i] = Block(title + "Tab", x, 0, width, 48, Ink);
            Label(title, title, x, 0, width, 48, 17, Cream);
        }
        Block("EditFace", 750, 4, 104, 40, Gold);
        Label("EditHud", "Edit HUD", 748, 0, 108, 48, 17, Ink);
        Block("ModeSwitch", Width - 230, 0, 158, 48, Panel);
        mode = Label("Mode", "", Width - 230, 0, 158, 48, 16, Gold);
        Label("Close", "Close", Width - 72, 0, 72, 48, 16, Gold);
        Block("Body", 0, 48, Width, 192, Panel);
        edge = Block("Edge", 0, 240, Width, 3, Gold);
        extra = Block("ChestDetails", 0, 240, Width, 96, Panel);
        chestEdge = Block("ChestEdge", 0, 336, Width, 3, Gold);
        hint = Label("ChestHint", "", 8, 288, Width - 16, 48, 15, Gold);
        about = Label("Version", "", 8, 48, Width - 16, 192, 19, Cream);
        for (int i = 0; i < lines.Length; i++)
            lines[i] = Label("Option" + i, "", 0, 48 * (i + 1), Width, 48, 18, Cream);
        Refresh();
    }

    void Refresh()
    {
        for (int i = 0; i < tabs.Length; i++) tabs[i].color = (int)selected == i ? Panel : Ink;
        about.gameObject.SetActive(selected == Tab.About);
        lastAllowed = rules.ScoresAllowed;
        lastCasual = rules.Casual;
        mode.text = !rules.Ready ? "Safe mode\n<size=12>Guard unavailable</size>" :
            (lastCasual ? "Casual  >" : "Competitive  >") + "\n<size=12>" +
            (lastAllowed ? "Game score rules" : lastCasual ? "Scores blocked" : "Fresh run required") + "</size>";
        about.text = "<b>GigaBonk  v" + Release.Version + "</b>\n\n" +
            (!rules.Ready ? "Score protection unavailable. Casual features disabled." :
            lastCasual ? "Casual blocks leaderboard submissions.\nSwitch to Competitive before starting a new run." :
            "Competitive disables chest changes and keeps the HUD.\n" +
            (lastAllowed ? "MegaBonk decides whether to accept this score." :
            "Start a fresh Competitive run to use the game's score rules.")) +
            "\n<size=15>Click the mode in the top bar to switch.</size>";
        bool chestTab = selected == Tab.Chests;
        edge.gameObject.SetActive(!Extended);
        extra.gameObject.SetActive(Extended);
        chestEdge.gameObject.SetActive(Extended);
        hint.gameObject.SetActive(Extended);
        for (int i = 0; i < lines.Length; i++)
            lines[i].gameObject.SetActive(selected != Tab.About && (i < 4 || Extended));
        if (chestTab)
        {
            lines[0].text = "Mode     <color=#FFD21A>" + chests.Current + "</color>    >";
            lines[1].text = "Fast speed     " + chests.Multiplier + "x    >";
            lines[2].text = "Keep legendary reveal     " + (chests.KeepLegendary.Value ? "ON" : "OFF");
            lines[3].text = "Auto-open and pay     " + (chests.AutoOpen.Value ? "ON" : "OFF");
            lines[4].text = "Banish protection     " + (chests.Guard.Value ? "ON" : "OFF");
            if (!rules.Casual)
                foreach (var line in lines)
                    line.text = "<color=#EFBC76>[INACTIVE]</color>   " + line.text;
            hint.text = !rules.Ready ? "Score protection unavailable. Chest changes disabled."
                : !rules.Casual ? "Competitive ignores these settings. Changes are saved for Casual."
                : !ChestModule.Available ? "Chest controls unavailable. Check the BepInEx log."
                : ChestModule.NativeSkip ? "Turn off Skip Chest Animation in MegaBonk to use these controls."
                : chests.Current switch
                {
                    ChestMode.Fast => "Faster opening, spin and music. You still choose the item.",
                    ChestMode.Instant => "Skip the spin and keep your item choices.",
                    ChestMode.Smart => "Skip the spin. Auto-take only with zero banishes left.",
                    _ => "Vanilla leaves all chest behavior to MegaBonk."
                };
        }
        if (selected == Tab.Speed)
        {
            string display = speed.Mode.Value switch { 0 => "Off", 2 => "Full 3D", _ => "Horizontal" };
            string position = Layout.Custom(Widget.Speed) ? "Custom" : speed.Position.Value switch { 1 => "Bottom center", 2 => "Top center", _ => "Below inputs" };
            lines[0].text = "Speedometer     <color=#FFD21A>" + display + "</color>    >";
            lines[1].text = "Momentum graph     " + (speed.Graph.Value ? "ON" : "OFF");
            lines[2].text = "Position     " + position + "    >";
            lines[3].text = "Scale     " + speed.Size.Value + "%    >";
            lines[4].text = "Opacity     " + speed.Opacity.Value + "%    >";
            hint.text = "Game units per second. Horizontal ignores jumps and falls. Peak covers the last 4 seconds.";
        }
        if (selected == Tab.Inputs)
        {
            string corner = Layout.Custom(Widget.Inputs) ? "Custom" : inputs.Corner.Value switch { 1 => "Bottom right", 2 => "Top right", 3 => "Top left", _ => "Bottom left" };
            lines[0].text = "Keyboard display     " + (inputs.Enabled.Value ? "ON" : "OFF");
            lines[1].text = "Position     " + corner + "    >";
            lines[2].text = "Scale     " + inputs.Size.Value + "%    >";
            lines[3].text = "Opacity     " + inputs.Opacity.Value + "%    >";
            lines[4].text = "Mouse buttons     " + (inputs.Mouse.Value ? "ON" : "OFF");
            hint.text = "Shows primary keyboard bindings in both modes.";
        }
        if (selected == Tab.Damage)
        {
            string view = damage.Mode.Value switch { 0 => "Off", 2 => "Run total", _ => "Live DPS (5 seconds)" };
            lines[0].text = "Damage meter     <color=#FFD21A>" + view + "</color>    >";
            lines[1].text = "Run recap     " + (damage.Results.Value ? "ON" : "OFF");
            lines[2].text = "Scale     " + damage.Size.Value + "%    >";
            lines[3].text = "Opacity     " + damage.Opacity.Value + "%    >";
            lines[4].text = "Sources shown during play     " + damage.Rows.Value + "    >";
            hint.text = "Peak is your best 5-second DPS. Press Tab on results to see more sources.";
        }
        if (selected == Tab.Settings)
        {
            lines[0].text = "Main menu badge     " + (badge.Value ? "ON" : "OFF");
            lines[1].text = "Yellow shimmer     " + (shine.Value ? "ON" : "OFF");
            lines[2].text = "Menu key     F" + key.Value + "    >";
            string stats = pickerStats.Value switch { 0 => "Off", 2 => "Follow cursor", _ => "Bottom center" };
            lines[3].text = "Character picker stats     <color=#FFD21A>" + stats + "</color>    >";
        }
        if (selected == Tab.Timeline)
        {
            string mode = timeline.Mode.Value switch { 0 => "Off", 2 => "Next only", _ => "Full" };
            lines[0].text = "Events     <color=#FFD21A>" + mode + "</color>    >";
            lines[1].text = "Side     " + (Layout.Custom(Widget.Timeline) ? "Custom" : timeline.Left.Value ? "Left" : "Right") + "    >";
            lines[2].text = "Scale     " + timeline.Size.Value + "%    >";
            lines[3].text = "Opacity     " + timeline.Opacity.Value + "%    >";
        }
    }

    void Close()
    {
        Dispose();
        if (currentScene != "GeneratedMap" && currentScene != "FinalBossMap") return;
        // The game can process the same click or Escape later in this frame.
        // Recheck once after its window stack has settled.
        refreshNextFrame = true;
        RestoreGameCursor();
    }

    static void RestoreGameCursor()
    {
        WindowManager.RefreshCursor();
        var game = GameManager.Instance;
        if (!game || !game.isPlaying || game.cutscene || game.isGameOver ||
            MyTime.paused || WindowManager.HasOpenWindow()) return;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public override void Dispose()
    {
        editor?.Dispose();
        editor = null;
        if (open)
        {
            Cursor.lockState = previousLock;
            Cursor.visible = previousVisible;
        }
        IsOpen = open = false;
        base.Dispose();
    }
}
