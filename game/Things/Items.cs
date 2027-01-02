using System;
using Transpose;

namespace Village;

/// <summary>What one has on: a plain { face, head, hand } of JavaScript, each the key of a thing or missing.</summary>
[ObjectLiteral]
public sealed class Outfit
{
    [Name("face")] public string? Face;
    [Name("head")] public string? Head;
    [Name("hand")] public string? Hand;
}

/// <summary>Things that lie at one place of a map.</summary>
public sealed class Heap
{
    public string Id = "", Key = "";
    public double Many, X, Y;
    /// <summary>Where it comes from while a storm blows it there, or null.</summary>
    public HeapSlide? Slide;
}

public sealed class HeapSlide
{
    public double FromX, FromY, Since, Ms;
}

/// <summary>What the player does with a thing: at a piece, or not (`Not`: why it is not done).</summary>
public sealed class Deed
{
    public string? Key, Not;
    public string Label = "";
    public bool Hold;
    public Piece? Piece;
}

/// <summary>What changed of what lies on a map, or of its ground, as the live server says it: nothing in it is trusted.</summary>
[ObjectLiteral]
public sealed class LandChange
{
    [Name("map")] public string? Map;
    /// <summary>[id, key, many, x, y] each for what lies, [id, flower or null, x, y, watered] for the ground.</summary>
    [Name("put")] public Rows<Rows<object>>? Put;
    [Name("gone")] public Rows<string>? Gone;
    /// <summary>How long those that lay somewhere else slide to there.</summary>
    [Name("ms")] public double? Ms;
}

/// <summary>Something that flies, as the live server says it. `Id`: the heap it is once it landed, or null.</summary>
[ObjectLiteral]
public sealed class FlightSaid
{
    [Name("map")] public string? Map;
    [Name("id")] public string? Id;
    [Name("key")] public string? Key;
    [Name("from")] public Rows<double>? From;
    [Name("to")] public Rows<double>? To;
    [Name("ms")] public double Ms;
    /// <summary>How high it bounces where it lands, in tiles. Left out: as a ball.</summary>
    [Name("high")] public double? High;
}

/// <summary>What is in the ground of a map: a flower that grows, or a hole (no key), and since when.</summary>
public sealed class Planted
{
    public readonly string Id;
    public readonly string? Key;
    public readonly double X, Y;
    public readonly bool Wet;
    public readonly double Since, Soaked;

    public Planted(string id, string? key, double x, double y, bool wet, double since, double soaked)
    {
        Id = id; Key = key; X = x; Y = y; Wet = wet; Since = since; Soaked = soaked;
    }
}

/// <summary>
/// Things (items.js): what lies about the village, what members hold and wear,
/// and what one sees of what they did with it. The live server says all of it,
/// the engine asks here to draw it. What one looks like while they do something
/// is in Acts, the bag itself in BagPanel.
///
/// A thing is a tile of the artwork (items.py), drawn in its pixels wherever it
/// is. Without the artwork each is a disc of a colour of its own.
/// </summary>
public static partial class Items
{
    /// <summary>From how far one picks a thing up, in tiles across and down together. The server allows a little more.</summary>
    public const double Reach = 1.25;

    // How large a member is who ate a red mushroom, and how long they take to
    // shrink and to grow again (ms)
    private const double Small = 0.55, ShrinkMs = 300;
    // How far one sees at most, as the engine counts its zoom, and with binoculars
    private const double Near = 0.5, Far = 0.3;

    /// <summary>Where one has a thing on, in the order they are drawn, and what that is called.</summary>
    public static readonly Table<string, string> Slots = SlotNames();
    private static readonly Rows<string> s_slots = Rows.Of("face", "head", "hand");

    private static double s_grid = 16;
    private static Rows<double> s_hand = Rows.Of(0.0, 0.0);
    private static Table<string, Thing> s_kinds = new Table<string, Thing>();
    private static Picture? s_picture;
    // Plain objects of the scene, read with Js.Field
    private static object s_makes = Js.Nothing(), s_powers = Js.Nothing(), s_marks = Js.Nothing();

    // map id -> id -> what lies there
    private static readonly Table<string, Table<string, Heap>> s_lying = new Table<string, Table<string, Heap>>();
    private static readonly Table<string, Outfit> s_worn = new Table<string, Outfit>();
    private static readonly Table<string, Table<string, Planted>> s_ground = new Table<string, Table<string, Planted>>();
    // Only for whoever has the hat that shows it
    private static Rows<Buried> s_buried = new Rows<Buried>();
    // What was thrown, laid down or picked up, until it lies still
    private static Rows<Flight> s_flights = new Rows<Flight>();
    private static readonly Table<string, Shrunk> s_small = new Table<string, Shrunk>();
    // Whether the player looks through binoculars, or sits in the cinema
    private static bool s_far, s_wide;
    // Whether the player is told of the thing at hand, and by which key they pick it up: "" for none
    private static string? s_hint;
    // The one they were told of last, by its id, and who hears that it is another
    private static string? s_near;
    private static Action<Heap?>? s_whenNear;
    private static Gain? s_gained;
    // Those drawn who just got better at something, and where: until DrawRisen
    private static Rows<Better> s_better = new Rows<Better>();

    private sealed class Shrunk
    {
        public readonly double Since;
        public double Until;
        public Shrunk(double since, double until) { Since = since; Until = until; }
    }

    private static Table<string, string> SlotNames()
    {
        Table<string, string> names = new Table<string, string>();
        names.Set("face", "Face");
        names.Set("head", "Head");
        names.Set("hand", "Hand");
        return names;
    }

    /// <summary>To be called with `items` of the scene, before the engine starts.</summary>
    public static void Know(ThingBook? said)
    {
        s_grid = said?.Tile ?? 16;
        s_hand = said?.Hand ?? Rows.Of(0.0, 0.0);
        s_kinds = new Table<string, Thing>();
        Rows<Thing> kinds = said?.Kinds ?? new Rows<Thing>();
        for (int i = 0; i < kinds.Count; i++)
        {
            s_kinds.Set(kinds[i].Key, kinds[i]);
        }

        s_makes = said?.Makes ?? Js.Nothing();
        s_powers = said?.Powers ?? Js.Nothing();
        s_marks = said?.Marks ?? Js.Nothing();
    }

    /// <summary>The picture they are cut from, once it is there: the atlas.</summary>
    public static void ShowThings(Picture? image)
    {
        s_picture = image;
    }

    /// <summary>What is known of a thing, or null.</summary>
    public static Thing? KindOf(string? key) => s_kinds.Get(key) ?? null;

    /// <summary>What a thing is called.</summary>
    public static string NameOf(string key) => KindOf(key)?.Name ?? key;

    // --- what one feels ---

    /// <summary>That member is small for so many seconds more, once they have eaten, or no longer with none.</summary>
    public static void Shrink(string? userId, double seconds, double? now = null)
    {
        double at = now ?? Js.Now();
        string id = Js.TextOf(userId);
        Shrunk? was = s_small.Get(id);
        if (seconds > 0)
        {
            s_small.Set(id, new Shrunk(was != null && at < was.Until ? was.Since : at + Acts.UntilEaten(id, at), at + (seconds * 1000)));
        }
        else if (was != null)
        {
            was.Until = Math.Min(was.Until, at);
        }
    }

    /// <summary>The engine: how large it draws that member, 1 as ever.</summary>
    public static double SizeOf(string userId, double? now = null)
    {
        Shrunk? feels = s_small.Get(Js.TextOf(userId));
        if (feels == null)
        {
            return 1;
        }

        double at = now ?? Js.Now();
        double part = Math.Min(1, Math.Min((at - feels.Since) / ShrinkMs, (feels.Until + ShrinkMs - at) / ShrinkMs));
        if (at >= feels.Until + ShrinkMs)
        {
            s_small.Drop(Js.TextOf(userId));
        }

        return 1 - ((1 - Small) * Math.Max(0, part));
    }

    /// <summary>Whether that hand holds the thing one sees far with, as the scene has it.</summary>
    public static bool SeesFar(Outfit worn, ThingBook? things) => things != null && things.Far != null && worn.Hand == things.Far;

    /// <summary>Whether what the player holds shows more of the map.</summary>
    public static void LookFar(bool on)
    {
        s_far = on;
    }

    /// <summary>Whether the player sits in the cinema, whose screen is to be seen whole on a phone too (film.js).</summary>
    public static void LookWide(bool on)
    {
        s_wide = on;
    }

    /// <summary>The engine: how small it may draw the map.</summary>
    public static double LeastZoom() => s_far || s_wide ? Far : Near;

    // --- what one has on ---

    /// <summary>What a message says somebody has on: only the slots that hold a thing there is.</summary>
    public static Outfit OnOf(object? said)
    {
        Outfit on = new Outfit();
        if (!Js.IsObject(said))
        {
            return on;
        }

        for (int i = 0; i < s_slots.Count; i++)
        {
            string slot = s_slots[i];
            string? key = Js.Field<string>(said, slot);
            if (KindOf(key)?.Slot == slot)
            {
                Js.SetField(on, slot, key);
            }
        }

        return on;
    }

    /// <summary>That member has these on now, or nothing.</summary>
    public static void Dress(string? userId, object? on)
    {
        Outfit known = OnOf(on);
        if (Js.Keys(known).Count > 0)
        {
            s_worn.Set(Js.TextOf(userId), known);
        }
        else
        {
            s_worn.Drop(Js.TextOf(userId));
        }
    }

    /// <summary>Forgets everyone but those: they left the map.</summary>
    public static void OnlyDressed(Rows<string?> userIds)
    {
        Group<string> kept = new Group<string>(userIds.Map(id => Js.TextOf(id)));
        Rows<string> ids = s_worn.Keys();
        for (int i = 0; i < ids.Count; i++)
        {
            if (!kept.Has(ids[i]))
            {
                s_worn.Drop(ids[i]);
            }
        }
    }

    /// <summary>What that member has on: a copy.</summary>
    public static Outfit WornBy(string? userId) => Js.Copy(s_worn.Get(Js.TextOf(userId)));
}
