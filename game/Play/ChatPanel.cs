using System;
using System.Threading.Tasks;

namespace Village;

/// <summary>A line on the panel. With the stick one goes from one to the next: that is how what was said before is looked at.</summary>
internal sealed class SaidPart : Part
{
    private const string Theirs = "#8a4b16", Mine = "#3f6b2a";
    private readonly ChatLine _line;
    private readonly Action<ChatLine> _seen;

    /// <summary>`seen`: it is in sight, and its picture with it.</summary>
    public SaidPart(ChatLine line, Action<ChatLine> seen) : base("said:" + line.Said.Id, line.Words)
    {
        _line = line;
        _seen = seen;
        Press = () => { };
    }

    public override void Size(Canvas pen, double room, SheetSizes sizes)
    {
        Width = room;
        Height = _line.Lay(pen, room, true);
    }

    public override void Draw(Canvas pen, Skin skin, Meet meet)
    {
        _line.Draw(pen, X, Y, _line.Said.Mine ? Mine : Theirs, Skin.Ink);
        _seen(_line);
    }
}

/// <summary>
/// The room of the map, drawn by the game, for a version that is met with a
/// stick: its lines, the one to write, and whether they are read aloud. While it
/// is closed, what was just said is written over the map (DrawFresh). The page
/// has its own (Chat), of links, videos and a real input.
/// </summary>
public sealed class ChatPanel : Panel, IChatView
{
    /// <summary>Lines of the room kept, and how many of their pictures: more than are ever seen at once.</summary>
    private const int Kept = 60, KeptPictures = 8;
    /// <summary>What was just said stays over the map that long, that many rows of it at most.</summary>
    private const double FreshMs = 12000, FadeMs = 600;
    private const int FreshRows = 5;
    private const string Ground = "rgba(45, 43, 60, 0.8)", Theirs = "#ffcb6b", Mine = "#b5e48c";

    private readonly IWriting _writing;
    private readonly Rows<ChatLine> _lines = new Rows<ChatLine>(), _pictured = new Rows<ChatLine>();
    /// <summary>What is written over the map, and until when.</summary>
    private readonly Rows<ChatLine> _fresh = new Rows<ChatLine>();
    private readonly Table<string, double> _until = new Table<string, double>();
    private readonly Action<ChatLine> _seen;
    private ChatKeeper? _chat;
    private bool _isOpen;
    /// <summary>What one began to write, or could not send.</summary>
    private string _draft = "";

    public ChatPanel(IPanelStage stage, Skin skin, IWriting writing, Tabs? tabs = null) : base("chat", stage, skin, tabs)
    {
        _writing = writing;
        _seen = line => _ = PictureIn(line);
    }

    public void Serve(ChatKeeper chat) => _chat = chat;

    private ChatKeeper Chat => Js.Sure(_chat);

    public void Open()
    {
        _isOpen = true;
        ForgetFresh();
        Show();
    }

    public override void Close()
    {
        if (_isOpen)
        {
            _isOpen = false;
            Hide();
        }
    }

    public void Draw()
    {
        if (_isOpen)
        {
            Show();
        }
    }

    public void DrawVoice() => Draw();

    // --- its lines ---

    public void Add(RoomLine said, bool fresh)
    {
        ChatLine line = new ChatLine(said);
        _lines.Add(line);
        if (_lines.Count > Kept)
        {
            Drop(_lines[0]);
            _lines.Cut(0, 1);
        }

        if (fresh && !_isOpen)
        {
            _fresh.Add(line);
            _until.Set(said.Id, Js.Now() + FreshMs);
        }
    }

    public void Empty()
    {
        for (int i = 0; i < _lines.Count; i++)
        {
            Drop(_lines[i]);
        }

        _lines.Cut(0, _lines.Count);
        ForgetFresh();
    }

    private void Drop(ChatLine line)
    {
        line.Forget();
        int at = _pictured.IndexOf(line);
        if (at >= 0)
        {
            _pictured.Cut(at, 1);
        }
    }

    private void ForgetFresh()
    {
        _fresh.Cut(0, _fresh.Count);
        _until.Clear();
    }

    // --- their pictures ---

    public async Task<CamePicture?> PictureOf(RoomLine said)
    {
        ChatLine? line = _lines.Find(one => one.Said == said) ?? null;
        Photo? photo = line == null ? null : await PictureIn(line);
        return photo == null ? null : new CamePicture(new Bubbles.Shown { NaturalWidth = photo.NaturalWidth, NaturalHeight = photo.NaturalHeight, Picture = photo });
    }

    /// <summary>The picture of that line, asked for once.</summary>
    private Task<Photo?> PictureIn(ChatLine line)
    {
        if (line.Said.Picture == null)
        {
            return Task.FromResult<Photo?>(null);
        }

        return line.Asked ??= Bring(line, line.Said.Picture);
    }

    private async Task<Photo?> Bring(ChatLine line, SentImage picture)
    {
        // What a film is of cannot be drawn here: its words say it is one
        string? address = picture.Film || Chat.Company.Session == null ? null : await Account.SentPicture(Chat.Company.Session, picture.Mxc);
        Photo? photo = address == null ? null : await Developed(address);
        if (address != null)
        {
            NetPage.LetGo(address);
        }

        if (_lines.Has(line))
        {
            line.Came(photo);
            if (photo != null)
            {
                Keep(line);
            }

            Draw();
        }

        return photo;
    }

    private static Task<Photo?> Developed(string address)
    {
        TaskCompletionSource<Photo?> done = new TaskCompletionSource<Photo?>();
        Photo photo = new Photo();
        photo.WhenLoaded(() => done.TrySetResult(photo));
        photo.WhenLost(() => done.TrySetResult(null));
        photo.Load(address);
        return done.Task;
    }

    /// <summary>One more has its picture. Of too many, the farthest from it is let go: those in sight with it are not.</summary>
    private void Keep(ChatLine line)
    {
        _pictured.Add(line);
        if (_pictured.Count <= KeptPictures)
        {
            return;
        }

        int at = _lines.IndexOf(line);
        ChatLine farthest = line;
        int far = 0;
        for (int i = 0; i < _pictured.Count; i++)
        {
            int away = Math.Abs(_lines.IndexOf(_pictured[i]) - at);
            if (away > far)
            {
                farthest = _pictured[i];
                far = away;
            }
        }

        Drop(farthest);
    }

    // --- the panel ---

    /// <summary>What the box one writes in says while it is empty.</summary>
    private string Prompt => "Say something" + (Js.Truthy(Chat.Room?.Name) ? " in " + Js.Sure(Chat.Room).Name : "");

    protected override void Describe(Sheet sheet)
    {
        sheet.Fills = sheet.IsFromEnd = true;
        sheet.Start = Chat.IsOutside ? "join" : "say";
        Head(sheet, "Chat", "Close");
        sheet.Roll();
        sheet.Add(new FlowBlock(_lines.Map<Part>(line => new SaidPart(line, _seen))));
        sheet.Foot();
        string note = Chat.Note;
        if (note != "")
        {
            sheet.Add(new FlowBlock(Rows.Of<Part>(new TextPart("note", note, Chat.Notice != "" ? Skin.Wrong : Skin.Dim))));
        }

        if (Chat.IsOutside)
        {
            sheet.Add(new FlowBlock(Rows.Of<Part>(new ButtonPart("join", "Join " + Js.Or(Chat.Room?.Name, "this room") + " to talk here", () => NetPage.Loose(Chat.Join()), true))));
        }

        if (!Chat.IsOpen)
        {
            return;
        }

        Rows<Part> say = Rows.Of<Part>(new FieldPart("say", Prompt, _draft, Prompt, words => _draft = words) { Press = Write });
        Speech? speech = Chat.IsSaid ? Chat.Speech : null;
        if (speech == null)
        {
            sheet.Add(new FlowBlock(say));
        }
        else
        {
            sheet.Add(new EndsBlock(say, new ButtonPart("aloud", speech.Ready ? "Read aloud" : "No sound", () => speech.Turn(!speech.On)) { IsOn = speech.Ready && speech.On, IsOff = !speech.Ready }));
        }
    }

    private void Write()
    {
        _writing.Ask(new Writing
        {
            Title = Prompt,
            Words = _draft,
            Done = "Send",
            Most = Rooms.LineLength,
            Then = (words, isDone) =>
            {
                _draft = words;
                if (isDone && Js.Trim(words) != "")
                {
                    NetPage.Loose(Send(words));
                }

                Draw();
            },
        });
    }

    private async Task Send(string words)
    {
        _draft = "";
        // What could not be sent is there again, unless another line was begun
        if (!await Chat.Say(words) && _draft == "")
        {
            _draft = words;
            Draw();
        }
    }

    // --- over the map ---

    /// <summary>Writes what was just said over the map, on a screen that large: at its left, that far from its foot.</summary>
    public void DrawFresh(Canvas pen, double width, double height, double foot)
    {
        double now = Js.Now();
        while (_fresh.Count > 0 && _until.Get(_fresh[0].Said.Id) <= now)
        {
            _until.Drop(_fresh[0].Said.Id);
            _fresh.Cut(0, 1);
        }

        if (_fresh.Count == 0)
        {
            return;
        }

        const double Edge = 6, Above = 2, Between = 3;
        double room = Math.Floor(width * 0.45), bottom = height - foot;
        int rows = 0;
        pen.Save();
        pen.Font = Skin.Font;
        pen.TextAlign = "left";
        pen.TextBaseline = "alphabetic";
        for (int i = _fresh.Count - 1; i >= 0; i--)
        {
            ChatLine line = _fresh[i];
            double high = line.Lay(pen, room - (2 * Edge), false);
            rows += Js.Int(high / Skin.Line);
            // The last one whole, however long it is
            if (rows > FreshRows && i < _fresh.Count - 1)
            {
                break;
            }

            bottom -= high + (2 * Above);
            pen.GlobalAlpha = Math.Min(1, (_until.Get(line.Said.Id) - now) / FadeMs);
            pen.FillStyle = Ground;
            pen.FillRect(Edge, bottom, room, high + (2 * Above));
            line.Draw(pen, 2 * Edge, bottom + Above, line.Said.Mine ? Mine : Theirs, Skin.Light);
            bottom -= Between;
        }

        pen.Restore();
    }
}
