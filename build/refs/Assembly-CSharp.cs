using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using Assets.Scripts.Game.Spawning.New;
using Assets.Scripts.Game.Spawning.New.Timelines;
using Actors.Enemies;

public class GameManager : MonoBehaviour
{
    public GameManager() : base(System.IntPtr.Zero) {}
    public static GameManager Instance { get; set; }
    public bool isPlaying { get; set; }
    public bool cutscene { get; set; }
    public bool isGameOver { get; set; }
    public bool isCrypt { get; set; }
    public Assets.Scripts.Actors.Player.MyPlayer player { get; set; }
    public UiManager uiManager { get; set; }
    public int bossCurses { get; set; }
    public float GetStageTimeMax() => TestEnd;
    internal float TestEnd = 600;
}

public enum ECharacter { Fox, Calcium }

namespace Assets.Scripts.Actors.Player
{
    public class MyPlayer : MonoBehaviour
    {
        public MyPlayer() : base(System.IntPtr.Zero) {}
        public ECharacter character { get; set; }
        public PlayerInventory inventory { get; set; }
    }
}

public class PlayerInventory : Il2CppSystem.Object
{
    public Assets.Scripts.Inventory__Items__Pickups.AbilitiesPassive.PassiveAbility passiveAbility { get; set; }
}

namespace Assets.Scripts.Inventory__Items__Pickups.AbilitiesPassive
{
    public class PassiveAbility : Il2CppSystem.Object {}
    namespace Implementations
    {
        public class PassiveAbilitySpeedDemon : PassiveAbility
        {
            public float speedIncrease { get; set; }
            public float cap { get; set; }
        }
    }
}

public class PlayerCamera : MonoBehaviour
{
    public PlayerCamera() : base(System.IntPtr.Zero) {}
    public static PlayerCamera Instance { get; set; }
    public Camera camera { get; set; }
}

public class PlayerMovement : MonoBehaviour
{
    public PlayerMovement() : base(System.IntPtr.Zero) {}
    public static PlayerMovement Instance { get; set; }
    public bool grounded { get; set; }
    public int aerialJumps { get; set; }
    internal Vector3 Head, Feet;
    public Vector3 GetRbHeadPosition() => Head;
    public Vector3 GetRbFeetPosition() => Feet;
    internal Vector3 Velocity;
    public Vector3 GetVelocity() => Velocity;
}

public static class WindowManager
{
    internal static bool WindowOpen;
    internal static int Refreshes;
    public static bool HasOpenWindow() => WindowOpen;
    public static void RefreshCursor()
    {
        Refreshes++;
        if (WindowOpen)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}

public class UiManager : MonoBehaviour
{
    public UiManager() : base(System.IntPtr.Zero) {}
    public GameObject hud { get; set; }
    public DeathScreen deathScreen { get; set; }
}

public class DeathScreen : MonoBehaviour
{
    public DeathScreen() : base(System.IntPtr.Zero) {}
    public GameObject deadUiWindow { get; set; }
    public GameObject statsWindow { get; set; }
    public GameObject leaderboardsWindow { get; set; }
    public GameObject victoryScreen { get; set; }
}

namespace Assets.Scripts.Managers
{
    public class EnemyManager : MonoBehaviour
    {
        public EnemyManager() : base(System.IntPtr.Zero) {}
        public static EnemyManager Instance { get; set; }
        public bool stageBossIsDead { get; set; }
        public Il2CppSystem.Collections.Generic.Dictionary<uint,Assets.Scripts.Actors.Enemies.Enemy> enemies { get; set; }
        public SummonerController summonerController { get; set; }
    }
}

namespace Assets.Scripts.Utility
{
    public class MyTime
    {
        public static void OnNewRunStarted() {}
        public static float time { get; set; }
        public static float stageTimer { get; set; }
        public static bool paused { get; set; }
    }
}

namespace Assets.Scripts.Game.Spawning.New
{
    public class SummonerController
    {
        public StageTimeline timeline { get; set; }
        public bool isFinalSwarmStarted { get; set; }
        public bool areSummonersDestroyed { get; set; }
        public bool AreEventsDisabled() => TestDisabled;
        internal bool TestDisabled = false;
    }
}

namespace Assets.Scripts.Game.Spawning.New.Timelines
{
    public enum ETimelineEvent { EAddEnemyCard, EMiniBoss, ESwarm }
    public class StageTimeline
    {
        public Il2CppSystem.Collections.Generic.List<TimelineEvent> events { get; set; } = new();
        public float GetStageTime() => 600;
    }
    public class TimelineEvent
    {
        public ETimelineEvent eTimelineEvent { get; set; }
        public Il2CppSystem.Collections.Generic.List<EEnemy> enemies { get; set; } = new();
        public float GetTimeSeconds() => TestSeconds;
        internal float TestSeconds = 0;
    }
}
namespace Actors.Enemies { public enum EEnemy { Mummy = 8, Goblin = 12, Ghost = 16 } }

namespace Assets.Scripts.Inventory__Items__Pickups.Items
{
    public enum EItemRarity { Common, Rare, Epic, Legendary, Corrupted, Quest }
}
namespace Assets.Scripts.Settings___Saves.SaveFiles
{
    public class CFGameSettings { public int skip_chest_animation { get; set; } }
    namespace ConfigSaves
    {
        public class ConfigSaveFile
        {
            public CFGameSettings cfGameSettings { get; set; }
            public Assets.Scripts.Saves___Serialization.SaveFiles.Configs.ConfigSettingsTypes.CFVisualsSettings cfVisualsSettings { get; set; }
        }
    }
}
public class SaveManager : MonoBehaviour
{
    public SaveManager() : base(System.IntPtr.Zero) {}
    public static SaveManager Instance { get; set; }
    public Assets.Scripts.Settings___Saves.SaveFiles.ConfigSaves.ConfigSaveFile config { get; set; }
}
public class ItemData : UnityEngine.Object
{
    public Assets.Scripts.Inventory__Items__Pickups.Items.EItemRarity rarity { get; set; }
}
public class Window : MonoBehaviour
{
    public Window() : base(System.IntPtr.Zero) {}
    public bool isFocused { get; set; }
}
public class MyButton : MonoBehaviour
{
    public MyButton() : base(System.IntPtr.Zero) {}
    public enum EButtonState { Active, Inactive, InactiveWithSelection }
    public EButtonState state { get; set; }
    public UnityEngine.UI.Button button { get; set; }
}
public class LevelupScreen : MonoBehaviour
{
    public LevelupScreen() : base(System.IntPtr.Zero) {}
    internal int Banishes;
    public int GetBanishes() => Banishes;
}
public class ChestOpening : MonoBehaviour
{
    public ChestOpening() : base(System.IntPtr.Zero) {}
    public class _AnimateOpening_d__48
    {
        public int __1__state { get; set; }
        public Il2CppSystem.Object __2__current { get; set; }
        public ChestOpening __4__this { get; set; }
        public float _waitTime_5__3 { get; set; }
        public bool MoveNext() => false;
    }
    public class _AnimateEffects_d__54
    {
        public int __1__state { get; set; }
        public Il2CppSystem.Object __2__current { get; set; }
        public ChestOpening __4__this { get; set; }
        public bool MoveNext() => false;
    }
    public AudioClip buildupCommon { get; set; }
    public AudioClip buildupRare { get; set; }
    public AudioClip buildupEpic { get; set; }
    public AudioClip buildupLegendary { get; set; }
    public AudioSource sfxBuildup { get; set; }
    public bool spinning { get; set; }
    public float nextIconUpdate { get; set; }
    public void Update() {}
    public Animator chestAnimator { get; set; }
    public float timeBetweenTiers { get; set; }
    public bool canSkip { get; set; }
    public bool skipped { get; set; }
    public void OpenChest(ItemData itemData) {}
}
public class ChestWindowUi : MonoBehaviour
{
    public ChestWindowUi() : base(System.IntPtr.Zero) {}
    public Window window { get; set; }
    public ChestOpening chestOpening { get; set; }
    public LevelupScreen levelupScreen { get; set; }
    public MyButton b_open { get; set; }
    public MyButton b_take { get; set; }
    internal int Opens, Takes;
    public void Open() {}
    public void OpenButton() => Opens++;
    public void TakeButton() => Takes++;
    public void OpeningFinished(ItemData unused) {}
    public void DiscardButton() {}
    public void BanishButton() {}
    public void OnClose() {}
}

namespace Assets.Scripts.Steam
{
    public static class Leaderboards
    {
        public static void UploadScore(int score) {}
    }
}

public static class SteamLeaderboardsManagerNew
{
    public static void QueueLeaderboardUpload(string leaderboardName, int score, Il2CppStructArray<int> details, bool isFriendsLb) {}
    public static void UploadLeaderboardScore(string leaderboardName, int score, Il2CppStructArray<int> details, bool isFriendsLb) {}
    public static void DownloadLeaderboardEntries() {}
}

public static class MyInputManager
{
    public static string MoveVertical => "Vertical";
    public static string MoveHorizontal => "Horizontal";
    public static string Interact => "Interact";
    public static string Jump => "Jump";
    public static string Slide => "Slide";
    public static Rewired.Player Player;
    public static Rewired.Player GetPlayer() => Player;
}

namespace Assets.Scripts.Saves___Serialization.Progression.Achievements
{
    public class UnlockableBase : UnityEngine.Object {}
}

public class CharacterData : Assets.Scripts.Saves___Serialization.Progression.Achievements.UnlockableBase
{
    internal bool Masked;
    public bool IsBlackedOutInCharacterSelectionScreen() => Masked;
}

public class CharacterMenu : Window
{
    public MyButtonCharacter selectedButton { get; set; }
}

public class MyButtonCharacter : MyButton
{
    public CharacterData characterData { get; set; }
}

public class UnlocksExtraInformation : MonoBehaviour
{
    public UnlocksExtraInformation() : base(System.IntPtr.Zero) {}
    internal CharacterData Shown;
    internal int Refreshes;
    public void TrySetInfo(Assets.Scripts.Saves___Serialization.Progression.Achievements.UnlockableBase unlockable)
    {
        Shown = (CharacterData)unlockable;
        Refreshes++;
    }
}

namespace Assets.Scripts.Saves___Serialization.Progression.Stats
{
    public class DamageSource
    {
        public string damageSource { get; set; }
        public float damage { get; set; }
        public Texture GetIcon() => new Texture();
    }
    public static class RunStats
    {
        public static Il2CppSystem.Collections.Generic.Dictionary<string,DamageSource> damageSources { get; set; }
    }
}
namespace Assets.Scripts.UI.Localization
{
    public static class LocalizationUtility
    {
        public static string GetLocalizedDamageSource(string source) => source;
    }
}

namespace Assets.Scripts.Saves___Serialization.SaveFiles.Configs.ConfigSettingsTypes
{
    public class CFVisualsSettings { public int warning_color { get; set; } }
}

public enum EHpBarColor { Red, White, Yellow, Blue, Magenta }
namespace Assets.Scripts.Utility
{
    public static class MyColorUtility
    {
        public static Color GetWarningColor(EHpBarColor color) => new Color(.25f, (int)color / 5f, .5f, 1f);
    }
}

public class Outline : MonoBehaviour
{
    public Outline() : base(System.IntPtr.Zero) {}
    public enum Mode { OutlineAll, OutlineVisible, OutlineHidden, OutlineAndSilhouette, SilhouetteOnly }
    public Mode OutlineMode { get; set; }
    public Color OutlineColor { get; set; }
    public float OutlineWidth { get; set; }
}

namespace Assets.Scripts.Actors.Enemies
{
    public class Enemy : MonoBehaviour
    {
        public Enemy() : base(System.IntPtr.Zero) {}
        public Renderer renderer { get; set; }
        public Outline outline { get; set; }
        internal bool Dying;
        public bool IsDeadOrDyingNextFrame() => Dying;
    }
}
