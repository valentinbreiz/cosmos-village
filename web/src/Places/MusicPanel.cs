using System;
using System.Threading.Tasks;
using Transpose;
using Transpose.Core;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>What plays, or waits its turn, as the live server says it: a plain object of JSON.</summary>
[ObjectLiteral]
public sealed class PanelTrack
{
    /// <summary>Which one of the list it is, whatever its video.</summary>
    [Name("k")] public double K;
    /// <summary>The video of YouTube.</summary>
    [Name("id")] public string Id = "";
    [Name("title")] public string? Title;
    /// <summary>The member who added it.</summary>
    [Name("by")] public string? By;
    /// <summary>How long it is, 0 for a live one, or none while nobody knows.</summary>
    [Name("seconds")] public double? Seconds;
    /// <summary>How long ago it began (ms), of what plays.</summary>
    [Name("into")] public double? Into;
}

/// <summary>What the live server says of a place, once read.</summary>
public sealed class PanelNews
{
    public readonly string Map;
    public readonly PanelTrack? Now;
    public readonly Rows<PanelTrack> Next;
    /// <summary>Of the cinema: how many who sit there ask for the next one, and how many it takes.</summary>
    public readonly Rows<double>? Asked;
    public PanelNews(string map, PanelTrack? now, Rows<PanelTrack> next, Rows<double>? asked) { Map = map; Now = now; Next = next; Asked = asked; }
}

/// <summary>What one asks of the live server: { do: "add", id }, { do: "drop", k } or { do: "skip", k }.</summary>
[ObjectLiteral]
public sealed class PanelChange
{
    [Name("do")] public string Do = "";
    [Name("k")] public double? K;
    [Name("id")] public string? Id;
}

/// <summary>What it answers: {} or { error }.</summary>
[ObjectLiteral]
public sealed class MusicAnswer
{
    [Name("error")] public string? Error;
}

/// <summary>What the page may be told of a panel, and a test read: a plain object.</summary>
[ObjectLiteral]
public class PanelState
{
    [Name("map")] public string? Map;
    [Name("now")] public double? Now;
    [Name("id")] public string? Id;
    [Name("next")] public Rows<double>? Next;
    [Name("asked")] public Rows<double>? Asked;
    [Name("shown")] public bool Shown;
    [Name("listening")] public bool Listening;
    [Name("playing")] public bool Playing;
    [Name("apart")] public double? Apart;
    [Name("trouble")] public string Trouble = "";
    [Name("lit")] public bool Lit;
}

/// <summary>A button: its word, and what it says on hover.</summary>
public sealed class PanelWords
{
    public readonly string Text, Title;
    public PanelWords(string text, string title) { Text = text; Title = title; }
}

/// <summary>What differs from a panel to another: the club of the Studio, or the cinema.</summary>
public sealed class PanelPlace
{
    /// <summary>The id of the panel, and how those of its parts begin.</summary>
    public readonly string Box;
    /// <summary>Where the browser keeps how loud, and how loud at first.</summary>
    public readonly string VolumeKey;
    public readonly double Volume;
    /// <summary>Something plays on a map since a moment of performance.now(), or nothing.</summary>
    public readonly Action<string, double> Begins;
    public readonly Action Ends;
    public readonly PanelWords Listen, Stop;
    /// <summary>What is said to a guest.</summary>
    public readonly string Guest;
    /// <summary>Why the list was not changed.</summary>
    public readonly Table<string, string> NotChanged;
    /// <summary>Where the browser keeps whether the lights are on, for a panel with a button for them.</summary>
    public string? LightsKey;
    /// <summary>How often a guest elsewhere asks what plays (ms), if they do.</summary>
    public double? Outside;
    /// <summary>Whether the member may take that one off.</summary>
    public Func<PanelTrack, bool>? Takes;
    /// <summary>What the button says that goes on to the next.</summary>
    public Func<PanelTrack, PanelWords>? Skips;
    /// <summary>Once it is drawn.</summary>
    public Action<PanelNews?>? Drawn;

    public PanelPlace(string box, string volumeKey, double volume, Action<string, double> begins, Action ends, PanelWords listen, PanelWords stop, string guest, Table<string, string> notChanged)
    {
        Box = box;
        VolumeKey = volumeKey;
        Volume = volume;
        Begins = begins;
        Ends = ends;
        Listen = listen;
        Stop = stop;
        Guest = guest;
        NotChanged = notChanged;
    }
}

/// <summary>What a panel asks of the page.</summary>
public sealed class PanelPage
{
    /// <summary>The map one stands on.</summary>
    public readonly Func<string?> Where;
    /// <summary>The member's id, or null for a guest.</summary>
    public readonly Func<string?> Me;
    /// <summary>Whether the live server is there to be asked.</summary>
    public readonly Func<bool> May;
    /// <summary>Asks it for a change.</summary>
    public readonly Func<PanelChange, Task<MusicAnswer>> Ask;
    /// <summary>Tells it how long that one is (s), 0 for a live one.</summary>
    public readonly Action<double, double> Lasts;
    /// <summary>What a guest reads of the music: the plain object of the live server, or null.</summary>
    public readonly Func<Task<object?>> Look;
    /// <summary>A member's name, or null when nobody is there to be asked.</summary>
    public readonly Func<string, Task<string?>?> Called;
    /// <summary>Gives the keys back to the map.</summary>
    public readonly Action Back;
    /// <summary>Something of it changed.</summary>
    public readonly Action Change;

    public PanelPage(Func<string?> where, Func<string?> me, Func<bool> may, Func<PanelChange, Task<MusicAnswer>> ask, Action<double, double> lasts,
        Func<Task<object?>> look, Func<string, Task<string?>?> called, Action back, Action change)
    {
        Where = where;
        Me = me;
        May = may;
        Ask = ask;
        Lasts = lasts;
        Look = look;
        Called = called;
        Back = back;
        Change = change;
    }
}

/// <summary>The panel, filled in and followed (makePanel): what plays, what comes next, and the player.</summary>
public sealed class MusicPanel
{
    /// <summary>A guest has no connection: how often their page asks what plays, while they are there.</summary>
    private const double GuestMs = 5000;

    private readonly PanelPlace _as;
    private readonly PanelPage _page;
    private readonly Dom.HTMLElement _box, _fold, _brief, _holder, _body, _title, _who, _waiting, _form, _note;
    private readonly Dom.HTMLButtonElement _listen, _skip, _add;
    private readonly Dom.HTMLInputElement _volume, _link;
    private readonly Dom.HTMLElement? _lights;
    private readonly MusicPlayer _player;

    /// <summary>What the live server says.</summary>
    private PanelNews? _state;
    /// <summary>When what plays began, on performance.now().</summary>
    private double _began;
    private bool _open;
    /// <summary>Whether one listens: null until they said so or added a video.</summary>
    private bool? _listening;
    private bool _asking;
    private string _words = "", _drawn = "";
    private double? _polling;
    /// <summary>A member's id -> their name, once known.</summary>
    private readonly Table<string, string?> _names = new Table<string, string?>();
    private bool _lit;

    public MusicPanel(PanelPlace place, PanelPage page)
    {
        _as = place;
        _page = page;
        _box = Part<Dom.HTMLElement>("");
        _fold = Part<Dom.HTMLElement>("-fold");
        _brief = Part<Dom.HTMLElement>("-brief");
        _holder = Part<Dom.HTMLElement>("-player");
        _body = Part<Dom.HTMLElement>("-body");
        _title = Part<Dom.HTMLElement>("-title");
        _who = Part<Dom.HTMLElement>("-who");
        _listen = Part<Dom.HTMLButtonElement>("-listen");
        _skip = Part<Dom.HTMLButtonElement>("-skip");
        _volume = Part<Dom.HTMLInputElement>("-volume");
        _waiting = Part<Dom.HTMLElement>("-next");
        _form = Part<Dom.HTMLElement>("-form");
        _link = Part<Dom.HTMLInputElement>("-link");
        _add = Part<Dom.HTMLButtonElement>("-add");
        _note = Part<Dom.HTMLElement>("-note");
        _lights = Part<Dom.HTMLElement>("-lights");

        _open = !PlacesPage.Media("(max-width: 760px)").matches;
        // Unless they chose, nothing moves for who asked their system for less movement
        _lit = IsLitAtFirst(place.LightsKey);
        double first = Js.Number(Kept(place.VolumeKey) ?? Js.Text(place.Volume));
        _volume.value = Js.Text(Js.IsFinite(first) ? Math.Min(100, Math.Max(0, Js.Round(first))) : place.Volume);

        _player = new MusicPlayer(_holder, Js.Number(_volume.value), page.Lasts, Draw);
        PlacesPage.OnMessage(_player.Hear);
        // A click in the player takes the keys, which it has no use for: they go
        // back to the map, once the click is over. Whoever came there with the
        // Tab key stays
        PlacesPage.On("blur", () => PlacesPage.Later(GiveBack, 250));
        Listen();
    }

    [IgnoreGeneric]
    private T Part<T>(string id) => PlacesPage.Find<T>(_as.Box + id);

    private static bool IsLitAtFirst(string? key)
    {
        if (key == null)
        {
            return true;
        }

        string? kept = Kept(key);
        return kept != null ? kept == "on" : !PlacesPage.Media("(prefers-reduced-motion: reduce)").matches;
    }

    [Template("localStorage.getItem({key})")]
    private static extern string? Read(string key);

    [Template("localStorage.setItem({key}, {value})")]
    private static extern void Write(string key, string value);

    private static string? Kept(string key)
    {
        try
        {
            return Read(key);
        }
        catch
        {
            // A browser that keeps nothing
            return null;
        }
    }

    private static void Keep(string key, string value)
    {
        try
        {
            Write(key, value);
        }
        catch
        {
            // The choice lasts as long as the page
        }
    }

    private void GiveBack()
    {
        if (_player.Frame != null && PlacesPage.Active() == _player.Frame && _holder.matches(":hover"))
        {
            _page.Back();
        }
    }

    private bool IsHere() => _state != null && _page.Where() == _state.Map;

    private static string NameOf(PanelTrack track) => Js.Truthy(track.Title) ? Js.As<string>(track.Title) : "YouTube video";

    private bool MayTake(PanelTrack track) => Js.Truthy(_page.Me()) && (_as.Takes == null || _as.Takes(track));

    private string By(PanelTrack track)
    {
        string? by = track.By;
        if (by == null || by == "")
        {
            return "";
        }

        if (by == _page.Me())
        {
            return "added by you";
        }

        if (!_names.Has(by))
        {
            _names.Set(by, null);
            Task<string?>? asked = _page.Called(by);
            if (asked != null)
            {
                Learn(by, asked);
            }
        }

        string? name = _names.Get(by);
        return Js.Truthy(name) ? "added by " + name : "";
    }

    private async void Learn(string by, Task<string?> asked)
    {
        string? name = await asked;
        _names.Set(by, name);
        Draw();
    }

    /// <summary>One that waits, with a cross to take it off for whoever may.</summary>
    private Dom.HTMLElement Row(PanelTrack track)
    {
        Dom.HTMLElement item = PlacesPage.Make<Dom.HTMLElement>("li"), name = PlacesPage.Make<Dom.HTMLElement>("span"), added = PlacesPage.Make<Dom.HTMLElement>("small");
        name.textContent = item.title = NameOf(track);
        added.textContent = By(track);
        name.Append(added);
        item.Append(name);
        if (MayTake(track))
        {
            Dom.HTMLButtonElement off = PlacesPage.Make<Dom.HTMLButtonElement>("button");
            off.type = "button";
            off.title = "Take it off the list";
            off.setAttribute("aria-label", "Take " + NameOf(track) + " off the list");
            off.disabled = _asking || !_page.May();
            off.className = "village-bare";
            off.Append(PlacesPage.First(".village-picture-close i").cloneNode(true));
            off.Hears("click", () =>
            {
                _page.Back();
                Send(new PanelChange { Do = "drop", K = track.K });
            });
            item.Append(off);
        }

        return item;
    }

    private static string WhyNot(string trouble)
    {
        switch (trouble)
        {
            case "refused": return "YouTube does not play this one here. Skip goes on to the next, for everyone.";
            case "paused": return "Paused for you. Press play in the player to be with the others again.";
            case "silent": return "Not started? Press play in the player.";
            case "stumbled": return "YouTube stopped sending this one. Trying again…";
            case "broken": return "YouTube stopped sending this one. In some browsers it does so after a minute: another browser may play it whole.";
            default: return "";
        }
    }

    /// <summary>What the list shows, as words: it is made again only when they change.</summary>
    [Template("JSON.stringify([{next}, {takes}, {asking}, {may}, [...{names}]])")]
    private static extern string Said(Rows<PanelTrack>? next, Rows<bool>? takes, bool asking, bool may, Table<string, string?> names);

    public void Draw()
    {
        bool shown = IsHere();
        PanelNews? state = _state;
        PanelTrack? now = state == null ? null : state.Now;
        _box.hidden = !shown;
        if (shown && now != null && _listening == true)
        {
            _player.Play(now, _began);
        }
        else
        {
            _player.Stop();
        }

        if (state != null && now != null && _lit)
        {
            _as.Begins(state.Map, _began);
        }
        else
        {
            _as.Ends();
        }

        bool member = Js.Truthy(_page.Me());
        _holder.hidden = _player.Frame == null;
        _fold.setAttribute("aria-expanded", _open ? "true" : "false");
        _body.hidden = !_open;
        _brief.textContent = _open || now == null ? "" : NameOf(now);
        _title.textContent = _title.title = now != null ? NameOf(now) : "Nothing plays";
        _who.textContent = now != null ? By(now) : member ? "Paste a YouTube link to start." : "";
        _who.hidden = !Js.Truthy(_who.textContent);
        PanelWords listen = _listening == true ? _as.Stop : _as.Listen;
        _listen.textContent = listen.Text;
        _listen.title = listen.Title;
        _listen.hidden = now == null;
        _skip.hidden = !member || now == null;
        _skip.disabled = _add.disabled = _asking || !_page.May();
        if (now != null && _as.Skips != null)
        {
            PanelWords skip = _as.Skips(now);
            _skip.textContent = skip.Text;
            _skip.title = skip.Title;
        }

        _form.hidden = !member;
        if (_lights != null)
        {
            _lights.setAttribute("aria-pressed", _lit ? "true" : "false");
        }

        string trouble = _listening == true ? WhyNot(_player.Trouble) : "";
        _note.textContent = _words != "" ? _words : trouble != "" ? trouble : member ? "" : _as.Guest;
        _note.hidden = !Js.Truthy(_note.textContent);
        _note.Toggle("data-wrong", _words != "");
        DrawList(state);
        if (_as.Drawn != null)
        {
            _as.Drawn(state);
        }

        _page.Change();
    }

    /// <summary>The list is made again only when it changed: a cross keeps the keys while others add.</summary>
    private void DrawList(PanelNews? state)
    {
        Rows<PanelTrack>? next = state == null ? null : state.Next;
        string list = Said(next, next == null ? null : next.Map(MayTake), _asking, _page.May(), _names);
        if (list != _drawn)
        {
            _drawn = list;
            _waiting.Refill(next == null ? new Rows<Dom.HTMLElement>() : next.Map(Row));
        }

        _waiting.hidden = _waiting.childElementCount == 0;
    }

    private async Task<MusicAnswer> Request(PanelChange what)
    {
        if (_asking)
        {
            return new MusicAnswer { Error = "slow down" };
        }

        _asking = true;
        _words = "";
        Draw();
        MusicAnswer answer = await _page.Ask(what);
        _asking = false;
        // Somebody else did it first: what one wanted is done
        if (Js.Truthy(answer.Error) && answer.Error != "gone")
        {
            _words = _as.NotChanged.Get(Js.As<string>(answer.Error)) ?? _as.NotChanged.Get("unreachable") ?? "";
        }

        Draw();
        return answer;
    }

    /// <summary>The same, whatever comes of it.</summary>
    private async void Send(PanelChange what)
    {
        await Request(what);
    }

    /// <summary>What the live server says of the music, or null where there is none.</summary>
    public void Tell(object? next)
    {
        PanelTrack? was = _state == null ? null : _state.Now;
        _state = null;
        if (next != null && Js.IsObject(next) && Js.IsString(Js.Field<object>(next, "map")))
        {
            object? then = Js.Field<object>(next, "next"), asked = Js.Field<object>(next, "asked");
            _state = new PanelNews(Js.As<string>(Js.Field<string>(next, "map")), Js.Field<PanelTrack>(next, "now"),
                Js.IsArray(then) ? Js.As<Rows<PanelTrack>>(then) : new Rows<PanelTrack>(), Js.IsArray(asked) ? Js.As<Rows<double>>(asked) : null);
        }

        PanelTrack? now = _state == null ? null : _state.Now;
        double start = Js.Now() - (now == null ? 0 : now.Into ?? 0);
        // The same one again: told a moment sooner or later, it did not move
        if (now != null && (was == null || now.K != was.K || Math.Abs(start - _began) > 1000))
        {
            _began = start;
        }

        Draw();
    }

    private async void Poll()
    {
        PlacesPage.Forget(_polling);
        object? read = await _page.Look();
        if (Js.Truthy(_page.Me()))
        {
            return;
        }

        // No answer: what one heard goes on
        if (Js.Truthy(read))
        {
            Tell(read);
        }

        PlacesPage.Forget(_polling);
        _polling = null;
        if (IsHere())
        {
            _polling = PlacesPage.Later(Poll, GuestMs);
        }
        else if (_as.Outside != null)
        {
            _polling = PlacesPage.Later(Poll, Js.As<double>(_as.Outside));
        }
    }

    // --- its buttons ---

    private void Listen()
    {
        _fold.Hears("click", () =>
        {
            _open = !_open;
            Draw();
        });
        _listen.Hears("click", Turn);
        _skip.Hears("click", () =>
        {
            if (_state != null && _state.Now != null)
            {
                Send(new PanelChange { Do = "skip", K = _state.Now.K });
            }
        });
        _volume.Hears("input", () =>
        {
            _player.Volume = Js.Number(_volume.value);
            Keep(_as.VolumeKey, _volume.value);
        });
        _volume.Hears("change", () => _page.Back());
        if (_lights != null)
        {
            _lights.Hears("click", () =>
            {
                _lit = !_lit;
                Keep(Js.As<string>(_as.LightsKey), _lit ? "on" : "off");
                Draw();
            });
        }

        _form.HearsEvent("submit", e =>
        {
            e.preventDefault();
            Submit();
        });
        _link.Hears("input", () =>
        {
            if (_words == "")
            {
                return;
            }

            _words = "";
            Draw();
        });
        _box.HearsKeys(e =>
        {
            if (e.key == "Escape")
            {
                _page.Back();
            }
        });
    }

    private async void Submit()
    {
        string? id = Music.TrackOf(_link.value);
        if (PlacesPage.Trim(_link.value) == "")
        {
            return;
        }

        if (id == null)
        {
            _words = "That is not the link of a YouTube video.";
            Draw();
            return;
        }

        MusicAnswer answer = await Request(new PanelChange { Do = "add", Id = id });
        if (Js.Truthy(answer.Error))
        {
            return;
        }

        _link.value = "";
        _page.Back();
        // Whoever adds one means to hear it, unless they had stopped the sound
        _listening = _listening ?? true;
        Draw();
    }

    // --- what the page calls ---

    /// <summary>One walked to another map: the sound stays in the club, and goes on for who comes back.</summary>
    public void Moved()
    {
        _words = "";
        Draw();
        if (!Js.Truthy(_page.Me()) && IsHere())
        {
            Poll();
        }
    }

    /// <summary>Who the player is is known: a guest asks by themselves, a member is told.</summary>
    public void Begin()
    {
        if (!Js.Truthy(_page.Me()))
        {
            Poll();
        }

        Draw();
    }

    /// <summary>The village went to another tab, and the sound with it.</summary>
    public void Leave()
    {
        _listening = null;
        Draw();
    }

    /// <summary>Starts or stops it here, as its button does.</summary>
    public void Turn()
    {
        _listening = _listening != true;
        Draw();
    }

    /// <summary>Whether one listens.</summary>
    public bool Listening => _listening == true;

    /// <summary>How many ask for the next one, and how many it takes, or null.</summary>
    public Rows<double>? Asked => _state == null ? null : _state.Asked;

    public PanelState State
    {
        get
        {
            PanelNews? state = _state;
            PanelTrack? now = state == null ? null : state.Now;
            return new PanelState
            {
                Map = state == null ? null : state.Map,
                Now = now == null ? null : now.K,
                Id = now == null ? null : now.Id,
                Next = state == null ? new Rows<double>() : state.Next.Map(track => track.K),
                Asked = Asked,
                Shown = !_box.hidden,
                Listening = Listening,
                Playing = _player.Playing,
                Apart = _player.Apart,
                Trouble = _player.Trouble,
                Lit = _lit,
            };
        }
    }
}
