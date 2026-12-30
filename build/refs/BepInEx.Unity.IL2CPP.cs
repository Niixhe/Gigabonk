namespace BepInEx.Unity.IL2CPP;
public abstract class BasePlugin
{
    public Logging.ManualLogSource Log { get; } = new();
    public Configuration.ConfigFile Config { get; } = new();
    public abstract void Load();
    public T AddComponent<T>() => default;
}
