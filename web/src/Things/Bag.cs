using System;
using System.Threading.Tasks;
using Transpose;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>Where the player stands.</summary>
public sealed class BagPlace
{
    public readonly string Map;
    public readonly double X, Y;
    public BagPlace(string map, double x, double y) { Map = map; X = x; Y = y; }
}

/// <summary>What the player feels, and for how many seconds, as the server says it: a plain { fast, small }.</summary>
[ObjectLiteral]
public sealed class BagFeels
{
    [Name("fast")] public double? Fast;
    [Name("small")] public double? Small;
}

/// <summary>What makeBag is given.</summary>
public sealed class BagOptions
{
    /// <summary>The engine's canvas, which gets the keys back.</summary>
    public Dom.HTMLCanvasElement Canvas = null;
    /// <summary>How many different things a bag holds.</summary>
    public double Room;
    /// <summary>Where the player stands.</summary>
    public Func<BagPlace> Where = null;
    /// <summary>The live server: a plain { map, do, ... } with the keys the JavaScript sends, and no other.</summary>
    public Func<object, Task<LiveAnswer>> Ask = null;
    /// <summary>walk(map, find, then): walks the player up to what find() gives.</summary>
    public Action<string, Func<Heap?>, Func<Heap, Task>> Walk = null;
    /// <summary>Says for a moment what went wrong.</summary>
    public Action<string> Say = null;
    /// <summary>Whether the player walks: they do not build, nor look at a picture.</summary>
    public Func<bool> Free = null;
    /// <summary>Whether the page is steered with one.</summary>
    public bool Finger;
    /// <summary>The furniture of the map they are on.</summary>
    public Func<Rows<Piece>> Pieces = null;
    /// <summary>In how long what they do is seen to have come to something (ms): 0 when it is not seen.</summary>
    public Func<double>? Wait;
    /// <summary>The panel opens; what is shown changed.</summary>
    public Action? OnOpen, OnChange;
    /// <summary>What they feel, and for how many seconds.</summary>
    public Action<BagFeels>? OnFeels;
}

/// <summary>For a test to read, and for the page: a plain object with the keys of the JavaScript.</summary>
[ObjectLiteral]
public sealed class BagState
{
    [Name("offered")] public bool Offered;
    [Name("open")] public bool Open;
    /// <summary>A plain { thing: how many }.</summary>
    [Name("bag")] public object Bag = null;
    [Name("on")] public Outfit On = null;
    [Name("chosen")] public object? Chosen;
    [Name("note")] public string Note = "";
    [Name("deed")] public string? Deed;
    [Name("feels")] public string Feels = "";
    [Name("busy")] public bool Busy;
}

/// <summary>What the server says the player carries, has on and feels. Nothing in it is sure.</summary>
[ObjectLiteral]
internal sealed class BagSaid
{
    /// <summary>A plain { thing: how many }.</summary>
    [Name("bag")] public object? Bag;
    [Name("on")] public object? On;
    [Name("feels")] public BagFeels? Feels;
}

/// <summary>What is asked of the live server: a plain object with the keys live.py takes, in the order the JavaScript has them.</summary>
[ObjectLiteral]
internal sealed class BagQuestion
{
    [Name("do")] public string Do = "";
    [Name("key")] public string? Key;

    [Template("({ do: \"take\", id: {id} })")] public static extern BagQuestion Take(string id);
    [Template("({ do: \"wear\", key: {key} })")] public static extern BagQuestion Wear(string? key);
    /// <summary>What they have on there goes back into the bag.</summary>
    [Template("({ do: \"bare\", slot: {slot} })")] public static extern BagQuestion Bare(string slot);
    [Template("({ do: \"lay\", slot: {slot} })")] public static extern BagQuestion LayWorn(string slot);
    [Template("({ do: \"lay\", key: {key}, many: {many} })")] public static extern BagQuestion Lay(string key, double many);
    [Template("({ do: \"make\", key: {key} })")] public static extern BagQuestion Make(string key);
    [Template("({ do: \"use\", key: {key} })")] public static extern BagQuestion Use(string? key);
    /// <summary>At that piece of furniture.</summary>
    [Template("({ do: \"use\", key: {key}, id: {piece} })")] public static extern BagQuestion UseAt(string? key, string piece);
    /// <summary>The same, on that map: what is sent.</summary>
    [Template("({ map: {map}, ...{what} })")] public static extern object On(string map, BagQuestion what);
}

/// <summary>What the bag and the body ask of the page that PanelDom has no word for.</summary>
internal static class BagPage
{
    [Template("{element}.append({child})")] public static extern void Append(object element, object child);
    [Template("clearTimeout({id})")] public static extern void Forget(int? id);
    /// <summary>A Map as a plain object.</summary>
    [Template("Object.fromEntries({table})")] public static extern object Plain(Table<string, double> table);

    /// <summary>For an attribute that says "true" or "false".</summary>
    public static string YesNo(bool yes) => yes ? "true" : "false";

    /// <summary>Whether whoever presses that key writes, or is in a dialog.</summary>
    public static bool IsTyping(Dom.KeyboardEvent e) => PanelDom.IsIn(e.target, "input, textarea, select, dialog, [contenteditable]");
}

/// <summary>
/// The bag (bag.js): what a member carries, how they come by it, and what they
/// do with it.
///
/// A click on what lies about walks the member up to it and picks it up; a key
/// picks up what is at hand. The panel shows the bag and what one has on, what
/// the one chosen is for, and what can be done with it: use it, hold it, wear
/// it, put it away, lay it down. What is in the hand is used by a key or a
/// button, wherever one stands, and at a piece of furniture by a click on it
/// (Objects). The live server decides of all of them (live.py), and says what
/// the bag holds afterwards: nothing is shown before it did.
///
/// A guest, whom the server does not know, sees what lies about and has no bag.
/// </summary>
public sealed class BagKeeper
{
    // A thing in the panel, in pixels: two for one of the artwork
    private const double Size = 32;
    private const string TakeKey = "e", OpenKey = "i", UseKey = "f";

    /// <summary>Where one has a thing on, in the order of the panel.</summary>
    private static readonly Rows<string> s_slots = Rows.Of("hand", "head", "face");
    /// <summary>What takes a while, which a step ends (live.py).</summary>
    private static readonly Rows<string> s_slow = Rows.Of("fish", "grill");
    /// <summary>What is said when nothing came of it.</summary>
    private static readonly Table<string, string> s_nothing = NothingWords();
    private static readonly Table<string, string> s_feelings = FeelingWords();
    /// <summary>Why something was not picked up, laid down or put on (live.py).</summary>
    private static readonly Table<string, string> s_notCarried = NotCarriedWords();

    private readonly BagOptions _options;
    private readonly Dom.HTMLElement _openButton, _all, _close, _on, _things, _name, _note, _hint, _deed, _feeling;
    private readonly Dom.HTMLButtonElement _use, _hold, _lay, _every;
    /// <summary>Thing -> how many.</summary>
    private Table<string, double> _bag = new Table<string, double>();
    private Outfit _worn = new Outfit();
    private Picked? _chosen;
    private bool _opened, _offered, _asking;
    /// <summary>Fishing, or grilling: the rest of the bag stays theirs meanwhile.</summary>
    private bool _busy;
    /// <summary>Fast or small -> until when.</summary>
    private Table<string, double> _feels = new Table<string, double>();
    private int? _ticking;

    /// <summary>The thing one chose: of the bag, or of what one has on when it has a slot.</summary>
    private sealed class Picked
    {
        public readonly string Key;
        public readonly string? Slot;
        public Picked(string key, string? slot) { Key = key; Slot = slot; }
    }

    /// <summary>What can be done with the one chosen, right from the bag.</summary>
    private sealed class Doable
    {
        public readonly string Label;
        public readonly BagQuestion What;
        public Doable(string label, BagQuestion what) { Label = label; What = what; }
    }

    /// <summary>How a question ended. `Wrong`: what went wrong, or null. Not `Asked` when another one still waits for its answer.</summary>
    private sealed class Outcome
    {
        public readonly bool Asked;
        public readonly string? Wrong;
        public Outcome(bool asked, string? wrong) { Asked = asked; Wrong = wrong; }
    }

    private static Table<string, string> NothingWords()
    {
        Table<string, string> words = new Table<string, string>();
        words.Set("dig", "Nothing here");
        words.Set("fish", "It got away");
        return words;
    }

    private static Table<string, string> FeelingWords()
    {
        Table<string, string> words = new Table<string, string>();
        words.Set("fast", "Fast");
        words.Set("small", "Small");
        return words;
    }

    private static Table<string, string> NotCarriedWords()
    {
        Table<string, string> why = new Table<string, string>();
        why.Set("gone", "Somebody was faster: it is gone.");
        why.Set("far", "You cannot get to it from here.");
        why.Set("full", "Your bag is full: lay something down first.");
        why.Set("stack", "Your bag holds no more of those.");
        why.Set("laid", "Too much of yours lies about already: pick some up first.");
        why.Set("crowded", "Too much lies about here already.");
        why.Set("unknown", "You no longer have that.");
        why.Set("refused", "You may not carry anything in this village.");
        why.Set("lost", "The village lost sight of you: take a step, then try again.");
        why.Set("hand", "Take it in your hand first.");
        why.Set("place", "Not here.");
        why.Set("hard", "The ground is too hard here: try grass or earth.");
        why.Set("theirs", "This land is not yours.");
        why.Set("taken", "No room here: take a step.");
        why.Set("tired", "Enough holes for now: yours fill up in a few minutes.");
        why.Set("dry", "No flower here waits for water: plant one first.");
        why.Set("weak", "A ghost cannot do that: eat something first.");
        why.Set("slow down", "Too fast: wait a moment.");
        why.Set("not kept", "The village could not keep that: nothing changed.");
        why.Set("unreachable", "No answer: try again in a moment.");
        return why;
    }

    private static string? WhyNot(string? error) => s_notCarried.Get(error) ?? s_notCarried.Get("unreachable");

    /// <summary>To be made once the page is there.</summary>
    public BagKeeper(BagOptions options)
    {
        _options = options;
        _openButton = PanelDom.ById<Dom.HTMLElement>("village-bag-open");
        _all = PanelDom.ById<Dom.HTMLElement>("village-bag");
        _close = PanelDom.ById<Dom.HTMLElement>("village-bag-close");
        _on = PanelDom.ById<Dom.HTMLElement>("village-bag-on");
        _things = PanelDom.ById<Dom.HTMLElement>("village-bag-things");
        _name = PanelDom.ById<Dom.HTMLElement>("village-bag-name");
        _use = PanelDom.ById<Dom.HTMLButtonElement>("village-bag-use");
        _lay = PanelDom.ById<Dom.HTMLButtonElement>("village-bag-lay");
        _every = PanelDom.ById<Dom.HTMLButtonElement>("village-bag-every");
        _note = PanelDom.ById<Dom.HTMLElement>("village-bag-note");
        _hint = PanelDom.ById<Dom.HTMLElement>("village-bag-hint");
        _hold = PanelDom.ById<Dom.HTMLButtonElement>("village-bag-hold");
        _deed = PanelDom.ById<Dom.HTMLElement>("village-deed");
        _feeling = PanelDom.ById<Dom.HTMLElement>("village-feels");

        PanelDom.Listen(_deed, "click", _ => UseHand());
        PanelDom.Listen(_openButton, "click", _ => Turn());
        PanelDom.Listen(_close, "click", _ => Close());
        PanelDom.Listen(_use, "click", _ => UseChosen());
        PanelDom.Listen(_hold, "click", _ => HoldChosen());
        PanelDom.Listen(_lay, "click", _ => LayChosen());
        PanelDom.Listen(_every, "click", _ => LayEvery());
        PanelDom.ListenAll("keydown", e => Pressed(Js.As<Dom.KeyboardEvent>(e)), false);
        Draw();
    }

    // --- the panel ---

    private void Note(string words)
    {
        _note.textContent = words;
    }

    /// <summary>One place of the panel: a button, or an empty one. `label` says what the place is for.</summary>
    private static Dom.HTMLElement PlaceMade(string tag, string? label)
    {
        Dom.HTMLElement made = PanelDom.Make<Dom.HTMLElement>(tag);
        made.className = "village-bag-place";
        if (label != null)
        {
            PanelDom.SetData(made, "label", label);
        }

        return made;
    }

    /// <summary>One place of the panel with a thing in it, which is on them when it has a slot.</summary>
    private Dom.HTMLElement PlaceOf(string key, double many, string? slot, string? label)
    {
        Dom.HTMLElement made = PlaceMade("button", label);
        Surface cut = PanelDom.Make<Surface>("canvas");
        string name = Items.KindOf(key)?.Name ?? "";
        Js.SetField(made, "type", "button");
        made.title = many > 1 ? name + ", " + Js.Text(many) + " of them" : name;
        made.setAttribute("aria-label", made.title + (slot != null ? ", on you" : ""));
        made.setAttribute("aria-pressed", BagPage.YesNo(_chosen != null && _chosen.Key == key && _chosen.Slot == slot));
        PanelDom.SetData(made, "thing", key);
        cut.Width = cut.Height = Size;
        Canvas ctx = cut.Pen();
        ctx.ImageSmoothingEnabled = false;
        Items.DrawThing(ctx, key, 0, Size, Size);
        BagPage.Append(made, cut);
        if (many > 1)
        {
            Dom.HTMLElement count = PanelDom.Make<Dom.HTMLElement>("b");
            count.textContent = Js.Text(many);
            BagPage.Append(made, count);
        }

        PanelDom.Listen(made, "click", _ =>
        {
            _chosen = new Picked(key, slot);
            Note("");
            Draw();
            PanelDom.Focus(_options.Canvas);
        });
        return made;
    }

    private double ManyOf(string key) => _bag.Has(key) ? _bag.Get(key) : 0;

    private bool IsThere(Picked one) => one.Slot != null ? Js.Field<string>(_worn, one.Slot) == one.Key : _bag.Has(one.Key);

    public void Draw()
    {
        _openButton.hidden = !_offered;
        _openButton.setAttribute("aria-expanded", BagPage.YesNo(_opened));
        _all.hidden = !_opened;
        // What was chosen may be gone, or on oneself by now
        if (_chosen != null && !IsThere(_chosen))
        {
            _chosen = null;
        }

        if (_opened)
        {
            DrawPlaces();
            DrawChosen();
        }

        DrawDeed();
        _options.OnChange?.Invoke();
    }

    /// <summary>What they have on, then what is in the bag, and the room that is left in it.</summary>
    private void DrawPlaces()
    {
        Rows<Dom.HTMLElement> places = new Rows<Dom.HTMLElement>();
        for (int i = 0; i < s_slots.Count; i++)
        {
            string slot = s_slots[i];
            string? key = Js.Field<string>(_worn, slot), label = Items.Slots.Get(slot);
            places.Add(key != null ? PlaceOf(key, 1, slot, label) : PlaceMade("span", label));
        }

        Rows<Dom.HTMLElement> things = new Rows<Dom.HTMLElement>();
        Rows<string> keys = _bag.Keys();
        for (int i = 0; i < keys.Count; i++)
        {
            things.Add(PlaceOf(keys[i], ManyOf(keys[i]), null, null));
        }

        while (things.Count < _options.Room)
        {
            things.Add(PlaceMade("span", null));
        }

        PanelDom.Fill(_on, places);
        PanelDom.Fill(_things, things);
    }

    /// <summary>What the one chosen is for, and what can be done with it.</summary>
    private void DrawChosen()
    {
        Thing? kind = _chosen == null ? null : Items.KindOf(_chosen.Key);
        double many = _chosen != null && _chosen.Slot == null ? ManyOf(_chosen.Key) : 1;
        bool some = _bag.Count > 0 || Js.Keys(_worn).Count > 0;
        _name.textContent = kind != null ? kind.Name : some ? "Choose something" : "Nothing yet: pick up what lies about.";
        _hint.textContent = kind?.Hint ?? "";
        Doable? does = FromBag();
        _use.hidden = does == null;
        if (does != null)
        {
            _use.textContent = does.Label;
        }

        _hold.hidden = _lay.hidden = kind == null;
        _every.hidden = kind == null || many < 2;
        if (_chosen != null && kind != null)
        {
            _hold.textContent = _chosen.Slot != null ? "Put away" : kind.Slot == "hand" ? "Hold" : "Wear";
        }

        _every.textContent = "Lay all " + Js.Text(many) + " down";
        _use.disabled = _asking;
        _hold.disabled = _asking;
        _lay.disabled = _asking;
        _every.disabled = _asking;
    }

    /// <summary>What can be done with the one chosen, right from the bag, or null.</summary>
    private Doable? FromBag()
    {
        if (_chosen == null)
        {
            return null;
        }

        string? made = Items.MadeOf(_chosen.Key, _bag, _worn);
        if (made != null)
        {
            string name = Items.KindOf(made)?.Name ?? "";
            return new Doable("Make a " + PanelDom.Lower(name), BagQuestion.Make(made));
        }

        // What is held for it, or done somewhere, is done from the hand
        ThingUse? use = Items.KindOf(_chosen.Key)?.Use;
        return use != null && !use.Held && use.At.Count == 0 ? new Doable(use.Label, BagQuestion.Use(_chosen.Key)) : null;
    }

    /// <summary>The button of what is in the hand, where they stand.</summary>
    private Deed? InHand()
    {
        if (!_offered || _busy || _worn.Hand == null || !_options.Free())
        {
            return null;
        }

        BagPlace at = _options.Where();
        return Items.DeedInHand(_bag, _worn, _options.Pieces(), at.X, at.Y);
    }

    private void DrawDeed()
    {
        Deed? deed = InHand();
        _deed.hidden = deed == null;
        if (deed != null)
        {
            _deed.textContent = deed.Label + (_options.Finger ? "" : " (F)");
        }

        double now = Js.Now();
        Rows<string> left = new Rows<string>(), feels = _feels.Keys();
        for (int i = 0; i < feels.Count; i++)
        {
            double until = _feels.Get(feels[i]);
            if (until > now)
            {
                left.Add(s_feelings.Get(feels[i]) + " " + Js.Text(Math.Ceiling((until - now) / 1000)) + " s");
            }
        }

        _feeling.hidden = left.Count == 0;
        _feeling.textContent = left.Join(", ");
        BagPage.Forget(_ticking);
        if (left.Count > 0)
        {
            _ticking = Js.Later(() => DrawDeed(), 500);
        }
    }

    public void Open()
    {
        if (!_offered || _opened)
        {
            return;
        }

        _opened = true;
        Note("");
        _options.OnOpen?.Invoke();
        Draw();
    }

    public void Close()
    {
        if (!_opened)
        {
            return;
        }

        _opened = false;
        _chosen = null;
        Draw();
    }

    private void Turn()
    {
        if (_opened)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    // --- what is asked of the server ---

    /// <summary>One change at a time.</summary>
    private async Task<Outcome> Change(BagQuestion what)
    {
        if (_asking)
        {
            return new Outcome(false, null);
        }

        _asking = true;
        Draw();
        LiveAnswer answer = await _options.Ask(BagQuestion.On(_options.Where().Map, what));
        _asking = false;
        Draw();
        if (Js.Truthy(answer.Error))
        {
            return new Outcome(true, WhyNot(answer.Error));
        }

        Gained(answer.Got, what.Do == "use" ? Items.KindOf(what.Key)?.Use?.Do : null);
        return new Outcome(true, null);
    }

    /// <summary>A button of the panel: what goes wrong is said there.</summary>
    private async Task Press(BagQuestion what)
    {
        Note("");
        Outcome done = await Change(what);
        if (done.Wrong != null)
        {
            Note(done.Wrong);
        }
    }

    // --- what one does with them ---

    /// <summary>What came of it is said over their head, once it is seen there. `did`: what they did, or null.</summary>
    private void Gained(object? got, string? did)
    {
        if (!Js.Truthy(got))
        {
            return;
        }

        Rows<string> words = new Rows<string>(), keys = Js.Keys(got);
        for (int i = 0; i < keys.Count; i++)
        {
            Thing? kind = Items.KindOf(keys[i]);
            if (kind != null)
            {
                words.Add("+" + Js.TextOf(Js.Field<object>(got, keys[i])) + " " + kind.Name);
            }
        }

        bool some = words.Count > 0;
        string? said = some ? words.Join(", ") : s_nothing.Get(did);
        if (said != null)
        {
            Items.SayGained(said, _options.Wait == null ? 0 : _options.Wait(), some);
        }
    }

    /// <summary>Uses that thing, at a piece of furniture or where they stand. `hold`: it goes in the hand first.</summary>
    private async Task Perform(string? key, Piece? piece, bool hold)
    {
        ThingUse? use = Items.KindOf(key)?.Use;
        if (use == null || _busy)
        {
            return;
        }

        if (hold)
        {
            Outcome held = await Change(BagQuestion.Wear(key));
            if (held.Wrong != null)
            {
                _options.Say(held.Wrong);
            }

            if (!held.Asked || held.Wrong != null)
            {
                return;
            }
        }

        BagQuestion what = piece != null ? BagQuestion.UseAt(key, piece.Id) : BagQuestion.Use(key);
        if (!s_slow.Has(use.Do))
        {
            Outcome done = await Change(what);
            if (done.Wrong != null)
            {
                _options.Say(done.Wrong);
            }

            return;
        }

        _busy = true;
        Draw();
        LiveAnswer answer = await _options.Ask(BagQuestion.On(_options.Where().Map, what));
        _busy = false;
        Draw();
        if (!Js.Truthy(answer.Error))
        {
            Gained(answer.Got, use.Do);
        }
        else if (answer.Error != "moved")
        {
            // Those who walked off know
            _options.Say(WhyNot(answer.Error));
        }
    }

    private void UseHand()
    {
        Deed? deed = InHand();
        if (deed != null)
        {
            NetPage.Loose(Perform(deed.Key, deed.Piece, false));
        }
    }

    private void UseChosen()
    {
        Doable? does = FromBag();
        if (does != null)
        {
            NetPage.Loose(Press(does.What));
        }
    }

    private void HoldChosen()
    {
        if (_chosen != null)
        {
            NetPage.Loose(Press(_chosen.Slot != null ? BagQuestion.Bare(_chosen.Slot) : BagQuestion.Wear(_chosen.Key)));
        }
    }

    private void LayChosen()
    {
        if (_chosen != null)
        {
            NetPage.Loose(Press(_chosen.Slot != null ? BagQuestion.LayWorn(_chosen.Slot) : BagQuestion.Lay(_chosen.Key, 1)));
        }
    }

    private void LayEvery()
    {
        if (_chosen != null && _chosen.Slot == null)
        {
            NetPage.Loose(Press(BagQuestion.Lay(_chosen.Key, ManyOf(_chosen.Key))));
        }
    }

    // --- picking up ---

    private async Task Take(Heap heap)
    {
        string key = heap.Key;
        double before = ManyOf(key);
        Outcome done = await Change(BagQuestion.Take(heap.Id));
        if (done.Wrong != null)
        {
            _options.Say(done.Wrong);
            return;
        }

        double many = ManyOf(key) - before;
        if (done.Asked && many > 0)
        {
            Items.SayGained("+" + Js.Text(many) + " " + Items.KindOf(key)?.Name);
        }
    }

    /// <summary>Walks up to that heap and picks it up.</summary>
    public void Fetch(string map, Heap heap)
    {
        string id = heap.Id;
        _options.Walk(map, () => Items.HeapOf(map, id), there => Take(there));
    }

    private void Pressed(Dom.KeyboardEvent e)
    {
        if (!_offered || BagPage.IsTyping(e) || e.repeat || e.ctrlKey || e.metaKey || e.altKey || !_options.Free())
        {
            return;
        }

        string key = PanelDom.Lower(e.key);
        if (key == OpenKey)
        {
            Turn();
        }
        else if (key == "escape")
        {
            Close();
        }
        else if (key == UseKey)
        {
            UseHand();
        }
        else if (key == TakeKey)
        {
            BagPlace at = _options.Where();
            Heap? heap = Items.HeapNear(at.Map, at.X, at.Y);
            if (heap != null)
            {
                NetPage.Loose(Take(heap));
            }
        }
    }

    // --- what the page asks and tells ---

    /// <summary>Whether there is a server that keeps a bag for the player.</summary>
    public void Offer(bool may)
    {
        _offered = may;
        if (!may)
        {
            _opened = false;
        }

        Draw();
    }

    /// <summary>What the player does at that piece with what they carry, or null for nothing.</summary>
    public ObjectsDeed? At(Piece piece)
    {
        Deed? deed = _offered ? Items.DeedAt(piece, _bag, _worn) : null;
        return deed == null ? null : new ObjectsDeed(deed.Label, there => DoAt(deed, there));
    }

    private void DoAt(Deed deed, Piece there)
    {
        if (deed.Not != null)
        {
            _options.Say(deed.Not);
        }
        else
        {
            NetPage.Loose(Perform(deed.Key, there, deed.Hold));
        }
    }

    /// <summary>They stand somewhere else: there may be something to do there with what they hold.</summary>
    public void Moved()
    {
        ThingUse? use = Items.KindOf(_worn.Hand)?.Use;
        if (use != null && use.At.Count > 0)
        {
            DrawDeed();
        }
    }

    /// <summary>`said`: what the server says the player carries, has on and feels, a plain { bag, on, feels }, or null.</summary>
    public void Tell(object? said)
    {
        BagSaid mine = Js.As<BagSaid?>(said) ?? new BagSaid();
        object has = mine.Bag ?? Plain.Empty();
        Rows<string> keys = Js.Keys(has);
        _bag = new Table<string, double>();
        for (int i = 0; i < keys.Count; i++)
        {
            object? many = Js.Field<object>(has, keys[i]);
            if (Items.KindOf(keys[i]) != null && Js.IsInteger(many) && Js.As<double>(many) > 0)
            {
                _bag.Set(keys[i], Js.As<double>(many));
            }
        }

        _worn = Items.OnOf(mine.On);
        BagFeels feels = mine.Feels ?? new BagFeels();
        double now = Js.Now();
        Rows<string> names = s_feelings.Keys();
        _feels = new Table<string, double>();
        for (int i = 0; i < names.Count; i++)
        {
            double seconds = Js.Field<double>(feels, names[i]);
            if (seconds > 0)
            {
                _feels.Set(names[i], now + (seconds * 1000));
            }
        }

        _options.OnFeels?.Invoke(feels);
        Draw();
    }

    public bool Opened => _opened;

    [Template("({ key: {key}, slot: ({slot}) ?? undefined })")] private static extern object PickedState(string key, string? slot);

    public BagState State => new BagState
    {
        Offered = _offered,
        Open = _opened,
        Bag = BagPage.Plain(_bag),
        On = Js.Copy(_worn),
        Chosen = _chosen == null ? null : PickedState(_chosen.Key, _chosen.Slot),
        Note = _note.textContent,
        Deed = _deed.hidden ? null : _deed.textContent,
        Feels = _feeling.hidden ? "" : _feeling.textContent,
        Busy = _busy,
    };
}
