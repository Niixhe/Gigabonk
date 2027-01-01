namespace Il2CppInterop.Runtime.InteropTypes
{
    public class Il2CppObjectBase
    {
        public Il2CppObjectBase(System.IntPtr pointer) {}
        public T TryCast<T>() where T : Il2CppObjectBase => this as T;
    }
}

namespace Il2CppInterop.Runtime.InteropTypes.Arrays
{
    public class Il2CppStructArray<T> where T : unmanaged {}
}
