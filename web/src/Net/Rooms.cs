using Transpose;
using Transpose.Core;

namespace Village;

/// <summary>
/// The room of a map (rooms.js): what is said in a Matrix room, read and written
/// as the member, straight from their homeserver.
///
/// Only plain messages are shown, as plain text: the `body` of an event, never
/// its HTML. The addresses in it are told apart (Links.cs), and so is the picture
/// a message carries: the page makes links and an image of them. An edit, a
/// reaction or a state change is passed by, an encrypted room shows nothing.
/// Nothing here touches the page.
/// </summary>
public static class Rooms
{
    /// <summary>The longest line of the log, in characters.</summary>
    public const int LineLength = 400;
    /// <summary>The longest text above a head: the engine folds it over three lines.</summary>
    public const int BubbleLength = 120;
    /// <summary>The longest message sent, in characters.</summary>
    public const int SentLength = 2000;

    /// <summary>The lines a reply starts with: those it answers, each after "> ", then an empty one.</summary>
    private static readonly es5.RegExp s_quoted = new es5.RegExp(@"^(?:> ?[^\n]*\n)+\n?", "u");
    private static readonly object s_files = Files();

    [Template("({ \"m.image\": \"picture\", \"m.video\": \"video\", \"m.audio\": \"sound\", \"m.file\": \"file\" })")] private static extern object Files();

    /// <summary>
    /// The picture a message carries, or null: another kind of message, or a
    /// picture sealed for an encrypted room.
    /// </summary>
    private static SentImage? Picture(RoomContent content, string body)
    {
        bool film = NetPage.Same(content.MsgType, "m.video") && NetPage.Same(NetPage.Of(content.Info, "fi.mau.gif"), true);
        if (!(film || NetPage.Same(content.MsgType, "m.image")) || !Js.IsString(content.Url))
        {
            return null;
        }

        bool moves = film || NetPage.Same(content.Info?.MimeType, "image/gif")
            || NetPage.Same(content.Info?.IsAnimated, true) || NetPage.Same(NetPage.Of(content.Info, "org.matrix.msc4230.is_animated"), true);
        double? width = Side(content.Info?.W), height = Side(content.Info?.H);
        bool named = Js.IsString(content.FileName) && !NetPage.Same(content.FileName, content.Body);
        return new SentImage(Js.As<string>(content.Url), height == null ? null : width, width == null ? null : height,
            Account.OneLine(named ? content.FileName : body, LineLength), named ? Account.OneLine(body, LineLength) : "", moves, film);
    }

    private static double? Side(object? value)
    {
        double side = Js.As<double>(value);
        return Js.IsInteger(value) && side > 0 && side <= 100000 ? side : null;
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
        if (!NetPage.IsRecord(said))
        {
            return null;
        }

        RoomEvent happened = Js.As<RoomEvent>(said);
        if (!NetPage.Same(happened.Type, "m.room.message") || !Js.IsString(happened.EventId) || !Js.IsString(happened.Sender) || !NetPage.IsRecord(happened.Content))
        {
            return null;
        }

        RoomContent content = Js.As<RoomContent>(happened.Content);
        if (!Js.IsString(content.Body))
        {
            return null;
        }

        object? relation = NetPage.Of(content, "m.relates_to");
        bool related = NetPage.IsRecord(relation);
        // An edit comes as a message of its own, about an earlier one
        if (related && NetPage.Same(Js.As<RoomContent>(relation).RelType, "m.replace"))
        {
            return null;
        }

        string body = Js.As<string>(content.Body);
        if (related && NetPage.IsRecord(NetPage.Of(relation, "m.in_reply_to")))
        {
            body = NetPage.Replace(body, s_quoted, "");
        }

        object? kind = content.MsgType;
        string words;
        if (NetPage.Same(kind, "m.text") || NetPage.Same(kind, "m.notice") || NetPage.Same(kind, "m.emote"))
        {
            words = body;
        }
        else if (NetPage.Owns(s_files, kind))
        {
            words = "[" + Js.Field<string>(s_files, Js.As<string>(kind)) + "] " + body;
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

        double at = Js.Number(happened.At);
        SentImage? image = Picture(content, body);
        string linked = image == null || (image.Words == "" && image.Film) ? words : image.Words == "" ? "" : body;
        return new RoomLine(Js.As<string>(happened.EventId), Js.As<string>(happened.Sender), text, Js.IsFinite(at) ? at : 0, NetPage.Same(kind, "m.emote"),
            Links.In(Account.OneLine(linked, double.PositiveInfinity)), image);
    }

    /// <summary>What a line becomes above its speaker's head.</summary>
    public static string Bubble(string text)
    {
        return Account.OneLine(text, BubbleLength);
    }
}
