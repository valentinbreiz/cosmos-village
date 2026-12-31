using System.Threading.Tasks;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>A picture pasted, until it is sent or taken off.</summary>
internal sealed class HeldPicture
{
    public readonly PastedFile File;
    public readonly string Name, Address;
    /// <summary>Its size, [width, height], or null for what is no picture.</summary>
    public Task<Rows<double>?>? Size;
    /// <summary>Where the homeserver keeps it, once it has it.</summary>
    public string? Mxc;
    /// <summary>What stops it, while it is being sent.</summary>
    public Dom.AbortController? Sending;
    public HeldPicture(PastedFile file, string name, string address) { File = file; Name = name; Address = address; }
}

// A picture to send
public sealed partial class Chat
{
    private readonly Dom.HTMLElement _heldBox = Elements.ById<Dom.HTMLElement>("village-chat-held"), _heldName = Elements.ById<Dom.HTMLElement>("village-chat-held-name"),
        _heldNote = Elements.ById<Dom.HTMLElement>("village-chat-held-note"), _heldDrop = Elements.ById<Dom.HTMLElement>("village-chat-held-drop");
    private readonly Dom.HTMLImageElement _heldImage = Elements.ById<Dom.HTMLImageElement>("village-chat-held-image");
    /// <summary>What a paste came to, when it is not one picture ready to be sent.</summary>
    private static readonly Phrases s_notHeld = new Phrases(Rows.Of(
        "kind", "Only pictures can be pasted here: PNG, JPEG, GIF or WebP.",
        "unread", "That picture cannot be read.",
        "others", "One picture at a time: this is the first.",
        "busy", "A picture is still being sent."));
    private HeldPicture? _held;

    private void DrawHeld()
    {
        bool sending = _held != null && _held.Sending != null;
        _heldBox.hidden = _held == null || _chatForm.hidden;
        Elements.Toggle(_heldBox, "data-sending", sending);
        _heldNote.textContent = sending ? "Sending…" : _finger ? "Ready to send" : "Enter to send it";
    }

    private void LetGo()
    {
        if (_held != null)
        {
            NetPage.LetGo(_held.Address);
        }

        _held = null;
        _heldImage.removeAttribute("src");
        _heldName.textContent = _heldImage.alt = "";
    }

    /// <summary>Shows a picture over the line to write. It leaves the page when that line is sent, not before.</summary>
    private async Task Hold(PastedFile file, string name, bool others)
    {
        LetGo();
        HeldPicture mine = new HeldPicture(file, name, Media.AddressOf(file));
        _held = mine;
        _notice = others ? s_notHeld.Of("others") : "";
        _heldName.textContent = _heldName.title = _heldImage.alt = name;
        _heldImage.src = mine.Address;
        DrawChat();
        // Its size, for the pages that keep its place before it comes. What is
        // no picture under its name is found out here
        Dom.HTMLImageElement image = _heldImage;
        Task<Rows<double>?> size = Media.SizeOf(image);
        mine.Size = size;
        if (await size != null || _held != mine)
        {
            return;
        }

        LetGo();
        _notice = s_notHeld.Of("unread");
        DrawChat();
    }

    /// <summary>Sends the picture held, with words or without.</summary>
    private async Task<ChatSent> SendHeld(HeldPicture mine, ChatRoom target, string words)
    {
        Dom.AbortController sending = new Dom.AbortController();
        mine.Sending = sending;
        DrawChat();
        Rows<double>? size = mine.Size == null ? null : await mine.Size;
        // One the homeserver has already is not handed over again
        Uploaded given = mine.Mxc != null ? new Uploaded(mine.Mxc) : size != null && _session != null
            ? await Account.Upload(_session, mine.File, mine.Name, sending.signal) : new Uploaded(null, "stopped");
        ChatSent sent = new ChatSent(false, sending.signal.aborted ? "stopped" : given.Why, given.Most);
        if (!sending.signal.aborted && given.Mxc != null && size != null)
        {
            mine.Mxc = given.Mxc;
            sent = SentOf(await target.Watch.SendPicture(new HandedPicture(given.Mxc, mine.File.Type, mine.File.Size, size[0], size[1], mine.Name), words));
        }

        mine.Sending = null;
        if (_held == mine && (sent.Ok || sent.Why == "stopped"))
        {
            LetGo();
        }

        return sent;
    }

    private void TakePaste(Dom.Event e)
    {
        object? target = Events.Aim(e);
        object? box = Elements.Closest(target, "input, textarea, select, [contenteditable]");
        if (_chatForm.hidden || _large.open || (box != null ? box != _chatInput : _game.Builder?.IsOpen == true))
        {
            return;
        }

        PastedPicture? found = Clipboard.Pasted(Events.Clipboard(e));
        if (found == null)
        {
            return;
        }

        e.preventDefault();
        Elements.Focus(_chatInput);
        if (found.File != null && (_held == null || _held.Sending == null))
        {
            NetPage.Loose(Hold(found.File, found.Name ?? "", found.Others));
            return;
        }

        _notice = s_notHeld.Of(found.File != null ? "busy" : found.Why);
        DrawChat();
    }

    private void ListenHeld()
    {
        // From the line's box, or from the map, where nothing else takes a paste
        Events.ListenAll("paste", TakePaste);
        // The keys stay in the line's box, as with the arrow that sends
        Events.Listen(_heldDrop, "mousedown", e => e.preventDefault());
        Events.Listen(_heldDrop, "click", _ =>
        {
            if (_held != null && _held.Sending != null)
            {
                _held.Sending.abort();
            }
            else
            {
                LetGo();
            }

            _notice = "";
            Elements.Focus(_chatInput);
            DrawChat();
        });
    }
}
