using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>
/// On the map, on the page: what one reaches without opening anything. With a
/// mouse it is a bar under the player: the pockets, each with its figure, and
/// what the hand does over them. With a finger it is the corner where the thumb
/// rests: one large button, which picks up what is at hand or uses what is in
/// it. The way into the bag is in both, beside that into build mode (BuildBar).
/// What one feels is said beside the hearts.
/// </summary>
public sealed class HandBar : IHandView
{
    private const string PickKey = "e", HandKey = "f";
    /// <summary>The bag's: the one it says, and the one it had before.</summary>
    private static readonly Rows<string> s_openKeys = Rows.Of("b", "i");
    /// <summary>The pockets' figures, by where they are on the keyboard: on a French one they want Shift. Or by what they write, as those at its right do.</summary>
    private static readonly Rows<string> s_digits = Rows.Of("Digit1", "Digit2", "Digit3", "Digit4", "Digit5"), s_figures = Rows.Of("1", "2", "3", "4", "5");
    /// <summary>The pictures, in pixels: two for one of the artwork, or three.</summary>
    private const double Small = 32, Large = 48;

    private readonly Dom.HTMLElement _open = Elements.ById<Dom.HTMLElement>("village-bag-open"), _deed = Elements.ById<Dom.HTMLElement>("village-deed"),
        _feeling = Elements.ById<Dom.HTMLElement>("village-feels"), _row = Elements.ById<Dom.HTMLElement>("village-pockets");
    /// <summary>The buttons of the pockets, none with a finger.</summary>
    private readonly Rows<Dom.HTMLElement> _pockets = new Rows<Dom.HTMLElement>();
    private readonly bool _finger;
    private BagKeeper _bag = null;

    /// <summary>`finger`: whether the page is steered with one, and no key is named.</summary>
    public HandBar(Dom.HTMLElement canvas, bool finger)
    {
        _finger = finger;
        TakeKey = finger ? "" : "E";
        UseKey = finger ? "" : "F";
        // The style sheet has a place for each of the two
        Elements.Toggle(canvas.parentElement, "data-finger", finger);
    }

    public string TakeKey { get; }
    public string UseKey { get; }

    public void Serve(BagKeeper bag)
    {
        _bag = bag;
        for (int i = 0; i < Pockets.Many && !_finger; i++)
        {
            _pockets.Add(MakePocket(i));
        }

        Elements.Fill(_row, _pockets);
        if (_finger)
        {
            ListenLarge();
        }
        else
        {
            Events.Listen(_deed, "click", _ => bag.UseHand());
        }

        Events.Listen(_open, "click", _ => bag.Turn());
        Events.ListenAll("keydown", e => Pressed(Js.As<Dom.KeyboardEvent>(e)));
    }

    /// <summary>
    /// The large button works as a finger lands on it: of a second one, while
    /// the first steers, the browser makes no click. That of the first is the
    /// same press again, and one with no finger (a key, a screen reader) counts none.
    /// </summary>
    private void ListenLarge()
    {
        Events.Listen(_deed, "pointerdown", e =>
        {
            if (Js.As<Dom.PointerEvent>(e).button == 0)
            {
                _bag.TakeShown();
            }
        });
        Events.Listen(_deed, "click", e =>
        {
            if (Js.As<Dom.MouseEvent>(e).detail == 0)
            {
                _bag.TakeShown();
            }
        });
    }

    private Dom.HTMLElement MakePocket(int place)
    {
        Dom.HTMLElement pocket = Elements.Make<Dom.HTMLElement>("button");
        pocket.setAttribute("type", "button");
        pocket.className = "village-tile village-pocket";
        pocket.setAttribute("aria-keyshortcuts", s_figures[place]);
        Events.Listen(pocket, "click", _ => _bag.TakeFrom(place));
        return pocket;
    }

    private void Pressed(Dom.KeyboardEvent e)
    {
        if (Events.IsTyping(e) || e.repeat || e.ctrlKey || e.metaKey || e.altKey)
        {
            return;
        }

        string key = Js.Lower(e.key);
        if (s_openKeys.Has(key) && _bag.MayTurn)
        {
            _bag.Turn();
        }

        if (!_bag.IsListening)
        {
            return;
        }

        switch (key)
        {
            case "escape":
                _bag.Close();
                break;
            case HandKey:
                _bag.UseHand();
                break;
            case PickKey:
                _bag.TakeNear();
                break;
            default:
                _bag.TakeFrom(s_digits.Has(e.code) ? s_digits.IndexOf(e.code) : s_figures.IndexOf(key));
                break;
        }
    }

    public void Draw()
    {
        _open.hidden = _row.hidden = !_bag.IsOffered;
        Elements.Mark(_open, "aria-expanded", _bag.IsOpen);
        for (int i = 0; i < _pockets.Count; i++)
        {
            DrawPocket(_pockets[i], i);
        }

        if (_finger)
        {
            DrawLarge();
        }
        else
        {
            DrawDeed();
        }

        _feeling.hidden = _bag.Feelings == "";
        _feeling.textContent = _bag.Feelings;
    }

    private static Dom.HTMLElement KeyOf(string key)
    {
        Dom.HTMLElement cap = Elements.Make<Dom.HTMLElement>("kbd");
        cap.textContent = key;
        cap.setAttribute("aria-hidden", "true");
        return cap;
    }

    private static void Name(Dom.HTMLElement button, string words, string key)
    {
        button.title = key == "" || words == "" ? words : words + " (" + key + ")";
        button.setAttribute("aria-label", words);
    }

    /// <summary>A pocket: its figure, and what it has, how many, and whether that is in the hand.</summary>
    private void DrawPocket(Dom.HTMLElement pocket, int place)
    {
        string? key = _bag.Pockets.At(place);
        Rows<object> parts = Rows.Of<object>(KeyOf(s_figures[place]));
        double many = key == null ? 0 : _bag.CountOf(key);
        if (key != null)
        {
            parts.Add(Items.PictureOf(key, Small));
        }

        if (many > 1)
        {
            Dom.HTMLElement count = Elements.Make<Dom.HTMLElement>("b");
            count.textContent = Js.Text(many);
            parts.Add(count);
        }

        Elements.Fill(pocket, parts);
        string name = key == null ? "Empty" : Items.NameOf(key);
        Name(pocket, many > 1 ? name + ", " + Js.Text(many) + " of them" : name, s_figures[place]);
        Elements.Mark(pocket, "aria-pressed", key != null && key == _bag.Worn.Hand);
        Elements.Toggle(pocket, "disabled", key == null);
    }

    /// <summary>What the hand does here, and its key. Nothing when it does nothing.</summary>
    private void DrawDeed()
    {
        _deed.hidden = _bag.DeedWords == null;
        if (_bag.DeedWords != null)
        {
            Elements.Fill(_deed, Rows.Of<object>(KeyOf(UseKey), _bag.DeedWords));
        }
    }

    /// <summary>The large button: what it picks up, or what is in the hand, and over it what it does.</summary>
    private void DrawLarge()
    {
        string? near = _bag.Near?.Key, key = near ?? _bag.Worn.Hand, words = near != null ? "Pick up" : _bag.DeedWords;
        Rows<object> parts = new Rows<object>();
        if (key != null)
        {
            parts.Add(Items.PictureOf(key, Large));
        }

        if (words != null)
        {
            Dom.HTMLElement said = Elements.Make<Dom.HTMLElement>("span");
            said.textContent = words;
            parts.Add(said);
        }

        _deed.hidden = !_bag.IsOffered;
        Elements.Fill(_deed, parts);
        Name(_deed, key == null ? "Nothing in the hand" : words == null ? Items.NameOf(key) : words + ": " + Items.NameOf(key), "");
        Elements.Toggle(_deed, "disabled", words == null);
    }
}
