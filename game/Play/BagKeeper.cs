using System;
using System.Threading.Tasks;
using Transpose;

namespace Village;

/// <summary>What the player feels, and for how many seconds, as the server says it: a plain { fast, small }.</summary>
[ObjectLiteral]
public sealed class BagFeels
{
    [Name("fast")] public double? Fast;
    [Name("small")] public double? Small;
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

/// <summary>The thing one chose: of the bag, or of what one has on when it has a slot.</summary>
[ObjectLiteral]
public sealed class BagPick
{
    [Name("key")] public string Key = "";
    [Name("slot")] public string? Slot;

    public static BagPick Of(string key, string? slot)
    {
        BagPick pick = new BagPick { Key = key };
        if (slot != null)
        {
            pick.Slot = slot;
        }

        return pick;
    }
}

/// <summary>For a test to read: a plain object.</summary>
[ObjectLiteral]
public sealed class BagState
{
    [Name("offered")] public bool Offered;
    [Name("open")] public bool Open;
    /// <summary>A plain { thing: how many }.</summary>
    [Name("bag")] public object Bag = null;
    [Name("on")] public Outfit On = null;
    [Name("chosen")] public BagPick? Chosen;
    [Name("note")] public string Note = "";
    [Name("deed")] public string? Deed;
    [Name("feels")] public string Feels = "";
    [Name("busy")] public bool Busy;
}

/// <summary>What shows the bag.</summary>
public interface IBagView
{
    /// <summary>Whose it is, before anything else is asked of it.</summary>
    void Serve(BagKeeper bag);
    void Draw();
}

/// <summary>What stands beside the map: the way into the bag, what the hand can do here, and what one feels.</summary>
public interface IHandView
{
    /// <summary>What one presses to pick something up, and to use what is in the hand, or "" where it is not said.</summary>
    string TakeKey { get; }
    string UseKey { get; }
    /// <summary>Whose it is, before anything else is asked of it.</summary>
    void Serve(BagKeeper bag);
    void Draw();
}

/// <summary>What the bag is made with.</summary>
public sealed class BagOptions
{
    /// <summary>How many different things a bag holds.</summary>
    public double Room;
    /// <summary>Where the player stands.</summary>
    public Func<LivePlace> Where = null;
    /// <summary>The live server.</summary>
    public Func<BagQuestion, Task<LiveAnswer>> Ask = null;
    /// <summary>(map, find, reach, then): walks the player up to what find() gives.</summary>
    public Action<string, Func<Box?>, double, Action<Box>> Walk = null;
    /// <summary>Says for a moment what went wrong.</summary>
    public Action<string> Say = null;
    /// <summary>Whether the player walks: they do not build, nor look at a picture.</summary>
    public Func<bool> Free = null;
    /// <summary>Whether they walk or build: the bag may be opened, which ends the other. As Free when it is not said.</summary>
    public Func<bool>? Clear;
    /// <summary>The furniture of the map they are on.</summary>
    public Func<Rows<Piece>> Pieces = null;
    /// <summary>In how long what they do is seen to have come to something (ms): 0 when it is not seen.</summary>
    public Func<double>? Wait;
    /// <summary>It opens; what is shown changed.</summary>
    public Action? OnOpen, OnChange;
    /// <summary>What they feel, and for how many seconds.</summary>
    public Action<BagFeels>? OnFeels;
}

/// <summary>
/// The bag (bag.js): what a member carries, how they come by it, and what they
/// do with it.
///
/// A click on what lies about walks the member up to it and picks it up; a key
/// picks up what is at hand. The one chosen in the bag can be used, held, worn,
/// put away or laid down. What is in the hand is used by a key or a button,
/// wherever one stands, and at a piece of furniture by a click on it (Handling).
/// The live server decides of all of them (live.py), and says what the bag holds
/// afterwards: nothing is shown before it did.
///
/// A guest, whom the server does not know, sees what lies about and has no bag.
/// </summary>
public sealed class BagKeeper
{
    /// <summary>What takes a while, which a step ends (live.py).</summary>
    private static readonly Rows<string> s_slow = Rows.Of("fish", "grill");
    /// <summary>What is said when nothing came of it.</summary>
    private static readonly Phrases s_nothing = new Phrases(Rows.Of("dig", "Nothing here", "fish", "It got away"));
    private static readonly Phrases s_feelings = new Phrases(Rows.Of("fast", "Fast", "small", "Small"));

    private readonly BagOptions _options;
    private readonly IBagView _view;
    private readonly IHandView _hand;
    /// <summary>Thing -> how many.</summary>
    private Table<string, double> _bag = new Table<string, double>();
    /// <summary>Fast or small -> until when.</summary>
    private Table<string, double> _feels = new Table<string, double>();
    private int? _ticking;
    /// <summary>What they want in the hand and the server has not put there yet, or null. And whether it is being asked for.</summary>
    private string? _wanted;
    private bool _isFollowing;

    /// <summary>What can be done with the one chosen, right from the bag.</summary>
    private sealed class Doable
    {
        public readonly string Label;
        public readonly Func<string?, BagQuestion> What;
        public Doable(string label, Func<string?, BagQuestion> what) { Label = label; What = what; }
    }

    /// <summary>How a question ended. `Wrong`: what went wrong, or null. Not `Asked` when another one still waits for its answer.</summary>
    private sealed class Outcome
    {
        public readonly bool Asked;
        public readonly string? Wrong;
        public Outcome(bool asked, string? wrong) { Asked = asked; Wrong = wrong; }
    }

    public BagKeeper(BagOptions options, IBagView view, IHandView hand)
    {
        _options = options;
        _view = view;
        _hand = hand;
        view.Serve(this);
        hand.Serve(this);
        Items.WhenNear(heap =>
        {
            Near = heap;
            _hand.Draw();
        });
        Draw();
    }

    // --- what is shown ---

    public bool IsOpen { get; private set; }

    /// <summary>Whether there is a server that keeps a bag for the player.</summary>
    public bool IsOffered { get; private set; }

    /// <summary>An answer of the server is waited for.</summary>
    public bool IsAsking { get; private set; }

    /// <summary>Fishing, or grilling: the rest of the bag stays theirs meanwhile.</summary>
    public bool IsBusy { get; private set; }

    /// <summary>Whether what one presses is for the bag.</summary>
    public bool IsListening => IsOffered && _options.Free();

    /// <summary>Whether a key opens it, or closes it.</summary>
    public bool MayTurn => IsOffered && (_options.Clear ?? _options.Free)();

    public double Room => _options.Room;
    public Outfit Worn { get; private set; } = new Outfit();
    /// <summary>What is in the hand, or what they just asked to have there.</summary>
    public string? Held => _wanted ?? Worn.Hand;
    public BagPick? Chosen { get; private set; }

    /// <summary>What went wrong with what was pressed in it, or "".</summary>
    public string Note { get; private set; } = "";

    /// <summary>What the hand does here, or null. And the same with its key, where it is said.</summary>
    public string? DeedWords { get; private set; }
    public string? DeedLabel { get; private set; }

    /// <summary>What lies at hand, as they are told on the map, or null.</summary>
    public Heap? Near { get; private set; }

    /// <summary>What they take in the hand without opening it.</summary>
    public Pockets Pockets { get; } = new Pockets();

    /// <summary>What one feels, and for how long yet, or "".</summary>
    public string Feelings { get; private set; } = "";

    public Rows<string> Things => _bag.Keys();
    public double ManyOf(string key) => _bag.Has(key) ? _bag.Get(key) : 0;
    /// <summary>The one in the hand with them.</summary>
    public double CountOf(string key) => ManyOf(key) + (Worn.Hand == key ? 1 : 0);
    public bool IsEmpty => _bag.Count == 0 && Js.Keys(Worn).Count == 0;
    public Thing? ChosenKind => Chosen == null ? null : Items.KindOf(Chosen.Key);
    public double ChosenMany => Chosen != null && Chosen.Slot == null ? ManyOf(Chosen.Key) : 1;

    /// <summary>What the one chosen does right from the bag, or null.</summary>
    public string? ChosenUse => FromBag()?.Label;

    /// <summary>Whether they carry that thing, in the hand or in the bag.</summary>
    public bool Has(string key) => Worn.Hand == key || _bag.Has(key);

    private void Tell(string note)
    {
        Note = note;
        _view.Draw();
    }

    private bool IsThere(BagPick one) => one.Slot != null ? Js.Field<string>(Worn, one.Slot) == one.Key : _bag.Has(one.Key);

    public void Draw()
    {
        // What was chosen may be gone, or on oneself by now
        if (Chosen != null && !IsThere(Chosen))
        {
            Chosen = null;
        }

        _view.Draw();
        DrawDeed();
        _options.OnChange?.Invoke();
    }

    /// <summary>What can be done with the one chosen, right from the bag, or null.</summary>
    private Doable? FromBag()
    {
        if (Chosen == null)
        {
            return null;
        }

        string key = Chosen.Key;
        string? made = Items.MadeOf(key, _bag, Worn);
        if (made != null)
        {
            return new Doable("Make a " + Js.Lower(Items.KindOf(made)?.Name ?? ""), map => BagQuestion.Make(map, made));
        }

        // What is held for it, or done somewhere, is done from the hand
        ThingUse? use = Items.KindOf(key)?.Use;
        return use != null && !use.Held && use.At.Count == 0 ? new Doable(use.Label, map => BagQuestion.Use(map, key)) : null;
    }

    /// <summary>What is in the hand does that, where they stand.</summary>
    private Deed? InHand()
    {
        if (!IsOffered || IsBusy || Worn.Hand == null || !_options.Free())
        {
            return null;
        }

        LivePlace at = _options.Where();
        return Items.DeedInHand(_bag, Worn, _options.Pieces(), at.X, at.Y);
    }

    private void DrawDeed()
    {
        Deed? deed = InHand();
        DeedWords = deed?.Label;
        DeedLabel = deed == null ? null : deed.Label + (_hand.UseKey == "" ? "" : " (" + _hand.UseKey + ")");
        double now = Js.Now();
        Rows<string> left = new Rows<string>(), feels = _feels.Keys();
        for (int i = 0; i < feels.Count; i++)
        {
            double until = _feels.Get(feels[i]);
            if (until > now)
            {
                left.Add(s_feelings.Of(feels[i]) + " " + Js.Text(Math.Ceiling((until - now) / 1000)) + " s");
            }
        }

        Feelings = left.Join(", ");
        _hand.Draw();
        Js.Forget(_ticking);
        if (left.Count > 0)
        {
            _ticking = Js.Later(DrawDeed, 500);
        }
    }

    public void Open()
    {
        if (!IsOffered || IsOpen)
        {
            return;
        }

        IsOpen = true;
        Tell("");
        _options.OnOpen?.Invoke();
        Draw();
    }

    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        IsOpen = false;
        Chosen = null;
        Draw();
    }

    public void Turn()
    {
        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    /// <summary>The player chose that thing, which is on them when it has a slot.</summary>
    public void Choose(string key, string? slot)
    {
        Chosen = BagPick.Of(key, slot);
        Tell("");
        Draw();
    }

    // --- what is asked of the server ---

    /// <summary>One change at a time, on the map one is on.</summary>
    private async Task<Outcome> Change(Func<string?, BagQuestion> what)
    {
        if (IsAsking)
        {
            return new Outcome(false, null);
        }

        IsAsking = true;
        Draw();
        BagQuestion question = what(_options.Where().Map);
        LiveAnswer answer = await _options.Ask(question);
        IsAsking = false;
        Draw();
        NetPage.Loose(Follow());
        if (Js.Truthy(answer.Error))
        {
            return new Outcome(true, Refusals.Carry.Of(answer.Error));
        }

        Gained(answer.Got, question.Do == "use" ? Items.KindOf(question.Key)?.Use?.Do : null);
        return new Outcome(true, null);
    }

    /// <summary>Something done with the one chosen: what goes wrong is said beside it.</summary>
    private async Task Press(Func<string?, BagQuestion> what)
    {
        Tell("");
        Outcome done = await Change(what);
        if (done.Wrong != null)
        {
            Tell(done.Wrong);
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

        string words = Items.WordsOfGot(Js.Sure(got));
        string? said = words != "" ? words : s_nothing.Find(did);
        if (said != null)
        {
            Items.SayGained(said, _options.Wait == null ? 0 : _options.Wait(), words != "");
        }
    }

    /// <summary>Uses that thing, at a piece of furniture or where they stand. `hold`: it goes in the hand first.</summary>
    private async Task Perform(string? key, Piece? piece, bool hold)
    {
        ThingUse? use = Items.KindOf(key)?.Use;
        if (use == null || IsBusy)
        {
            return;
        }

        if (hold)
        {
            Outcome held = await Change(map => BagQuestion.Wear(map, key));
            if (held.Wrong != null)
            {
                _options.Say(held.Wrong);
            }

            if (!held.Asked || held.Wrong != null)
            {
                return;
            }
        }

        Func<string?, BagQuestion> what = map => piece != null ? BagQuestion.UseAt(map, key, piece.Id) : BagQuestion.Use(map, key);
        if (!s_slow.Has(use.Do))
        {
            Outcome done = await Change(what);
            if (done.Wrong != null)
            {
                _options.Say(done.Wrong);
            }

            return;
        }

        IsBusy = true;
        Draw();
        LiveAnswer answer = await _options.Ask(what(_options.Where().Map));
        IsBusy = false;
        Draw();
        if (!Js.Truthy(answer.Error))
        {
            Gained(answer.Got, use.Do);
        }
        else if (answer.Error != "moved")
        {
            // Those who walked off know
            _options.Say(Refusals.Carry.Of(answer.Error));
        }
    }

    public void UseHand()
    {
        Deed? deed = InHand();
        if (deed != null)
        {
            NetPage.Loose(Perform(deed.Key, deed.Piece, false));
        }
    }

    /// <summary>Takes in the hand what has that place of the pockets. What is there already is used.</summary>
    public void TakeFrom(int pocket)
    {
        string? key = Pockets.At(pocket);
        if (key == null || !IsListening)
        {
            return;
        }

        if (key == Worn.Hand)
        {
            UseHand();
        }
        else
        {
            Want(key);
        }
    }

    /// <summary>Takes in the hand what the next pocket has, or the one before with -1.</summary>
    public void TakeNext(int way)
    {
        string? key = IsListening ? Pockets.Next(Held, way) : null;
        if (key != null)
        {
            Want(key);
        }
    }

    private void Want(string key)
    {
        _wanted = key;
        _hand.Draw();
        NetPage.Loose(Follow());
    }

    /// <summary>Asks for what they want in the hand, as soon as nothing else is waited for. What they only went past is not asked for.</summary>
    private async Task Follow()
    {
        if (_isFollowing)
        {
            return;
        }

        _isFollowing = true;
        while (_wanted != null && !IsAsking)
        {
            string key = _wanted;
            Outcome? done = key == Worn.Hand ? null : await Change(map => BagQuestion.Wear(map, key));
            if (_wanted == key || done?.Wrong != null)
            {
                _wanted = null;
            }

            if (done?.Wrong != null)
            {
                _options.Say(done.Wrong);
            }
        }

        _isFollowing = false;
        _hand.Draw();
    }

    public void UseChosen()
    {
        Doable? does = FromBag();
        if (does != null)
        {
            NetPage.Loose(Press(does.What));
        }
    }

    /// <summary>Into the hand or on them, or back into the bag.</summary>
    public void HoldChosen()
    {
        BagPick? of = Chosen;
        if (of != null)
        {
            NetPage.Loose(Press(map => of.Slot != null ? BagQuestion.Bare(map, of.Slot) : BagQuestion.Wear(map, of.Key)));
        }
    }

    public void LayChosen()
    {
        BagPick? of = Chosen;
        if (of != null)
        {
            NetPage.Loose(Press(map => of.Slot != null ? BagQuestion.LayWorn(map, of.Slot) : BagQuestion.Lay(map, of.Key, 1)));
        }
    }

    public void LayEvery()
    {
        BagPick? of = Chosen;
        if (of != null && of.Slot == null)
        {
            double many = ManyOf(of.Key);
            NetPage.Loose(Press(map => BagQuestion.Lay(map, of.Key, many)));
        }
    }

    // --- picking up ---

    private async Task Take(Heap heap)
    {
        string key = heap.Key;
        double before = ManyOf(key);
        Outcome done = await Change(map => BagQuestion.Take(map, heap.Id));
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

    /// <summary>Picks up what is at hand.</summary>
    public void TakeNear()
    {
        LivePlace at = _options.Where();
        Heap? heap = Items.HeapNear(at.Map, at.X, at.Y);
        if (heap != null)
        {
            NetPage.Loose(Take(heap));
        }
    }

    /// <summary>One button for both: picks up what is at hand, or uses what is in it.</summary>
    public void TakeOrUse()
    {
        LivePlace at = _options.Where();
        if (Items.HeapNear(at.Map, at.X, at.Y) != null)
        {
            TakeNear();
        }
        else
        {
            UseHand();
        }
    }

    /// <summary>The same, by what they are shown: what they are not told of yet is not picked up.</summary>
    public void TakeShown()
    {
        if (Near != null)
        {
            NetPage.Loose(Take(Near));
        }
        else
        {
            UseHand();
        }
    }

    /// <summary>Walks up to that heap and picks it up.</summary>
    public void Fetch(string map, Heap heap)
    {
        Heap? found = null;
        _options.Walk(map, () =>
        {
            found = Items.HeapOf(map, heap.Id);
            // It takes a tile, as a member does
            return found == null ? null : Box.Of(found.X, found.Y, 1, 1);
        }, Items.Reach, _ => NetPage.Loose(Take(Js.Sure(found))));
    }

    // --- what the game asks and tells ---

    public void Offer(bool may)
    {
        IsOffered = may;
        if (!may)
        {
            IsOpen = false;
        }

        Draw();
    }

    /// <summary>What the player does at that piece with what they carry, or null for nothing.</summary>
    public PieceDeed? At(Piece piece)
    {
        Deed? deed = IsOffered ? Items.DeedAt(piece, _bag, Worn) : null;
        return deed == null ? null : new PieceDeed(deed.Label, there => DoAt(deed, there));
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
        ThingUse? use = Items.KindOf(Worn.Hand)?.Use;
        if (use != null && use.At.Count > 0)
        {
            DrawDeed();
        }
    }

    /// <summary>`said`: what the server says the player carries, has on and feels, a plain { bag, on, feels }, or null.</summary>
    public void Know(object? said)
    {
        BagSaid mine = Js.As<BagSaid?>(said) ?? new BagSaid();
        object has = mine.Bag ?? Js.Nothing();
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

        Worn = Items.OnOf(mine.On);
        Pockets.Settle(_bag.Keys(), Worn.Hand);
        BagFeels feels = mine.Feels ?? new BagFeels();
        double now = Js.Now();
        _feels = new Table<string, double>();
        Rows<string> names = s_feelings.Names;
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

    private object PlainBag()
    {
        object plain = Js.Nothing();
        Rows<string> keys = _bag.Keys();
        for (int i = 0; i < keys.Count; i++)
        {
            Js.SetField(plain, keys[i], _bag.Get(keys[i]));
        }

        return plain;
    }

    public BagState State => new BagState
    {
        Offered = IsOffered,
        Open = IsOpen,
        Bag = PlainBag(),
        On = Js.Copy(Worn),
        Chosen = Chosen,
        Note = Note,
        Deed = DeedLabel,
        Feels = Feelings,
        Busy = IsBusy,
    };
}
