using System;
using System.Threading.Tasks;
using Transpose;

namespace Village;

public static partial class Atlas
{
    /// <summary>A Uint8Array.</summary>
    [External, Name("Uint8Array")]
    public sealed class Octets
    {
        [Template("new Uint8Array({size})")] public extern Octets(int size);
        [Name("length")] public extern int Count { get; }
        public extern int this[int index] { get; set; }
    }
}

public static partial class Atlas
{
    /// <summary>
    /// What only the browser has, one expression each. Its promises are said to be
    /// tasks, to be awaited on the spot: ToTask would put other words on what fails.
    /// </summary>
    private static class Own
    {
        [Template("String({url}).split(/[?#]/, 1)[0].endsWith(\".vtex.bin\")")] public static extern bool IsPacked(string? url);
        /// <summary>Four bytes of the header, the lowest first.</summary>
        [Template("new DataView({bytes}.buffer, {bytes}.byteOffset, 20).getUint32({at}, true)")] public static extern double Unsigned(Octets bytes, int at);
        [Template("fetch({url})")] public static extern Task<object> Fetch(string url);
        [Template("{answer}.ok")] public static extern bool IsOk(object answer);
        [Template("{answer}.status")] public static extern double Status(object answer);
        [Template("{answer}.arrayBuffer()")] public static extern Task<object> Buffer(object answer);
        [Template("new Uint8Array({buffer})")] public static extern Octets Bytes(object buffer);
        [Template("URL.createObjectURL(new Blob([{png}], { type: \"image/png\" }))")] public static extern string Address(Octets png);
        [Template("Promise.all({promises})")] public static extern Task<Rows<string>> All(Rows<object> promises);
    }
}

public static partial class Atlas
{
    /// <summary>The same of several: address -> address to load. Fails as soon as one does.</summary>
    public static async Task<Table<string, string>> ResolvePreviewImages(Rows<string?> urls)
    {
        Rows<string> wanted = new Group<string>(Js.As<Rows<string>>(urls.Where(url => url != null && url != ""))).Items();
        Rows<string> found = await Own.All(wanted.Map<object>(url => ResolveImageUrl(url).ToPromise()));
        Table<string, string> images = new Table<string, string>();
        for (int i = 0; i < wanted.Count; i++)
        {
            images.Set(wanted[i], found[i]);
        }

        return images;
    }
}
