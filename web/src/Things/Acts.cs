using System;
using Transpose;

namespace Village;

/// <summary>Somebody does something with a thing, as the live server says it.</summary>
[ObjectLiteral]
public sealed class ActSaid
{
    [Name("id")] public string Id = "";
    [Name("do")] public string Do = "";
    [Name("key")] public string? Key;
    [Name("map")] public string Map = "";
    // Where they are and the way they look
    [Name("x")] public double X;
    [Name("y")] public double Y;
    [Name("f")] public double? F;
    /// <summary>The places it is done at, [x, y] each.</summary>
    [Name("to")] public Rows<Rows<double>>? To;
    /// <summary>What came of it, a plain { thing: how many }, or null.</summary>
    [Name("got")] public object? Got;
    /// <summary>The piece of furniture it is done at.</summary>
    [Name("piece")] public Box? Piece;
}

/// <summary>What is said over a member who got better at something: `T` since it is, `Up` how high it went, from 0 to 1.</summary>
public sealed class Rose
{
    public readonly string Words;
    public readonly double T, Up, Alpha;
    public Rose(string words, double t, double up, double alpha) { Words = words; T = t; Up = up; Alpha = alpha; }
}

/// <summary>
/// What one sees of somebody who does something with a thing (acts.js): the
/// line in the water and the fish that comes out of it, the shovel and the
/// earth it throws, the water poured on a flower, a bite taken out of an apple.
/// The live server says who does what, where, and what came of it; all the rest
/// is worked out here from the page's clock, and nothing is sent for it.
///
/// An act is one member's, and they do one at a time. What is on them, the hand
/// and what it holds, is drawn with them (DrawOnMember) and goes where they go;
/// what is on the map stays where it is (DrawOnMap).
///
/// Lengths are in pixels of the artwork, sixteen to a tile, but for places,
/// which are in tiles.
/// </summary>
public static partial class Acts
{
    private const double Tile = 16;
    // As the engine draws a member (DrawCharacter): the middle of the token in its tile
    private const double MiddleX = 0.5, MiddleY = 0.35;

    // How long each lasts, once it is done (ms). Those that are not here, fish
    // and grill, go on until the server says how they ended
    private const double EatMs = 1000, ShrinkMs = 1250, DigMs = 1000, PlantMs = 650, WaterMs = 1050, FillMs = 850, OpenMs = 1000, MakeMs = 750, ReadMs = 2800, ThrowMs = 260;
    private static readonly Table<string, double> s_lasts = Lasts();
    // And from when on what came of it is shown, held up for so long
    private const double ShowMs = 900;
    // What somebody got better at is said after that, and after the words of it, for so long
    private const double SaidMs = 1400, RiseMs = 2400;
    // A shovel goes in three times; a flower is in the ground, and wet, after so long
    private const double StrokeMs = 300, PlantedMs = 330, WetMs = 520;
    // The line: drawn back, thrown, in the water. And once something bit, or not:
    // under, then out of the water and up to whoever caught it, or back to the rod
    private const double BackMs = 260, CastMs = 480, BiteMs = 260, LeapMs = 520, ReelMs = 380;
    // How long it takes to bring what was grilled back
    private const double HomeMs = 380;
    /// <summary>For how long a thing bounces where it landed (ms).</summary>
    public const double BounceMs = 420;
    private const double BloomMs = 900;

    // How far from whoever fishes the line lands, in tiles, the first that is in the water
    private static readonly Rows<double> s_casts = Rows.Of(3.0, 2.5, 3.5, 2.0);
    // The ways one looks, as the engine numbers them: down, left, right, up
    private static readonly Rows<Spot> s_ways = Rows.Of(Spot.Of(0, 1), Spot.Of(-1.0, 0), Spot.Of(1, 0), Spot.Of(0, -1.0));

    private static readonly Table<string, Busy> s_acts = new Table<string, Busy>();
    private static Rows<Blooming> s_blooms = new Rows<Blooming>();
    // They got better at something
    private static readonly Table<string, Rising> s_rises = new Table<string, Rising>();
    // map id -> "x,y" of the tiles one can fish in
    private static readonly Table<string, Group<string>> s_waters = new Table<string, Group<string>>();

    /// <summary>What a member is at.</summary>
    private sealed class Busy
    {
        public readonly string Do, Map;
        public readonly string? Key;
        public readonly double X, Y, F, Since;
        public readonly Rows<Rows<double>> To;
        public readonly Box? Piece;
        /// <summary>Where their line lands, or null.</summary>
        public readonly Spot? Cast;
        public string? Got;
        /// <summary>Of what goes on until the server says so: whether it did, and when.</summary>
        public bool Over;
        public double Ended;

        public Busy(string deed, string? key, string map, double x, double y, double f, Rows<Rows<double>> to, string? got, Box? piece, Spot? cast, double since)
        {
            Do = deed; Key = key; Map = map; X = x; Y = y; F = f; To = to; Got = got; Piece = piece; Cast = cast; Since = since;
        }
    }

    private sealed class Blooming
    {
        public readonly string Map;
        public readonly string? Key;
        public readonly double X, Y, Since;
        public Blooming(string map, string? key, double x, double y, double since) { Map = map; Key = key; X = x; Y = y; Since = since; }
    }

    private sealed class Rising
    {
        public readonly string Words;
        public readonly double Since;
        public Rising(string words, double since) { Words = words; Since = since; }
    }

    private static class Raw
    {
        /// <summary>A letter of a row, or null outside of it, and of no row.</summary>
        [Template("(({row}) ?? \"\")[{x}]")] public static extern string? Letter(string? row, int x);
        /// <summary>The same number, whole or not, for a place of a Rows: undefined when it is not one.</summary>
        [Template("{x}")] public static extern int Place(double x);
    }

    private static Table<string, double> Lasts()
    {
        Table<string, double> lasts = new Table<string, double>();
        lasts.Set("eat", EatMs);
        lasts.Set("shrink", ShrinkMs);
        lasts.Set("dig", DigMs);
        lasts.Set("plant", PlantMs);
        lasts.Set("water", WaterMs);
        lasts.Set("fill", FillMs);
        lasts.Set("open", OpenMs);
        lasts.Set("make", MakeMs);
        lasts.Set("read", ReadMs);
        lasts.Set("throw", ThrowMs);
        return lasts;
    }

    private static double HashOf(string words)
    {
        double sum = 7;
        Rows<string> letters = Js.Letters(Js.TextOf(words));
        for (int i = 0; i < letters.Count; i++)
        {
            sum = ((sum * 31) + Js.Code(letters[i])) % 9973;
        }

        return sum;
    }

    /// <summary>The first thing of what somebody got, or null.</summary>
    private static string? FirstOf(object? got) => got == null ? null : Js.Keys(got)[0] ?? null;

    // --- where there is water ---

    /// <summary>To be called with the maps of the scene: where a line can land.</summary>
    public static void KnowWater(Rows<Map>? maps)
    {
        s_waters.Clear();
        for (int i = 0; maps != null && i < maps.Count; i++)
        {
            ForestFloor? floor = maps[i].Forest?.Floor;
            if (floor == null)
            {
                continue;
            }

            Group<string> wet = new Group<string>();
            Rows<Rows<string>> layers = floor.Layers;
            for (int y = 0; y < layers[0].Count; y++)
            {
                for (int x = 0; x < layers[0][y].Length; x++)
                {
                    if (IsWater(Js.Field<string>(floor.Keys, Over(layers, x, y))))
                    {
                        wet.Add(Js.Text(x) + "," + Js.Text(y));
                    }
                }
            }

            s_waters.Set(Js.TextOf(maps[i].Id), wet);
        }
    }

    /// <summary>The mark of the topmost layer that has one there.</summary>
    private static string? Over(Rows<Rows<string>> layers, int x, int y)
    {
        for (int n = layers.Count - 1; n >= 0; n--)
        {
            string? mark = Raw.Letter(layers[n][y], x);
            if (mark != null && mark != ".")
            {
                return mark;
            }
        }

        return null;
    }

    private static bool IsWater(string? key) => key != null && (Js.Starts(key, "forest.floor.pond.all") || Js.Starts(key, "forest.floor.ripple."));

    private static Spot WayOf(double f) => s_ways[Raw.Place(f)] ?? s_ways[0];

    /// <summary>Where the line of whoever fishes there lands, in tiles: the way they look if there is water, or else beside them. Null for no water.</summary>
    public static Spot? CastFrom(string map, double x, double y, double f, string id = "")
    {
        Group<string>? wet = s_waters.Get(Js.TextOf(map));
        if (wet == null)
        {
            return null;
        }

        // Two who stand at the same place do not have the same line
        double asideX = ((HashOf(id) % 9) - 4) / Tile, asideY = ((HashOf(id + "y") % 9) - 4) / Tile;
        Rows<Spot> ways = Rows.Of(WayOf(f), s_ways[2], s_ways[1], s_ways[3], s_ways[0]);
        for (int i = 0; i < ways.Count; i++)
        {
            for (int n = 0; n < s_casts.Count; n++)
            {
                double toX = x + MiddleX + (ways[i].X * s_casts[n]) + asideX, toY = y + MiddleY + (ways[i].Y * s_casts[n]) + asideY;
                if (wet.Has(Js.Text(Math.Floor(toX)) + "," + Js.Text(Math.Floor(toY))))
                {
                    return Spot.Of(toX, toY);
                }
            }
        }

        return null;
    }

    // --- who does what ---

    /// <summary>That member does this from now on.</summary>
    public static void Act(ActSaid said, double? now = null)
    {
        double at = now ?? Js.Now();
        if (!s_lasts.Has(said.Do) && said.Do != "fish" && said.Do != "grill")
        {
            return;
        }

        double f = said.F ?? 0;
        Spot? cast = said.Do == "fish" ? CastFrom(said.Map, said.X, said.Y, f, Js.TextOf(said.Id)) : null;
        s_acts.Set(Js.TextOf(said.Id), new Busy(said.Do, said.Key, Js.TextOf(said.Map), said.X, said.Y, f, said.To ?? new Rows<Rows<double>>(), FirstOf(said.Got), said.Piece, cast, at));
    }

    /// <summary>What goes on until the server says so is over: with what they `got`, {} for nothing, or cut short, null.</summary>
    public static void EndAct(string id, object? got, double? now = null)
    {
        Busy? one = s_acts.Get(Js.TextOf(id));
        if (one == null || one.Over || s_lasts.Has(one.Do))
        {
            return;
        }

        if (!Js.Truthy(got))
        {
            s_acts.Drop(Js.TextOf(id));
            return;
        }

        one.Over = true;
        one.Ended = now ?? Js.Now();
        one.Got = FirstOf(got);
    }

    /// <summary>Forgets what everyone does but those: they left the map.</summary>
    public static void OnlyActing(Rows<string?> ids)
    {
        Group<string> kept = new Group<string>(ids.Map(id => Js.TextOf(id)));
        Rows<string> all = s_acts.Keys();
        for (int i = 0; i < all.Count; i++)
        {
            if (!kept.Has(all[i]))
            {
                s_acts.Drop(all[i]);
            }
        }

        all = s_rises.Keys();
        for (int i = 0; i < all.Count; i++)
        {
            if (!kept.Has(all[i]))
            {
                s_rises.Drop(all[i]);
            }
        }
    }

    /// <summary>A watered flower came into bloom there.</summary>
    public static void Bloom(string map, string? key, double x, double y, double? now = null)
    {
        double at = now ?? Js.Now();
        s_blooms = s_blooms.Where(one => at < one.Since + BloomMs);
        s_blooms.Add(new Blooming(Js.TextOf(map), key, x, y, at));
    }

    /// <summary>How long that act lasts in all, from its beginning, or infinity: nobody knows yet.</summary>
    private static double LastOf(Busy one)
    {
        if (one.Do == "fish")
        {
            return !one.Over ? double.PositiveInfinity : one.Ended - one.Since + (one.Got != null ? BiteMs + LeapMs + ShowMs : BiteMs + ReelMs);
        }

        if (one.Do == "grill")
        {
            return !one.Over ? double.PositiveInfinity : one.Ended - one.Since + HomeMs + ShowMs;
        }

        return s_lasts.Get(one.Do) + (one.Got != null ? ShowMs : 0);
    }

    /// <summary>What that member does at this moment, or null.</summary>
    private static Busy? ActOf(string id, double now)
    {
        Busy? one = s_acts.Get(id);
        if (one == null)
        {
            return null;
        }

        if (now < one.Since + LastOf(one))
        {
            return one;
        }

        s_acts.Drop(id);
        return null;
    }

    /// <summary>For a test to read, and for the page: what that member does, or null.</summary>
    public static string? Doing(string? id, double? now = null)
    {
        Busy? one = ActOf(Js.TextOf(id), now ?? Js.Now());
        return one == null ? null : one.Do;
    }

    /// <summary>In how long what that member got is seen (ms): it is said then, and not before.</summary>
    public static double UntilShown(string? id, double? now = null)
    {
        double moment = now ?? Js.Now();
        Busy? one = ActOf(Js.TextOf(id), moment);
        if (one == null)
        {
            return 0;
        }

        double at;
        if (one.Do == "fish")
        {
            at = !one.Over ? 0 : one.Ended - one.Since + BiteMs + (one.Got != null ? LeapMs : 0);
        }
        else if (one.Do == "grill")
        {
            at = !one.Over ? 0 : one.Ended - one.Since + HomeMs;
        }
        else
        {
            at = s_lasts.Get(one.Do);
        }

        return Math.Max(0, one.Since + at - moment);
    }

    /// <summary>In how long a member who eats has eaten (ms): what they feel begins then.</summary>
    public static double UntilEaten(string? id, double? now = null)
    {
        double moment = now ?? Js.Now();
        Busy? one = ActOf(Js.TextOf(id), moment);
        return one != null && (one.Do == "eat" || one.Do == "shrink") ? Math.Max(0, one.Since + EatMs - moment) : 0;
    }

    /// <summary>That member got better at something: it is said over their head, once what they did has been seen.</summary>
    public static void Rise(string id, string words, double? now = null)
    {
        double at = now ?? Js.Now();
        s_rises.Set(Js.TextOf(id), new Rising(words, at + UntilShown(id, at) + SaidMs));
    }

    /// <summary>What is said of it at that moment, or null.</summary>
    public static Rose? RoseOf(string id, double? now = null)
    {
        Rising? one = s_rises.Get(Js.TextOf(id));
        if (one == null)
        {
            return null;
        }

        double t = (now ?? Js.Now()) - one.Since;
        if (t >= RiseMs)
        {
            s_rises.Drop(Js.TextOf(id));
        }

        return t < 0 || t >= RiseMs ? null : new Rose(one.Words, t, ActPen.Slow(ActPen.Part(t, 0, 500)), 1 - ActPen.Part(t, RiseMs - 400, RiseMs));
    }

    /// <summary>How much of a hole is dug at a moment after it was begun, in the ground of a flower.</summary>
    public static double Dug(double t)
    {
        if (t < 0)
        {
            return 0;
        }

        return t >= 3 * StrokeMs ? 1 : t < StrokeMs ? 0 : t < 2 * StrokeMs ? 0.45 : 0.75;
    }

    /// <summary>How high a sprout stands, of its height: it comes up, a little too far, and settles.</summary>
    public static double Risen(double t)
    {
        if (t < PlantedMs)
        {
            return 0;
        }

        return t >= PlantedMs + 320 ? 1 : Math.Min(1.25, ActPen.Part(t, PlantedMs, PlantedMs + 140) * 1.25) - (0.25 * ActPen.Part(t, PlantedMs + 160, PlantedMs + 320));
    }

    /// <summary>Whether the ground is wet that long after it was watered (acts.js, soaked).</summary>
    public static bool IsSoaked(double t) => t >= WetMs;

    /// <summary>How high a thing is over the ground after it landed, of the height it bounces to.</summary>
    public static double Bounce(double t) => t < 0 || t >= BounceMs ? 0 : Math.Abs(Math.Sin(2 * Math.PI * t / BounceMs)) * (t < BounceMs / 2 ? 1 : 0.4);

    /// <summary>Forgets all of it: for a test.</summary>
    public static void StopAll()
    {
        s_acts.Clear();
        s_rises.Clear();
        s_blooms = new Rows<Blooming>();
    }
}
