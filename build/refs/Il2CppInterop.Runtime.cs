namespace Il2CppInterop.Runtime.InteropTypes;
public class Il2CppObjectBase
{
    public Il2CppObjectBase(System.IntPtr pointer) {}
    public T TryCast<T>() where T : Il2CppObjectBase => this as T;
}
