using System;
using System.IO;
#if !CTR
using System.IO.Compression;
#endif

namespace Village;

/// <summary>zlib for the tapes and the pictures of a check. The .NET of a 3DS has none: the artist's own reads there, and nothing is made smaller.</summary>
internal static class Zip
{
#if CTR
    private sealed class All : Inflate.Taker
    {
        public readonly MemoryStream Bytes = new MemoryStream();

        public override void Take(ReadOnlySpan<byte> bytes) => Bytes.Write(bytes);
    }

    public static byte[] Unpack(byte[] packed)
    {
        All all = new All();
        Inflate.Read(packed, all);
        return all.Bytes.ToArray();
    }

    public static byte[] Pack(byte[] bytes)
    {
        const int most = 65535;
        MemoryStream packed = new MemoryStream();
        packed.Write(new byte[] { 0x78, 0x01 });
        for (int at = 0; at < bytes.Length; at += most)
        {
            int length = Math.Min(most, bytes.Length - at);
            packed.Write(new[] { (byte)(at + length == bytes.Length ? 1 : 0), (byte)length, (byte)(length >> 8), (byte)~length, (byte)(~length >> 8) });
            packed.Write(bytes, at, length);
        }

        uint low = 1, high = 0;
        foreach (byte one in bytes)
        {
            low = (low + one) % 65521;
            high = (high + low) % 65521;
        }

        packed.Write(new[] { (byte)(high >> 8), (byte)high, (byte)(low >> 8), (byte)low });
        return packed.ToArray();
    }
#else
    public static byte[] Unpack(byte[] packed)
    {
        using ZLibStream from = new ZLibStream(new MemoryStream(packed), CompressionMode.Decompress);
        using MemoryStream to = new MemoryStream();
        from.CopyTo(to);
        return to.ToArray();
    }

    public static byte[] Pack(byte[] bytes)
    {
        using MemoryStream packed = new MemoryStream();
        using (ZLibStream zip = new ZLibStream(packed, CompressionLevel.Fastest, true))
        {
            zip.Write(bytes);
        }

        return packed.ToArray();
    }
#endif
}
