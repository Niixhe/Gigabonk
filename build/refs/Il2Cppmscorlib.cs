namespace Il2CppSystem
{
    public class Object : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase
    {
        public Object() : base(System.IntPtr.Zero) {}
    }
}
namespace Il2CppSystem.Collections.Generic
{
public class List<T>
{
    readonly System.Collections.Generic.List<T> values = new();
    public int Count => values.Count;
    public T this[int index] => values[index];
    public void Clear() => values.Clear();
    public void Add(T value) => values.Add(value);
}
}
namespace Il2CppSystem.Collections.Generic
{
    public class KeyValuePair<TKey,TValue>
    {
        public TKey Key { get; set; }
        public TValue Value { get; set; }
    }
    public class Dictionary<TKey,TValue>
    {
        readonly System.Collections.Generic.Dictionary<TKey,TValue> data = new();
        public TValue this[TKey key] { get => data[key]; set => data[key] = value; }
        public Enumerator GetEnumerator() => new Enumerator(data);
        public class Enumerator
        {
            System.Collections.Generic.Dictionary<TKey,TValue>.Enumerator iter;
            internal Enumerator(System.Collections.Generic.Dictionary<TKey,TValue> data) => iter = data.GetEnumerator();
            public bool MoveNext() => iter.MoveNext();
            public KeyValuePair<TKey,TValue> Current => new() { Key = iter.Current.Key, Value = iter.Current.Value };
        }
    }
}
