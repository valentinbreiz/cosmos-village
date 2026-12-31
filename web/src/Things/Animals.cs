using System;

namespace Village;

/// <summary>
/// The animals of the village (animals.js): where each one is, what it does,
/// and how it is drawn (Animals.Draw.cs).
///
/// What there are, where they live and what they need is said by animals.py
/// and its fauna/. Where one is follows from the time: the live server works
/// it out by the same rules (live.py, Animals), so everybody sees it at the
/// same place and nothing is sent. The server only says what members changed
/// of that, as `acts`: one that fled, one that comes for what somebody holds,
/// one that eats, one that walks home after that.
/// </summary>
public static partial class Animals
{
    private const double Day = Sky.DayMs / 1000, Spell = Sky.SpellMs / 1000;
    /// <summary>How long one that finds its way stays where it was called, for the server to say where it goes next (live.py).</summary>
    private const double Stands = 2;

    private static double s_grid = 16;
    private static object s_kinds = Raw.Nothing(), s_poses = Raw.Nothing();
    private static Table<string, Animal> s_every = new Table<string, Animal>();
    private static Table<string, Rows<Animal>> s_byMap = new Table<string, Rows<Animal>>();
    /// <summary>Animal -> how many meals the player gave it.</summary>
    private static object s_mine = Raw.Nothing();
    private static object s_acts = Raw.Nothing(), s_fed = Raw.Nothing();
    /// <summary>How far the server's clock is from the page's, in seconds.</summary>
    private static double s_ahead;
    private static readonly Table<string, AnimalScript> s_scripts = new Table<string, AnimalScript>();
    private static readonly Table<string, AnimalScript> s_own = new Table<string, AnimalScript>();

    /// <summary>The frames of a picture drawn in fauna/, letter by letter, as strokes of one ink.</summary>
    private static Rows<Rows<Dab>> StrokesOf(AnimalPose pose)
    {
        Rows<Rows<Dab>> made = new Rows<Rows<Dab>>();
        Rows<Rows<string>> frames = Raw.Sure(pose.Frames);
        for (int n = 0; n < frames.Count; n++)
        {
            Rows<Dab> strokes = new Rows<Dab>();
            for (int y = 0; y < frames[n].Count; y++)
            {
                string row = frames[n][y];
                for (int x = 0; x < row.Length;)
                {
                    string ink = Raw.LetterAt(row, x);
                    int from = x;
                    do
                    {
                        x++;
                    }
                    while (x < row.Length && Raw.LetterAt(row, x) == ink);

                    if (ink != ".")
                    {
                        strokes.Add(new Dab(from, y, x - from, 1, "#" + Js.TextOf(Js.Field<string>(Raw.Sure(pose.Inks), ink))));
                    }
                }
            }

            made.Add(strokes);
        }

        return made;
    }

    /// <summary>To be called with `animals` of the scene, before the engine starts.</summary>
    public static void KnowAnimals(AnimalBook? said)
    {
        s_grid = Js.As<double?>(said?.Tile) ?? 16;
        s_kinds = said?.Kinds ?? Raw.Nothing();
        s_poses = Raw.Nothing();
        object poses = said?.Poses ?? Raw.Nothing();
        Rows<string> names = Js.Keys(poses);
        for (int i = 0; i < names.Count; i++)
        {
            AnimalPose pose = Raw.Sure(Js.Field<AnimalPose>(poses, names[i]));
            if (pose.Frames != null)
            {
                pose = Js.Copy(pose);
                pose.Strokes = StrokesOf(pose);
            }

            Js.SetField(s_poses, names[i], pose);
        }

        s_every = new Table<string, Animal>();
        s_byMap = new Table<string, Rows<Animal>>();
        Rows<Animal> animals = Js.As<Rows<Animal>?>(said?.Animals) ?? new Rows<Animal>();
        for (int i = 0; i < animals.Count; i++)
        {
            s_every.Set(animals[i].Id, animals[i]);
        }

        // Of two of the same name, the last one, as in s_every
        animals = s_every.Values();
        for (int i = 0; i < animals.Count; i++)
        {
            Rows<Animal>? there = s_byMap.Get(animals[i].Map);
            if (there == null)
            {
                there = new Rows<Animal>();
                s_byMap.Set(animals[i].Map, there);
            }

            there.Add(animals[i]);
        }
    }

    /// <summary>
    /// Takes the script of each kind there is. One that is not there leaves its
    /// pictures. `from`: what gives a script by its kind, for a test.
    /// </summary>
    public static void LoadFauna(Func<string, AnimalScript>? from = null)
    {
        Rows<string> names = Js.Keys(s_kinds);
        for (int i = 0; i < names.Count; i++)
        {
            string kind = names[i];
            try
            {
                s_scripts.Set(kind, from != null ? from(kind) : OwnScript(kind));
            }
            catch (Exception error)
            {
                Js.Warn("village: fauna-" + kind + ".js:", error);
            }
        }
    }

    /// <summary>The scripts there are, by the kind each is of. One for all of the kind, and the same each time, as a module is.</summary>
    private static AnimalScript OwnScript(string kind)
    {
        if (s_own.Count == 0)
        {
            s_own.Set("butterfly", new Butterfly());
            s_own.Set("cat", new Cat());
            s_own.Set("crow", new Crow());
            s_own.Set("fish", new Fish());
            s_own.Set("frog", new Frog());
            s_own.Set("gull", new Gull());
            s_own.Set("pigeon", new Pigeon());
            s_own.Set("spider", new Spider());
            s_own.Set("worm", new Worm());
        }

        return s_own.Get(kind) ?? throw new InvalidOperationException("there is no such script");
    }

    /// <summary>
    /// What the live server says they do: an AnimalNews, of every map without
    /// its `Map`. `page`: the page's clock at that moment, in seconds.
    /// </summary>
    public static void TellAnimals(object? said, double? page = null)
    {
        double at = page ?? Js.Date() / 1000;
        if (!Js.IsObject(said))
        {
            return;
        }

        AnimalNews news = Js.As<AnimalNews>(said);
        if (Js.IsFinite(news.Now))
        {
            s_ahead = Raw.Sure(news.Now) - at;
        }

        if (Js.Truthy(news.Acts))
        {
            s_acts = Raw.Both(Others(s_acts, news), news.Acts);
        }

        if (Js.Truthy(news.Fed))
        {
            s_fed = Raw.Both(Others(s_fed, news), news.Fed);
        }

        if (Js.Truthy(news.Mine))
        {
            s_mine = Raw.Sure(news.Mine);
        }
    }

    /// <summary>Of those, the ones of the maps nothing was said of.</summary>
    private static object Others(object some, AnimalNews news)
    {
        object kept = Raw.Nothing();
        if (!Raw.IsSaid(news.Map))
        {
            return kept;
        }

        Rows<string> ids = Js.Keys(some);
        for (int i = 0; i < ids.Count; i++)
        {
            if (s_every.Get(ids[i])?.Map != news.Map)
            {
                Js.SetField(kept, ids[i], Js.Field<object>(some, ids[i]));
            }
        }

        return kept;
    }

    /// <summary>Whether it minds the player: they did not feed it often enough yet.</summary>
    public static bool IsWary(Animal one) => KindOf(one).Trust > (Js.Field<double?>(s_mine, one.Id) ?? 0);

    /// <summary>The server's clock, in seconds.</summary>
    public static double Clock() => (Js.Date() / 1000) + s_ahead;

    public static Animal? AnimalOf(string id) => s_every.Get(id);

    public static AnimalKind KindOf(Animal one) => Raw.Sure(Js.Field<AnimalKind>(s_kinds, one.Kind));

    // --- where it is: the same rules as live.py, Animals, line by line ---

    /// <summary>What sends it home at that moment, or null.</summary>
    private static string? NeedAt(AnimalKind kind, double at)
    {
        double hour = at % Day / Day * 24;
        bool fair = Sky.WeatherOf(Math.Floor(at / Spell)) == Sky.Fair;
        Rows<double>? hours = kind.Hours;
        if (hours != null && (fair || kind.Rain != "wakes"))
        {
            double first = hours[0], last = hours[1];
            if (!(first <= last ? first <= hour && hour < last : hour >= first || hour < last))
            {
                return "sleep";
            }
        }

        return kind.Rain == (fair ? "out" : "in") ? "shelter" : null;
    }

    /// <summary>
    /// What sends it home in that slot, or null. With PlaceIn it is `settled` of
    /// the JavaScript, which gives both in an array: no object for it here, one
    /// asks for each animal several times at every frame.
    /// </summary>
    private static string? NeedIn(Animal one, AnimalKind kind, double n) => NeedAt(kind, (n * kind.Slot) - (one.Seed % kind.Slot));

    /// <summary>Where it is once it has settled in that slot. `need`: what NeedIn said.</summary>
    private static Rows<double> PlaceIn(Animal one, AnimalKind kind, double n, string? need)
    {
        if (need != null)
        {
            return one.Home;
        }

        double last = 0;
        while (last < 8 && !(Sky.Chance(n - last, one.Seed) < kind.Roams))
        {
            last++;
        }

        double drawn = Sky.Chance(n - last, one.Seed + 1);
        Rows<Rows<double>> spots = one.Spots;
        if (kind.Line)
        {
            return Between(spots[0], spots[1], drawn);
        }

        return spots[Js.Int(Math.Floor(drawn * spots.Count))];
    }

    private static double Far(Rows<double> a, Rows<double> b)
    {
        return Math.Sqrt(((b[0] - a[0]) * (b[0] - a[0])) + ((b[1] - a[1]) * (b[1] - a[1])) + ((b[2] - a[2]) * (b[2] - a[2])));
    }

    private static Rows<double> Between(Rows<double> a, Rows<double> b, double k)
    {
        return Rows.Of(a[0] + ((b[0] - a[0]) * k), a[1] + ((b[1] - a[1]) * k), a[2] + ((b[2] - a[2]) * k));
    }

    /// <summary>How long the way through those points is, in tiles.</summary>
    private static double Long(Rows<Rows<double>> points)
    {
        double sum = 0;
        Rows<double> from = points[0];
        for (int n = 1; n < points.Count; n++)
        {
            Rows<double> to = points[n];
            sum += Far(from, to);
            from = to;
        }

        return sum;
    }

    /// <summary>The place that far along them, from 0 to 1, and the leg one is on.</summary>
    private static AnimalState Along(Rows<Rows<double>> points, double k, string doing, double n, double? whole = null)
    {
        double left = k * (whole ?? Long(points));
        Rows<double> from = points[0], to = from;
        for (int i = 1; i < points.Count; i++)
        {
            from = to;
            to = points[i];
            double leg = Far(from, to);
            if (left < leg)
            {
                return new AnimalState(Between(from, to, left / leg), doing, from, to, k, n);
            }

            left -= leg;
        }

        return new AnimalState(to, doing, from, to, k, n);
    }

    /// <summary>Which of its places that is, its home being the last, or -1.</summary>
    private static double NumberOf(Animal one, Rows<double> place)
    {
        Rows<Rows<double>> spots = one.Spots;
        for (int n = 0; n < spots.Count; n++)
        {
            if (Far(spots[n], place) == 0)
            {
                return n;
            }
        }

        return Far(one.Home, place) == 0 ? spots.Count : -1.0;
    }

    /// <summary>From one of its places to another, by those where it turns.</summary>
    private static Rows<Rows<double>> WayFrom(Animal one, Rows<double> from, Rows<double> to)
    {
        if (one.Turns == null)
        {
            return Rows.Of(from, to);
        }

        string a = Js.Text(NumberOf(one, from)), b = Js.Text(NumberOf(one, to));
        Rows<Rows<double>> way = Rows.Of(from);
        Rows<Rows<double>>? turns = Js.Field<Rows<Rows<double>>>(one.Turns, a + "-" + b);
        if (turns != null)
        {
            way.AddAll(turns);
        }
        else
        {
            turns = Js.Field<Rows<Rows<double>>>(one.Turns, b + "-" + a);
            if (turns != null)
            {
                way.AddAll(turns.Copy().Reverse());
            }
        }

        way.Add(to);
        return way;
    }

    /// <summary>What an animal does in a slot: the same at every frame of it, for minutes.</summary>
    private sealed class Settled
    {
        public readonly double N, Whole;
        public readonly string? Need;
        public readonly Rows<double> From, To;
        public readonly Rows<Rows<double>> Points;

        public Settled(Animal one, AnimalKind kind, double n)
        {
            N = n;
            Need = NeedIn(one, kind, n);
            From = PlaceIn(one, kind, n - 1, NeedIn(one, kind, n - 1));
            To = PlaceIn(one, kind, n, Need);
            Points = WayFrom(one, From, To);
            Whole = Long(Points);
        }
    }

    private static readonly Notes<Animal, Settled> s_settled = new Notes<Animal, Settled>();

    /// <summary>Where it is when nobody troubles it, at a moment in seconds.</summary>
    public static AnimalState LifeAt(Animal one, double at)
    {
        AnimalKind kind = KindOf(one);
        double slot = kind.Slot, since = at + (one.Seed % slot), n = Math.Floor(since / slot);
        Settled? settled = s_settled.Get(one);
        if (settled == null || settled.N != n)
        {
            settled = new Settled(one, kind, n);
            s_settled.Set(one, settled);
        }

        double takes = Math.Min(settled.Whole / kind.Speed, slot * 0.8), into = since - (n * slot);
        if (into < takes)
        {
            return Along(settled.Points, into / takes, "go", n, settled.Whole);
        }

        return new AnimalState(settled.To, settled.Need ?? "rest", settled.From, settled.To, 1, n);
    }

    /// <summary>Where it is, whatever members did.</summary>
    public static AnimalState StateAt(Animal one, double? when = null)
    {
        double at = when ?? Clock();
        Rows<object>? act = Js.Field<Rows<object>>(s_acts, one.Id);
        if (act == null || at < Js.As<double>(act[3]))
        {
            return LifeAt(one, at);
        }

        AnimalKind kind = KindOf(one);
        string what = Js.As<string>(act[0]);
        Rows<double> from = Js.As<Rows<double>>(act[1]), to = Js.As<Rows<double>>(act[2]);
        double since = Js.As<double>(act[3]), until = Js.As<double>(act[4]);
        double takes = Js.As<double?>(act[6]) ?? Far(from, to) / kind.Dash;
        if (at < since + takes)
        {
            Rows<Rows<double>> way = Rows.Of(from);
            Rows<Rows<double>>? turns = Js.As<Rows<Rows<double>>?>(act[5]);
            if (turns != null)
            {
                way.AddAll(turns);
            }

            way.Add(to);
            return Along(way, (at - since) / takes, what == "fled" ? "flee" : what == "back" ? "back" : "come", Math.Floor(since));
        }

        if (at < until)
        {
            return new AnimalState(to, what, from, to, 1, Math.Floor(since));
        }

        double away = Far(to, LifeAt(one, until).At);
        AnimalState life = LifeAt(one, at);
        // Nowhere to go back to, or nobody to see it: it is there
        if (!(away > 0) || what == "back" || (kind.Unseen.Has(what) && kind.Unseen.Has(life.Doing)))
        {
            return life;
        }

        if (kind.Finds)
        {
            return at < until + Stands ? new AnimalState(to, what, from, to, 1, Math.Floor(since)) : life;
        }

        double back = Math.Min(8, Math.Max(0.5, away / kind.Speed));
        if (at >= until + back)
        {
            return life;
        }

        double part = (at - until) / back;
        return new AnimalState(Between(to, life.At, part), "back", to, life.At, part, life.N);
    }

    /// <summary>Whether it would eat.</summary>
    public static bool IsHungry(Animal one, double? when = null)
    {
        double at = when ?? Clock();
        AnimalKind kind = KindOf(one);
        return kind.Likes.Count > 0 && at - (Js.Field<double?>(s_fed, one.Id) ?? 0) >= kind.Hungry * Day / 24;
    }
}
