using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GigaBonk;

internal abstract class Overlay : IModule
{
    protected static readonly Color Gold = new(1f, .84f, .12f, 1f);
    protected static readonly Color Cream = new(1f, .98f, .88f, 1f);
    protected static readonly Color Ink = new(.09f, .065f, .12f, .98f);
    protected static readonly Color Panel = new(.16f, .12f, .19f, .98f);
    protected GameObject Root;
    private Canvas canvas;
    private TMP_FontAsset font;
    protected float Scale { get; private set; }

    RectTransform viewport, hud;
    CanvasGroup visibility;
    float lastWidth, lastHeight, lastAlpha;
    int pixelWidth, pixelHeight;
    Vector2 lastAnchor, lastOffset;
    bool positioned, hadDemon;
    protected HudLayout Layout => Host.Owner.Layout;

    protected void Create(string name, bool interactive, bool gameplay = false)
    {
        // Borrow a font from a live label without modifying the game's font or materials.
        try
        {
            var sample = UnityEngine.Object.FindObjectOfType<TextMeshProUGUI>();
            font = sample ? sample.font : null;
        }
        catch (MissingMethodException) { font = null; } // Stripped player. Use TMP defaults.
        Scale = 0;
        Root = new GameObject(name);
        if (gameplay)
        {
            viewport = Root.AddComponent<RectTransform>();
            visibility = Root.AddComponent<CanvasGroup>();
            lastAlpha = -1;
            positioned = false;
        }
        canvas = Root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = interactive ? 32001 : gameplay ? -1 : 1;
        if (interactive) Root.AddComponent<GraphicRaycaster>();
        Resize();
    }

    protected void Resize(float factor = 1)
    {
        float next = factor * Math.Max(.35f, Math.Min(Screen.width / 1280f, Screen.height / 720f));
        // A nested canvas inherits HUD fades and renders below native windows.
        // Size this viewport in the same logical units as the editor without
        // modifying the scale factor of the game's own root canvas.
        if (viewport)
        {
            var game = GameManager.Instance;
            var ui = game ? game.uiManager : null;
            var parent = ui ? ui.hud : null;
            if (parent && (!hud || hud.gameObject.GetInstanceID() != parent.GetInstanceID()))
            {
                hud = parent.GetComponent<RectTransform>();
                if (hud)
                {
                    viewport.SetParent(hud, false);
                    viewport.SetAsFirstSibling();
                    viewport.anchorMin = viewport.anchorMax = viewport.pivot = new Vector2(.5f, .5f);
                    viewport.anchoredPosition = default;
                    lastWidth = -1;
                }
            }
        }
        if (hud)
        {
            var bounds = hud.rect;
            if (bounds.width > 0 && bounds.height > 0 &&
                (next != Scale || bounds.width != lastWidth || bounds.height != lastHeight ||
                 pixelWidth != Screen.width || pixelHeight != Screen.height))
            {
                lastWidth = bounds.width;
                lastHeight = bounds.height;
                pixelWidth = Screen.width;
                pixelHeight = Screen.height;
                float local = Math.Min(lastWidth * next / pixelWidth, lastHeight * next / pixelHeight);
                viewport.localScale = new Vector3 { x = local, y = local, z = 1 };
                viewport.sizeDelta = new Vector2(lastWidth / local, lastHeight / local);
            }
        }
        else if (next != Scale || Scale == 0) canvas.scaleFactor = next;
        Scale = next;
    }

    protected void SetHudAlpha(float alpha)
    {
        if (lastAlpha != alpha) visibility.alpha = lastAlpha = alpha;
    }

    protected void PlaceHud(RectTransform anchor, Widget widget, int opacity, float damageHeight = 0,
        RectTransform demon = null)
    {
        Resize(Layout.Saved[(int)widget].Scale);
        float alpha = Layout.Editing || (!hud && WindowManager.HasOpenWindow()) ? 0 : opacity / 100f;
        SetHudAlpha(alpha);
        HudBox box = Layout.Box(widget, Layout.Saved, damageHeight);
        var point = new Vector2(box.X, 1 - box.Y);
        var offset = new Vector2(box.Left, -box.Top);
        if (widget == Widget.Timeline && !Layout.Compact) offset.y -= 23;
        if (widget == Widget.Damage) offset.y -= box.Height / 2;
        if (demon && box.X > .5f) offset.x += 108;
        if (positioned && hadDemon == (demon != null) && point.x == lastAnchor.x && point.y == lastAnchor.y &&
            offset.x == lastOffset.x && offset.y == lastOffset.y) return;
        positioned = true;
        hadDemon = demon != null;
        anchor.anchorMin = anchor.anchorMax = lastAnchor = point;
        anchor.anchoredPosition = lastOffset = offset;
        if (demon) demon.anchoredPosition = new Vector2(box.X > .5f ? -108 : 202, 0);
    }

    protected GameObject Element(string name, float x, float y, float w, float h, bool right = false, Transform parent = null)
    {
        var node = new GameObject(name);
        var rect = node.AddComponent<RectTransform>();
        rect.SetParent(parent ?? Root.transform, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(right ? 1 : 0, 1);
        rect.anchoredPosition = new Vector2(right ? -x : x, -y);
        rect.sizeDelta = new Vector2(w,h);
        return node;
    }

    protected TextMeshProUGUI Label(string name, string value, float x, float y,
        float width, float height, float size, Color color, bool right = false, Transform parent = null)
    {
        var label = Element(name, x, y, width, height, right, parent).AddComponent<TextMeshProUGUI>();
        if (font) label.font = font;
        label.raycastTarget = false;
        label.alignment = right ? TextAlignmentOptions.Right : TextAlignmentOptions.Center;
        label.fontSize = size;
        label.color = color;
        label.text = value;
        return label;
    }

    protected Image Block(string name, float x, float y, float w, float h, Color color, Transform parent = null)
    {
        var background = Element(name, x, y, w, h, false, parent).AddComponent<Image>();
        background.color = color;
        background.raycastTarget = parent == null;
        return background;
    }

    public abstract void Tick(string scene);
    public virtual void Dispose()
    {
        if (Root) UnityEngine.Object.Destroy(Root);
        Root = null;
        hud = viewport = null;
        visibility = null;
        Scale = 0;
    }
}
