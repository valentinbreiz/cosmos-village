using System;
using System.Threading.Tasks;
using Transpose;
using Transpose.Core;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>Where the player stands.</summary>
public sealed class MeetingPlace
{
    public readonly string Map;
    public readonly double X, Y;
    public MeetingPlace(string map, double x, double y) { Map = map; X = x; Y = y; }
}

/// <summary>Where one walks to: an animal, as large as a tile.</summary>
[ObjectLiteral]
public sealed class AnimalGround : Box
{
    [Name("id")] public string Id = "";
}

/// <summary>What the live server is asked: a plain { map, id, do }.</summary>
[ObjectLiteral]
public sealed class AnimalAsk
{
    [Name("map")] public string Map = "";
    [Name("id")] public string Id = "";
    [Name("do")] public string Do = "";
}

/// <summary>What it answers: why nothing was done, or what one got ({ thing: how many }) and the meals one gave ({ animal: how many }).</summary>
[ObjectLiteral]
public sealed class AnimalAnswer
{
    [Name("error")] public string? Error;
    [Name("got")] public object? Got;
    [Name("mine")] public object? Mine;
}

/// <summary>What the box says, for a test to read.</summary>
[ObjectLiteral]
public sealed class MeetingState
{
    [Name("id")] public string Id = "";
    [Name("name")] public string Name = "";
    [Name("note")] public string Note = "";
    [Name("deeds")] public Rows<string> Deeds = new Rows<string>();
}

/// <summary>
/// A click on an animal (meet.js): what it is up to, and what one can do with
/// it.
///
/// A small box opens where one clicked, as for a piece of furniture
/// (objects.js). Its buttons walk the member up to the animal, which may move
/// meanwhile, and ask the live server, which decides (live.py, approach).
///
/// A guest, whom the server does not know, reads the box and has no button.
/// </summary>
public sealed class Meeting
{
    private const double Gap = 10, Edge = 8;
    /// <summary>How long one waits for an animal to make up its mind, and to arrive, in ms.</summary>
    private const double Decides = 1200, Arrives = 10000, Looks = 100;

    /// <summary>Why nothing came of it (live.py).</summary>
    private static readonly Table<string, string> s_notDone = NotDone();
    private static readonly Table<string, string> s_does = Does();

    private readonly Dom.HTMLCanvasElement _canvas;
    private readonly Func<MeetingPlace> _where;
    private readonly Func<bool> _may;
    private readonly Func<string, bool> _has;
    private readonly Func<string?> _held;
    private readonly Func<string, Task<bool>> _hold;
    private readonly Func<string, string> _named;
    private readonly Func<AnimalAsk, Task<AnimalAnswer>> _ask;
    private readonly Action<string, Func<AnimalGround?>, double, Func<Task>> _walk;
    private readonly Action<string> _say;
    private readonly Action<object> _gained;
    private readonly Dom.HTMLElement _box, _name, _note, _does;
    /// <summary>The id of the animal the box is of.</summary>
    private string? _shown;

    private static Table<string, string> NotDone()
    {
        Table<string, string> why = new Table<string, string>();
        why.Set("far", "It is too far away.");
        why.Set("away", "It is gone.");
        why.Set("scared", "It is scared: leave it alone for a moment.");
        why.Set("asleep", "It is not to be disturbed now.");
        why.Set("fed", "It is not hungry.");
        why.Set("later", "Not again so soon.");
        why.Set("wary", "It does not know you yet: feed it first.");
        why.Set("nothing", "You have nothing it likes.");
        why.Set("full", "Your bag is full: lay something down first.");
        why.Set("stack", "Your bag holds no more of those.");
        why.Set("refused", "You may not do that in this village.");
        why.Set("lost", "The village lost sight of you: take a step, then try again.");
        why.Set("slow down", "Too fast: wait a moment.");
        why.Set("not kept", "The village could not keep that: nothing changed.");
        why.Set("unreachable", "No answer: try again in a moment.");
        return why;
    }

    private static string Why(string error) => Raw.Sure(s_notDone.Get(error));

    private static Table<string, string> Does()
    {
        Table<string, string> does = new Table<string, string>();
        does.Set("sleep", "Asleep.");
        does.Set("shelter", "Out of the rain.");
        does.Set("flee", "Leaving.");
        does.Set("fled", "It keeps its distance for now.");
        does.Set("come", "On its way to somebody.");
        does.Set("hungry", "Looks hungry.");
        return does;
    }

    /// <summary>To be made once the page is there.</summary>
    /// <param name="canvas">The canvas of the village.</param>
    /// <param name="where">Where the player stands.</param>
    /// <param name="may">Whether the live server knows them.</param>
    /// <param name="has">Whether they carry that thing, in the hand or in the bag.</param>
    /// <param name="held">What is in their hand, or null.</param>
    /// <param name="hold">Puts that thing there: whether it is.</param>
    /// <param name="named">What a thing is called.</param>
    /// <param name="ask">The live server.</param>
    /// <param name="walk">(map, find, reach, then) walks the player up to what find() gives.</param>
    /// <param name="say">Says for a moment what went wrong.</param>
    /// <param name="gained">What they got is shown: a plain { thing: how many }.</param>
    public Meeting(
        Dom.HTMLCanvasElement canvas,
        Func<MeetingPlace> where,
        Func<bool> may,
        Func<string, bool> has,
        Func<string?> held,
        Func<string, Task<bool>> hold,
        Func<string, string> named,
        Func<AnimalAsk, Task<AnimalAnswer>> ask,
        Action<string, Func<AnimalGround?>, double, Func<Task>> walk,
        Action<string> say,
        Action<object> gained)
    {
        _canvas = canvas;
        _where = where;
        _may = may;
        _has = has;
        _held = held;
        _hold = hold;
        _named = named;
        _ask = ask;
        _walk = walk;
        _say = say;
        _gained = gained;
        _box = Dom.document.getElementById("village-animal");
        _name = Dom.document.getElementById("village-animal-name");
        _note = Dom.document.getElementById("village-animal-note");
        _does = Dom.document.getElementById("village-animal-do");
        Page.OnKey(key =>
        {
            if (key == "Escape")
            {
                Close();
            }
        });
        Page.OnResize(Close);
    }

    /// <summary>What the page has that the bindings have not, or not so.</summary>
    private static class Page
    {
        [Template("addEventListener(\"keydown\", (event) => ({then})(event.key))")] internal static extern void OnKey(Action<string> then);
        [Template("addEventListener(\"resize\", () => ({then})())")] internal static extern void OnResize(Action then);
        [Template("{button}.addEventListener(\"click\", () => ({then})())")] internal static extern void OnClick(Dom.HTMLElement button, Action then);
        [Template("{box}.replaceChildren(...{children})")] internal static extern void Fill(Dom.HTMLElement box, Rows<Dom.HTMLElement> children);
        [Template("[...{box}.children]")] internal static extern Rows<Dom.HTMLElement> Children(Dom.HTMLElement box);
        [Template("({box}.dataset.deed = {deed})")] internal static extern void SetDeed(Dom.HTMLElement box, string deed);
        [Template("{box}.dataset.deed")] internal static extern string Deed(Dom.HTMLElement box);
        [Template("{text}.toLowerCase()")] internal static extern string Lower(string text);
        [Template("{canvas}.focus({ preventScroll: true })")] internal static extern void Focus(Dom.HTMLCanvasElement canvas);
        [Template("{canvas}.getBoundingClientRect()")] internal static extern Box Room(Dom.HTMLCanvasElement canvas);
        [Template("new Promise((then) => setTimeout(then, {ms}))")] internal static extern es5.Promise<object> Wait(double ms);
    }

    public void Close()
    {
        _shown = null;
        _box.hidden = true;
    }

    private static bool IsQuiet(string doing) => doing == "sleep" || doing == "shelter";

    /// <summary>What is read of it: what its file says, or what every animal does.</summary>
    private string Words(Animal one, AnimalSeen seen)
    {
        AnimalKind kind = Animals.KindOf(one);
        string doing = seen.Doing;
        bool quiet = IsQuiet(doing), hungry = Animals.IsHungry(one) && doing != "flee" && doing != "fled" && (!quiet || kind.Tempted);
        string does = Js.Field<string>(kind.Words, doing) ?? s_does.Get(doing) ?? Js.Field<string>(kind.Words, "rest") ?? "";
        string wants = hungry ? Js.Field<string>(kind.Words, "hungry") ?? Raw.Sure(s_does.Get("hungry")) : "";
        // Asleep, and what would get it up
        string line = quiet ? Joined(Rows.Of(does, wants)) : wants != "" ? wants : does;
        if (!_may())
        {
            return Joined(Rows.Of(line, "Sign in to the chat to get to know it."));
        }

        bool eats = Js.Has(kind.Deeds, "feed");
        string wary = Animals.IsWary(one) && eats ? "It does not know you yet." : "";
        string likes = hungry && eats && !kind.Likes.Any(_has) ? "It likes: " + Page.Lower(kind.Likes.Map(_named).Join(", ")) + "." : "";
        // Or whoever holds its food out to it wonders why it does not come
        string full = kind.Likes.Has(Raw.Sure(_held())) && !Animals.IsHungry(one) ? Why("fed") : "";
        return Joined(Rows.Of(line, wary, likes, full));
    }

    private static string Joined(Rows<string> words) => words.Where(word => word != "").Join(" ");

    /// <summary>Until it is beside them, when it comes for what they hold: one does not walk into it. Whether they stayed for it.</summary>
    private async Task<bool> Comes(Animal one)
    {
        MeetingPlace from = _where();
        double since = Js.Now();
        while (true)
        {
            string doing = Animals.StateAt(one).Doing;
            MeetingPlace here = _where();
            double waited = Js.Now() - since;
            if (here.Map != from.Map || here.X != from.X || here.Y != from.Y)
            {
                return false;
            }

            if (waited > (doing == "come" ? Arrives : Decides) || doing == "called" || doing == "fed")
            {
                return true;
            }

            await Page.Wait(Looks).ToTask();
        }
    }

    /// <summary>Where it is, by quarters of a tile, or null when it is not seen.</summary>
    private static AnimalGround? GroundOf(Animal one)
    {
        AnimalSeen? seen = Animals.Look(one);
        return seen == null ? null : new AnimalGround { Id = one.Id, X = Js.Round(seen.X * 4) / 4, Y = Js.Round(seen.Y * 4) / 4, Width = 1, Height = 1 };
    }

    private async Task Go(Animal one, string deed)
    {
        Close();
        AnimalKind kind = Animals.KindOf(one);
        string map = _where().Map;
        if (GroundOf(one) == null)
        {
            _say(Why("away"));
            return;
        }

        // What it likes is held out to it: it comes then, instead of leaving
        if (deed == "feed" && !kind.Likes.Has(Raw.Sure(_held())) && !await _hold(Raw.Sure(kind.Likes.Find(_has))))
        {
            _say(Why("nothing"));
            return;
        }

        if (deed == "feed" && kind.Comes != 0 && !kind.Lands && !await Comes(one))
        {
            return;
        }

        _walk(map, () => GroundOf(one), kind.Reach - 0.25, () => Arrived(one, kind, map, deed));
    }

    /// <summary>They are beside it: the server is asked.</summary>
    private async Task Arrived(Animal one, AnimalKind kind, string map, string deed)
    {
        AnimalAnswer answer = await _ask(new AnimalAsk { Map = map, Id = one.Id, Do = deed });
        if (Js.Truthy(answer.Mine))
        {
            Animals.TellAnimals(new AnimalNews { Map = map, Mine = answer.Mine });
        }

        bool failed = Js.Truthy(answer.Error);
        // A thief did not wait to be asked
        if (failed && deed == "feed" && kind.Steals != 0 && !kind.Likes.Has(Raw.Sure(_held())))
        {
            return;
        }

        if (failed)
        {
            _say(s_notDone.Get(Raw.Sure(answer.Error)) ?? Why("unreachable"));
            return;
        }

        if (Js.Truthy(answer.Got))
        {
            _gained(Raw.Sure(answer.Got));
        }
    }

    /// <summary>What one can do with it now.</summary>
    private Rows<string> DeedsOf(Animal one, AnimalKind kind, bool quiet)
    {
        Rows<string> deeds = new Rows<string>();
        if (!_may())
        {
            return deeds;
        }

        Rows<string> all = Js.Keys(kind.Deeds);
        for (int i = 0; i < all.Count; i++)
        {
            bool now = !quiet || Raw.Sure(Js.Field<AnimalDeed>(kind.Deeds, all[i])).Asleep;
            if (now && (all[i] == "feed" ? kind.Likes.Any(_has) && Animals.IsHungry(one) : !Animals.IsWary(one)))
            {
                deeds.Add(all[i]);
            }
        }

        return deeds;
    }

    private Dom.HTMLElement ButtonOf(Animal one, string deed, string label, bool isFirst)
    {
        Dom.HTMLElement button = Dom.document.createElement("button");
        Js.SetField(button, "type", "button");
        button.textContent = label;
        Page.SetDeed(button, deed);
        if (isFirst)
        {
            button.className = "village-main";
        }

        Page.OnClick(button, () =>
        {
            _ = Go(one, deed);
            Page.Focus(_canvas);
        });
        return button;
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

        _shown = id;
        AnimalKind kind = Animals.KindOf(one);
        string note = Words(one, seen);
        _name.textContent = kind.Name;
        _note.textContent = note;
        _note.hidden = note == "";
        Rows<string> deeds = DeedsOf(one, kind, IsQuiet(seen.Doing));
        Rows<Dom.HTMLElement> buttons = new Rows<Dom.HTMLElement>();
        for (int n = 0; n < deeds.Count; n++)
        {
            buttons.Add(ButtonOf(one, deeds[n], Raw.Sure(Js.Field<AnimalDeed>(kind.Deeds, deeds[n])).Label, n == 0));
        }

        Page.Fill(_does, buttons);
        _does.hidden = deeds.Count == 0;
        _box.hidden = false;
        double width = _box.offsetWidth, height = _box.offsetHeight;
        Box room = Page.Room(_canvas);
        double above = top - (size * 0.6) - Gap - height;
        _box.style.left = Js.Text(Js.Round(Math.Max(Edge, Math.Min(left - (width / 2), room.Width - width - Edge)))) + "px";
        _box.style.top = Js.Text(Js.Round(above >= Edge ? above : Math.Min(top + (size * 0.6) + Gap, room.Height - height - Edge))) + "px";
    }

    /// <summary>For a test to read: null while the box is closed.</summary>
    public MeetingState? State
    {
        get
        {
            if (_shown == null)
            {
                return null;
            }

            return new MeetingState { Id = _shown, Name = _name.textContent, Note = _note.textContent, Deeds = Page.Children(_does).Map(button => Page.Deed(button)) };
        }
    }
}
