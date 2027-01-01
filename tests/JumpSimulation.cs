using Assets.Scripts.Utility;
using GigaBonk;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

static class JumpSimulation
{
    public static void Run(Action<bool,string> check)
    {
        var plugin = new Plugin();
        plugin.Load();
        var host = new Host(IntPtr.Zero);
        var options = new JumpOptions(plugin);
        var hud = new GameObject("JumpHud").AddComponent<RectTransform>();
        hud.sizeDelta = new Vector2(1600, 900);
        var game = GameManager.Instance = new GameManager
            { isPlaying = true, uiManager = new UiManager { hud = hud.gameObject } };
        var player = PlayerMovement.Instance = new PlayerMovement {
            grounded = true, aerialJumps = 3,
            Head = new Vector3 { x = 960, y = 690, z = 4 },
            Feet = new Vector3 { x = 930, y = 450, z = 4 }
        };
        PlayerCamera.Instance = new PlayerCamera { camera = new Camera() };
        MyTime.paused = false;
        MyTime.time = 1;
        Scene.TestName = "GeneratedMap";
        void Frame(int x = -1, int y = 24, KeyCode key = 0)
        {
            Input.TestKey = key;
            Input.TestMouse = new Vector3 { x = 1.5f*x, y = 1080 - 1.5f*y };
            host.Update();
            host.LateUpdate();
        }
        T Find<T>(string name) where T : Component =>
            GameObject.Components.OfType<T>().Last(c => c.gameObject.Name == name);
        RectTransform Rect(string name) => Find<RectTransform>(name);
        RawImage Gem(int i) => Find<RawImage>("JumpDiamond" + i);
        bool Live() => GameObject.Live.Contains("GigaBonkJumps");
        bool Visible() => Live() && Rect("GigaBonkJumps").gameObject.activeInHierarchy;
        float Alpha() => Find<CanvasGroup>("GigaBonkJumps").alpha;
        string Digits() => Find<TextMeshProUGUI>("JumpsLeft").text;

        Frame();
        check(!Live(), "airborne mode waits for takeoff without allocating a canvas");
        player.grounded = false;
        Frame();
        var full = Gem(0).texture;
        var anchor = Rect("JumpAnchor");
        check(Visible() && Gem(2).texture == full && !Gem(3).gameObject.activeInHierarchy &&
            !Rect("JumpCounter").gameObject.activeInHierarchy, "walking off a ledge keeps all three air jumps");
        check(Rect("GigaBonkJumps").Parent == hud && Rect("GigaBonkJumps").First &&
            !Gem(0).raycastTarget && !Find<TextMeshProUGUI>("JumpsLeft").raycastTarget,
            "player indicator uses the native HUD layer without intercepting clicks");
        check(anchor.anchoredPosition.x == 0 && anchor.anchoredPosition.y > 100 &&
            Rect("JumpDiamond1").anchoredPosition.y > Rect("JumpDiamond0").anchoredPosition.y,
            "diamonds arc above the projected head");
        player.Head.x += 90;
        player.aerialJumps = 1;
        Frame();
        check(anchor.anchoredPosition.x == 60 && Gem(0).texture == full &&
            Gem(1).texture != full && Gem(1).texture == Gem(2).texture, "motion and multi-jump consumption update in one frame");
        player.aerialJumps = 0;
        Frame();
        check(Visible() && Gem(0).texture == Gem(2).texture, "zero remaining shows empty slots until landing");
        player.aerialJumps = 4;
        Frame();
        check(Gem(3).gameObject.activeInHierarchy && Gem(3).texture == full, "midair refill increases available slots");
        player.grounded = true;
        Frame();
        check(Visible() && Alpha() == 1 && Gem(0).texture != full, "landing flashes the refill");
        MyTime.time += .22f;
        Frame();
        check(Alpha() > 0 && Alpha() < 1 && Gem(0).texture == full, "refill fades after the flash");
        MyTime.time += .2f;
        Frame();
        check(!Visible(), "grounded indicator fades away");

        Frame(key: KeyCode.F3);
        Frame(750);
        check(Find<TextMeshProUGUI>("Option0").text.Contains("Airborne"), "F3 opens the Jumps settings");
        Frame(250,72);
        Frame(250,120);
        Frame(250,168);
        Frame(250,216);
        Frame(250,264);
        var saved = new JumpOptions(plugin);
        check(saved.Visibility.Value == 2 && saved.Style.Value == 1 && saved.Below.Value &&
            saved.Size.Value == 120 && saved.Opacity.Value == 80, "all five jump preferences persist");
        check(Visible() && anchor.anchoredPosition.x == -20 && anchor.anchoredPosition.y < -60 &&
            anchor.localScale.x == 1.2f && Alpha() == .8f && Digits() == "4" &&
            !Gem(0).gameObject.activeInHierarchy, "scaled number tracks feet in Always mode");
        Frame(250,120);
        check(Gem(3).gameObject.activeInHierarchy && Rect("JumpCounter").gameObject.activeInHierarchy,
            "Both combines digits and diamonds");
        player.aerialJumps = 10;
        Frame();
        player.grounded = false;
        player.aerialJumps = 2;
        Frame();
        check(!Gem(0).gameObject.activeInHierarchy && Digits() == "2",
            "ten-slot builds stay compact as jumps are spent");
        Frame(250,72);
        check(!Live() && options.Visibility.Value == 0, "Off disposes jump graphics");
        Frame(250,72);
        Frame(key: KeyCode.F3);
        player.Feet.z = -1;
        Frame();
        check(!Visible(), "behind-camera positions are hidden");
        player.Feet.z = 4;
        WindowManager.WindowOpen = true;
        Frame();
        check(!Visible(), "native windows suppress the jump indicator");
        WindowManager.WindowOpen = false;
        Scene.TestName = "FinalBossMap";
        Frame();
        check(Visible() && Digits() == "2", "jump display resumes in the boss scene");
        game.isGameOver = true;
        Frame();
        check(!Live(), "run end removes jump graphics");
        host.OnDestroy();
        GameManager.Instance = null;
        PlayerMovement.Instance = null;
        PlayerCamera.Instance = null;
    }
}
