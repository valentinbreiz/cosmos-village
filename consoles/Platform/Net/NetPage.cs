using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;

namespace Village;

/// <summary>What the network's part asks of a browser (web/src/Platform/Net/NetPage.cs), on a console: with the same results.</summary>
internal static class NetPage
{
    /// <summary>What the servers are told of who asks.</summary>
    public const string Program = "CosmosVillage (console)";
    /// <summary>The page of the village: what is asked beside it is asked of there.</summary>
    public static string Site = "https://chat.gocosmos.org/village/";
    /// <summary>Why nothing came the last time (Wires), 0 once something did.</summary>
    public static int LastError;

    private static readonly SiteStorage s_storage = new SiteStorage();
    private static int s_pictures;

    /// <summary>This machine itself: a trial.</summary>
    public static bool IsHere(string host) => host is "localhost" or "127.0.0.1";

    /// <summary>An address with no server in it is one beside the page.</summary>
    public static Task<HttpAnswer> Fetch(object address, HttpOptions options)
    {
        string asked = (string)address;
        return Http.Fetch(new WebAddress(asked.Contains("://") ? asked : Site + asked), options);
    }

    /// <summary>Until when an answer is waited for.</summary>
    public static object Timeout(double ms) => Stage.Now() + ms;
    public static object Beside(string name) => Site + name;
    public static string LiveAddress() => "ws" + Site.Substring("http".Length) + "live";

    public static object JsonHeaders()
    {
        PlainObject headers = new PlainObject();
        headers["Content-Type"] = "application/json";
        return headers;
    }

    public static object Bearer(object? headers, string token)
    {
        PlainObject proof = new PlainObject();
        proof["Authorization"] = "Bearer " + token;
        return Plains.Both(headers, proof);
    }

    /// <summary>A name for that picture, which an image loads it by.</summary>
    public static string AddressOf(PastedFile blob)
    {
        string name = "blob:net-" + ++s_pictures;
        Photo.Unpacked.Set(name, blob.Data);
        return name;
    }

    public static void LetGo(string address) => Photo.Unpacked.Drop(address);

    /// <summary>encodeURIComponent.</summary>
    public static string Encoded(string text)
    {
        StringBuilder made = new StringBuilder();
        foreach (byte letter in Encoding.UTF8.GetBytes(text))
        {
            if (char.IsAsciiLetterOrDigit((char)letter) || "-_.!~*'()".Contains((char)letter))
            {
                made.Append((char)letter);
            }
            else
            {
                made.Append('%').Append(letter.ToString("X2", CultureInfo.InvariantCulture));
            }
        }

        return made.ToString();
    }

    /// <summary>x.toString(36), with ten digits after the point at most: what a name for a message is made of.</summary>
    public static string Base36(double x)
    {
        const string Digits = "0123456789abcdefghijklmnopqrstuvwxyz";
        const int Most = 10;
        long whole = (long)x;
        double rest = x - whole;
        StringBuilder made = new StringBuilder();
        do
        {
            made.Insert(0, Digits[(int)(whole % 36)]);
            whole /= 36;
        }
        while (whole > 0);

        for (int i = 0; i < Most && rest > 0; i++)
        {
            made.Append(i == 0 ? "." : "").Append(Digits[(int)(rest * 36)]);
            rest = (rest * 36) - Math.Floor(rest * 36);
        }

        return made.ToString();
    }

    public static SiteStorage Storage() => s_storage;

    public static bool Same(object? a, object? b) => a is double or int ? b is double or int && Js.Number(a) == Js.Number(b) : a == null ? b == null : a.Equals(b);
    public static bool Missing(object? x) => x == null;
    public static bool IsRecord(object? x) => Js.IsObject(x) && !Js.IsArray(x);

    /// <summary>
    /// Date.parse, of the date a server gives: "Thu, 31 Dec 2026 04:25:37 GMT". Not by .NET, which wants to know the zones
    /// for it, and with them the directories, that a 3DS has not.
    /// </summary>
    public static double DateOf(string? text)
    {
        const string Months = "JanFebMarAprMayJunJulAugSepOctNovDec";
        string[] words = (text ?? "").Split(' ', ':');
        int month = words.Length == 8 && words[2].Length == 3 ? Months.IndexOf(words[2], StringComparison.Ordinal) : -1;
        if (month < 0 || month % 3 != 0 || words[7] != "GMT" || !Whole(words[1], 1, 31, out int day) || !Whole(words[3], 1970, 9999, out int year)
            || !Whole(words[4], 0, 23, out int hour) || !Whole(words[5], 0, 59, out int minute) || !Whole(words[6], 0, 60, out int second) || day > DateTime.DaysInMonth(year, (month / 3) + 1))
        {
            return double.NaN;
        }

        return (new DateTime(year, (month / 3) + 1, day, hour, minute, 0) - DateTime.UnixEpoch).TotalMilliseconds + (second * 1000);
    }

    private static bool Whole(string text, int least, int most, out int number) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number) && number >= least && number <= most;

    /// <summary>Nobody waits for that one: what goes wrong in it is written down.</summary>
    public static async void Loose(Task task)
    {
        try
        {
            await task;
        }
        catch (Exception error)
        {
            Stage.Say("error: " + error);
        }
    }
}
