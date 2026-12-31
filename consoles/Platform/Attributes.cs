// The words of Transpose the common code is written with. To .NET they only say something about a field.
namespace Transpose
{
    /// <summary>What a field is called in JSON.</summary>
    [System.AttributeUsage(System.AttributeTargets.All)]
    public sealed class NameAttribute : System.Attribute
    {
        public string Name { get; }
        public NameAttribute(string name) { Name = name; }
    }

    /// <summary>A plain object of JSON. make-literals.py writes how each is read (Literals.g.cs).</summary>
    [System.AttributeUsage(System.AttributeTargets.All)]
    public sealed class ObjectLiteralAttribute : System.Attribute { }

    [System.AttributeUsage(System.AttributeTargets.All)]
    public sealed class IgnoreGenericAttribute : System.Attribute { }
}

namespace Transpose.Core
{
    /// <summary>What is asked of the machine and comes later.</summary>
    public readonly struct Promise<T>
    {
        private readonly System.Threading.Tasks.Task<T> _task;
        public Promise(System.Threading.Tasks.Task<T> task) { _task = task; }
        public System.Threading.Tasks.Task<T> ToTask() => _task;
    }

    /// <summary>What the common code has of the types of JavaScript itself.</summary>
    public static class es5
    {
        /// <summary>Bytes of the network.</summary>
        public sealed class ArrayBuffer
        {
            internal readonly byte[] Data;
            public ArrayBuffer(byte[] data) { Data = data; }
            public int byteLength => Data.Length;
            public ArrayBuffer slice(int from) => new ArrayBuffer(System.MemoryExtensions.AsSpan(Data, from).ToArray());
        }
    }
}
