using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>The bag, on the page: its panel, the button of what is in the hand, and the keys.</summary>
public sealed class BagPanel : IBagView
{
    /// <summary>A thing in the panel, in pixels: two for one of the artwork.</summary>
    private const double Size = 32;
    private const string PickKey = "e", OpenKey = "i", HandKey = "f";

    /// <summary>Where one has a thing on, in the order of the panel.</summary>
    private static readonly Rows<string> s_slots = Rows.Of("hand", "head", "face");

    /// <summary>The engine's canvas, which gets the keys back.</summary>
    private readonly Dom.HTMLCanvasElement _canvas;
    private readonly Dom.HTMLElement _open = Elements.ById<Dom.HTMLElement>("village-bag-open"), _panel = Elements.ById<Dom.HTMLElement>("village-bag"),
        _close = Elements.ById<Dom.HTMLElement>("village-bag-close"), _on = Elements.ById<Dom.HTMLElement>("village-bag-on"),
        _things = Elements.ById<Dom.HTMLElement>("village-bag-things"), _name = Elements.ById<Dom.HTMLElement>("village-bag-name"),
        _note = Elements.ById<Dom.HTMLElement>("village-bag-note"), _hint = Elements.ById<Dom.HTMLElement>("village-bag-hint"),
        _deed = Elements.ById<Dom.HTMLElement>("village-deed"), _feeling = Elements.ById<Dom.HTMLElement>("village-feels");
    private readonly Dom.HTMLButtonElement _use = Elements.ById<Dom.HTMLButtonElement>("village-bag-use"), _hold = Elements.ById<Dom.HTMLButtonElement>("village-bag-hold"),
        _lay = Elements.ById<Dom.HTMLButtonElement>("village-bag-lay"), _every = Elements.ById<Dom.HTMLButtonElement>("village-bag-every");
    private BagKeeper _bag = null;

    /// <summary>`finger`: whether the page is steered with one, and no key is named.</summary>
    public BagPanel(Dom.HTMLCanvasElement canvas, bool finger)
    {
        _canvas = canvas;
        TakeKey = finger ? "" : "E";
        UseKey = finger ? "" : "F";
    }

    public string TakeKey { get; }
    public string UseKey { get; }

    public void Serve(BagKeeper bag)
    {
        _bag = bag;
        Events.Listen(_deed, "click", _ => bag.UseHand());
        Events.Listen(_open, "click", _ => bag.Turn());
        Events.Listen(_close, "click", _ => bag.Close());
        Events.Listen(_use, "click", _ => bag.UseChosen());
        Events.Listen(_hold, "click", _ => bag.HoldChosen());
        Events.Listen(_lay, "click", _ => bag.LayChosen());
        Events.Listen(_every, "click", _ => bag.LayEvery());
        Events.ListenAll("keydown", e => Pressed(Js.As<Dom.KeyboardEvent>(e)));
    }

    private void Pressed(Dom.KeyboardEvent e)
    {
        if (Events.IsTyping(e) || e.repeat || e.ctrlKey || e.metaKey || e.altKey || !_bag.IsListening)
        {
            return;
        }

        switch (Js.Lower(e.key))
        {
            case OpenKey:
                _bag.Turn();
                break;
            case "escape":
                _bag.Close();
                break;
            case HandKey:
                _bag.UseHand();
                break;
            case PickKey:
                _bag.TakeNear();
                break;
        }
    }

    public void Draw()
    {
        _open.hidden = !_bag.IsOffered;
        Elements.Mark(_open, "aria-expanded", _bag.IsOpen);
        _panel.hidden = !_bag.IsOpen;
        if (_bag.IsOpen)
        {
            DrawPlaces();
            DrawChosen();
        }
    }

    public void DrawNote() => _note.textContent = _bag.Note;

    public void DrawDeed()
    {
        _deed.hidden = _bag.DeedLabel == null;
        if (_bag.DeedLabel != null)
        {
            _deed.textContent = _bag.DeedLabel;
        }

        _feeling.hidden = _bag.Feelings == "";
        _feeling.textContent = _bag.Feelings;
    }

    /// <summary>One place of the panel: a button, or an empty one. `label` says what the place is for.</summary>
    private static Dom.HTMLElement PlaceMade(string tag, string? label)
    {
        Dom.HTMLElement made = Elements.Make<Dom.HTMLElement>(tag);
        made.className = "village-bag-place";
        if (label != null)
        {
            Elements.SetData(made, "label", label);
        }

        return made;
    }

    /// <summary>One place of the panel with a thing in it, which is on them when it has a slot.</summary>
    private Dom.HTMLElement PlaceOf(string key, double many, string? slot, string? label)
    {
        Dom.HTMLElement made = PlaceMade("button", label);
        string name = Items.KindOf(key)?.Name ?? "";
        BagPick? chosen = _bag.Chosen;
        Js.SetField(made, "type", "button");
        made.title = many > 1 ? name + ", " + Js.Text(many) + " of them" : name;
        made.setAttribute("aria-label", made.title + (slot != null ? ", on you" : ""));
        Elements.Mark(made, "aria-pressed", chosen != null && chosen.Key == key && (chosen.Slot ?? null) == slot);
        Elements.SetData(made, "thing", key);
        Elements.Append(made, Items.PictureOf(key, Size));
        if (many > 1)
        {
            Dom.HTMLElement count = Elements.Make<Dom.HTMLElement>("b");
            count.textContent = Js.Text(many);
            Elements.Append(made, count);
        }

        Events.Listen(made, "click", _ =>
        {
            _bag.Choose(key, slot);
            Elements.Focus(_canvas);
        });
        return made;
    }

    /// <summary>What they have on, then what is in the bag, and the room that is left in it.</summary>
    private void DrawPlaces()
    {
        Elements.Fill(_on, s_slots.Map(slot =>
        {
            string? key = Js.Field<string>(_bag.Worn, slot), label = Items.Slots.Get(slot);
            return key != null ? PlaceOf(key, 1, slot, label) : PlaceMade("span", label);
        }));

        Rows<Dom.HTMLElement> things = _bag.Things.Map(key => PlaceOf(key, _bag.ManyOf(key), null, null));
        while (things.Count < _bag.Room)
        {
            things.Add(PlaceMade("span", null));
        }

        Elements.Fill(_things, things);
    }

    /// <summary>What the one chosen is for, and what can be done with it.</summary>
    private void DrawChosen()
    {
        Thing? kind = _bag.ChosenKind;
        double many = _bag.ChosenMany;
        string? use = _bag.ChosenUse;
        _name.textContent = kind != null ? kind.Name : _bag.IsEmpty ? "Nothing yet: pick up what lies about." : "Choose something";
        _hint.textContent = kind?.Hint ?? "";
        _use.hidden = use == null;
        if (use != null)
        {
            _use.textContent = use;
        }

        _hold.hidden = _lay.hidden = kind == null;
        _every.hidden = kind == null || many < 2;
        if (kind != null)
        {
            _hold.textContent = _bag.Chosen?.Slot != null ? "Put away" : kind.Slot == "hand" ? "Hold" : "Wear";
        }

        _every.textContent = "Lay all " + Js.Text(many) + " down";
        _use.disabled = _hold.disabled = _lay.disabled = _every.disabled = _bag.IsAsking;
    }
}
