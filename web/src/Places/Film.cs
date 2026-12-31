using System;
using Transpose;
using Transpose.Core;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>What the page may be told of the film, and a test read: that of its panel, and where it is.</summary>
[ObjectLiteral]
public sealed class FilmState : PanelState
{
    [Name("hush")] public bool Hush;
    /// <summary>The row they sit at, or null.</summary>
    [Name("row")] public double? Row;
    /// <summary>Where the screen was last put: "left,top,width,height,open", or "".</summary>
    [Name("screen")] public string Screen = "";
}

/// <summary>
/// The film of the cinema (film.js): its panel, and YouTube's player on the screen of the hall. What plays
/// is the live server's to say, as in the club: the panel and the player are those of the music, with other
/// words, and this besides:
///
///   - the player is not in the panel. It is a box of the page over the canvas, put where the screen is at
///     each picture (Cinema.cs), which moves by its style alone: a frame moved in the document would start
///     again. Nothing is drawn over it, nor stands before it, as YouTube asks.
///   - until a member presses Watch it holds that button instead, and YouTube does not know they are there.
///   - whoever sits sees the screen whole: the view goes there, as near as it fits, and comes back when they
///     get up.
///   - one does not go on to the next for the others alone: who added it does, or a manager, and the rest
///     ask for it (live.py).
/// </summary>
public sealed class Film
{
    /// <summary>How often the page of a guest who is not in the hall asks what the canopy says.</summary>
    private const double OutsideMs = 60000;
    /// <summary>Up to that width of window the panel goes across it, and above, down its right side.</summary>
    private const double Narrow = 760;

    private readonly PanelPage _page;
    private readonly string _hall;
    private readonly Func<bool> _manager;
    private readonly Func<double> _zoom, _scale;
    private readonly Action<double> _zoomTo;
    private readonly Dom.HTMLElement _screen, _watch, _full, _box, _fold, _title, _ways;
    private readonly MusicPanel _panel;

    /// <summary>What the live server says plays, or null.</summary>
    private PanelTrack? _playing;
    /// <summary>Where the screen was last put.</summary>
    private string _at = "";
    /// <summary>The row they sit at, and how near they looked until then.</summary>
    private double? _row;
    private double _before = 1;

    /// <summary>`hall`: the map of the cinema. `zoom`: how near they look, `zoomTo` to look so. `scale`: how large a tile is drawn at a zoom of 1 (px).</summary>
    public Film(PanelPage page, string hall, Func<bool> manager, Func<double> zoom, Action<double> zoomTo, Func<double> scale)
    {
        _page = page;
        _hall = hall;
        _manager = manager;
        _zoom = zoom;
        _zoomTo = zoomTo;
        _scale = scale;
        _screen = Elements.ById<Dom.HTMLElement>("village-film-screen");
        _watch = Elements.ById<Dom.HTMLElement>("village-film-watch");
        _full = Elements.ById<Dom.HTMLElement>("village-film-full");
        _box = Elements.ById<Dom.HTMLElement>("village-film");
        _fold = Elements.ById<Dom.HTMLElement>("village-film-fold");
        _title = Elements.First(".village-topbar > *");
        _ways = Elements.First(".village-ways");
        _panel = Music.MakePanel(HallPlace(), page);

        Cinema.OpenHall(hall, Put, Sits);
        Events.ListenAll("resize", Fit);
        Events.Listen(_watch, "click", () =>
        {
            _panel.Turn();
            _page.Back();
        });
        Events.Listen(_full, "click", () => Elements.FillScreen(_screen));
    }

    private PanelPlace HallPlace()
    {
        Table<string, string> notChanged = Music.NotChanged();
        notChanged.Set("refused", "You may not choose the film in this village.");
        notChanged.Set("lost", "Only from inside the cinema.");
        notChanged.Set("off", "There is no film in this village.");
        notChanged.Set("stands", "Sit down first: those who sit here ask for the next one.");
        notChanged.Set("theirs", "Only who added it takes it off, or a manager.");
        PanelPlace place = new PanelPlace(
            box: "village-film", volumeKey: "village.film.volume", volume: 70,
            begins: (map, began) => Cinema.Dim(began), ends: () => Cinema.Lighten(),
            listen: new PanelWords("Watch", "Watch it here, from YouTube, with the others"),
            stop: new PanelWords("Stop", "Stop it here. The others go on watching"),
            guest: "Sign in to the chat to choose the film.",
            notChanged: notChanged);
        place.Outside = OutsideMs;
        place.Takes = IsTheirs;
        place.Skips = Skips;
        place.Drawn = Drawn;
        return place;
    }

    /// <summary>Whether that one is the member's to take off or to end: they added it, or they are a manager.</summary>
    private bool IsTheirs(PanelTrack track) => track.By == _page.Me() || _manager();

    private PanelWords Skips(PanelTrack now)
    {
        if (IsTheirs(now))
        {
            return new PanelWords("Skip", "Go on to the next one, for everyone");
        }

        Rows<double>? asked = _panel.Asked;
        return new PanelWords(asked != null ? "Skip " + Js.TextOf(asked[0]) + "/" + Js.TextOf(asked[1]) : "Skip", "Ask for the next one: it takes half of those who sit here");
    }

    private void Drawn(PanelNews? state)
    {
        PanelTrack? playing = state == null ? null : state.Now;
        _playing = playing;
        Cinema.Announce(playing == null ? null : playing.Title ?? "", playing != null && playing.Seconds == 0);
        bool listening = _panel.Listening;
        _watch.hidden = listening;
        _full.hidden = !Screen.MayFillScreen() || playing == null || !listening;
        if (playing == null || _page.Where() != _hall)
        {
            Put(null);
        }
    }

    /// <summary>Puts the screen there on the canvas, or away with null. Shut, the curtain is before it.</summary>
    private void Put(HallScreen? place)
    {
        string next = place != null && _playing != null
            ? Js.Text(place.Left) + "," + Js.Text(place.Top) + "," + Js.Text(place.Width) + "," + Js.Text(place.Height) + (place.Open ? ",true" : ",false") : "";
        if (next == _at)
        {
            return;
        }

        _at = next;
        _screen.hidden = next == "";
        if (place == null || next == "")
        {
            return;
        }

        Elements.Style(_screen, "left", Js.Text(place.Left) + "px");
        Elements.Style(_screen, "top", Js.Text(place.Top) + "px");
        Elements.Style(_screen, "width", Js.Text(place.Width) + "px");
        Elements.Style(_screen, "height", Js.Text(place.Height) + "px");
        // Not `hidden`: the player loads meanwhile
        Elements.Style(_screen, "visibility", place.Open ? "" : "hidden");
    }

    /// <summary>
    /// What the panel takes of the window over the screen, or beside it, the name of the place in the corner,
    /// and the hearts and the buttons at the bottom.
    /// </summary>
    private HallTaken Taken()
    {
        Bounds under = Elements.Room(_ways);
        double bottom = under.Height != 0 ? Screen.High() - under.Top + 4 : 0;
        if (_box.hidden)
        {
            return new HallTaken(0, 0, bottom, 0);
        }

        if (Screen.Wide() <= Narrow)
        {
            return new HallTaken(Elements.Room(_fold).Bottom + 12, 0, bottom, 0);
        }

        return new HallTaken(0, Screen.Wide() - Elements.Room(_box).Left + 8, bottom, Elements.Room(_title).Bottom + 6);
    }

    /// <summary>As near as the whole screen fits in the window.</summary>
    private void Fit()
    {
        if (_row != null)
        {
            _zoomTo(Cinema.SizeFor(Screen.Wide(), Screen.High(), Js.As<double>(_row), Taken()) / _scale());
        }
    }

    /// <summary>They sit at that row of the hall, or got up.</summary>
    private void Sits(double? next)
    {
        if (next == _row)
        {
            return;
        }

        if (_row == null)
        {
            _before = _zoom();
        }

        _row = next;
        Items.LookWide(next != null);
        if (next == null)
        {
            _zoomTo(_before);
        }
        else
        {
            Fit();
        }
    }

    // --- what the page calls: that of the panel, and what the hall adds ---

    /// <summary>What the live server says of the film, or null where there is none.</summary>
    public void Tell(object? next) => _panel.Tell(next);

    public void Begin() => _panel.Begin();

    public void Leave() => _panel.Leave();

    public void Draw() => _panel.Draw();

    public void Turn() => _panel.Turn();

    /// <summary>One walked to another map.</summary>
    public void Moved()
    {
        if (_page.Where() != _hall)
        {
            Sits(null);
            Put(null);
        }

        _panel.Moved();
    }

    /// <summary>Whether one is in the hall while something plays: nobody talks there.</summary>
    public bool Hush => _playing != null && _page.Where() == _hall;

    public FilmState State
    {
        get
        {
            // The plain object of the panel, which is a new one each time
            FilmState state = Js.As<FilmState>(_panel.State);
            state.Hush = Hush;
            state.Row = _row;
            state.Screen = _at;
            return state;
        }
    }
}
