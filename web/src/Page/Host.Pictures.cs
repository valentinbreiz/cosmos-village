using System;
using System.Threading.Tasks;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>The picture of a line, once it came: what shows it, and whether the GIF took the place of its small one, or null for one that does not move.</summary>
internal sealed class CamePicture
{
    public readonly object Image;
    public readonly Task<bool>? Whole;
    public CamePicture(object image, Task<bool>? whole) { Image = image; Whole = whole; }
}

// The pictures of the room
public sealed partial class Host
{
    /// <summary>The most a picture takes in the log, in pixels, and what is kept for one whose size its sender did not say. village.css has less for a phone.</summary>
    private const double PictureWide = 200, PictureHigh = 72, UnsaidWide = 96, UnsaidHigh = 72;

    /// <summary>A line of the log -> the address of its picture, let go with the line.</summary>
    private readonly Table<object, string> _pictures = new Table<object, string>();
    /// <summary>A line with a picture -> what asks for it, once, and gives its image.</summary>
    private readonly Notes<object, Func<Task<CamePicture?>>> _waiting = new Notes<object, Func<Task<CamePicture?>>>();
    /// <summary>A picture is asked for once its line shows: of the history, most lines have left by the top before anyone sees them.</summary>
    private HostWatcher _seen = null;
    /// <summary>What plays the films that came before the first key or click.</summary>
    private Action<Dom.Event> _playFilms = null;

    private readonly Dom.HTMLDialogElement _large = Find<Dom.HTMLDialogElement>("village-picture");
    private readonly Dom.HTMLImageElement _largeImage = Find<Dom.HTMLImageElement>("village-picture-image");
    private readonly Dom.HTMLElement _largeName = Find<Dom.HTMLElement>("village-picture-name"), _largeNote = Find<Dom.HTMLElement>("village-picture-note");
    /// <summary>The picture shown large.</summary>
    private OpenedPicture? _opened;

    // Of the pictures shown in bubbles: the time of the last frame, and how many were put in it before the last
    private double? _placedAt;
    private double _placedCount;

    private sealed class OpenedPicture
    {
        /// <summary>Its address, once it came whole.</summary>
        public string? Address;
        /// <summary>What plays it, when it is a film.</summary>
        public readonly object? Film;
        public OpenedPicture(object? film) { Film = film; }
    }

    /// <summary>What shows a picture: an image, or for a film what plays it, without a sound, over and over.</summary>
    private static Dom.HTMLElement FrameOf(SentImage picture)
    {
        Dom.HTMLElement frame = PanelDom.Make<Dom.HTMLElement>(picture.Film ? "video" : "img");
        string name = picture.Name != "" ? picture.Name : "Picture";
        if (picture.Film)
        {
            HostPage.Loop(frame);
            frame.setAttribute("aria-label", name);
        }
        else
        {
            HostPage.SetAlt(frame, name);
        }

        return frame;
    }

    /// <summary>Puts there what is at an address: whether it can be drawn.</summary>
    private static Task<bool> Load(object frame, string address)
    {
        HostPage.SetSource(frame, address);
        if (HostPage.CanDecode(frame))
        {
            return HostPage.Decoded(frame);
        }

        TaskCompletionSource<bool> done = new TaskCompletionSource<bool>();
        HostPage.Once(frame, "loadeddata", () => done.TrySetResult(true));
        HostPage.Once(frame, "error", () => done.TrySetResult(false));
        return done.Task;
    }

    private static readonly Rows<string> s_touches = Rows.Of("keydown", "pointerup", "click");

    /// <summary>
    /// A browser may play no video by itself, silent or not, on a page nobody has
    /// touched, as LibreWolf does: those that came before the first key or click
    /// play from there on. The ones after it need nothing.
    /// </summary>
    private void PlayFilms(Dom.Event e)
    {
        if (HostPage.IsUntouched())
        {
            return;
        }

        for (int i = 0; i < s_touches.Count; i++)
        {
            HostPage.UnlistenFirst(s_touches[i], _playFilms);
        }

        Rows<object> films = HostPage.Films(".village-chat-picture video, .village-moving video");
        for (int i = 0; i < films.Count; i++)
        {
            object film = films[i];
            HostPage.PlayOn(film);
        }
    }

    /// <summary>A picture in its line, small.</summary>
    private sealed class LinePicture
    {
        private readonly Host _host;
        private readonly Dom.HTMLElement _item, _button, _frame;
        private readonly RoomLine _said;
        private readonly SentImage _picture;
        /// <summary>The line has the picture as it was sent, not a small one of it.</summary>
        private bool _whole;
        private Task<CamePicture?>? _asked;

        public LinePicture(Host host, Dom.HTMLElement item, RoomLine said, SentImage picture)
        {
            _host = host;
            _item = item;
            _said = said;
            _picture = picture;
            bool sized = Js.Truthy(picture.Width);
            double w = sized ? Js.As<double>(picture.Width) : UnsaidWide, h = sized ? Js.As<double>(picture.Height) : UnsaidHigh;
            double scale = Math.Min(1, Math.Min(PictureWide / w, PictureHigh / h));
            Dom.HTMLButtonElement button = PanelDom.Make<Dom.HTMLButtonElement>("button");
            Dom.HTMLElement frame = FrameOf(picture);
            button.type = "button";
            button.className = "village-chat-picture";
            button.title = picture.Name;
            // Its place is kept before it comes: the lines do not move when it does
            HostPage.SetWidth(frame, Math.Max(1, Js.Round(w * scale)));
            HostPage.SetHeight(frame, Math.Max(1, Js.Round(h * scale)));
            HostPage.Append(button, frame);
            _button = button;
            _frame = frame;
            PanelDom.Listen(button, "click", _ => NetPage.Loose(_host.OpenPicture(_picture, _host._pictures.Get(_item), _whole)));
            HostPage.Append(item, button);
        }

        /// <summary>Asked once, whoever asks.</summary>
        public Task<CamePicture?> Asked() => _asked ??= Ask();

        private async Task<CamePicture?> Ask()
        {
            _host._seen.Unobserve(_item);
            // No homeserver makes a small one of a film
            string? address = await Account.SentPicture(Js.As<Session>(_host._session), _picture.Mxc, false, _picture.Film, _picture.Film);
            if (!HostPage.IsThere(_item))
            {
                if (address != null)
                {
                    NetPage.LetGo(address);
                }

                return null;
            }

            // One the homeserver does not hand out is named, as a file is
            if (address == null)
            {
                HostPage.Replace(_button, _picture.Words != "" ? " [picture]" : WordsOf(_said.Text, _said.Links));
                return null;
            }

            _host._pictures.Set(_item, address);
            _whole = _picture.Film;
            bool drawn = await Load(_frame, address);
            return drawn ? new CamePicture(_frame, _picture.Moves && !_picture.Film ? BringWhole() : null) : null;
        }

        /// <summary>The small one of a GIF is still. The GIF takes its place once it has come, unless it is a heavy one, and tells whether it did.</summary>
        private async Task<bool> BringWhole()
        {
            string? address = await Account.SentPicture(Js.As<Session>(_host._session), _picture.Mxc, false, true);
            // Read before it is shown: the line does not blink
            bool ready = address != null && await Load(new Photo(), address);
            if (address == null || !ready || !HostPage.IsThere(_item))
            {
                if (address != null)
                {
                    NetPage.LetGo(address);
                }

                return false;
            }

            NetPage.LetGo(Js.As<string>(_host._pictures.Get(_item)));
            _host._pictures.Set(_item, address);
            _whole = true;
            HostPage.SetSource(_frame, address);
            return true;
        }
    }

    private void AddPicture(Dom.HTMLElement item, RoomLine said, SentImage picture)
    {
        LinePicture line = new LinePicture(this, item, said, picture);
        _waiting.Set(item, line.Asked);
        _seen.Observe(item);
    }

    /// <summary>
    /// What shows in a bubble a picture that moves (Bubbles.Shown.Place). A canvas
    /// draws the first picture of a GIF, whatever the page shows of it. So this one
    /// is of the page, behind the canvas: put where the bubble has room for it each
    /// time that is drawn, and taken off when it no longer is.
    /// </summary>
    private sealed class MovingPicture
    {
        private readonly Host _host;
        private readonly Dom.HTMLElement _frame, _behind = Find<Dom.HTMLElement>("village-moving");
        private readonly Action _follow;
        private bool _drawn;

        public MovingPicture(Host host, Dom.HTMLElement frame)
        {
            _host = host;
            _frame = frame;
            _follow = Follow;
        }

        private void Follow()
        {
            if (!_drawn)
            {
                HostPage.Remove(_frame);
                return;
            }

            _drawn = false;
            HostPage.NextFrame(_follow);
        }

        public void Place(double left, double top, double width, double height)
        {
            _drawn = true;
            // Two that meet are one over the other as their bubbles are: the
            // clock stands still while a frame is drawn
            double? now = HostPage.FrameTime();
            _host._placedCount = _host._placedAt == now ? _host._placedCount + 1 : 0;
            _host._placedAt = now;
            HostPage.Lay(_frame, "translate(" + Js.Text(left) + "px, " + Js.Text(top) + "px)", Js.Text(width) + "px", Js.Text(height) + "px", _host._placedCount);
            if (HostPage.IsThere(_frame))
            {
                return;
            }

            HostPage.Append(_behind, _frame);
            HostPage.NextFrame(_follow);
        }
    }

    private async Task<Bubbles.Shown?> Behind(SentImage picture, string? address)
    {
        Dom.HTMLElement frame = FrameOf(picture);
        HostPage.DrawAtOnce(frame);
        if (address == null || !await Load(frame, address))
        {
            return null;
        }

        MovingPicture moving = new MovingPicture(this, frame);
        return new Bubbles.Shown { NaturalWidth = HostPage.WidthOf(frame), NaturalHeight = HostPage.HeightOf(frame), Place = moving.Place };
    }

    /// <summary>
    /// Above the head of whoever sent it: the picture once it has come, the same
    /// the log shows, or the words that name it when it does not.
    /// </summary>
    private async Task ShowPicture(Dom.HTMLElement item, RoomLine said, SentImage picture, HostRoom from)
    {
        Func<Task<CamePicture?>>? ask = _waiting.Get(item);
        CamePicture? came = ask == null ? null : await ask();
        if (came != null)
        {
            KeepPicture(said, picture, from, picture.Film ? await Behind(picture, _pictures.Get(item)) : came.Image);
        }

        if (_room != from)
        {
            return;
        }

        _engine?.PushBubble(said.Sender, Rooms.Bubble(said.Text), said.Id);
        // Until a GIF has come whole, its bubble has the small one
        if (came != null && came.Whole != null && await came.Whole)
        {
            KeepPicture(said, picture, from, await Behind(picture, _pictures.Get(item)));
        }
    }

    private void KeepPicture(RoomLine said, SentImage picture, HostRoom from, object? image)
    {
        if (image != null && _room == from)
        {
            Bubbles.KeepPicture(said.Id, said.Sender, image, Rooms.Bubble(picture.Words));
        }
    }

    /// <summary>A picture as it was sent, over the page. `small` stands for it until it comes, or is it already when `whole`.</summary>
    private async Task OpenPicture(SentImage picture, string? small, bool whole)
    {
        if (_opened != null)
        {
            return;
        }

        bool film = picture.Film;
        OpenedPicture mine = new OpenedPicture(film ? FrameOf(picture) : null);
        _opened = mine;
        object image = mine.Film ?? _largeImage;
        _largeImage.hidden = film;
        if (film)
        {
            HostPage.After(_largeImage, image);
        }
        else
        {
            HostPage.SetAlt(image, picture.Name != "" ? picture.Name : "Picture");
        }

        _largeName.textContent = picture.Name;
        _largeNote.textContent = whole ? "" : "Loading…";
        if (Js.Truthy(picture.Width))
        {
            double width = Js.As<double>(picture.Width), height = Js.As<double>(picture.Height);
            double scale = Math.Min(1, Math.Min(HostPage.Wide() * 0.94 / width, HostPage.High() * 0.82 / height));
            HostPage.SetWidth(image, Math.Max(1, Js.Round(width * scale)));
            HostPage.SetHeight(image, Math.Max(1, Js.Round(height * scale)));
        }

        if (small != null)
        {
            HostPage.SetSource(image, small);
        }

        _large.showModal();
        if (whole)
        {
            return;
        }

        string? address = await Account.SentPicture(Js.As<Session>(_session), picture.Mxc, true, false, film);
        if (_opened != mine)
        {
            if (address != null)
            {
                NetPage.LetGo(address);
            }

            return;
        }

        _largeNote.textContent = address != null ? "" : "The whole picture did not come.";
        if (address != null)
        {
            mine.Address = address;
            HostPage.SetSource(image, address);
        }
    }

    private void ClosedPicture()
    {
        if (_opened != null && _opened.Address != null)
        {
            NetPage.LetGo(_opened.Address);
        }

        if (_opened != null && _opened.Film != null)
        {
            HostPage.Remove(_opened.Film);
        }

        _largeImage.hidden = false;
        _opened = null;
        _largeImage.removeAttribute("src");
        _largeImage.removeAttribute("width");
        _largeImage.removeAttribute("height");
    }

    private void ListenPictures()
    {
        _seen = HostPage.WatchSight(line =>
        {
            Func<Task<CamePicture?>>? ask = _waiting.Get(line);
            if (ask != null)
            {
                NetPage.Loose(ask());
            }
        });
        _playFilms = PlayFilms;
        for (int i = 0; i < s_touches.Count; i++)
        {
            HostPage.ListenFirst(s_touches[i], _playFilms);
        }

        PanelDom.Listen(_large, "close", _ => ClosedPicture());
        // A click anywhere closes it, and Escape, which is the browser's own. The
        // keys pressed meanwhile do not walk: the engine listens to the window.
        // It still hears a key let go, or the player would walk on
        PanelDom.Listen(_large, "click", _ => _large.close());
        PanelDom.Listen(_large, "keydown", e => e.stopPropagation());
        // A press on a link or a picture leaves the keys where they are, in the
        // line's box or on the map
        PanelDom.Listen(_chatLog, "mousedown", e =>
        {
            if (Js.As<Dom.MouseEvent>(e).button == 0)
            {
                e.preventDefault();
            }
        });
    }
}
