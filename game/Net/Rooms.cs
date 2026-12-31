namespace Village;

/// <summary>
/// The room of a map (rooms.js): what is said in a Matrix room, read and written
/// as the member, straight from their homeserver.
///
/// Only plain messages are shown, as plain text: the `body` of an event, never
/// its HTML. The addresses in it are told apart (Links.cs), and so is the picture
/// a message carries: the page makes links and an image of them. An edit, a
/// reaction or a state change is passed by, an encrypted room shows nothing.
///
/// An event is whatever its sender made it: each field is looked at before it is
/// taken for anything (Of). Nothing here touches the page.
/// </summary>
public static class Rooms
{
    /// <summary>The longest line of the log, in characters.</summary>
    public const int LineLength = 400;
    /// <summary>The longest text above a head: the engine folds it over three lines.</summary>
    public const int BubbleLength = 120;
    /// <summary>The longest message sent, in characters.</summary>
    public const int SentLength = 2000;

    private static readonly Phrases s_files = new Phrases(Rows.Of("m.image", "picture", "m.video", "video", "m.audio", "sound", "m.file", "file"));

    /// <summary>A field of what the homeserver gave, or null where that is no object, or has none by that name.</summary>
    internal static object? Of(object? item, string key) => NetPage.IsRecord(item) ? Js.FieldOf<object>(item, key) : null;

    /// <summary>A reply without the lines it starts with: those it answers, each after ">", then an empty one.</summary>
    private static string Unquoted(string body)
    {
        Rows<string> lines = Js.Split(body, "\n");
        int last = lines.Count - 1, from = 0;
        while (from < last && Js.Starts(lines[from], ">"))
        {
            from++;
        }

        return from == 0 ? body : lines.From(from < last && lines[from] == "" ? from + 1 : from).Join("\n");
    }

    /// <summary>
    /// The picture a message carries, or null: another kind of message, or a
    /// picture sealed for an encrypted room.
    /// </summary>
    private static SentImage? Picture(object? content, string body)
    {
        object? kind = Of(content, "msgtype"), info = Of(content, "info"), url = Of(content, "url"), file = Of(content, "filename");
        bool film = NetPage.Same(kind, "m.video") && NetPage.Same(Of(info, "fi.mau.gif"), true);
        if (!(film || NetPage.Same(kind, "m.image")) || !Js.IsString(url))
        {
            return null;
        }

        bool moves = film || NetPage.Same(Of(info, "mimetype"), "image/gif")
            || NetPage.Same(Of(info, "is_animated"), true) || NetPage.Same(Of(info, "org.matrix.msc4230.is_animated"), true);
        double? width = Side(Of(info, "w")), height = Side(Of(info, "h"));
        bool named = Js.IsString(file) && !NetPage.Same(file, Of(content, "body"));
        return new SentImage(Js.As<string>(url), height == null ? null : width, width == null ? null : height,
            Account.OneLine(named ? file : body, LineLength), named ? Account.OneLine(body, LineLength) : "", moves, film);
    }

    private static double? Side(object? value)
    {
        double side = Js.IsInteger(value) ? Js.As<double>(value) : 0;
        return side > 0 && side <= 100000 ? side : null;
    }

    /// <summary>
    /// What an event of a room says, or null for anything that is not a message
    /// to show: another kind of event, an edit, a message taken back. With a
    /// picture, the text is what stands for it in words, and the links are those
    /// of its own words, or of the text for a film without any: its body is the
    /// page it was found on.
    /// </summary>
    public static RoomLine? Line(object? said)
    {
        object? id = Of(said, "event_id"), sender = Of(said, "sender"), content = Of(said, "content"), written = Of(content, "body");
        if (!NetPage.Same(Of(said, "type"), "m.room.message") || !Js.IsString(id) || !Js.IsString(sender) || !Js.IsString(written))
        {
            return null;
        }

        object? relation = Of(content, "m.relates_to");
        // An edit comes as a message of its own, about an earlier one
        if (NetPage.Same(Of(relation, "rel_type"), "m.replace"))
        {
            return null;
        }

        string body = Js.As<string>(written);
        if (NetPage.IsRecord(Of(relation, "m.in_reply_to")))
        {
            body = Unquoted(body);
        }

        object? kind = Of(content, "msgtype");
        string file = s_files.Of(Js.TextOf(kind));
        string words;
        if (NetPage.Same(kind, "m.text") || NetPage.Same(kind, "m.notice") || NetPage.Same(kind, "m.emote"))
        {
            words = body;
        }
        else if (file != "")
        {
            words = "[" + file + "] " + body;
        }
        else
        {
            return null;
        }

        string text = Account.OneLine(words, LineLength);
        if (text == "")
        {
            return null;
        }

        double at = Js.Number(Of(said, "origin_server_ts"));
        SentImage? image = Picture(content, body);
        string linked = image == null || (image.Words == "" && image.Film) ? words : image.Words == "" ? "" : body;
        return new RoomLine(Js.As<string>(id), Js.As<string>(sender), text, Js.IsFinite(at) ? at : 0, NetPage.Same(kind, "m.emote"),
            Links.In(Account.OneLine(linked, double.PositiveInfinity)), image);
    }

    /// <summary>What a line becomes above its speaker's head.</summary>
    public static string Bubble(string text)
    {
        return Account.OneLine(text, BubbleLength);
    }
}
