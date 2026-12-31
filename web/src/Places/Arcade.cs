using System;
using System.Threading.Tasks;
using Transpose;
using Transpose.Core;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>What is on in the cabinet, for a test to read: no game while one chooses. A plain object.</summary>
[ObjectLiteral]
public sealed class ArcadeState
{
    [Name("game")] public string? Game;
    [Name("title")] public string? Title;
}

/// <summary>
/// The arcade cabinet one plays at (arcade.js): a click on one, Play, and it stands before the whole page.
/// Its screen shows the games of wasm4.org, one chooses, and comes back to them from the game without
/// leaving the cabinet.
///
/// The games are not ours and are not here. games.json (games.py) says which there are. Their pictures are
/// wasm4.org's, and the screen, once one plays, is a frame that holds its player: it reads nothing of this
/// page. That site is asked by whoever stands at a cabinet, not before. What a game keeps, a high score, it
/// keeps there.
///
/// The keys are the game's while one plays, Escape too: a frame of another site tells this page nothing of
/// them. One leaves by the buttons, or by a click beside the cabinet.
///
/// On a touch screen that player draws a pad of its own, beside or under the game, and the cabinet is what
/// is left around it.
///
/// A game is the three words games.json has of it: its name, its title, its authors.
/// </summary>
public sealed partial class Arcade
{
    private const string Site = "https://wasm4.org";
    // What its screen says behind the game, which hides it. Without WebGL that
    // player ends before it draws anything, and says so to nobody: LibreWolf, for
    // one, asks its user first, by an icon that is all one sees of it
    private const string Loading = "Loading…";
    private const string Nothing = "Nothing to see? The games are drawn with WebGL, which your browser keeps off. "
        + "Allow it for wasm4.org, from the icon in the address bar, then play again.";
    private const double NothingMs = 1500;

    private readonly Dom.HTMLElement _canvas;
    private readonly Action<string> _say;
    private readonly Action? _change;
    private readonly Dom.HTMLDialogElement _box;
    private readonly Dom.HTMLElement _room, _sign, _name, _by, _screen, _note, _panel, _menu, _grid, _none, _back;
    private readonly Surface _cabinet;
    private readonly Dom.HTMLAnchorElement _page;
    private readonly Dom.HTMLInputElement _search;
    /// <summary>What wasm4.org's player asks before it draws its pad, in the same words.</summary>
    private readonly Dom.MediaQueryList _touch;
    /// <summary>Once they were asked for.</summary>
    private Rows<Rows<string>>? _games;
    /// <summary>The element of each, in the list.</summary>
    private readonly Table<Rows<string>?, Dom.HTMLElement> _tiles = new Table<Rows<string>?, Dom.HTMLElement>();
    private bool _asking;
    /// <summary>Those that have what is typed.</summary>
    private Rows<Rows<string>> _shown = new Rows<Rows<string>>();
    /// <summary>The one Enter starts.</summary>
    private Rows<string>? _chosen;
    /// <summary>The one on, null while one chooses.</summary>
    private Rows<string>? _game;
    private ArcadeLook _look = s_red;
    private Dom.HTMLIFrameElement? _frame;
    /// <summary>Where the button of the mouse went down.</summary>
    private Dom.HTMLElement? _pressed;

    /// <summary>`canvas`: the map, which gets the keys back. `say`: what went wrong, over the map. `change`: one came to the games, began to play, or left.</summary>
    public Arcade(Dom.HTMLElement canvas, Action<string> say, Action? change = null)
    {
        _canvas = canvas;
        _say = say;
        _change = change;
        _box = Elements.ById<Dom.HTMLDialogElement>("village-arcade");
        _room = Elements.ById<Dom.HTMLElement>("village-arcade-room");
        _cabinet = Elements.ById<Surface>("village-arcade-cabinet");
        _sign = Elements.ById<Dom.HTMLElement>("village-arcade-sign");
        _name = Elements.ById<Dom.HTMLElement>("village-arcade-name");
        _by = Elements.ById<Dom.HTMLElement>("village-arcade-by");
        _page = Elements.ById<Dom.HTMLAnchorElement>("village-arcade-page");
        _screen = Elements.ById<Dom.HTMLElement>("village-arcade-screen");
        _note = Elements.ById<Dom.HTMLElement>("village-arcade-note");
        _panel = Elements.ById<Dom.HTMLElement>("village-arcade-panel");
        _menu = Elements.ById<Dom.HTMLElement>("village-arcade-menu");
        _search = Elements.ById<Dom.HTMLInputElement>("village-arcade-search");
        _grid = Elements.ById<Dom.HTMLElement>("village-arcade-games");
        _none = Elements.ById<Dom.HTMLElement>("village-arcade-none");
        _back = Elements.ById<Dom.HTMLElement>("village-arcade-back");
        _touch = Screen.Asks("(hover: none) or (pointer: coarse)");
        Listen();
    }

    // --- the games ---

    [Template("{a}.localeCompare({b}, \"en\", { ignorePunctuation: true })")]
    private static extern double Compare(string a, string b);

    [Template("{words}.normalize(\"NFKD\").toLowerCase().replace({signs}, \"\")")]
    private static extern string Bare(string words, es5.RegExp signs);

    [Template("{text}.split(/\\s+/)")]
    private static extern Rows<string> Words(string text);

    private static readonly es5.RegExp s_signs = new es5.RegExp("[^\\p{L}\\p{N}\\s]", "gu");

    /// <summary>The games as one looks for them: by title, whatever sign it begins with.</summary>
    public static Rows<Rows<string>> Ordered(Rows<Rows<string>> games)
    {
        return games.Copy().Sort((a, b) => Compare(a[1], b[1]));
    }

    /// <summary>As one types it: no accent, no capital, no sign.</summary>
    private static string Plain(string words) => Bare(words, s_signs);

    /// <summary>Whether a game has every word typed in its title or in its authors.</summary>
    public static bool Meant(Rows<string> game, string typed)
    {
        string said = Plain(Js.TextOf(game[1]) + " " + Js.TextOf(game[2]));
        return Words(Plain(typed)).All(word => NetPage.Holds(said, word));
    }

    /// <summary>Where an arrow leads from the game `at`, among `count` in rows of `columns`.</summary>
    public static int Step(int at, string key, int count, int columns)
    {
        int to = at + (key == "ArrowLeft" ? -1 : key == "ArrowRight" ? 1 : key == "ArrowUp" ? -columns : key == "ArrowDown" ? columns : 0);
        if (to < 0)
        {
            return at;
        }

        if (to < count)
        {
            return to;
        }

        // The last row may be a short one: down to its end
        double across = columns;
        return Math.Floor(at / across) < Math.Floor((count - 1) / across) ? count - 1 : at;
    }

    /// <summary>The address of wasm4.org's player for a game, as its own pages write it.</summary>
    public static string PlayerOf(Rows<string> game)
    {
        return Site + "/embed/#?url=" + NetPage.Encoded("/carts/" + game[0] + ".wasm") + "&disk-prefix=" + NetPage.Encoded(game[0]);
    }

    /// <summary>The picture wasm4.org shows of a game.</summary>
    public static string PictureOf(Rows<string> game) => Site + "/carts/" + NetPage.Encoded(game[0]) + ".png";

    /// <summary>The page wasm4.org has for a game.</summary>
    public static string PageOf(Rows<string> game) => Site + "/play/" + NetPage.Encoded(game[0]);

    [Template("fetch({address})")]
    private static extern es5.Promise<Dom.Response> Fetch(Dom.URL address);

    [Template("{answer}.json()")]
    private static extern es5.Promise<object> Read(Dom.Response answer);

    private async Task List()
    {
        try
        {
            Dom.Response answer = await Fetch(Screen.Beside("games.json")).ToTask();
            if (answer.ok)
            {
                object said = await Read(answer).ToTask();
                _games = Ordered(Js.As<Rows<Rows<string>>>(Js.Field<object>(said, "games")));
            }
        }
        catch
        {
            // Said by Play(), and asked again the next time
        }

        if (_games != null)
        {
            for (int i = 0; i < _games.Count; i++)
            {
                _tiles.Set(_games[i], Tile(_games[i]));
            }
        }

        Elements.AppendAll(_grid, _tiles.Values());
    }

    private Dom.HTMLElement Tile(Rows<string> each)
    {
        Dom.HTMLElement element = Elements.Make<Dom.HTMLElement>("div");
        Dom.HTMLImageElement picture = Elements.Make<Dom.HTMLImageElement>("img");
        Dom.HTMLElement title = Elements.Make<Dom.HTMLElement>("strong"), authors = Elements.Make<Dom.HTMLElement>("span");
        element.id = "village-arcade-game-" + each[0];
        element.className = "village-arcade-game";
        element.setAttribute("role", "option");
        element.title = each[1] + ", by " + each[2];
        // Asked for once it is about to be seen
        Media.Lazy(picture);
        Media.Referrer(picture, "no-referrer");
        picture.alt = "";
        picture.draggable = false;
        picture.src = PictureOf(each);
        title.textContent = each[1];
        authors.textContent = each[2];
        Elements.AppendAll(element, Rows.Of(picture, title, authors));
        Events.Listen(element, "click", () => Start(each));
        return element;
    }

    private void Choose(Rows<string>? next)
    {
        Dom.HTMLElement? before = _tiles.Get(_chosen);
        if (before != null)
        {
            before.removeAttribute("aria-selected");
        }

        _chosen = next;
        Dom.HTMLElement? element = _tiles.Get(next);
        _search.setAttribute("aria-activedescendant", element == null ? "" : element.id);
        if (element == null)
        {
            return;
        }

        element.setAttribute("aria-selected", "true");
        // The list alone: scrollIntoView() may move the cabinet, whose foot is
        // under the window
        _grid.scrollTop = Math.Min(element.offsetTop, Math.Max(_grid.scrollTop, element.offsetTop + element.offsetHeight - _grid.clientHeight));
    }

    /// <summary>The games, once they came: nobody chooses among them before.</summary>
    private Rows<Rows<string>> GamesThere => Js.As<Rows<Rows<string>>>(_games);

    /// <summary>The games that have what is typed.</summary>
    private void Sift()
    {
        Rows<Rows<string>> shown = GamesThere.Where(each => Meant(each, _search.value));
        _shown = shown;
        _tiles.Each((element, each) =>
        {
            element.hidden = each == null || !shown.Has(each);
        });
        _none.hidden = shown.Count > 0;
    }

    // --- one plays, or chooses ---

    /// <summary>The game ends with its frame, its sound too.</summary>
    private void End()
    {
        if (_frame != null)
        {
            _frame.remove();
        }

        _frame = null;
        _game = null;
    }

    /// <summary>What the cabinet shows around the screen: with a game on, or to choose one.</summary>
    private void Dress()
    {
        Rows<string>? game = _game;
        _menu.hidden = game != null;
        _back.hidden = _note.hidden = game == null;
        Elements.Toggle(_box, "data-playing", game != null);
        _name.textContent = _name.title = game != null ? game[1] : "Choose a game";
        _by.textContent = _by.title = game != null ? "by " + game[2] + ", on" : Js.Text(GamesThere.Count) + " games, on";
        _page.href = game != null ? PageOf(game) : Site + "/play/";
        Lay();
    }

    private void Changed()
    {
        if (_change != null)
        {
            _change();
        }
    }

    /// <summary>The games, with the last one played under the keys.</summary>
    private void Offer()
    {
        End();
        Dress();
        Choose(_chosen);
        // A finger would get the keyboard of the phone over the games
        Elements.Focus((_touch.matches ? _grid : _search));
        Changed();
    }

    [Template("document.activeElement?.closest(\"#village-arcade-panel\")")]
    private static extern Dom.Element? PanelWithKeys();

    private void Start(Rows<string> next)
    {
        Choose(next);
        _game = next;
        Dom.HTMLIFrameElement frame = Elements.Make<Dom.HTMLIFrameElement>("iframe");
        _frame = frame;
        frame.title = next[1];
        // Sound without a click in it, and a pad plugged in. Not the full
        // screen: it takes it at the first touch, and hides the way out
        Media.Allow(frame, "autoplay; gamepad");
        Media.Referrer(frame, "no-referrer");
        // It may neither move this page nor open another
        Media.Sandbox(frame, "allow-scripts allow-same-origin");
        _note.textContent = Loading;
        Events.Listen(frame, "load", () =>
        {
            if (frame != _frame)
            {
                return;
            }

            if (PanelWithKeys() == null)
            {
                frame.focus();
            }

            Js.Later(
                () =>
                {
                    if (frame == _frame)
                    {
                        _note.textContent = Nothing;
                    }
                },
                NothingMs);
        });
        frame.src = PlayerOf(next);
        Elements.Append(_screen, frame);
        Dress();
        frame.focus();
        Changed();
    }

    private static void Put(Dom.HTMLElement element, ArcadeBox place)
    {
        Elements.Style(element, "left", Js.Text(place.Left) + "px");
        Elements.Style(element, "top", Js.Text(place.Top) + "px");
        Elements.Style(element, "width", Js.Text(place.Width) + "px");
        Elements.Style(element, "height", Js.Text(place.Height) + "px");
    }

    /// <summary>All of it, for the window as it is. The frame stays: made again, the game would start over.</summary>
    private void Lay()
    {
        if (!_box.open)
        {
            return;
        }

        ArcadePlan plan = Fit(_room.clientWidth, _room.clientHeight, _touch.matches, Screen.PixelRatio());
        Elements.Toggle(_box, "data-touch", plan.Touch);
        Put(Js.As<Dom.HTMLElement>(_cabinet), plan.Cabinet);
        Put(_sign, plan.Sign);
        Put(_screen, plan.Screen);
        Put(_panel, plan.Panel ?? plan.Sign);
        Draw(_cabinet, plan, _look);
        if (_frame != null)
        {
            Elements.Style(_frame, "width", Js.Text(100 / plan.Shrink) + "%");
            Elements.Style(_frame, "height", Js.Text(100 / plan.Shrink) + "%");
            Elements.Style(_frame, "transform", plan.Shrink < 1 ? "scale(" + Js.Text(plan.Shrink) + ")" : "");
        }

        // As large as it goes: the font is drawn at 12 or at 24
        _name.removeAttribute("data-small");
        Elements.Toggle(_name, "data-small", _name.scrollWidth > _name.clientWidth);
    }

    // --- what one does ---

    private void Listen()
    {
        Events.ListenAll("resize", Lay);
        Events.Listen(_box, "close", () =>
        {
            End();
            Elements.Focus(_canvas);
            Changed();
        });
        // Escape, when the keys are not the game's, and the way back of a phone:
        // from the game to the others, then out
        Events.Listen(_box, "cancel", e =>
        {
            if (_game == null)
            {
                return;
            }

            e.preventDefault();
            Offer();
        });
        Events.Listen(_back, "click", Offer);
        Events.Listen(Elements.ById<Dom.HTMLElement>("village-arcade-quit"), "click", () => _box.close());
        Events.Listen(_box, "click", Clicked);
        Events.Listen(_box, "mousedown", e =>
        {
            _pressed = Events.Aim(e);
            if (_game != null && Events.Aim(e).closest("a, button") == null)
            {
                e.preventDefault();
            }
        });
        Events.Listen(_search, "input", () =>
        {
            Sift();
            Choose(_shown[0]);
        });
        // Nobody walks meanwhile: the engine listens to the window. It still
        // hears a key let go, or the player would walk on
        Events.ListenKeysFirst(Pressed);
    }

    private void Clicked(Dom.Event e)
    {
        Dom.HTMLElement target = Events.Aim(e);
        if (target == _box || target == _room)
        {
            // Not where a hand that scrolled the games let go
            if (target == _pressed)
            {
                _box.close();
            }
        }
        else if (_frame != null)
        {
            // The keys stay the game's, whatever of the cabinet one touches
            _frame.focus();
        }
        else if (_box.open && !_touch.matches)
        {
            Elements.Focus(_search);
        }
    }

    [Template("({e}.isComposing || {e}.ctrlKey || {e}.altKey || {e}.metaKey || {e}.shiftKey)")]
    private static extern bool IsMeantElsewhere(Dom.KeyboardEvent e);

    private void Pressed(Dom.KeyboardEvent e)
    {
        if (!_box.open)
        {
            return;
        }

        e.stopPropagation();
        if (_game != null || IsMeantElsewhere(e))
        {
            return;
        }

        if (Js.Starts(e.key, "Arrow"))
        {
            e.preventDefault();
            int at = _chosen == null ? -1 : _shown.IndexOf(_chosen);
            Choose(_shown[Step(Js.Int(Math.Max(0, at)), e.key, _shown.Count, Elements.Columns(_grid))]);
        }
        else if (e.key == "Enter" && !e.repeat && Events.Aim(e).closest("a, button") == null)
        {
            e.preventDefault();
            // The keyboard of a phone lies over the games it found
            if (_touch.matches && Events.Aim(e) == _search)
            {
                _search.blur();
            }
            else if (_chosen != null)
            {
                Start(_chosen);
            }
        }
    }

    // --- what the page calls ---

    /// <summary>Whether that piece is one to play at.</summary>
    public bool Is(Piece piece) => Js.Starts(piece.DefinitionKey, "recreation.arcade.");

    public async Task Play(Piece piece)
    {
        if (_box.open || _asking)
        {
            return;
        }

        _asking = true;
        await (_games != null ? Task.CompletedTask : List());
        _asking = false;
        if (_games == null)
        {
            _say("The machine does not start: try again in a moment.");
            return;
        }

        _look = LookOf(piece.DefinitionKey);
        _search.value = "";
        Sift();
        _chosen = _chosen ?? _shown[0];
        _box.showModal();
        Offer();
    }

    public bool Open => _box.open;

    /// <summary>What is on, or null when nobody stands at a cabinet.</summary>
    public ArcadeState? State => _box.open ? new ArcadeState { Game = _game == null ? null : _game[0], Title = _game == null ? null : _game[1] } : null;
}
