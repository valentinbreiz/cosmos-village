using Transpose;

namespace Village;

// --- what the scene says of the animals (animals.py): plain objects of JSON ---

/// <summary>One animal. A place is [x, y, how high], in tiles.</summary>
[ObjectLiteral]
public sealed class Animal
{
    [Name("id")] public string Id = "";
    [Name("kind")] public string Kind = "";
    /// <summary>Which of the pictures of its kind it has, or "".</summary>
    [Name("look")] public string Look = "";
    [Name("map")] public string Map = "";
    [Name("spots")] public Rows<Rows<double>> Spots = new Rows<Rows<double>>();
    [Name("home")] public Rows<double> Home = new Rows<double>();
    [Name("seed")] public double Seed;
    /// <summary>"0-2" -> where it turns between those two of its places: a plain object.</summary>
    [Name("turns")] public object? Turns;
}

/// <summary>A kind of animal: what all of them are and do. KIND of animals.py says what each field is.</summary>
[ObjectLiteral]
public sealed class AnimalKind
{
    [Name("name")] public string Name = "";
    /// <summary>What it does -> the name of its picture, with {look} and {way} in it: a plain object.</summary>
    [Name("poses")] public object Poses = Raw.Nothing();
    [Name("ways")] public Rows<string>? Ways;
    /// <summary>"ground", "water", "air" or "wall".</summary>
    [Name("on")] public string On = "";
    [Name("finds")] public bool Finds;
    [Name("line")] public bool Line;
    [Name("speed")] public double Speed;
    [Name("dash")] public double Dash;
    [Name("lift")] public double Lift;
    [Name("hop")] public double Hop;
    [Name("slot")] public double Slot;
    [Name("roams")] public double Roams;
    [Name("hours")] public Rows<double>? Hours;
    /// <summary>"any", "in", "out" or "wakes".</summary>
    [Name("rain")] public string Rain = "";
    [Name("unseen")] public Rows<string> Unseen = new Rows<string>();
    [Name("shy")] public double Shy;
    [Name("trust")] public double Trust;
    [Name("stays")] public Rows<double> Stays = new Rows<double>();
    [Name("likes")] public Rows<string> Likes = new Rows<string>();
    [Name("hungry")] public double Hungry;
    [Name("comes")] public double Comes;
    [Name("tempted")] public bool Tempted;
    [Name("lands")] public bool Lands;
    [Name("steals")] public double Steals;
    [Name("reach")] public double Reach;
    /// <summary>What one does with it -> an AnimalDeed: a plain object.</summary>
    [Name("deeds")] public object Deeds = Raw.Nothing();
    /// <summary>What it does -> what is read of it: a plain object.</summary>
    [Name("words")] public object Words = Raw.Nothing();
}

/// <summary>What one does with an animal, as the page needs it.</summary>
[ObjectLiteral]
public sealed class AnimalDeed
{
    [Name("label")] public string Label = "";
    [Name("asleep")] public bool Asleep;
}

/// <summary>A picture that moves: on the atlas, or letter by letter in `Frames`.</summary>
[ObjectLiteral]
public sealed class AnimalPose
{
    /// <summary>[column, row] on the atlas, or null for one that is drawn.</summary>
    [Name("at")] public Rows<double>? At;
    [Name("size")] public Rows<double> Size = new Rows<double>();
    /// <summary>What of it is not empty: [left, top, right, bottom].</summary>
    [Name("box")] public Rows<double> Box = new Rows<double>();
    [Name("count")] public double Count;
    [Name("ms")] public double Ms;
    /// <summary>A letter -> its colour, without its #: a plain object.</summary>
    [Name("inks")] public object? Inks;
    [Name("frames")] public Rows<Rows<string>>? Frames;
    /// <summary>`Frames` as strokes of one ink, once KnowAnimals read them.</summary>
    [Name("strokes")] public Rows<Rows<Dab>>? Strokes;
}

// --- what the live server says of them ---

/// <summary>
/// What they do that the time does not say. `Acts`: animal -> [what, from, to,
/// since, until], in seconds, and for one that finds its way [..., where it
/// turns, how long that takes]. `Fed`: animal -> when it last ate. `Mine`:
/// animal -> how many meals the player gave it. All three are plain objects.
/// </summary>
[ObjectLiteral]
public sealed class AnimalNews
{
    [Name("now")] public double? Now;
    [Name("map")] public string? Map;
    [Name("acts")] public object? Acts;
    [Name("fed")] public object? Fed;
    [Name("mine")] public object? Mine;
}

/// <summary>Somebody did something with an animal.</summary>
[ObjectLiteral]
public sealed class Tended
{
    [Name("animal")] public string Animal = "";
    [Name("id")] public string? Id;
    [Name("do")] public string? Do;
    /// <summary>The thing it was done with.</summary>
    [Name("key")] public string? Key;
    /// <summary>Thing -> how many: a plain object.</summary>
    [Name("got")] public object? Got;
    [Name("says")] public string? Says;
}

// --- what is worked out of all that ---

/// <summary>Where an animal is at a moment, and what it does there. `From` and `To`: the leg of its way it is on, `Part`: how much of the way is behind it.</summary>
public sealed class AnimalState
{
    public readonly Rows<double> At, From, To;
    public readonly string Doing;
    public readonly double Part, N;

    public AnimalState(Rows<double> at, string doing, Rows<double> from, Rows<double> to, double part, double n)
    {
        At = at;
        Doing = doing;
        From = from;
        To = to;
        Part = part;
        N = n;
    }
}

/// <summary>An animal as it is drawn at a moment. The script of its kind changes it.</summary>
public sealed class AnimalSeen
{
    public double X, Y, High;
    public readonly string Doing;
    public readonly double Part;
    public string Way;
    public double Alpha = 1;
    /// <summary>The name of its picture. "": it is not seen.</summary>
    public string Pose;
    /// <summary>The frame shown, or null: it goes through all.</summary>
    public double? Frame;
    /// <summary>A frog: 1 with its head out of the water, 2 all under. `Gone`: how far the rings are, 0 to 1.</summary>
    public double? Deep, Gone;
    /// <summary>A worm: the earth over it, [x, y, rows].</summary>
    public Rows<double>? Heap;

    public AnimalSeen(double x, double y, double high, string doing, double part, string way, string pose)
    {
        X = x;
        Y = y;
        High = high;
        Doing = doing;
        Part = part;
        Way = way;
        Pose = pose;
    }
}

/// <summary>An animal one sees on a map.</summary>
public sealed class AnimalSight
{
    public readonly Animal One;
    public readonly AnimalSeen Seen;
    public AnimalSight(Animal one, AnimalSeen seen) { One = one; Seen = seen; }
}

/// <summary>Pixels of the artwork of one colour.</summary>
public sealed class Dab
{
    public readonly double X, Y, W, H;
    public readonly string Colour;

    public Dab(double x, double y, double w, double h, string colour)
    {
        X = x;
        Y = y;
        W = w;
        H = h;
        Colour = colour;
    }
}
