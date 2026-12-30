using System;
using BepInEx.Configuration;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GigaBonk;

internal sealed class PickerStats : Overlay
{
    readonly ConfigEntry<int> placement;
    CharacterMenu menu;
    UnlocksExtraInformation template, panel;
    RectTransform rect;
    CharacterData shown;
    bool masked;
    float retryAt;

    internal static ConfigEntry<int> Preference(Plugin owner) =>
        owner.Config.Bind("Menu", "CharacterPickerStats", 1, "0 off, 1 bottom center, 2 follow cursor.");

    public PickerStats(Plugin owner) => placement = Preference(owner);

    public override void Tick(string scene)
    {
        if (scene != "MainMenu" || placement.Value == 0)
        {
            if (Root || menu || template) Dispose();
            return;
        }

        // Both tabs are in the menu scene, but the Unlocks tab is inactive
        // during character selection. Cache the originals, never edit them.
        if (!menu || !template)
        {
            if (Time.unscaledTime < retryAt) return;
            retryAt = Time.unscaledTime + .5f;
            if (!menu) menu = Object.FindObjectOfType<CharacterMenu>(true);
            if (!template) template = Object.FindObjectOfType<UnlocksExtraInformation>(true);
            if (!menu || !template) return;
        }

        if (!menu.gameObject.activeInHierarchy)
        {
            if (Root) ReleasePanel();
            return;
        }
        var button = menu.selectedButton;
        var data = button && button.gameObject.activeInHierarchy ? button.characterData : null;
        if (MenuBar.IsOpen || !data)
        {
            Hide();
            return;
        }

        bool changed = !shown || shown.GetInstanceID() != data.GetInstanceID();
        if (changed)
        {
            shown = data;
            masked = data.IsBlackedOutInCharacterSelectionScreen();
        }
        if (masked)
        {
            Hide();
            return;
        }
        if (!Root || !panel)
        {
            Build();
            changed = true;
        }
        if (!Root.activeInHierarchy) Root.SetActive(true);
        if (changed)
        {
            // Use the same localized labels, stat math and signed deltas as Unlocks.
            panel.gameObject.SetActive(true);
            panel.TrySetInfo(data);
        }
        Resize(.72f);
        var bounds = rect.rect;
        var mouse = Input.mousePosition;
        rect.anchoredPosition = Position(Screen.width / Scale, Screen.height / Scale,
            bounds.width, bounds.height, mouse.x / Scale, mouse.y / Scale, placement.Value == 2);
    }

    void Build()
    {
        if (Root) base.Dispose();
        Create("GigaBonkPickerStats", false);
        // No GraphicRaycaster on this canvas. The grid underneath stays clickable.
        panel = Object.Instantiate(template, Root.transform, false);
        rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 0);
    }

    internal static Vector2 Position(float width, float height, float w, float h, float mx, float my, bool follow)
    {
        const float margin = 16, gap = 24;
        float x = (width - w) / 2, y = margin;
        if (follow)
        {
            x = mx + gap + w <= width - margin ? mx + gap : mx - gap - w;
            y = my - h / 2;
        }
        return new Vector2(Math.Max(margin, Math.Min(width - w - margin, x)),
            Math.Max(margin, Math.Min(height - h - margin, y)));
    }

    void Hide()
    {
        if (Root && Root.activeInHierarchy) Root.SetActive(false);
    }

    void ReleasePanel()
    {
        base.Dispose();
        panel = null;
        rect = null;
        shown = null;
    }

    public override void Dispose()
    {
        ReleasePanel();
        menu = null;
        template = null;
        retryAt = 0;
    }
}
