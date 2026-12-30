using System;
using System.Threading.Tasks;
using Transpose.Core;

namespace Village;

/// <summary>What is asked of the live server, what it is told, and what one may know of the others.</summary>
public sealed partial class Live
{
    /// <summary>How long the sound of a line is waited for.</summary>
    private const double SoundWaitMs = 20000;
    /// <summary>How long an answer about the rooms or the furniture is: for the first the server asks the homeserver, page after page.</summary>
    private const double AnswerWaitMs = 30000;
    /// <summary>What is sent of a line to have it said: the server says less, and takes no message longer than a few of these.</summary>
    private const int SpokenLength = 240;

    /// <summary>The number of a line asked to be said -> who waits for its sound.</summary>
    private readonly Table<double, Waiting<es5.ArrayBuffer?>> _sounds = new Table<double, Waiting<es5.ArrayBuffer?>>();
    private int _spoken;
    /// <summary>The number of a question -> who waits for its answer.</summary>
    private readonly Table<double, Waiting<LiveAnswer>> _questions = new Table<double, Waiting<LiveAnswer>>();
    private int _questioned;

    /// <summary>Whoever waits for an answer, and until when.</summary>
    private sealed class Waiting<T>
    {
        public readonly TaskCompletionSource<T> Source = new TaskCompletionSource<T>();
        public int Timer;
    }

    // --- lines said aloud ---

    private void Sound(double n, es5.ArrayBuffer? wav)
    {
        Waiting<es5.ArrayBuffer?>? waiting = _sounds.Get(n);
        if (waiting == null)
        {
            return;
        }

        _sounds.Drop(n);
        Js.Forget(waiting.Timer);
        waiting.Source.TrySetResult(wav);
    }

    /// <summary>Asks for a line by that writer to be said: its wav, or null.</summary>
    public Task<es5.ArrayBuffer?> Speak(string? who, string? text)
    {
        Waiting<es5.ArrayBuffer?> waiting = new Waiting<es5.ArrayBuffer?>();
        if (_info == null || !_info.Speech || !Js.IsString(who) || !Js.IsString(text))
        {
            waiting.Source.TrySetResult(null);
            return waiting.Source.Task;
        }

        int n = ++_spoken;
        if (!Send(new LiveSent { T = "speak", N = n, Who = who, Text = NetPage.Slice(Js.As<string>(text), 0, SpokenLength) }))
        {
            waiting.Source.TrySetResult(null);
            return waiting.Source.Task;
        }

        waiting.Timer = Js.Later(() => Sound(n, null), SoundWaitMs);
        _sounds.Set(n, waiting);
        return waiting.Source.Task;
    }

    // --- what the server answers: the rooms of the maps, for whoever may link them, and the furniture ---

    private void Answered(double n, LiveAnswer answer)
    {
        Waiting<LiveAnswer>? waiting = _questions.Get(n);
        if (waiting == null)
        {
            return;
        }

        _questions.Drop(n);
        Js.Forget(waiting.Timer);
        waiting.Source.TrySetResult(answer);
    }

    private Task<LiveAnswer> Question(object asked)
    {
        int n = ++_questioned;
        Waiting<LiveAnswer> waiting = new Waiting<LiveAnswer>();
        if (_info == null || !Send(LiveSent.Numbered(asked, n)))
        {
            waiting.Source.TrySetResult(new LiveAnswer { Error = "unreachable" });
            return waiting.Source.Task;
        }

        waiting.Timer = Js.Later(() => Answered(n, new LiveAnswer { Error = "unreachable" }), AnswerWaitMs);
        _questions.Set(n, waiting);
        return waiting.Source.Task;
    }

    /// <summary>The member just wrote in the room of the map: the others are told. False when there is nobody to tell.</summary>
    public bool Said()
    {
        return Send(new LiveSent { T = "said" });
    }

    /// <summary>The rooms one may link, for a manager: `Rooms`, or `Error`.</summary>
    public Task<LiveAnswer> Choices()
    {
        return Question(new LiveSent { T = "choices" });
    }

    /// <summary>Links a room to a map, or none with null.</summary>
    public Task<LiveAnswer> Link(string map, string? room)
    {
        return Question(new LiveSent { T = "link", Map = map, Room = room });
    }

    /// <summary>Places, moves or removes a piece: a plain { map, do, ... } as live.py takes it.</summary>
    public Task<LiveAnswer> Furnish(object change)
    {
        return Question(LiveSent.About("furnish", change));
    }

    /// <summary>Asks for a parcel nobody has.</summary>
    public Task<LiveAnswer> Claim(string parcel)
    {
        return Question(new LiveSent { T = "claim", Id = parcel });
    }

    /// <summary>Gives one back, or takes it from its member for a manager.</summary>
    public Task<LiveAnswer> Free(string parcel)
    {
        return Question(new LiveSent { T = "free", Id = parcel });
    }

    /// <summary>
    /// Builds a house on one's own parcel, a plain { look, x, y, clear }: with an
    /// error, `Count` for the pieces it takes the place of, and `Walls`, until
    /// `clear` says they may go.
    /// </summary>
    public Task<LiveAnswer> Build(object house)
    {
        return Question(LiveSent.About("build", house));
    }

    /// <summary>Takes down the house of that parcel.</summary>
    public Task<LiveAnswer> Raze(string parcel)
    {
        return Question(new LiveSent { T = "raze", Id = parcel });
    }

    /// <summary>Paints the ground, or builds walls: a plain { map, do, key, at } as live.py takes it.</summary>
    public Task<LiveAnswer> Paint(object stroke)
    {
        return Question(LiveSent.About("paint", stroke));
    }

    /// <summary>Sits the player on a place of a piece beside them, or on none with null.</summary>
    public Task<LiveAnswer> Sit(string map, string? piece, double? place)
    {
        return Question(new LiveSent { T = "sit", Map = map, Id = piece, At = place });
    }

    /// <summary>The player does something with that piece: the others are told.</summary>
    public bool Use(string map, string piece)
    {
        return Send(new LiveSent { T = "use", Map = map, Id = piece });
    }

    /// <summary>What YouTube says of a video: `Title` and `Picture`, or `Error`. The picture may be missing.</summary>
    public Task<LiveAnswer> Video(string id)
    {
        return Question(new LiveSent { T = "video", Id = id });
    }

    /// <summary>Changes the music of the club: a plain { do, ... } as live.py takes it.</summary>
    public Task<LiveAnswer> Music(object change)
    {
        return Question(LiveSent.About("music", change));
    }

    /// <summary>How long what plays there is, in whole seconds, 0 for a live one: the server cannot know. `k`: the track's own, as the server gave it.</summary>
    public bool Lasts(object k, double seconds)
    {
        return Send(new LiveSent { T = "music", Do = "length", K = k, Seconds = seconds });
    }

    /// <summary>The same two for the film of the cinema.</summary>
    public Task<LiveAnswer> Film(object change)
    {
        return Question(LiveSent.About("film", change));
    }

    public bool FilmLasts(object k, double seconds)
    {
        return Send(new LiveSent { T = "film", Do = "length", K = k, Seconds = seconds });
    }

    /// <summary>Picks something up, lays it down, puts it on or away, makes or uses it: a plain { map, do, ... } as live.py takes it. `Got`, or `Error`.</summary>
    public Task<LiveAnswer> Item(object change)
    {
        return Question(LiveSent.About("item", change));
    }

    /// <summary>Does something with an animal: a plain { map, id, do }. `Got`, or `Error`.</summary>
    public Task<LiveAnswer> Animal(object change)
    {
        return Question(LiveSent.About("animal", change));
    }

    // --- what one may know ---

    /// <summary>"connecting", "live", "offline", "elsewhere" or "refused".</summary>
    public string State => _state;

    /// <summary>The welcome, while connected.</summary>
    public LiveInfo? Info => _info;

    /// <summary>Who else is on the map, as last handed to LiveHandlers.People: a copy.</summary>
    public Rows<LivePerson> People
    {
        get
        {
            Rows<LivePerson> list = _people.Values();
            for (int i = 0; i < list.Count; i++)
            {
                list[i] = Js.Copy(list[i]);
            }

            return list;
        }
    }

    /// <summary>Whether that member stands on the map.</summary>
    public bool Has(string id)
    {
        return _people.Has(id);
    }

    /// <summary>The address of anyone's picture, on the map or not: "" when they have none.</summary>
    public Task<string> Face(string id)
    {
        return Meet(id).Face.Task;
    }

    /// <summary>Anyone's name, on the map or not.</summary>
    public Task<string> Called(string id)
    {
        return Meet(id).Called.Task;
    }

    /// <summary>The name they are drawn under, once known.</summary>
    public string? Name(string id)
    {
        return _known.Get(id)?.Name;
    }
}
