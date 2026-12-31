using System;
using System.Threading.Tasks;

namespace Village;

/// <summary>The room of the map one stands on.</summary>
public sealed class ChatRoom
{
    public readonly string Id;
    public string Name;
    /// <summary>As RoomWatchOptions.State says it.</summary>
    public string State = "loading";
    public RoomWatch Watch = null;
    public ChatRoom(string id, string name) { Id = id; Name = name; }
}

/// <summary>What came of a line sent. `Why` not, and `Most`: the bytes a picture may be, when it was too large.</summary>
public sealed class ChatSent
{
    public readonly bool Ok;
    public readonly string? Why;
    public readonly double? Most;
    public ChatSent(bool ok, string? why, double? most = null) { Ok = ok; Why = why; Most = most; }
}

/// <summary>The picture of a line once it came, as Bubbles.KeepPicture takes one: null for one that cannot be drawn.</summary>
public sealed class CamePicture
{
    public readonly object? Image;
    /// <summary>What brings the one that takes its place later, as a GIF does of its small one, or null.</summary>
    public readonly Func<Task<object?>>? Whole;
    public CamePicture(object? image, Func<Task<object?>>? whole = null) { Image = image; Whole = whole; }
}

/// <summary>What shows the room: its lines, and how one writes there.</summary>
public interface IChatView
{
    /// <summary>Whose it is, before anything else is asked of it.</summary>
    void Serve(ChatKeeper chat);
    /// <summary>What is around the lines changed: which room it is, whether one may write there, what went wrong.</summary>
    void Draw();
    /// <summary>Whether lines are read aloud changed, or one is being read.</summary>
    void DrawVoice();
    /// <summary>One more line, the last. `fresh`: it was just said, and not read of what was there before.</summary>
    void Add(RoomLine said, bool fresh);
    /// <summary>One left the room: none of its lines is to be seen any more.</summary>
    void Empty();
    /// <summary>The picture of a line that was added, or null when it does not come.</summary>
    Task<CamePicture?> PictureOf(RoomLine said);
}

/// <summary>What ChatKeeper is made with.</summary>
public sealed class ChatOptions
{
    public Company Company = null;
    /// <summary>The map one is on, and what it is called.</summary>
    public Func<string> Where = null, Place = null;
    public Func<Engine?> Engine = null;
    /// <summary>Whether nobody is to be heard, as during a film.</summary>
    public Func<bool>? Hush;
    /// <summary>The room said what it is called.</summary>
    public Action? Named;
}

/// <summary>
/// The room of the map one stands on, read and written as the member (RoomWatch).
/// A line shows over the head of whoever said it, or brings their ghost when they
/// are not on the map, and is said aloud (Speech) where the live server has lines
/// said. How the lines are shown, and what one writes with, is its view's.
/// </summary>
public sealed class ChatKeeper
{
    /// <summary>What stands in the place of the room for whoever is not there as a member.</summary>
    private static readonly Phrases s_alone = new Phrases(Rows.Of(
        "guest", "Sign in to the chat to meet the others here and talk with them.",
        "refused", "Sign in to the chat again to meet the others here.",
        "unreachable", "The chat's server did not answer: you walk alone for now."));

    /// <summary>What is said of the connection to the live server, when it is not live.</summary>
    private static readonly Phrases s_waiting = new Phrases(Rows.Of(
        LiveStates.Connecting, "Looking for the others…",
        LiveStates.Offline, "Connection lost. Trying again…",
        LiveStates.Elsewhere, "The village is open in another tab or window.",
        LiveStates.Refused, "The village could not check who you are."));

    /// <summary>Why the room of a map shows nothing.</summary>
    private static readonly Phrases s_closed = new Phrases(Rows.Of(
        "loading", "…",
        "closed", "This room cannot be read from here.",
        "unreachable", "The chat's server does not answer."));

    private static readonly Phrases s_notSent = new Phrases(Rows.Of(
        "forbidden", "You may not write in this room.",
        "slow", "Too fast: wait a moment.",
        "unreachable", "Not sent: the chat's server does not answer.",
        "refused", "Not sent.",
        "large", "Not sent: the picture is too large."), "refused");

    private readonly ChatOptions _options;
    private readonly IChatView _view;
    private readonly Company _company;

    public ChatKeeper(ChatOptions options, IChatView view)
    {
        _options = options;
        _company = options.Company;
        _view = view;
        view.Serve(this);
    }

    public Company Company => _company;

    /// <summary>The room of the place one is at, or null where none is linked, or nobody is there to say.</summary>
    public ChatRoom? Room { get; private set; }

    /// <summary>What the player is called to look at after something they tried, until the next time.</summary>
    public string Notice = "";

    /// <summary>What says the lines of the room, once the live server has them said.</summary>
    public Speech? Speech { get; private set; }
    /// <summary>Whether it has them said now.</summary>
    public bool IsSaid { get; private set; }

    /// <summary>Where one is, for a view that says it.</summary>
    public string PlaceName => _options.Place();

    /// <summary>What became of the connection, or null for whoever is no member.</summary>
    public string? State => _company.Member != null ? _company.State : null;

    /// <summary>One reads the room, and may write there.</summary>
    public bool IsOpen => State == LiveStates.Live && Room != null && Room.State == "open";
    /// <summary>One is no member of the room, and may ask to be.</summary>
    public bool IsOutside => State == LiveStates.Live && Room != null && Room.State == "outside";

    public void Draw() => _view.Draw();

    /// <summary>What is said beside the name of the room, "" for nothing.</summary>
    public string Note
    {
        get
        {
            if (_company.Member == null)
            {
                return s_alone.Of(_company.Account?.State);
            }

            if (_company.State != LiveStates.Live)
            {
                return s_waiting.Of(_company.State);
            }

            if (Notice != "")
            {
                return Notice;
            }

            if (Room == null)
            {
                return "No room is linked to this place.";
            }

            return Room.State != "open" && Room.State != "outside" ? s_closed.Of(Room.State) : "";
        }
    }

    // --- which room ---

    /// <summary>The live server knows the member. `speaks`: it has lines said aloud.</summary>
    public void Welcome(bool speaks)
    {
        IsSaid = speaks;
        if (speaks && Speech == null)
        {
            Speech = new Speech((who, text) => _company.Live?.Speak(who, text), _view.DrawVoice);
        }

        _view.DrawVoice();
        Open();
    }

    /// <summary>The room of the map one stands on, when it is another than the one open.</summary>
    public void Open()
    {
        LiveRoom? entry = _company.Live?.Info != null ? _company.RoomOf(_options.Where()) : null;
        string? open = Room == null ? null : Room.Id, wanted = entry == null ? null : entry.Room ?? null;
        if (open == wanted)
        {
            Draw();
            return;
        }

        Room?.Watch.Stop();
        Room = null;
        Notice = "";
        _view.Empty();
        // The ghosts were of the room that is left
        Ghosts.Clear();
        if (entry != null && _company.Member != null && _company.Session != null)
        {
            ChatRoom mine = new ChatRoom(entry.Room, entry.Name ?? "");
            Room = mine;
            mine.Watch = new RoomWatch(_company.Session, entry.Room, WatchOf(mine, _company.Member));
        }

        Draw();
    }

    private RoomWatchOptions WatchOf(ChatRoom mine, Identity member)
    {
        RoomWatchOptions options = new RoomWatchOptions();
        options.Visible = LivePage.IsShown;
        // Its lines are still heard while another tab or app is in front
        options.Awake = () => Speech != null && Speech.On && Speech.Ready;
        options.Known = Rows.Of(Rows.Of(member.UserId ?? "", member.Name ?? ""));
        options.Lines = (list, fresh) =>
        {
            if (Room == mine)
            {
                TakeLines(mine, list, fresh);
            }
        };
        options.State = name =>
        {
            if (Room != mine)
            {
                return;
            }

            mine.State = name;
            Draw();
        };
        options.Title = name =>
        {
            if (Room != mine)
            {
                return;
            }

            mine.Name = name;
            Draw();
            _options.Named?.Invoke();
        };
        return options;
    }

    /// <summary>Somebody just wrote in the room, or may have.</summary>
    public void Poke() => Room?.Watch.Poke();

    // --- what is said ---

    private void TakeLines(ChatRoom mine, Rows<RoomLine> list, bool fresh)
    {
        // Of what came at once the last ones are said aloud and bring a ghost,
        // not a page of them
        Rows<RoomLine> last = fresh ? list.From(-Speech.Together) : new Rows<RoomLine>();
        for (int i = 0; i < list.Count; i++)
        {
            RoomLine said = list[i];
            _view.Add(said, fresh);
            if (!fresh)
            {
                continue;
            }

            // Above the head of whoever said it. They stand on this map, or they
            // wrote from the chat and come as a ghost
            bool here = said.Mine || (_company.Live != null && _company.Live.Has(said.Sender));
            if (!here && !last.Has(said))
            {
                continue;
            }

            if (!here)
            {
                Ghosts.Haunt(said.Sender, said.Name, _options.Where());
                if (_company.Live != null)
                {
                    NetPage.Loose(DressGhost(said.Sender, _company.Live.Face(said.Sender)));
                }
            }

            if (said.Picture != null)
            {
                NetPage.Loose(ShowPicture(said, said.Picture, mine));
            }
            else
            {
                ShowBubble(said);
            }
        }

        // Said aloud, the member's own too. Nobody talks during the film: what
        // is said is only read
        for (int i = 0; i < last.Count; i++)
        {
            Voice(last[i].Sender, last[i].Text);
        }

        Draw();
    }

    private void ShowBubble(RoomLine said) => _options.Engine()?.PushBubble(said.Sender, Rooms.Bubble(said.Text), said.Id);

    private static async Task DressGhost(string id, Task<string> asked)
    {
        Ghosts.Dress(id, await asked);
    }

    /// <summary>
    /// Above the head of whoever sent it: the picture once it has come, the same
    /// the lines show, or the words that name it when it does not.
    /// </summary>
    private async Task ShowPicture(RoomLine said, SentImage picture, ChatRoom from)
    {
        CamePicture? came = await _view.PictureOf(said);
        if (came != null)
        {
            KeepPicture(said, picture, from, came.Image);
        }

        if (Room != from)
        {
            return;
        }

        ShowBubble(said);
        // Until a GIF has come whole, its bubble has the small one
        if (came != null && came.Whole != null)
        {
            KeepPicture(said, picture, from, await came.Whole());
        }
    }

    private void KeepPicture(RoomLine said, SentImage picture, ChatRoom from, object? image)
    {
        if (image != null && Room == from)
        {
            Bubbles.KeepPicture(said.Id, said.Sender, image, Rooms.Bubble(picture.Words));
        }
    }

    /// <summary>Says that aloud in the voice of a member, unless one is quiet.</summary>
    public void Voice(string who, string text)
    {
        if (IsSaid && !(_options.Hush != null && _options.Hush()))
        {
            Speech?.Say(who, text);
        }
    }

    // --- what one says ---

    /// <summary>Says that in the room. False when it is still to be said: what went wrong is in Notice.</summary>
    public Task<bool> Say(string text) => Send(watch => Written(watch, text));

    private static async Task<ChatSent> Written(RoomWatch watch, string text) => SentOf(await watch.Send(text));

    public static ChatSent SentOf(RoomSent sent) => new ChatSent(sent.Ok, sent.Why);

    /// <summary>Sends something to the room, by `how`. As Say.</summary>
    public async Task<bool> Send(Func<RoomWatch, Task<ChatSent>> how)
    {
        ChatRoom? target = Room;
        if (target == null)
        {
            return false;
        }

        Notice = "";
        ChatSent sent = await how(target.Watch);
        if (sent.Ok)
        {
            _company.Live?.Said();
        }
        else if (Room == target)
        {
            if (sent.Why != "stopped")
            {
                Notice = s_notSent.Of(sent.Why);
            }

            if (Js.Truthy(sent.Most))
            {
                Notice = "Not sent: the chat takes pictures of " + Js.Text(Math.Floor(Js.As<double>(sent.Most) / (1 << 20))) + " MB at most.";
            }
        }

        Draw();
        return sent.Ok || Room != target;
    }

    /// <summary>Asks to be let in the room.</summary>
    public async Task Join()
    {
        ChatRoom? target = Room;
        if (target == null)
        {
            return;
        }

        bool joined = await target.Watch.Join();
        if (!joined && Room == target)
        {
            Notice = "The room did not let you in.";
        }

        Draw();
    }
}
