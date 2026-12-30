using GigaBonk;
using UnityEngine;
using UnityEngine.SceneManagement;

static class PickerSimulation
{
    public static void Run(Action<bool, string> check)
    {
        var owner = new Plugin();
        owner.Load();
        owner.Rules.Toggle();
        var host = new Host(IntPtr.Zero);
        var preference = PickerStats.Preference(owner);
        Scene.TestName = "MainMenu";
        void Step(int x = -1, int y = 0, KeyCode key = 0)
        {
            Time.unscaledTime += .1f;
            Input.TestKey = key;
            Input.TestMouse = new Vector3 { x = x * 1.5f, y = 1080 - y * 1.5f };
            host.Update();
        }
        bool Mounted() => GameObject.Live.Contains("GigaBonkPickerStats");
        var template = new GameObject("UnlocksPanel");
        template.AddComponent<RectTransform>().sizeDelta = new Vector2(350, 280);
        var original = template.AddComponent<UnlocksExtraInformation>();
        template.SetActive(false);
        var menu = new GameObject("Characters").AddComponent<CharacterMenu>();
        var first = new GameObject("Fox").AddComponent<MyButtonCharacter>();
        first.characterData = new CharacterData();
        var next = new GameObject("Calcium").AddComponent<MyButtonCharacter>();
        next.characterData = new CharacterData();
        menu.gameObject.SetActive(false);
        Step();
        check(!Mounted(), "stats stay hidden outside the picker");
        menu.gameObject.SetActive(true);
        Step();
        check(!Mounted(), "wait for a selection");
        menu.selectedButton = first;
        Step();
        var copy = GameObject.Components.OfType<UnlocksExtraInformation>().Last();
        var canvas = GameObject.Components.OfType<Canvas>().Last(c => c.gameObject.Name == "GigaBonkPickerStats");
        var rect = copy.GetComponent<RectTransform>();
        check(Mounted() && copy != original && copy.Shown == first.characterData && original.Refreshes == 0 &&
            !template.activeInHierarchy, "picker uses a separate native stats panel in Competitive");
        check(Math.Abs(rect.anchoredPosition.x + 175 - 960 / canvas.scaleFactor) < .01f &&
            rect.anchoredPosition.y == 16 && canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null,
            "panel centered below the preview and click-through");
        Step();
        check(copy.Refreshes == 1, "reuse stats while selection stays unchanged");
        menu.selectedButton = next;
        Step();
        check(copy.Shown == next.characterData && copy.Refreshes == 2, "selection changes refresh the native comparison");
        first.characterData.Masked = true;
        menu.selectedButton = first;
        Step();
        Step();
        check(!canvas.gameObject.activeInHierarchy && copy.Refreshes == 2, "silhouettes hide previous stats without revealing locked data");
        menu.selectedButton = next;
        Step();
        check(canvas.gameObject.activeInHierarchy, "restore panel after leaving a silhouette");
        Step(key:KeyCode.F3);
        Step(245, 20);
        Step(220, 215);
        check(preference.Value == 2 && !canvas.gameObject.activeInHierarchy, "Settings selects cursor mode without covering F3");
        Step(key:KeyCode.F3);
        Step(20, 5);
        check(rect.anchoredPosition.x > 30 / canvas.scaleFactor &&
            rect.anchoredPosition.y + 280 <= 1080 / canvas.scaleFactor - 15, "cursor panel stays below the top edge");
        Step(1275, 715);
        check(rect.anchoredPosition.x + 350 < 1275 * 1.5f / canvas.scaleFactor && rect.anchoredPosition.y == 16,
            "cursor panel flips left and stays above the bottom edge");
        Step(key:KeyCode.F3);
        Step(220, 215);
        check(preference.Value == 0 && !Mounted(), "turn picker stats off from Settings");
        Step(220, 215);
        Step(key:KeyCode.F3);
        check(preference.Value == 1 && Mounted(), "restore fixed placement without reopening picker");
        menu.gameObject.SetActive(false);
        Step();
        check(!Mounted() && original.Refreshes == 0, "map selection removes only the picker copy");
        menu.gameObject.SetActive(true);
        Step();
        Scene.TestName = "GeneratedMap";
        Step();
        check(!Mounted(), "starting a run clears picker stats");
        host.OnDestroy();
    }
}
