using System;
using Transpose;
using Transpose.Core;

namespace Village;

/// <summary>
/// The music of the club (music.js): the panel one opens in the Studio (MusicPanel), YouTube's player in
/// it (MusicPlayer), and the lights (Club.cs) while something plays.
///
/// What plays is the live server's to say (live.py): which video, how long ago it began, and what comes
/// next. Each page plays it by itself from where it is by now, so that everyone hears the same thing at
/// the same time, or within a second or two of it. Nothing is asked of YouTube before a member presses
/// Listen or adds a video: until then YouTube does not know they are there. Its player stays in sight, as
/// YouTube asks of whoever shows one.
///
/// A page speaks to the player with messages, those YouTube's own script sends; that script itself is not
/// loaded, the page's policy has no room for one from elsewhere. The page cannot hear the sound: the
/// lights keep a beat of their own.
///
/// The cinema has the same panel and the same player (Film.cs): what differs between the two is said by
/// PanelPlace.
/// </summary>
public static class Music
{
    public const string Site = "https://www.youtube-nocookie.com";
    /// <summary>Further than that from the others (s), the player is sent to where they are.</summary>
    public const double Apart = 1.5;
    /// <summary>And not again before (ms): it takes a moment to load, and an advertisement goes on whatever it is told.</summary>
    public const double AgainMs = 8000;
    /// <summary>The state YouTube gives a player that plays.</summary>
    public const double Playing = 1;

    private static readonly es5.RegExp s_address = new es5.RegExp("^https?:\\/\\/", "i");

    /// <summary>The id of the video somebody pasted the address of, with or without its https://, or null.</summary>
    public static string? TrackOf(object? text)
    {
        string words = text == null ? "" : PlacesPage.Trim(Js.TextOf(text));
        if (words == "")
        {
            return null;
        }

        Rows<string> ways = Rows.Of(words, "https://" + words);
        for (int i = 0; i < ways.Count; i++)
        {
            if (!s_address.test(ways[i]))
            {
                continue;
            }

            try
            {
                VideoLink? video = Video.VideoOf(Rows.Of(ways[i]));
                return video == null ? null : video.Id;
            }
            catch
            {
                // Not an address
            }
        }

        return null;
    }

    /// <summary>The address of the player for a video, `into` milliseconds after it began. It takes whole seconds, and about one to load.</summary>
    public static string PlayerFor(string id, double into, string origin)
    {
        return Site + "/embed/" + id + "?autoplay=1&playsinline=1&rel=0&controls=0&disablekb=1&enablejsapi=1&origin=" + PlacesPage.Encode(origin)
            + (into >= 1000 ? "&start=" + Js.Text(Math.Floor(into / 1000) + 1) : "");
    }

    /// <summary>
    /// Where the player is to be sent, in seconds, or null to leave it alone. `heard` is what it last said;
    /// `began` when the video began for everyone; `sent` when it was last sent somewhere.
    /// </summary>
    public static double? CatchUp(PlayerHeard heard, double began, double sent, double now)
    {
        if (heard.State != Playing || heard.Live || !Js.IsFinite(heard.Time))
        {
            return null;
        }

        if (now - sent < AgainMs)
        {
            return null;
        }

        double wanted = (now - began) / 1000, there = heard.Time + ((now - heard.At) / 1000);
        if (Math.Abs(wanted - there) <= Apart)
        {
            return null;
        }

        // Others are at its end: there is nothing left to go to
        if (Js.Truthy(heard.Duration) && wanted > heard.Duration - 1)
        {
            return null;
        }

        return Math.Max(0, wanted);
    }

    /// <summary>Why a list was not changed, wherever it is of: what the live server answers, and the words for it. A new one each time.</summary>
    public static Table<string, string> NotChanged()
    {
        Table<string, string> words = new Table<string, string>();
        words.Set("unknown", "YouTube has no such video, or it may not be played on other sites.");
        words.Set("full", "The list is full: take one off, or wait for the next.");
        words.Set("slow down", "Too fast: wait a moment.");
        words.Set("unreachable", "No answer: try again in a moment.");
        return words;
    }

    /// <summary>The panel of the club, in the Studio (makeMusic).</summary>
    public static MusicPanel MakeMusic(PanelPage page)
    {
        Table<string, string> notChanged = NotChanged();
        notChanged.Set("refused", "You may not change the music in this village.");
        notChanged.Set("lost", "Only from inside the Studio.");
        notChanged.Set("off", "There is no music in this village.");
        PanelPlace club = new PanelPlace(
            box: "village-music", volumeKey: "village.music.volume", volume: 50,
            begins: (map, began) => Club.Light(map, began), ends: () => Club.Unlight(),
            listen: new PanelWords("Listen", "Hear what plays, from YouTube"),
            stop: new PanelWords("Stop", "Stop the sound here. The others go on listening"),
            guest: "Sign in to the chat to choose the music.",
            notChanged: notChanged);
        club.LightsKey = "village.music.lights";
        return MakePanel(club, page);
    }

    /// <summary>The same for the place `where` says.</summary>
    public static MusicPanel MakePanel(PanelPlace where, PanelPage page) => new MusicPanel(where, page);
}
