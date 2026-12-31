using System;
using System.Threading.Tasks;
using Transpose;

namespace Village;

/// <summary>
/// The atlas of the artwork (engine/VillageAtlasProtection.js), a PNG that is
/// scrambled on the site. That hides it from whoever looks for pictures: it is
/// no secret, and lets nobody in or out.
/// </summary>
public static partial class Atlas
{
    /// <summary>What comes before the picture: eight letters, its length, its sum, its seed.</summary>
    private const int Header = 20;
    private const double Most = 16 * 1024 * 1024;

    private static readonly Rows<int> s_magic = Rows.Of(86, 76, 84, 69, 88, 48, 48, 49);
    private static readonly Rows<int> s_pngSignature = Rows.Of(137, 80, 78, 71, 13, 10, 26, 10);
    /// <summary>The address of an atlas -> that of its picture, asked for once in the life of the page.</summary>
    private static readonly Table<string, Task<string>> s_imageUrls = new Table<string, Task<string>>();

    public static bool IsProtectedVillageAtlas(string? url) => Own.IsPacked(url);

    /// <summary>The PNG in such a file. Throws for any other, and for one that is damaged.</summary>
    public static Octets DecodeVillageAtlas(Octets encoded)
    {
        if (encoded.Count < 44 || !StartsWith(encoded, s_magic))
        {
            throw new Exception("Unsupported Village atlas package.");
        }

        double length = Own.Unsigned(encoded, 8);
        if (length < 24 || length > Most || length != encoded.Count - Header)
        {
            throw new Exception("Invalid Village atlas size.");
        }

        int seed = Js.Int(Own.Unsigned(encoded, 16));
        int checksum = unchecked((int)2166136261);
        Octets png = new Octets(Js.Int(length));
        int from = Header;
        for (int i = 0; i < length; i++)
        {
            seed ^= seed << 13;
            seed ^= seed >>> 17;
            seed ^= seed << 5;
            int octet = encoded[from] ^ (seed & 255);
            from++;
            png[i] = octet;
            checksum = Js.Imul(checksum ^ octet, 16777619);
        }

        if (Js.Unsigned(checksum) != Own.Unsigned(encoded, 12) || !StartsWith(png, s_pngSignature))
        {
            throw new Exception("The Village atlas package is damaged.");
        }

        return png;
    }

    private static bool StartsWith(Octets bytes, Rows<int> start)
    {
        for (int i = 0; i < start.Count; i++)
        {
            if (bytes[i] != start[i])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The address to load that picture from: its own, or that of the decoded atlas.</summary>
    public static Task<string> ResolveImageUrl(string url)
    {
        if (!IsProtectedVillageAtlas(url))
        {
            return Task.FromResult(url);
        }

        Task<string>? existing = s_imageUrls.Get(url);
        if (existing != null)
        {
            return existing;
        }

        Task<string> pending = Ask(url);
        s_imageUrls.Set(url, pending);
        return pending;
    }

    private static async Task<string> Unpack(string url)
    {
        object response = await Own.Fetch(url);
        if (!Own.IsOk(response))
        {
            throw new Exception("Unable to load Village atlas (" + Js.Text(Own.Status(response)) + ").");
        }

        object buffer = await Own.Buffer(response);
        return Own.Address(DecodeVillageAtlas(Own.Bytes(buffer)));
    }

    /// <summary>One that did not come is asked for again the next time.</summary>
    private static async Task<string> Ask(string url)
    {
        try
        {
            return await Unpack(url);
        }
        catch (Exception)
        {
            s_imageUrls.Drop(url);
            throw;
        }
    }
}
