using System;
using Transpose;
using Transpose.Core;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>A video of YouTube: its id, from which second, and whether it is a short.</summary>
public sealed class VideoLink
{
    public readonly string Id;
    public readonly double From;
    public readonly bool Tall;
    public VideoLink(string id, double from, bool tall) { Id = id; From = from; Tall = tall; }
}

/// <summary>
/// The YouTube video a line of the room links to (video.js).
///
/// The page asks YouTube nothing by itself: the title and the picture of a video come from the village's
/// own server (live.py), and YouTube's player is loaded for whoever presses play, not before. It is the
/// one of youtube-nocookie.com, the only other site this page may frame (Caddyfile).
///
/// Only an id and a time are taken out of a link, and an address is made anew from them: nothing else of
/// what someone wrote reaches YouTube.
/// </summary>
public static class Video
{
    private static readonly es5.RegExp s_hosts = new es5.RegExp("^(?:(?:www|m|music)\\.)?(youtu\\.be|youtube\\.com|youtube-nocookie\\.com)$");
    private static readonly es5.RegExp s_id = new es5.RegExp("^[A-Za-z0-9_-]{11}$");
    private static readonly es5.RegExp s_time = new es5.RegExp("^(?:(\\d{1,2})h)?(?:(\\d{1,3})m)?(?:(\\d{1,5})s?)?$");
    /// <summary>youtube.com/[one of these]/[id].</summary>
    private static readonly Rows<string> s_paths = Rows.Of("shorts", "live", "embed", "v");

    /// <summary>What an expression finds in a text, the whole of it first. Empty when it finds nothing.</summary>
    [Template("({expression}.exec({text}) ?? [])")]
    private static extern Rows<string?> Exec(es5.RegExp expression, string text);

    /// <summary>A time as YouTube writes it, 90, 90s or 1h2m3s, in seconds. 0 for anything else.</summary>
    private static double Seconds(string? time)
    {
        Rows<string?> found = Exec(s_time, time ?? "");
        if (found.Count == 0)
        {
            return 0;
        }

        return (Js.Number(found[1] ?? "0") * 3600) + (Js.Number(found[2] ?? "0") * 60) + Js.Number(found[3] ?? "0");
    }

    /// <summary>The video an address leads to, or null. Throws when it is no address.</summary>
    private static VideoLink? VideoAt(string href)
    {
        Dom.URL url = new Dom.URL(href);
        string? host = Exec(s_hosts, url.hostname)[1];
        if (host == null)
        {
            return null;
        }

        Rows<string> path = Js.Split(url.pathname, "/");
        string? first = path[1], id = null;
        if (host == "youtu.be")
        {
            id = first;
        }
        else if (first == "watch")
        {
            id = url.searchParams.get("v");
        }
        else if (first != null && s_paths.Has(first))
        {
            id = path[2];
        }

        // embed/videoseries is a playlist, and as long as an id
        if (id == null || !s_id.test(id) || id == "videoseries")
        {
            return null;
        }

        return new VideoLink(id, Seconds(url.searchParams.get("t") ?? url.searchParams.get("start")), first == "shorts");
    }

    /// <summary>The first video among the addresses of a line (the `href` of each of its links), or null.</summary>
    public static VideoLink? VideoOf(Rows<string> hrefs)
    {
        for (int i = 0; i < hrefs.Count; i++)
        {
            VideoLink? video = VideoAt(hrefs[i]);
            if (video != null)
            {
                return video;
            }
        }

        return null;
    }

    /// <summary>The address of YouTube's player for a video, which starts by itself.</summary>
    public static string PlayerOf(VideoLink video)
    {
        return "https://www.youtube-nocookie.com/embed/" + video.Id + "?autoplay=1&playsinline=1&rel=0" + (video.From != 0 ? "&start=" + Js.Text(video.From) : "");
    }

    [Template("new Blob([Uint8Array.from(atob({picture}), (letter) => letter.charCodeAt(0))], { type: \"image/jpeg\" })")]
    private static extern Dom.Blob Jpeg(string picture);

    /// <summary>The picture of a video as live.py hands it, a JPEG in base64, or null.</summary>
    public static Dom.Blob? StillOf(object? picture)
    {
        if (!Js.IsString(picture) || Js.As<string>(picture) == "")
        {
            return null;
        }

        try
        {
            return Jpeg(Js.As<string>(picture));
        }
        catch
        {
            return null;
        }
    }
}
