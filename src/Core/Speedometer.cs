using System;
using System.Globalization;
using Assets.Scripts.Utility;
using Assets.Scripts.Inventory__Items__Pickups.AbilitiesPassive.Implementations;
using BepInEx.Configuration;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GigaBonk;

internal sealed class SpeedOptions
{
    public readonly ConfigEntry<int> Mode, Position, Size, Opacity;
    public readonly ConfigEntry<bool> Graph;

    public SpeedOptions(Plugin owner)
    {
        Mode = owner.Config.Bind("Speed", "Mode", 1, "0 off, 1 horizontal speed, 2 full 3D speed.");
        Graph = owner.Config.Bind("Speed", "Graph", true, "Show the last four seconds of movement.");
        Position = owner.Config.Bind("Speed", "Position", 0, "0 below inputs, 1 bottom center, 2 top center.");
        Size = owner.Config.Bind("Speed", "Scale", 100, "Speedometer size in percent.");
        Opacity = owner.Config.Bind("Speed", "Opacity", 100, "Speedometer opacity in percent.");
    }
}

// One column per 1/15 second of game time. Retain the fastest frame in each
// column so a short slide boost is visible even between display refreshes.
internal sealed class SpeedHistory
{
    public const int Count = 60;
    readonly float[] samples = new float[Count];
    int last = -1;
    public float Peak { get; private set; }
    public float this[int index] => samples[index];

    public void Clear()
    {
        Array.Clear(samples, 0, Count);
        last = -1;
        Peak = 0;
    }

    public void Record(float seconds, float speed)
    {
        int bucket = (int)(seconds * 15);
        int shift = bucket - last;
        if (shift < 0 || shift >= Count) Clear();
        else if (shift > 0)
        {
            Array.Copy(samples, shift, samples, 0, Count - shift);
            Array.Clear(samples, Count - shift, shift);
            Peak = 0;
            for (int i = 0; i < Count - shift; i++) Peak = Math.Max(Peak, samples[i]);
        }
        last = bucket;
        samples[Count - 1] = Math.Max(samples[Count - 1], speed);
        Peak = Math.Max(Peak, speed);
    }
}

internal sealed class Speedometer : Overlay
{
    const int Width = InputDisplay.Width;
    readonly SpeedOptions options;
    readonly SpeedHistory history = new();
    readonly RectTransform[] bars = new RectTransform[SpeedHistory.Count];
    readonly int[] heights = new int[SpeedHistory.Count];
    const int DemonWidth = 102;
    RectTransform anchor, demonPanel, demonDigits;
    TextMeshProUGUI demonLabel;
    int demonPercent = -1;
    TextMeshProUGUI value, peak;
    int player, mode, lastValue, lastPeak;
    bool graph;
    string stage;
    float nextDraw;

    public Speedometer(Plugin owner)
    {
        options = new SpeedOptions(owner);
    }

    public override void Tick(string scene)
    {
        var game = GameManager.Instance;
        if (options.Mode.Value == 0 || (scene != "GeneratedMap" && scene != "FinalBossMap") ||
            !game || game.isGameOver)
        {
            if (anchor != null) Dispose();
            return;
        }
        var ui = game.uiManager;
        var movement = PlayerMovement.Instance;
        if (!game.isPlaying || game.cutscene || !movement || (ui && ui.hud && !ui.hud.activeInHierarchy))
        {
            if (Root && Root.activeInHierarchy) Root.SetActive(false);
            Layout.Demon = false;
            return;
        }

        int id = movement.GetInstanceID();
        if (!Root || scene != stage || id != player || options.Mode.Value != mode)
        {
            history.Clear();
            stage = scene;
            player = id;
            mode = options.Mode.Value;
            nextDraw = 0;
        }
        if (!Root || graph != options.Graph.Value) Build();
        if (!Root.activeInHierarchy) Root.SetActive(true);
        float now = Time.unscaledTime;
        bool paused = MyTime.paused;
        if (now >= nextDraw) UpdateDemon(game);
        Layout.Demon = demonPercent >= 0;
        PlaceHud(anchor, Widget.Speed, Math.Max(40, Math.Min(100, options.Opacity.Value)),
            demon: Layout.Demon ? demonPanel : null);
        if (demonPercent >= 90)
            demonDigits.anchoredPosition = paused ? default : Shake(demonPercent, now);
        if (paused) return;

        Vector3 v = movement.GetVelocity();
        float speed = (float)Math.Sqrt(v.x * v.x + v.z * v.z + (mode == 2 ? v.y * v.y : 0));
        if (float.IsNaN(speed) || float.IsInfinity(speed)) return;
        history.Record(MyTime.time, speed);
        if (now < nextDraw) return;
        nextDraw = now + .04f;
        WriteNumber(value, speed, ref lastValue);
        WriteNumber(peak, history.Peak, ref lastPeak);
        if (graph) DrawGraph();
    }

    static void WriteNumber(TextMeshProUGUI label, float speed, ref int previous)
    {
        int tenths = (int)(speed * 10 + .5f);
        if (tenths == previous) return;
        previous = tenths;
        label.text = (tenths / 10f).ToString("0.0", CultureInfo.InvariantCulture);
    }

    void DrawGraph()
    {
        float ceiling = Math.Max(10, (float)Math.Ceiling(history.Peak / 10) * 10);
        for (int i = 0; i < bars.Length; i++)
        {
            int h = (int)Math.Round(23 * history[i] / ceiling);
            if (heights[i] == h) continue;
            heights[i] = h;
            bars[i].sizeDelta = new Vector2(3, h);
        }
    }

    // The passive builds over time and loses charge on damage, independently
    // of velocity. Only show 100% once the game actually reaches its cap.
    static int ReadDemon(GameManager game)
    {
        var character = game.player;
        if (!character || character.character != ECharacter.Calcium) return -1;
        var demon = character.inventory?.passiveAbility?.TryCast<PassiveAbilitySpeedDemon>();
        if (demon == null) return -1;
        float cap = demon.cap, bonus = demon.speedIncrease;
        if (!(cap > 0) || float.IsInfinity(cap) || float.IsNaN(bonus) || float.IsInfinity(bonus)) return -1;
        if (bonus >= cap) return 100;
        return Math.Min(99, (int)(Math.Max(0, bonus) / cap * 100f));
    }

    void UpdateDemon(GameManager game)
    {
        int percent = ReadDemon(game);
        if (percent == demonPercent) return;
        demonPercent = percent;
        if (percent < 0)
        {
            demonPanel.gameObject.SetActive(false);
            return;
        }
        if (!demonPanel) BuildDemon();
        if (!demonPanel.gameObject.activeInHierarchy) demonPanel.gameObject.SetActive(true);
        demonLabel.text = percent + "%";
        demonLabel.color = percent == 100 ? Gold : percent >= 90 ? new Color(1f,.67f,.23f,1f) : Cream;
        if (percent < 90) demonDigits.anchoredPosition = default;
    }

    internal static Vector2 Shake(int percent, float seconds)
    {
        if (percent < 90) return default;
        float amplitude = percent == 100 ? 2.8f : .5f + (percent - 90) * .07f;
        double phase = seconds * (percent == 100 ? 78 : 51);
        return new Vector2(amplitude * (float)Math.Sin(phase), amplitude * .65f * (float)Math.Cos(phase * 1.37));
    }

    void BuildDemon()
    {
        demonPanel = new GameObject("SpeedDemon").AddComponent<RectTransform>();
        demonPanel.SetParent(anchor, false);
        demonPanel.anchorMin = demonPanel.anchorMax = demonPanel.pivot = new Vector2(0, 1);
        demonPanel.sizeDelta = new Vector2(DemonWidth, Height);
        Block("DemonFrame", 0, 0, DemonWidth, Height, Ink, demonPanel);
        Block("DemonFace", 2, 2, DemonWidth-4, Height-4, Panel, demonPanel);
        Label("DemonTitle", "SPEED DEMON", 2, graph ? 9 : 3, DemonWidth-4, 13, 10, Gold, false, demonPanel);
        demonDigits = new GameObject("DemonDigits").AddComponent<RectTransform>();
        demonDigits.SetParent(demonPanel, false);
        demonDigits.anchorMin = demonDigits.anchorMax = demonDigits.pivot = new Vector2(0, 1);
        demonDigits.sizeDelta = demonPanel.sizeDelta;
        demonLabel = Label("DemonPercent", "", 0, graph ? 24 : 16, DemonWidth, graph ? 36 : 22,
            graph ? 27 : 18, Cream, false, demonDigits);
    }

    int Height => graph ? 72 : 42;

    void Build()
    {
        base.Dispose();
        demonPanel = demonDigits = null;
        demonLabel = null;
        demonPercent = -1;
        graph = options.Graph.Value;
        Array.Clear(bars, 0, bars.Length);
        Create("GigaBonkSpeed", false, true);
        anchor = new GameObject("SpeedAnchor").AddComponent<RectTransform>();
        anchor.SetParent(Root.transform, false);
        anchor.pivot = new Vector2(0, 1);
        anchor.sizeDelta = new Vector2(Width, Height);
        Block("MeterFrame", 0, 0, Width, Height, Ink, anchor);
        Block("MeterFace", 2, 2, Width-4, Height-4, Panel, anchor);
        Block("Accent", 2, 2, 3, 38, Gold, anchor);
        value = Label("SpeedValue", "0.0", 6, 2, 78, 38, 26, Gold, false, anchor);
        Label("SpeedUnit", "u/s", 84, 4, 28, 34, 14, Cream, false, anchor);
        Block("Divider", 118, 8, 1, 26, new Color(1,1,1,.2f), anchor);
        Label("PeakTitle", "4s PEAK", 121, 4, 72, 14, 10, Cream, false, anchor);
        peak = Label("SpeedPeak", "0.0", 121, 17, 72, 21, 17, Cream, false, anchor);
        lastValue = lastPeak = -1;
        nextDraw = 0;
        if (!graph) return;
        Block("GraphBed", 7, 40, 182, 25, Ink, anchor);
        Block("Midline", 8, 52, 180, 1, new Color(1,1,1,.12f), anchor);
        for (int i = 0; i < bars.Length; i++)
        {
            var bar = new GameObject("SpeedBar" + i).AddComponent<RectTransform>();
            bar.SetParent(anchor, false);
            bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0, 0);
            bar.anchoredPosition = new Vector2(8 + 3*i, 8);
            bar.sizeDelta = new Vector2(3, 0);
            var fill = bar.gameObject.AddComponent<Image>();
            fill.raycastTarget = false;
            fill.color = i == bars.Length - 1 ? Gold : new Color(.31f,.83f,.85f,.35f + .6f*i/bars.Length);
            bars[i] = bar;
            heights[i] = 0;
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        anchor = null;
        Layout.Demon = false;
        history.Clear();
        Array.Clear(bars, 0, bars.Length);
    }
}
