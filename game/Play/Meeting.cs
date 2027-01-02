using System;
using System.Threading.Tasks;
using Transpose;

namespace Village;

/// <summary>Where one walks to: an animal, as large as a tile.</summary>
[ObjectLiteral]
public sealed class AnimalGround : Box
{
    [Name("id")] public string Id = "";
}

/// <summary>What is said of an animal, for a test to read.</summary>
[ObjectLiteral]
public sealed class MeetingState
{
    [Name("id")] public string Id = "";
    [Name("name")] public string Name = "";
    [Name("note")] public string Note = "";
    [Name("deeds")] public Rows<string> Deeds = new Rows<string>();
}

/// <summary>An animal one looks at: what it is up to, and what one can do with it.</summary>
public sealed class AnimalOffer
{
    public readonly Animal Animal;
    public readonly AnimalKind Kind;
    /// <summary>What is read of it, or "".</summary>
    public readonly string Note;
    public readonly Rows<string> Deeds;
    public AnimalOffer(Animal animal, AnimalKind kind, string note, Rows<string> deeds) { Animal = animal; Kind = kind; Note = note; Deeds = deeds; }

    /// <summary>What doing that is called.</summary>
    public string LabelOf(string deed) => Js.Sure(Js.Field<AnimalDeed>(Kind.Deeds, deed)).Label;
}

/// <summary>What shows an animal one looks at: a box beside it.</summary>
public interface IMeetingView
{
    /// <summary>Whose it is, before anything else is asked of it.</summary>
    void Serve(Meeting meeting);
    void Open(AnimalOffer offer, double left, double top, double size);
    void Close();
}

/// <summary>What Meeting is made with.</summary>
public sealed class MeetingOptions
{
    /// <summary>Where the player stands.</summary>
    public Func<LivePlace> Where = null;
    /// <summary>Whether the live server knows them.</summary>
    public Func<bool> May = null;
    /// <summary>Whether they carry that thing, in the hand or in the bag.</summary>
    public Func<string, bool> Has = null;
    /// <summary>What is in their hand, or null.</summary>
    public Func<string?> Held = null;
    /// <summary>Puts that thing there: whether it is.</summary>
    public Func<string, Task<bool>> Hold = null;
    /// <summary>The live server.</summary>
    public Func<AnimalQuestion, Task<LiveAnswer>> Ask = null;
    /// <summary>(map, find, reach, then): walks the player up to what find() gives.</summary>
    public Action<string, Func<Box?>, double, Action<Box>> Walk = null;
    /// <summary>Says for a moment what went wrong.</summary>
    public Action<string> Say = null;
}

/// <summary>
/// An animal one chose (meet.js): what it is up to, and what one can do with it.
///
/// What one does walks the member up to the animal, which may move meanwhile,
/// and asks the live server, which decides (live.py, approach).
///
/// A guest, whom the server does not know, reads of it and can do nothing.
/// </summary>
public sealed class Meeting
{
    private const string Feed = "feed";
    /// <summary>How long one waits for an animal to make up its mind, and to arrive, in ms.</summary>
    private const double Decides = 1200, Arrives = 10000, Looks = 100;

    /// <summary>What every animal does, where its own file has no words for it.</summary>
    private static readonly Phrases s_does = new Phrases(Rows.Of(
        "sleep", "Asleep.",
        "shelter", "Out of the rain.",
        "flee", "Leaving.",
        "fled", "It keeps its distance for now.",
        "come", "On its way to somebody.",
        "hungry", "Looks hungry."));

    private readonly MeetingOptions _options;
    private readonly IMeetingView _view;
    private AnimalOffer? _offer;

    public Meeting(MeetingOptions options, IMeetingView view)
    {
        _options = options;
        _view = view;
        view.Serve(this);
    }

    public void Close()
    {
        // The view may close it in turn
        if (_offer != null)
        {
            _offer = null;
            _view.Close();
        }
    }

    /// <summary>That animal was clicked, there on the canvas, where a tile is `size` pixels.</summary>
    public void Select(string id, double left, double top, double size)
    {
        Animal? one = Animals.AnimalOf(id);
        AnimalSeen? seen = one == null ? null : Animals.Look(one);
        if (one == null || seen == null)
        {
            Close();
            return;
        }

        AnimalKind kind = Animals.KindOf(one);
        _offer = new AnimalOffer(one, kind, Words(one, seen), DeedsOf(one, kind, IsQuiet(seen.Doing)));
        _view.Open(_offer, left, top, size);
    }

    /// <summary>Whether there is something to do with that one now.</summary>
    public bool Offers(Animal one, AnimalSeen seen) => DeedsOf(one, Animals.KindOf(one), IsQuiet(seen.Doing)).Count > 0;

    private static bool IsQuiet(string doing) => doing == "sleep" || doing == "shelter";

    /// <summary>Whether that kind eats what is in the player's hand.</summary>
    private bool HoldsFood(AnimalKind kind) => kind.Likes.Has(Js.Sure(_options.Held()));

    /// <summary>What is read of it: what its file says, or what every animal does.</summary>
    private string Words(Animal one, AnimalSeen seen)
    {
        AnimalKind kind = Animals.KindOf(one);
        string doing = seen.Doing;
        bool quiet = IsQuiet(doing), hungry = Animals.IsHungry(one) && doing != "flee" && doing != "fled" && (!quiet || kind.Tempted);
        string does = Js.Field<string>(kind.Words, doing) ?? s_does.Find(doing) ?? Js.Field<string>(kind.Words, "rest") ?? "";
        string wants = hungry ? Js.Field<string>(kind.Words, "hungry") ?? s_does.Of("hungry") : "";
        // Asleep, and what would get it up
        string line = quiet ? Joined(Rows.Of(does, wants)) : wants != "" ? wants : does;
        if (!_options.May())
        {
            return Joined(Rows.Of(line, "Sign in to the chat to get to know it."));
        }

        bool eats = Js.Has(kind.Deeds, Feed);
        string wary = Animals.IsWary(one) && eats ? "It does not know you yet." : "";
        string likes = hungry && eats && !kind.Likes.Any(_options.Has) ? "It likes: " + Js.Lower(kind.Likes.Map(Items.NameOf).Join(", ")) + "." : "";
        // Or whoever holds its food out to it wonders why it does not come
        string full = HoldsFood(kind) && !Animals.IsHungry(one) ? Refusals.Tend.Of("fed") : "";
        return Joined(Rows.Of(line, wary, likes, full));
    }

    private static string Joined(Rows<string> words) => words.Where(word => word != "").Join(" ");

    /// <summary>What one can do with it now.</summary>
    private Rows<string> DeedsOf(Animal one, AnimalKind kind, bool quiet)
    {
        if (!_options.May())
        {
            return new Rows<string>();
        }

        return Js.Keys(kind.Deeds).Where(deed => (!quiet || Js.Sure(Js.Field<AnimalDeed>(kind.Deeds, deed)).Asleep)
            && (deed == Feed ? kind.Likes.Any(_options.Has) && Animals.IsHungry(one) : !Animals.IsWary(one)));
    }

    private static Task Wait(double ms)
    {
        TaskCompletionSource<bool> done = new TaskCompletionSource<bool>();
        Js.Later(() => done.TrySetResult(true), ms);
        return done.Task;
    }

    /// <summary>Until it is beside them, when it comes for what they hold: one does not walk into it. Whether they stayed for it.</summary>
    private async Task<bool> Comes(Animal one)
    {
        LivePlace from = _options.Where();
        double since = Js.Now();
        while (true)
        {
            string doing = Animals.StateAt(one).Doing;
            LivePlace here = _options.Where();
            double waited = Js.Now() - since;
            if (here.Map != from.Map || here.X != from.X || here.Y != from.Y)
            {
                return false;
            }

            if (waited > (doing == "come" ? Arrives : Decides) || doing == "called" || doing == "fed")
            {
                return true;
            }

            await Wait(Looks);
        }
    }

    /// <summary>Where it is, by quarters of a tile, or null when it is not seen.</summary>
    private static AnimalGround? GroundOf(Animal one)
    {
        AnimalSeen? seen = Animals.Look(one);
        return seen == null ? null : new AnimalGround { Id = one.Id, X = Js.Round(seen.X * 4) / 4, Y = Js.Round(seen.Y * 4) / 4, Width = 1, Height = 1 };
    }

    /// <summary>The player does that with the animal they look at.</summary>
    public void Do(string deed)
    {
        if (_offer != null)
        {
            NetPage.Loose(Go(_offer.Animal, deed));
        }
    }

    private async Task Go(Animal one, string deed)
    {
        Close();
        AnimalKind kind = Animals.KindOf(one);
        string map = Js.Sure(_options.Where().Map);
        if (GroundOf(one) == null)
        {
            _options.Say(Refusals.Tend.Of("away"));
            return;
        }

        // What it likes is held out to it: it comes then, instead of leaving
        if (deed == Feed && !HoldsFood(kind) && !await _options.Hold(Js.Sure(kind.Likes.Find(_options.Has))))
        {
            _options.Say(Refusals.Tend.Of("nothing"));
            return;
        }

        if (deed == Feed && kind.Comes != 0 && !kind.Lands && !await Comes(one))
        {
            return;
        }

        _options.Walk(map, () => GroundOf(one), kind.Reach - 0.25, _ => NetPage.Loose(Arrived(one, kind, map, deed)));
    }

    /// <summary>They are beside it: the server is asked.</summary>
    private async Task Arrived(Animal one, AnimalKind kind, string map, string deed)
    {
        LiveAnswer answer = await _options.Ask(new AnimalQuestion { Map = map, Id = one.Id, Do = deed });
        if (Js.Truthy(answer.Mine))
        {
            Animals.TellAnimals(new AnimalNews { Map = map, Mine = answer.Mine });
        }

        bool failed = Js.Truthy(answer.Error);
        // A thief did not wait to be asked
        if (failed && deed == Feed && kind.Steals != 0 && !HoldsFood(kind))
        {
            return;
        }

        if (failed)
        {
            _options.Say(Refusals.Tend.Of(answer.Error));
        }
        else if (Js.Truthy(answer.Got))
        {
            Items.SayGained(Items.WordsOfGot(Js.Sure(answer.Got)));
        }
    }

    /// <summary>For a test to read: null while none is looked at.</summary>
    public MeetingState? State => _offer == null ? null
        : new MeetingState { Id = _offer.Animal.Id, Name = _offer.Kind.Name, Note = _offer.Note, Deeds = _offer.Deeds };
}
