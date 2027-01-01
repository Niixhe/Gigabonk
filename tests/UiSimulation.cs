using GigaBonk;
using UnityEngine;
using UnityEngine.SceneManagement;

static class UiSimulation
{
    public static void Run(Action<bool,string> check)
    {
        var owner = new Plugin();
        owner.Load();
        var host = new Host(IntPtr.Zero);
        void Step(string scene, KeyCode key = 0, int x = -1, int y = 0)
        {
            Scene.TestName = scene;
            Input.TestKey = key;
            Input.TestMouse = new Vector3 { x = x * 1.5f, y = 1080 - y * 1.5f };
            host.Update();
        }
        bool Badge() => GameObject.Live.Contains("GigaBonkBadge");
        Step("BootScene");
        check(!Badge(), "no boot badge");
        Step("MainMenu");
        check(Badge(), "badge mounted in MainMenu");
        check(Enumerable.Range(0, 12).All(i => GameObject.Live.Contains("Halo" + i))
            && GameObject.Live.Contains("Gold"), "glow and foreground layers mounted");
        Cursor.lockState = CursorLockMode.Locked;
        Step("MainMenu", KeyCode.F3);
        check(Cursor.visible && Cursor.lockState == CursorLockMode.None, "F3 opens menu and unlocks cursor");
        Step("MainMenu", x:440, y:21);
        var options = new ChestOptions(owner);
        for (int i = 0; i < 5; i++) Step("MainMenu", x:250, y:72 + i * 48);
        check(options.Current == ChestMode.Instant && options.Multiplier == 4 &&
            !options.KeepLegendary.Value && options.AutoOpen.Value && !options.Guard.Value,
            "F3 Chests rows change all five preferences");
        Step("MainMenu", x:248, y:21);
        Step("MainMenu", x:220, y:65);
        Step("MainMenu");
        check(!Badge(), "settings hide the badge");
        Step("MainMenu", x:220, y:65);
        var outlines = EnemyOutlines.Preference(owner);
        foreach (int value in new[] { 2, 0, 1 })
        {
            Step("MainMenu", x:220, y:264);
            check(outlines.Value == value, "Settings cycles enemy outline style to " + value);
        }
        Step("MainMenu", x:220, y:177);
        Step("MainMenu", KeyCode.F4);
        check(Badge() && !Cursor.visible && Cursor.lockState == CursorLockMode.Locked, "rebound F4 closes and restores cursor");
        Step("MainMenu", KeyCode.F4);
        Step("GeneratedMap");
        check(!Badge() && !Cursor.visible, "scene change clears badge and open menu");
        Step("MainMenu");
        check(Badge(), "badge returns on the next menu visit");
        GameManager.Instance = new GameManager { isPlaying = true };
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Step("GeneratedMap", KeyCode.F4);
        Step("GeneratedMap", KeyCode.F4);
        check(WindowManager.Refreshes == 1 && !Cursor.visible && Cursor.lockState == CursorLockMode.Locked,
            "closing by hotkey refreshes the game cursor even with stale capture state");
        Cursor.lockState = CursorLockMode.None;
        Step("GeneratedMap");
        check(Cursor.lockState == CursorLockMode.Locked, "recover from a same-frame cursor reset");
        Step("GeneratedMap", KeyCode.F4);
        WindowManager.WindowOpen = true;
        Step("GeneratedMap", KeyCode.Escape);
        Step("GeneratedMap");
        check(Cursor.visible && Cursor.lockState == CursorLockMode.None, "native reward window keeps its cursor");
        WindowManager.WindowOpen = false;
        Step("FinalBossMap", KeyCode.F4);
        Step("FinalBossMap", x:1050, y:25);
        check(!Cursor.visible && Cursor.lockState == CursorLockMode.Locked, "Close button restores boss camera control");
        Step("FinalBossMap");
        Assets.Scripts.Utility.MyTime.paused = true;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        Step("FinalBossMap", KeyCode.F4);
        Step("FinalBossMap", KeyCode.Escape);
        Step("FinalBossMap");
        check(Cursor.visible && Cursor.lockState == CursorLockMode.None, "paused game keeps its cursor");
        Assets.Scripts.Utility.MyTime.paused = false;
        GameManager.Instance = null;
        Step("MainMenu");
        host.OnDestroy();
        check(!Badge(), "host cleanup");
    }
}
