using System;
using System.Globalization;
using System.Threading.Tasks;

namespace Village;

public static partial class Atlas
{
    /// <summary>Bytes: a Uint8Array.</summary>
    public sealed class Octets
    {
        internal readonly byte[] Data;
        public Octets(int size) { Data = new byte[size]; }
        internal Octets(byte[] data) { Data = data; }
        public int Count => Data.Length;
        public int this[int index] { get => Data[index]; set => Data[index] = (byte)value; }
    }

    private static class Own
    {
        public static bool IsPacked(string? url) => !Stage.IsFolded && url != null && url.Split('?', '#')[0].EndsWith(".vtex.bin", StringComparison.Ordinal);
        public static double Unsigned(Octets bytes, int at) => BitConverter.ToUInt32(bytes.Data, at);
        public static async Task<object> Fetch(string url) => await Stage.Files(url) ?? (object)false;
        public static bool IsOk(object answer) => answer is byte[];
        public static double Status(object answer) => 404;
        public static Task<object> Buffer(object answer) => Task.FromResult(answer);
        public static Octets Bytes(object buffer) => new Octets((byte[])buffer);

        /// <summary>Kept under a name of its own, for the one picture that is loaded from there.</summary>
        public static string Address(Octets png)
        {
            string name = "blob:" + png.Count.ToString(CultureInfo.InvariantCulture);
            Photo.Unpacked.Set(name, png.Data);
            return name;
        }
    }
}
