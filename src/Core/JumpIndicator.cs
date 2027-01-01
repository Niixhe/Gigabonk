using System;
using Assets.Scripts.Utility;
using BepInEx.Configuration;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GigaBonk;

internal sealed class JumpOptions
{
    public readonly ConfigEntry<int> Visibility, Style, Size, Opacity;
    public readonly ConfigEntry<bool> Below;

    public JumpOptions(Plugin owner)
    {
        Visibility = owner.Config.Bind("Jumps", "Visibility", 1, "0 off, 1 airborne, 2 always.");
        Style = owner.Config.Bind("Jumps", "Style", 0, "0 diamonds, 1 number, 2 both.");
        Below = owner.Config.Bind("Jumps", "BelowFeet", false, "Show below the feet instead of above the head.");
        Size = owner.Config.Bind("Jumps", "Scale", 100, "Jump indicator size in percent (60-140).");
        Opacity = owner.Config.Bind("Jumps", "Opacity", 100, "Jump indicator opacity in percent (40-100).");
    }
}

// The movement controller stores remaining air jumps. Ground takeoff, wall jumps
// and other free jumps should never be subtracted from this value.
internal sealed class JumpIndicator : Overlay
{
    const int MaxDiamonds = 9;
    const float FadeTime = .35f;
    readonly JumpOptions options;
    readonly RawImage[] diamonds = new RawImage[MaxDiamonds];
    Texture2D full, spent, flash;
    RectTransform anchor, counter;
    TextMeshProUGUI number;
    int player, capacity, lastCount, lastCapacity, lastStyle;
    bool airborne, flashing;
    float landedAt;
    string stage;

    public JumpIndicator(Plugin owner) => options = new JumpOptions(owner);

    public override void Tick(string scene)
    {
        var game = GameManager.Instance;
        if (options.Visibility.Value == 0 || (scene != "GeneratedMap" && scene != "FinalBossMap") ||
            !game || game.isGameOver)
        {
            if (stage != null) Dispose();
            return;
        }

        var movement = PlayerMovement.Instance;
        if (!movement || !game.isPlaying || game.cutscene)
        {
            Hide();
            return;
        }

        bool grounded = movement.grounded;
        int left = Math.Max(0, movement.aerialJumps);
        float now = MyTime.time;
        int id = movement.GetInstanceID();
        if (stage != scene || player != id)
        {
            stage = scene;
            player = id;
            capacity = left;
            airborne = false;
            landedAt = float.NegativeInfinity;
        }
        if (grounded && airborne) landedAt = now;
        airborne = !grounded;
        capacity = grounded ? left : Math.Max(capacity, left);

        float sinceLanding = now - landedAt;
        bool always = options.Visibility.Value == 2;
        bool fading = grounded && sinceLanding >= 0 && sinceLanding < FadeTime;
        var ui = game.uiManager;
        if ((!always && (capacity == 0 || grounded && !fading)) ||
            Layout.Editing || MyTime.paused || WindowManager.HasOpenWindow() || (ui && ui.hud && !ui.hud.activeInHierarchy))
        {
            Hide();
            return;
        }

        var cameraOwner = PlayerCamera.Instance;
        var camera = cameraOwner ? cameraOwner.camera : null;
        if (!camera) camera = Camera.main;
        if (!camera) { Hide(); return; }
        bool below = options.Below.Value;
        Vector3 point = camera.WorldToScreenPoint(below ? movement.GetRbFeetPosition() : movement.GetRbHeadPosition());
        if (!(point.z > 0 && point.x >= 0 && point.x <= Screen.width && point.y >= 0 && point.y <= Screen.height))
        {
            Hide();
            return;
        }

        if (!Root) Build();
        if (!Root.activeInHierarchy) Root.SetActive(true);
        Resize();
        float size = Math.Max(60, Math.Min(140, options.Size.Value)) / 100f;
        float alpha = Math.Max(40, Math.Min(100, options.Opacity.Value)) / 100f;
        if (grounded && !always) alpha *= Math.Min(1, (FadeTime - sinceLanding) / .24f);
        SetHudAlpha(alpha);
        // Leave room for MegaBonk's health bar at the feet and for the second
        // line in Both mode. Use screen-space gaps even when the camera zooms.
        int style = capacity > MaxDiamonds || capacity == 0 ? 1 : options.Style.Value;
        float offset = below ? -14 - 13 * size : 8 + (style == 2 ? 21 : 10) * size;
        if (anchor.localScale.x != size) anchor.localScale = new Vector3 { x = size, y = size, z = 1 };
        anchor.anchoredPosition = new Vector2((point.x - Screen.width * .5f) / Scale,
            (point.y - Screen.height * .5f) / Scale + offset);
        Draw(left, style, grounded && sinceLanding >= 0 && sinceLanding < .11f, now);
    }

    void Hide()
    {
        if (Root && Root.activeInHierarchy) Root.SetActive(false);
    }

    void Draw(int left, int style, bool refill, float now)
    {
        bool showDigits = style != 0;
        int slots = style == 1 ? 0 : capacity;
        if (lastCapacity != capacity || lastCount != left || lastStyle != style || flashing != refill)
        {
            for (int i = 0; i < diamonds.Length; i++)
            {
                var gem = diamonds[i];
                gem.gameObject.SetActive(i < slots);
                if (i >= slots) continue;
                float x = i - (slots - 1) * .5f;
                gem.GetComponent<RectTransform>().anchoredPosition = new Vector2(13 * x, 6 - .46f * x * x);
                gem.texture = i >= left ? spent : refill ? flash : full;
                gem.color = new Color(1, 1, 1, 1);
            }
            counter.gameObject.SetActive(showDigits);
            if (showDigits)
            {
                counter.anchoredPosition = new Vector2(0, slots > 0 ? -11 : 0);
                number.text = left.ToString();
                number.color = refill ? Cream : left == 0 ? new Color(.73f,.72f,.78f,1) : Gold;
            }
            lastCount = left;
            lastCapacity = capacity;
            lastStyle = style;
            flashing = refill;
        }
        if (left == 1 && airborne)
        {
            float pulse = .5f + .5f * (float)Math.Sin(now * 9);
            if (slots > 0) diamonds[0].color = new Color(1, .57f + .22f * pulse, .6f, 1);
            if (showDigits) number.color = new Color(1, .48f + .2f * pulse, .13f, 1);
        }
    }

    void Build()
    {
        DisposeGraphics();
        Create("GigaBonkJumps", false, true);
        anchor = new GameObject("JumpAnchor").AddComponent<RectTransform>();
        anchor.SetParent(Root.transform, false);
        anchor.anchorMin = anchor.anchorMax = anchor.pivot = new Vector2(.5f, .5f);
        anchor.sizeDelta = default;
        full = Diamond(Gold);
        spent = Diamond(new Color(.12f,.09f,.15f,.77f), true);
        flash = Diamond(Cream);
        for (int i = 0; i < diamonds.Length; i++)
        {
            var gem = Element("JumpDiamond" + i, 0, 0, 11, 11, false, anchor).AddComponent<RawImage>();
            gem.GetComponent<RectTransform>().pivot = new Vector2(.5f, .5f);
            gem.raycastTarget = false;
            diamonds[i] = gem;
        }

        counter = Element("JumpCounter", 0, 0, 34, 17, false, anchor).GetComponent<RectTransform>();
        counter.pivot = new Vector2(.5f, .5f);
        Block("JumpBacking", 1, 0, 32, 17, Ink, counter);
        number = Label("JumpsLeft", "", 0, 0, 34, 17, 14, Gold, false, counter);
        number.enableWordWrapping = false;
        number.enableAutoSizing = true;
        number.fontSizeMin = 8;
        number.fontSizeMax = 14;
        lastCount = -1;
    }

    static Texture2D Diamond(Color fill, bool empty = false)
    {
        var texture = new Texture2D(11, 11) { filterMode = FilterMode.Point };
        for (int y = 0; y < 11; y++)
        for (int x = 0; x < 11; x++)
        {
            int distance = Math.Abs(x - 5) + Math.Abs(y - 5);
            Color pixel = distance > 5 ? default : distance == 5 ? Ink :
                empty && distance == 4 ? new Color(.47f,.4f,.34f,.95f) :
                distance == 4 && y > 5 ? Cream : fill;
            texture.SetPixel(x, y, pixel);
        }
        texture.Apply(false, true);
        return texture;
    }

    void DisposeGraphics()
    {
        base.Dispose();
        if (full) UnityEngine.Object.Destroy(full);
        if (spent) UnityEngine.Object.Destroy(spent);
        if (flash) UnityEngine.Object.Destroy(flash);
        full = spent = flash = null;
    }

    public override void Dispose()
    {
        DisposeGraphics();
        stage = null;
    }
}
