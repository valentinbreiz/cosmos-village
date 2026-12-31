using System;
using System.Threading.Tasks;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>
/// The room of the map on the page (ChatKeeper): its lines, and the one to write.
/// In Chat.*.cs: the picture one sends (Held), those of the room (Pictures), its
/// videos (Videos), and the lines said aloud, with the page kept awake for them
/// (Aloud).
/// </summary>
public sealed partial class Chat : IChatView
{
    /// <summary>Lines of a room kept on the page.</summary>
    private const int LogLines = 60;

    private readonly Dom.HTMLElement _panel = Elements.ById<Dom.HTMLElement>("village-chat"), _chatNote = Elements.ById<Dom.HTMLElement>("village-chat-note"),
        _chatLog = Elements.ById<Dom.HTMLElement>("village-chat-log"), _chatForm = Elements.ById<Dom.HTMLElement>("village-chat-form"),
        _speechButton = Elements.ById<Dom.HTMLElement>("village-speech"), _stayButton = Elements.ById<Dom.HTMLElement>("village-stay");
    private readonly Dom.HTMLAnchorElement _chatRoom = Elements.ById<Dom.HTMLAnchorElement>("village-chat-room");
    private readonly Dom.HTMLButtonElement _chatJoin = Elements.ById<Dom.HTMLButtonElement>("village-chat-join");
    private readonly Dom.HTMLInputElement _chatInput = Elements.ById<Dom.HTMLInputElement>("village-chat-input");
    private readonly HostView _view;
    private readonly Session? _session;
    private readonly Dom.HTMLElement _canvas;
    /// <summary>Whether the page is steered with a finger.</summary>
    private readonly bool _finger;
    /// <summary>Whether build mode has the page: a picture pasted is not for the room.</summary>
    private readonly Func<bool> _builds;
    private ChatKeeper _chat = null;

    /// <summary>`canvas`: that of the village, which gets the keys back.</summary>
    public Chat(HostView view, Session? session, Dom.HTMLElement canvas, bool finger, Func<bool> builds)
    {
        _view = view;
        _session = session;
        _canvas = canvas;
        _finger = finger;
        _builds = builds;
    }

    public void Serve(ChatKeeper chat)
    {
        _chat = chat;
        ListenHeld();
        ListenPictures();
        ListenChat();
        ListenAloud();
    }

    private void GiveKeysBack() => Elements.Focus(_canvas);

    /// <summary>Whether a picture is shown large, over the village.</summary>
    public bool HasLargePicture => _large.open;

    public void Draw()
    {
        ChatRoom? room = _chat.Room;
        bool live = _chat.State == LiveStates.Live, open = _chat.IsOpen;
        string name = room == null ? "" : room.Name;
        Elements.SetData(_panel, "state", _chat.State == null ? "alone" : open ? "open" : live ? "live" : "waiting");
        _chatRoom.textContent = live ? name : "";
        _chatRoom.hidden = !Js.Truthy(_chatRoom.textContent);
        if (room != null)
        {
            _chatRoom.href = Account.Chat + "r/" + NetPage.Encoded(room.Id);
        }

        _chatRoom.title = name != "" ? "Open " + name + " in the chat" : "";
        string note = _chat.Note;
        _chatNote.textContent = note;
        _chatNote.hidden = note == "";
        if (_chat.State == LiveStates.Elsewhere)
        {
            Dom.HTMLAnchorElement back = Elements.Make<Dom.HTMLAnchorElement>("a");
            back.textContent = "Use it here";
            back.href = Screen.Here();
            Elements.WriteThen(_chatNote, " ", back);
        }

        _speechButton.hidden = !(_chat.IsSaid && open);
        _stayButton.hidden = !(_stay != null && open);
        _chatJoin.hidden = !_chat.IsOutside;
        _chatJoin.textContent = "Join " + (name != "" ? name : "this room") + " to talk here";
        _chatLog.hidden = !open && _playing == null;
        _chatForm.hidden = !open;
        DrawHeld();
        DrawPrompt();
        _view.Room = room == null ? null : HostView.RoomOf(room.Id, name, room.State, _chatLog.childElementCount);
    }

    /// <summary>What the line's box says while it is empty. From the map, how to start a line.</summary>
    private void DrawPrompt()
    {
        string name = _chat.Room == null ? "" : _chat.Room.Name;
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

    public void Add(RoomLine said, bool fresh)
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
    }

    public void Empty()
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

    private async Task SendLine()
    {
        string text = _chatInput.value;
        HeldPicture? picture = _held != null && _held.Sending == null ? _held : null;
        if (_chat.Room == null || !(picture != null || Js.Trim(text) != ""))
        {
            return;
        }

        _chatInput.value = "";
        // The line's box keeps the keys, as in Valour: the next line is typed
        // without a click. Escape, or a click on the map, gives them back to
        // walking
        Elements.Focus(_chatInput);
        bool isSent = await (picture != null ? _chat.Send(watch => SendHeld(picture, watch, text)) : _chat.Say(text));
        if (!isSent && _chatInput.value == "")
        {
            _chatInput.value = text;
        }
    }

    private async Task JoinRoom()
    {
        _chatJoin.disabled = true;
        await _chat.Join();
        _chatJoin.disabled = false;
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
