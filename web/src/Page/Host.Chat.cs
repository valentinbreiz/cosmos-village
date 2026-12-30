using System.Threading.Tasks;
using Dom = Transpose.Core.dom;

namespace Village;

// The room of the map one stands on: its lines, and the one to write
public sealed partial class Host
{
    /// <summary>Lines of a room kept on the page.</summary>
    private const int LogLines = 60;

    private readonly Dom.HTMLElement _chat = Find<Dom.HTMLElement>("village-chat"), _chatNote = Find<Dom.HTMLElement>("village-chat-note"),
        _chatLog = Find<Dom.HTMLElement>("village-chat-log"), _chatForm = Find<Dom.HTMLElement>("village-chat-form"),
        _speechButton = Find<Dom.HTMLElement>("village-speech"), _stayButton = Find<Dom.HTMLElement>("village-stay");
    private readonly Dom.HTMLAnchorElement _chatRoom = Find<Dom.HTMLAnchorElement>("village-chat-room");
    private readonly Dom.HTMLButtonElement _chatJoin = Find<Dom.HTMLButtonElement>("village-chat-join");
    private readonly Dom.HTMLInputElement _chatInput = Find<Dom.HTMLInputElement>("village-chat-input");
    /// <summary>Whether the page is steered with a finger: on a phone, or where the main pointer is one.</summary>
    private readonly bool _finger = HostPage.IsPhone() || HostPage.IsTouched();

    private HostRoom? _room;
    /// <summary>What the last try to write came to, until the next one.</summary>
    private string _notice = "";

    private void DrawChat()
    {
        string? state = _member != null ? _view.Live : null;
        HostRoom? room = _room;
        bool live = state == "live", open = live && room != null && room.State == "open";
        string name = room == null ? "" : room.Name;
        PanelDom.SetData(_chat, "state", _member == null ? "alone" : open ? "open" : live ? "live" : "waiting");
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
            Dom.HTMLAnchorElement back = PanelDom.Make<Dom.HTMLAnchorElement>("a");
            back.textContent = "Use it here";
            back.href = HostPage.Here();
            HostPage.WriteThen(_chatNote, " ", back);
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
        if (_member == null)
        {
            return Said(s_alone, _view.Account?.State);
        }

        if (state != "live")
        {
            return Said(s_live, state);
        }

        if (_notice != "")
        {
            return _notice;
        }

        if (_room == null)
        {
            return "No room is linked to this place.";
        }

        return _room.State != "open" && _room.State != "outside" ? Said(s_room, _room.State) : "";
    }

    /// <summary>What the line's box says while it is empty. From the map, how to start a line.</summary>
    private void DrawPrompt()
    {
        string name = _room == null ? "" : _room.Name;
        bool writing = HostPage.Active() == _chatInput;
        string what = _held != null && _held.Sending == null ? "Say something with it" : _finger || writing ? "Say something" : "Enter to talk";
        _chatInput.placeholder = what + (name != "" ? " in " + name : "");
    }

    /// <summary>What was written, its addresses made into links.</summary>
    private static Dom.HTMLElement WordsOf(string text, Rows<TextLink> links)
    {
        Dom.HTMLElement words = PanelDom.Make<Dom.HTMLElement>("span");
        Rows<LinePiece> pieces = Links.Pieces(text, links);
        for (int i = 0; i < pieces.Count; i++)
        {
            string? href = pieces[i].Href;
            if (href == null || href == "")
            {
                HostPage.Write(words, pieces[i].Text);
                continue;
            }

            Dom.HTMLAnchorElement link = PanelDom.Make<Dom.HTMLAnchorElement>("a");
            link.textContent = pieces[i].Text;
            link.href = link.title = href;
            link.target = "_blank";
            link.rel = "noopener noreferrer";
            HostPage.Append(words, link);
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
        HostPage.Remove(item);
    }

    private Dom.HTMLElement AddLine(RoomLine said)
    {
        Dom.HTMLElement item = PanelDom.Make<Dom.HTMLElement>("li"), who = PanelDom.Make<Dom.HTMLElement>("b");
        who.textContent = said.Name;
        SentImage? image = said.Picture;
        if (said.Emote)
        {
            HostPage.Write(item, "* ");
        }

        HostPage.Append(item, who);
        HostPage.WriteThen(item, " ", WordsOf(image != null ? image.Words : said.Text, said.Links));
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
            PanelDom.SetData(item, "mine", "");
        }

        item.title = said.Sender;
        HostPage.Append(_chatLog, item);
        while (_chatLog.childElementCount > LogLines)
        {
            DropLine(HostPage.Oldest(_chatLog));
        }

        HostPage.ScrollToEnd(_chatLog);
        return item;
    }

    /// <summary>The room of the map one stands on, when it is another than the one open.</summary>
    private void OpenRoom()
    {
        LiveRoom? entry = _live?.Info != null ? RoomOf(_view.MapId) : null;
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
        if (entry != null && _member != null && _session != null)
        {
            HostRoom mine = new HostRoom(entry.Room, entry.Name ?? "");
            _room = mine;
            mine.Watch = new RoomWatch(_session, entry.Room, WatchOf(mine, _member));
        }

        DrawChat();
    }

    private void EmptyLog()
    {
        Rows<Dom.HTMLElement> lines = PanelDom.Children(_chatLog);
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
        Rows<object> parts = HostPage.Parts(_playing.Item);
        for (int i = 0; i < parts.Count; i++)
        {
            if (parts[i] != _playing.Box)
            {
                HostPage.Remove(parts[i]);
            }
        }
    }

    private RoomWatchOptions WatchOf(HostRoom mine, Identity member)
    {
        RoomWatchOptions options = new RoomWatchOptions();
        options.Visible = HostPage.IsShown;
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
            DrawPlace();
        };
        return options;
    }

    private void TakeLines(HostRoom mine, Rows<RoomLine> list, bool fresh)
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
            bool here = said.Mine || (_live != null && _live.Has(said.Sender));
            if (!here && !last.Has(said))
            {
                continue;
            }

            if (!here)
            {
                Ghosts.Haunt(said.Sender, said.Name, _view.MapId);
                if (_live != null)
                {
                    NetPage.Loose(DressGhost(said.Sender, _live.Face(said.Sender)));
                }
            }

            if (said.Picture != null)
            {
                NetPage.Loose(ShowPicture(item, said, said.Picture, mine));
            }
            else
            {
                _engine?.PushBubble(said.Sender, Rooms.Bubble(said.Text), said.Id);
            }
        }

        // Said aloud, the member's own too. Nobody talks during the film: what
        // is said is only read
        if (_view.Speech.Offered && !_film.Hush)
        {
            for (int i = 0; i < last.Count; i++)
            {
                _speech?.Say(last[i].Sender, last[i].Text);
            }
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
        HostRoom? target = _room;
        HeldPicture? picture = _held != null && _held.Sending == null ? _held : null;
        if (target == null || !(picture != null || HostPage.Trim(text) != ""))
        {
            return;
        }

        _chatInput.value = "";
        _notice = "";
        // The line's box keeps the keys, as in Valour: the next line is typed
        // without a click. Escape, or a click on the map, gives them back to
        // walking
        PanelDom.Focus(_chatInput);
        HostSent sent = picture != null ? await SendHeld(picture, target, text) : SentOf(await target.Watch.Send(text));
        if (sent.Ok)
        {
            _live?.Said();
        }
        else if (_room == target)
        {
            if (sent.Why != "stopped")
            {
                _notice = Said(s_notSent, sent.Why, "refused");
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

    private static HostSent SentOf(RoomSent sent) => new HostSent(sent.Ok, sent.Why);

    private async Task JoinRoom()
    {
        HostRoom? target = _room;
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
        PanelDom.Listen(_chatForm, "submit", e =>
        {
            e.preventDefault();
            NetPage.Loose(SendLine());
        });
        PanelDom.Listen(_chatInput, "keydown", e =>
        {
            if (Js.As<Dom.KeyboardEvent>(e).key == "Escape")
            {
                GiveKeysBack();
            }
        });
        PanelDom.Listen(_chatInput, "focus", _ => DrawPrompt());
        PanelDom.Listen(_chatInput, "blur", _ => DrawPrompt());
        // A press on the arrow sends the line and leaves the focus where it is:
        // on a phone the keyboard would close and open again
        PanelDom.Listen(Find<Dom.HTMLElement>("village-chat-send"), "mousedown", e => e.preventDefault());
        PanelDom.Listen(_chatJoin, "click", _ => NetPage.Loose(JoinRoom()));
        // Enter starts a line, from the map
        HostPage.ListenAll("keydown", e =>
        {
            Dom.KeyboardEvent press = Js.As<Dom.KeyboardEvent>(e);
            object? target = HostPage.Aim(e);
            bool busy = HostPage.IsOne(target, "input, textarea, select, button, a, [contenteditable]");
            if (press.key != "Enter" || busy || _chatForm.hidden || HostPage.IsShortcut(press))
            {
                return;
            }

            e.preventDefault();
            HostPage.FocusAndShow(_chatInput);
        });
    }
}
