using System;
using System.Threading.Tasks;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>The room of the map one stands on.</summary>
internal sealed class ChatRoom
{
    public readonly string Id;
    public string Name;
    /// <summary>As RoomWatchOptions.State says it.</summary>
    public string State = "loading";
    public RoomWatch Watch = null;
    public ChatRoom(string id, string name) { Id = id; Name = name; }
}

/// <summary>What came of a line sent. `Why` not, and `Most`: the bytes a picture may be, when it was too large.</summary>
internal sealed class ChatSent
{
    public readonly bool Ok;
    public readonly string? Why;
    public readonly double? Most;
    public ChatSent(bool ok, string? why, double? most = null) { Ok = ok; Why = why; Most = most; }
}

/// <summary>
/// The room of the map one stands on, read and written as the member (RoomWatch):
/// its lines, and the one to write. In Chat.*.cs: the picture one sends (Held),
/// those of the room (Pictures), its videos (Videos), and the lines said aloud,
/// with the page kept awake for them (Aloud).
/// </summary>
public sealed partial class Chat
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

    /// <summary>Lines of a room kept on the page.</summary>
    private const int LogLines = 60;

    private readonly Dom.HTMLElement _panel = Elements.ById<Dom.HTMLElement>("village-chat"), _chatNote = Elements.ById<Dom.HTMLElement>("village-chat-note"),
        _chatLog = Elements.ById<Dom.HTMLElement>("village-chat-log"), _chatForm = Elements.ById<Dom.HTMLElement>("village-chat-form"),
        _speechButton = Elements.ById<Dom.HTMLElement>("village-speech"), _stayButton = Elements.ById<Dom.HTMLElement>("village-stay");
    private readonly Dom.HTMLAnchorElement _chatRoom = Elements.ById<Dom.HTMLAnchorElement>("village-chat-room");
    private readonly Dom.HTMLButtonElement _chatJoin = Elements.ById<Dom.HTMLButtonElement>("village-chat-join");
    private readonly Dom.HTMLInputElement _chatInput = Elements.ById<Dom.HTMLInputElement>("village-chat-input");
    private readonly Game _game;
    private readonly Company _company;
    private readonly HostView _view;
    private readonly Session? _session;
    private readonly Dom.HTMLElement _canvas;
    /// <summary>Whether the page is steered with a finger.</summary>
    private readonly bool _finger;
    /// <summary>Whether one is quiet: during the film.</summary>
    private readonly Func<bool> _hush;

    private ChatRoom? _room;
    /// <summary>What the last try to write came to, until the next one.</summary>
    private string _notice = "";

    /// <summary>`canvas`: that of the village, which gets the keys back.</summary>
    public Chat(Game game, HostView view, Session? session, Dom.HTMLElement canvas, bool finger, Func<bool> hush)
    {
        _game = game;
        _company = game.Company;
        _view = view;
        _session = session;
        _canvas = canvas;
        _finger = finger;
        _hush = hush;
        ListenHeld();
        ListenPictures();
        ListenChat();
        ReadyStay();
    }

    private void GiveKeysBack() => Elements.Focus(_canvas);

    /// <summary>Whether a picture is shown large, over the village.</summary>
    public bool HasLargePicture => _large.open;

    public void DrawChat()
    {
        string? state = _company.Member != null ? _company.State : null;
        ChatRoom? room = _room;
        bool live = state == "live", open = live && room != null && room.State == "open";
        string name = room == null ? "" : room.Name;
        Elements.SetData(_panel, "state", _company.Member == null ? "alone" : open ? "open" : live ? "live" : "waiting");
        _chatRoom.textContent = live ? name : "";
        _chatRoom.hidden = !Js.Truthy(_chatRoom.textContent);
        if (room != null)
        {
            _chatRoom.href = Account.Chat + "r/" + NetPage.Encoded(room.Id);
        }

        _chatRoom.title = name != "" ? "Open " + name + " in the chat" : "";
        string note = NoteOf(state);
        _chatNote.textContent = note;
        _chatNote.hidden = note == "";
        if (state == "elsewhere")
        {
            Dom.HTMLAnchorElement back = Elements.Make<Dom.HTMLAnchorElement>("a");
            back.textContent = "Use it here";
            back.href = Screen.Here();
            Elements.WriteThen(_chatNote, " ", back);
        }

        _speechButton.hidden = !(_view.Speech.Offered && open);
        _stayButton.hidden = !(_stay != null && open);
        _chatJoin.hidden = !(live && room != null && room.State == "outside");
        _chatJoin.textContent = "Join " + (name != "" ? name : "this room") + " to talk here";
        _chatLog.hidden = !open && _playing == null;
        _chatForm.hidden = !open;
        DrawHeld();
        DrawPrompt();
        _view.Room = room == null ? null : HostView.RoomOf(room.Id, name, room.State, _chatLog.childElementCount);
    }

    /// <summary>What is said beside the name of the room, "" for nothing.</summary>
    private string NoteOf(string? state)
    {
        if (_company.Member == null)
        {
            return s_alone.Of(_company.Account?.State);
        }

        if (state != "live")
        {
            return s_waiting.Of(state);
        }

        if (_notice != "")
        {
            return _notice;
        }

        if (_room == null)
        {
            return "No room is linked to this place.";
        }

        return _room.State != "open" && _room.State != "outside" ? s_closed.Of(_room.State) : "";
    }

    /// <summary>What the line's box says while it is empty. From the map, how to start a line.</summary>
    private void DrawPrompt()
    {
        string name = _room == null ? "" : _room.Name;
        bool writing = Elements.Active() == _chatInput;
        string what = _held != null && _held.Sending == null ? "Say something with it" : _finger || writing ? "Say something" : "Enter to talk";
        _chatInput.placeholder = what + (name != "" ? " in " + name : "");
    }

    /// <summary>What was written, its addresses made into links.</summary>
    private static Dom.HTMLElement WordsOf(string text, Rows<TextLink> links)
    {
        Dom.HTMLElement words = Elements.Make<Dom.HTMLElement>("span");
        Rows<LinePiece> pieces = Links.Pieces(text, links);
        for (int i = 0; i < pieces.Count; i++)
        {
            string? href = pieces[i].Href;
            if (href == null || href == "")
            {
                Elements.Write(words, pieces[i].Text);
                continue;
            }

            Dom.HTMLAnchorElement link = Elements.Make<Dom.HTMLAnchorElement>("a");
            link.textContent = pieces[i].Text;
            link.href = link.title = href;
            link.target = "_blank";
            link.rel = "noopener noreferrer";
            Elements.Append(words, link);
        }

        return words;
    }

    private void DropLine(Dom.HTMLElement item)
    {
        _seen.Unobserve(item);
        string? address = _pictures.Get(item);
        if (address != null)
        {
            NetPage.LetGo(address);
        }

        _pictures.Drop(item);
        Elements.Remove(item);
    }

    private Dom.HTMLElement AddLine(RoomLine said)
    {
        Dom.HTMLElement item = Elements.Make<Dom.HTMLElement>("li"), who = Elements.Make<Dom.HTMLElement>("b");
        who.textContent = said.Name;
        SentImage? image = said.Picture;
        if (said.Emote)
        {
            Elements.Write(item, "* ");
        }

        Elements.Append(item, who);
        Elements.WriteThen(item, " ", WordsOf(image != null ? image.Words : said.Text, said.Links));
        VideoLink? video = image != null ? null : Video.VideoOf(said.Links.Map(link => link.Href));
        if (image != null)
        {
            AddPicture(item, said, image);
        }

        if (video != null)
        {
            AddVideo(item, video);
        }

        if (said.Mine)
        {
            Elements.SetData(item, "mine", "");
        }

        item.title = said.Sender;
        Elements.Append(_chatLog, item);
        while (_chatLog.childElementCount > LogLines)
        {
            DropLine(Elements.Oldest(_chatLog));
        }

        Elements.ScrollToEnd(_chatLog);
        return item;
    }

    /// <summary>The room of the map one stands on, when it is another than the one open.</summary>
    public void OpenRoom()
    {
        LiveRoom? entry = _company.Live?.Info != null ? _company.RoomOf(_game.MapId) : null;
        string? open = _room == null ? null : _room.Id, wanted = entry == null ? null : entry.Room ?? null;
        if (open == wanted)
        {
            DrawChat();
            return;
        }

        _room?.Watch.Stop();
        _room = null;
        _notice = "";
        EmptyLog();
        // The ghosts were of the room that is left
        Ghosts.Clear();
        if (entry != null && _company.Member != null && _session != null)
        {
            ChatRoom mine = new ChatRoom(entry.Room, entry.Name ?? "");
            _room = mine;
            mine.Watch = new RoomWatch(_session, entry.Room, WatchOf(mine, _company.Member));
        }

        DrawChat();
    }

    private void EmptyLog()
    {
        Rows<Dom.HTMLElement> lines = Elements.Children(_chatLog);
        for (int i = 0; i < lines.Count; i++)
        {
            if (_playing == null || lines[i] != _playing.Item)
            {
                DropLine(lines[i]);
            }
        }

        // The video goes on, without what was said with it in the room left.
        // Its frame is not moved: it would start again
        if (_playing == null)
        {
            return;
        }

        _playing.Left = true;
        Rows<object> parts = Elements.Parts(_playing.Item);
        for (int i = 0; i < parts.Count; i++)
        {
            if (parts[i] != _playing.Box)
            {
                Elements.Remove(parts[i]);
            }
        }
    }

    private RoomWatchOptions WatchOf(ChatRoom mine, Identity member)
    {
        RoomWatchOptions options = new RoomWatchOptions();
        options.Visible = Screen.IsShown;
        // Its lines are still heard while another tab or app is in front
        options.Awake = () => _speech != null && _speech.On && _speech.Ready;
        options.Known = Rows.Of(Rows.Of(member.UserId ?? "", member.Name ?? ""));
        options.Lines = (list, fresh) =>
        {
            if (_room == mine)
            {
                TakeLines(mine, list, fresh);
            }
        };
        options.State = name =>
        {
            if (_room != mine)
            {
                return;
            }

            mine.State = name;
            DrawChat();
        };
        options.Title = name =>
        {
            if (_room != mine)
            {
                return;
            }

            mine.Name = name;
            DrawChat();
            _game.Place.Draw();
        };
        return options;
    }

    private void TakeLines(ChatRoom mine, Rows<RoomLine> list, bool fresh)
    {
        // Of what came at once the last ones are said aloud and bring a ghost,
        // not a page of them
        Rows<RoomLine> last = fresh ? list.From(-Speech.Together) : new Rows<RoomLine>();
        for (int i = 0; i < list.Count; i++)
        {
            RoomLine said = list[i];
            Dom.HTMLElement item = AddLine(said);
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
                Ghosts.Haunt(said.Sender, said.Name, _game.MapId);
                if (_company.Live != null)
                {
                    NetPage.Loose(DressGhost(said.Sender, _company.Live.Face(said.Sender)));
                }
            }

            if (said.Picture != null)
            {
                NetPage.Loose(ShowPicture(item, said, said.Picture, mine));
            }
            else
            {
                _game.Engine?.PushBubble(said.Sender, Rooms.Bubble(said.Text), said.Id);
            }
        }

        // Said aloud, the member's own too. Nobody talks during the film: what
        // is said is only read
        for (int i = 0; i < last.Count; i++)
        {
            Voice(last[i].Sender, last[i].Text);
        }

        DrawChat();
    }

    private static async Task DressGhost(string id, Task<string> asked)
    {
        Ghosts.Dress(id, await asked);
    }

    private async Task SendLine()
    {
        string text = _chatInput.value;
        ChatRoom? target = _room;
        HeldPicture? picture = _held != null && _held.Sending == null ? _held : null;
        if (target == null || !(picture != null || Js.Trim(text) != ""))
        {
            return;
        }

        _chatInput.value = "";
        _notice = "";
        // The line's box keeps the keys, as in Valour: the next line is typed
        // without a click. Escape, or a click on the map, gives them back to
        // walking
        Elements.Focus(_chatInput);
        ChatSent sent = picture != null ? await SendHeld(picture, target, text) : SentOf(await target.Watch.Send(text));
        if (sent.Ok)
        {
            _company.Live?.Said();
        }
        else if (_room == target)
        {
            if (sent.Why != "stopped")
            {
                _notice = s_notSent.Of(sent.Why);
            }

            if (Js.Truthy(sent.Most))
            {
                _notice = "Not sent: the chat takes pictures of " + Js.Text(System.Math.Floor(Js.As<double>(sent.Most) / (1 << 20))) + " MB at most.";
            }

            if (_chatInput.value == "")
            {
                _chatInput.value = text;
            }
        }

        DrawChat();
    }

    private static ChatSent SentOf(RoomSent sent) => new ChatSent(sent.Ok, sent.Why);

    private async Task JoinRoom()
    {
        ChatRoom? target = _room;
        if (target == null)
        {
            return;
        }

        _chatJoin.disabled = true;
        bool joined = await target.Watch.Join();
        _chatJoin.disabled = false;
        if (!joined && _room == target)
        {
            _notice = "The room did not let you in.";
        }

        DrawChat();
    }

    private void ListenChat()
    {
        Events.Listen(_chatForm, "submit", e =>
        {
            e.preventDefault();
            NetPage.Loose(SendLine());
        });
        Events.Listen(_chatInput, "keydown", e =>
        {
            if (Js.As<Dom.KeyboardEvent>(e).key == "Escape")
            {
                GiveKeysBack();
            }
        });
        Events.Listen(_chatInput, "focus", _ => DrawPrompt());
        Events.Listen(_chatInput, "blur", _ => DrawPrompt());
        // A press on the arrow sends the line and leaves the focus where it is:
        // on a phone the keyboard would close and open again
        Events.Listen(Elements.ById<Dom.HTMLElement>("village-chat-send"), "mousedown", e => e.preventDefault());
        Events.Listen(_chatJoin, "click", _ => NetPage.Loose(JoinRoom()));
        // Enter starts a line, from the map
        Events.ListenAll("keydown", e =>
        {
            Dom.KeyboardEvent press = Js.As<Dom.KeyboardEvent>(e);
            object? target = Events.Aim(e);
            bool busy = Elements.IsOne(target, "input, textarea, select, button, a, [contenteditable]");
            if (press.key != "Enter" || busy || _chatForm.hidden || Events.IsShortcut(press))
            {
                return;
            }

            e.preventDefault();
            Elements.FocusAndShow(_chatInput);
        });
    }
}
