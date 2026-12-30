using System;
using System.Text;
using BepInEx.Configuration;
using TMPro;
using UnityEngine;

namespace GigaBonk;

internal sealed class MenuBadge : Overlay
{
    internal const string Title = "GigaBonk";
    internal static readonly string[] Frames = MakeFrames();
    readonly ConfigEntry<bool> visible, shine;
    readonly RunRules rules;
    TextMeshProUGUI label, status;
    string previousStatus;
    int previous = -1;
    public MenuBadge(Plugin plugin)
    {
        rules = plugin.Rules;
        visible = plugin.Config.Bind("Menu", "ShowBadge", true, "Show GigaBonk on the main menu.");
        shine = plugin.Config.Bind("Menu", "Shimmer", true, "Animate the yellow lettering.");
    }

    // Generate once. No new rich-text strings or material instances per frame.
    static string[] MakeFrames()
    {
        var frames = new string[26];
        for (int f = 0; f < frames.Length; f++)
        {
            var text = new StringBuilder("<b>");
            for (int i = 0; i < Title.Length; i++)
            {
                int distance = Math.Abs(f - 5 - i * 2);
                string tint = distance == 0 ? "FFFEEE" : distance == 1 ? "FFFBC2" : distance == 2 ? "FFF799" :
                              distance == 3 ? "FFEE65" : distance == 4 ? "FFE739" : "FFD21A";
                text.Append("<color=#").Append(tint).Append(">").Append(Title[i]).Append("</color>");
            }
            frames[f] = text.Append("</b>").ToString();
        }
        return frames;
    }

    internal static int Frame(float seconds, bool animate) =>
        animate ? Math.Min(Frames.Length - 1, (int)((seconds % 3.2f) * 24f)) : 0;

    public override void Tick(string scene)
    {
        if (scene != "MainMenu" || !visible.Value)
        {
            if (Root) Dispose();
            return;
        }
        if (!Root)
        {
            Create("GigaBonkBadge", false);
            // Leave the uppermost row for the vanilla currency counter.
            const float right = 24, top = 62;
            const string word = "<b>" + Title + "</b>";
            // Static translucent layers work with the game's pixel fonts, even
            // when the font material doesn't expose a glow shader property.
            for (int i = 0; i < 12; i++)
            {
                double angle = i * Math.PI / 6;
                float radius = i % 2 == 0 ? 4 : 7;
                var glow = new Color(1f, .87f, .04f, i % 2 == 0 ? .18f : .07f);
                Label("Halo" + i, word, right + radius * (float)Math.Cos(angle),
                    top + radius * (float)Math.Sin(angle), 260, 44, 32, glow, true);
            }
            Label("Shadow", word, right - 2, top + 4, 260, 44, 32, Ink, true);
            Label("Amber", word, right - 1, top + 2, 260, 44, 32, new Color(.9f,.41f,.01f,1), true);
            label = Label("Gold", word, right, top, 260, 44, 32, Gold, true);
            status = Label("ModeBadge", "", right, top + 43, 260, 22, 13, Cream, true);
            previousStatus = null;
            previous = -1;
            Host.Owner.Log.LogInfo("Main menu badge created");
        }
        Resize();
        string text = !rules.Ready ? "Score guard unavailable" :
            rules.Casual ? "Casual  /  Scores off" : "Competitive";
        if (previousStatus != text) status.text = previousStatus = text;
        int frame = Frame(Time.unscaledTime, shine.Value);
        if (previous != frame) label.text = Frames[previous = frame];
    }
}
