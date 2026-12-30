using System;
using Transpose;

namespace Village;

// What lies about, what is in the ground, and in the air
public static partial class Items
{
    // Where the bottom of a thing that lies is, in its tile, and the depth it is
    // drawn at: just before whoever stands at the same place
    private const double Bottom = 0.85, Depth = 0.9;
    // How high a ball flies, in tiles for each tile it goes, and how high it
    // bounces where it lands. What one lays down barely does
    private const double Arc = 0.22, Ball = 0.45, Laid = 0.12;
    // How long a thing takes from a hand to the ground, and from there to a hand (ms)
    private const double LayMs = 240, TakeMs = 200;

    private sealed class Buried
    {
        public readonly string Map;
        public readonly double X, Y;
        public Buried(string map, double x, double y) { Map = map; X = x; Y = y; }
    }

    private sealed class Flight
    {
        public readonly string? Map, Id;
        public readonly string Key;
        public readonly double FromX, FromY, ToX, ToY, Since, Ms, High;

        public Flight(string? map, string? id, string key, Rows<double> from, Rows<double> to, double since, double ms, double high)
        {
            Map = map; Id = id; Key = key; FromX = from[0]; FromY = from[1]; ToX = to[0]; ToY = to[1]; Since = since; Ms = ms; High = high;
        }
    }

    // --- what lies about ---

    private static Heap? Read(Rows<object> entry)
    {
        if (!Js.IsArray(entry))
        {
            return null;
        }

        string key = Js.As<string>(entry[1]);
        double many = Js.As<double>(entry[2]);
        if (!Js.IsString(entry[0]) || !s_kinds.Has(key) || !Js.IsInteger(entry[2]) || !(many > 0) || !Bases.IsPlace(entry[3]) || !Bases.IsPlace(entry[4]))
        {
            return null;
        }

        return HeapAs(Js.As<string>(entry[0]), key, many, Js.As<double>(entry[3]), Js.As<double>(entry[4]), null);
    }

    private static Heap HeapAs(string id, string key, double many, double x, double y, HeapSlide? slide)
    {
        Heap heap = new Heap();
        heap.Id = id;
        heap.Key = key;
        heap.Many = many;
        heap.X = x;
        heap.Y = y;
        heap.Slide = slide;
        return heap;
    }

    /// <summary>All that lies about, map by map, over whatever is shown: { map: [[id, key, many, x, y]] }.</summary>
    public static void LieAll(object? maps)
    {
        s_lying.Clear();
        Rows<string> ids = maps == null ? new Rows<string>() : Js.Keys(maps);
        for (int i = 0; i < ids.Count; i++)
        {
            Lie(new LandChange { Map = ids[i], Put = Js.Field<Rows<Rows<object>>>(maps, ids[i]) });
        }
    }

    /// <summary>Where a thing is seen at that moment: on its way when a storm blows it, quick at first, then slower.</summary>
    private static Heap Shown(Heap heap, double now)
    {
        HeapSlide? slide = heap.Slide;
        double part = slide != null ? (now - slide.Since) / slide.Ms : 1;
        if (slide == null || part >= 1)
        {
            return heap;
        }

        double left = Math.Pow(1 - Math.Max(0, part), 2);
        return HeapAs(heap.Id, heap.Key, heap.Many, heap.X + ((slide.FromX - heap.X) * left), heap.Y + ((slide.FromY - heap.Y) * left), slide);
    }

    /// <summary>
    /// What changed of it. `who`: where whoever did it stands, [x, y]: it goes
    /// from their hand to there, or back.
    /// </summary>
    public static void Lie(LandChange? change, Rows<double>? who = null, double? now = null)
    {
        if (change == null || !Js.IsString(change.Map))
        {
            return;
        }

        double at = now ?? Js.Now();
        string map = change.Map;
        if (!s_lying.Has(map))
        {
            s_lying.Set(map, new Table<string, Heap>());
        }

        Table<string, Heap> there = s_lying.Get(map);
        Rows<string> gone = Js.IsArray(change.Gone) ? change.Gone : new Rows<string>();
        for (int i = 0; i < gone.Count; i++)
        {
            Heap? was = there.Get(gone[i]);
            if (was != null && who != null)
            {
                Taken(map, Shown(was, at), who, at);
            }

            there.Drop(gone[i]);
        }

        Rows<Rows<object>> put = Js.IsArray(change.Put) ? change.Put : new Rows<Rows<object>>();
        double ms = change.Ms ?? 0;
        for (int i = 0; i < put.Count; i++)
        {
            Heap? heap = Read(put[i]);
            if (heap == null)
            {
                continue;
            }

            Heap? before = there.Get(heap.Id);
            if (before != null && ms > 0 && ms < 5000)
            {
                Heap seen = Shown(before, at);
                heap.Slide = new HeapSlide { FromX = seen.X, FromY = seen.Y, Since = at, Ms = ms };
            }

            there.Set(heap.Id, heap);
            if (who == null)
            {
                continue;
            }

            if (before != null && before.Many > heap.Many)
            {
                Taken(map, heap, who, at);
            }
            else
            {
                // On those that lie there already: they stay to be seen
                Fly(new FlightSaid { Map = map, Id = before != null ? null : heap.Id, Key = heap.Key, From = who, To = Rows.Of(heap.X, heap.Y), Ms = LayMs, High = Laid }, at);
            }
        }
    }

    private static void Taken(string map, Heap heap, Rows<double> who, double now)
    {
        Fly(new FlightSaid { Map = map, Id = null, Key = heap.Key, From = Rows.Of(heap.X, heap.Y), To = who, Ms = TakeMs }, now);
    }

    /// <summary>The heap of that id on that map, or null.</summary>
    public static Heap? HeapOf(string map, string id)
    {
        Table<string, Heap>? there = s_lying.Get(map);
        return there == null ? null : there.Get(id) ?? null;
    }

    /// <summary>Those that lie on a map, where they are seen: what was thrown is one of them once it lands.</summary>
    public static Rows<Heap> HeapsOf(string map, double? now = null)
    {
        double at = now ?? Js.Now();
        Rows<Heap> seen = new Rows<Heap>();
        Table<string, Heap>? there = s_lying.Get(map);
        if (there == null)
        {
            return seen;
        }

        Group<string?> above = new Group<string?>();
        for (int i = 0; i < s_flights.Count; i++)
        {
            Flight flight = s_flights[i];
            if (at < flight.Since + flight.Ms)
            {
                above.Add(flight.Id);
            }
        }

        Rows<Heap> all = there.Values();
        for (int i = 0; i < all.Count; i++)
        {
            if (!above.Has(all[i].Id))
            {
                seen.Add(Shown(all[i], at));
            }
        }

        return seen;
    }

    /// <summary>The one a member at that place would pick up, the nearest, or null.</summary>
    public static Heap? HeapNear(string map, double x, double y, double reach = Reach)
    {
        Heap? best = null;
        double least = double.PositiveInfinity;
        Rows<Heap> heaps = HeapsOf(map);
        for (int i = 0; i < heaps.Count; i++)
        {
            double far = Math.Abs(heaps[i].X - x) + Math.Abs(heaps[i].Y - y);
            if (far <= reach && far < least)
            {
                least = far;
                best = heaps[i];
            }
        }

        return best;
    }

    /// <summary>The one drawn at that point of the map, in tiles: of two, the one whose middle is nearer.</summary>
    public static Heap? HeapAt(string map, double x, double y)
    {
        Heap? best = null;
        double least = 0;
        Rows<Heap> heaps = HeapsOf(map);
        for (int i = 0; i < heaps.Count; i++)
        {
            Heap heap = heaps[i];
            if (x >= heap.X && x <= heap.X + 1 && y >= heap.Y + Bottom - 1 && y <= heap.Y + Bottom)
            {
                double middle = Js.Hypot(heap.X + 0.5 - x, heap.Y + Bottom - 0.35 - y);
                if (best == null || middle < least)
                {
                    least = middle;
                    best = heap;
                }
            }
        }

        return best;
    }

    // --- what is in the ground, and in the air ---

    /// <summary>All that is seen of the ground, map by map: { map: [[id, flower or null for a hole, x, y, watered]] }.</summary>
    public static void GrowAll(object? maps)
    {
        s_ground.Clear();
        Rows<string> ids = maps == null ? new Rows<string>() : Js.Keys(maps);
        for (int i = 0; i < ids.Count; i++)
        {
            Grow(new LandChange { Map = ids[i], Put = Js.Field<Rows<Rows<object>>>(maps, ids[i]) }, double.NegativeInfinity);
        }
    }

    /// <summary>What changed of it. It is seen to: a hole is dug, a flower comes up, drinks, and blooms.</summary>
    public static void Grow(LandChange? change, double? now = null)
    {
        if (change == null || !Js.IsString(change.Map))
        {
            return;
        }

        double at = now ?? Js.Now();
        string map = change.Map;
        if (!s_ground.Has(map))
        {
            s_ground.Set(map, new Table<string, Planted>());
        }

        Table<string, Planted> there = s_ground.Get(map);
        Rows<string> gone = Js.IsArray(change.Gone) ? change.Gone : new Rows<string>();
        for (int i = 0; i < gone.Count; i++)
        {
            Planted? was = there.Get(gone[i]);
            if (was != null && was.Wet)
            {
                Acts.Bloom(map, was.Key, was.X, was.Y, at);
            }

            there.Drop(gone[i]);
        }

        Rows<Rows<object>> put = Js.IsArray(change.Put) ? change.Put : new Rows<Rows<object>>();
        for (int i = 0; i < put.Count; i++)
        {
            Rows<object> entry = put[i];
            if (!Js.IsArray(entry))
            {
                continue;
            }

            string? key = Js.As<string?>(entry[1]);
            if (Js.IsString(entry[0]) && (key == null || s_kinds.Has(key)) && Bases.IsPlace(entry[2]) && Bases.IsPlace(entry[3]))
            {
                string id = Js.As<string>(entry[0]);
                Planted? was = there.Get(id);
                there.Set(id, new Planted(id, key, Js.As<double>(entry[2]), Js.As<double>(entry[3]), Js.Truthy(entry[4]), was != null ? was.Since : at, was != null && was.Wet ? was.Soaked : at));
            }
        }
    }

    /// <summary>What is seen of the ground of a map.</summary>
    public static Rows<Planted> GroundOf(string map)
    {
        Table<string, Planted>? there = s_ground.Get(map);
        return there == null ? new Rows<Planted>() : there.Values();
    }

    /// <summary>Where things are buried, for whoever is told: [[map, x, y]].</summary>
    public static void ShowBuried(Rows<Rows<object>>? list)
    {
        s_buried = new Rows<Buried>();
        if (!Js.IsArray(list))
        {
            return;
        }

        for (int i = 0; i < list.Count; i++)
        {
            Rows<object> entry = list[i];
            if (Js.IsArray(entry) && Bases.IsPlace(entry[1]) && Bases.IsPlace(entry[2]))
            {
                s_buried.Add(new Buried(Js.As<string>(entry[0]), Js.As<double>(entry[1]), Js.As<double>(entry[2])));
            }
        }
    }

    /// <summary>Something flies, until it lies still.</summary>
    public static void Fly(FlightSaid? said, double? now = null)
    {
        double at = now ?? Js.Now();
        Rows<Flight> still = new Rows<Flight>();
        for (int i = 0; i < s_flights.Count; i++)
        {
            Flight flight = s_flights[i];
            if (at < flight.Since + flight.Ms + Acts.BounceMs)
            {
                still.Add(flight);
            }
        }

        s_flights = still;
        if (said == null || !s_kinds.Has(said.Key) || !ArePlaces(said.From) || !ArePlaces(said.To) || !(said.Ms > 0 && said.Ms < 5000))
        {
            return;
        }

        s_flights.Add(new Flight(said.Map, said.Id, said.Key, said.From, said.To, at, said.Ms, HighOf(said.High, Ball)));
    }

    /// <summary>A default parameter of JavaScript: a null the server says is no missing one.</summary>
    [Template("({high} === undefined ? {otherwise} : {high})")] private static extern double HighOf(double? high, double otherwise);

    private static bool ArePlaces(Rows<double>? at) => Js.IsArray(at) && at.All(value => Bases.IsPlace(value));
}
