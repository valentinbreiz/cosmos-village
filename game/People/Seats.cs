using System;

namespace Village;

/// <summary>A place on a seat: where a member is drawn, the row the seat is drawn at, whether it hides them.</summary>
public sealed class SeatPlace
{
    public string Map = "";
    public double X, Y, Front;
    public bool Behind;
}

/// <summary>Who sits, and where (seats.js). Whoever sits keeps the tile they came from: they are only drawn on the seat.</summary>
public static class Seats
{
    /// <summary>How long it takes to sit down, or to get up (ms).</summary>
    private const double GlideMs = 160;
    /// <summary>Drawn right before the seat, or right after it.</summary>
    private const double Apart = 0.005;

    private static readonly Table<string, Held> s_held = new Table<string, Held>();

    private sealed class Held
    {
        public readonly SeatPlace Place;
        /// <summary>Sitting, or getting up.</summary>
        public bool On = true;
        public double Since;
        public Held(SeatPlace place, double since) { Place = place; Since = since; }
    }

    /// <summary>Where somebody is on the way to their seat or from it. `Down`: how far, from 0 to 1.</summary>
    private sealed class Seated
    {
        public readonly SeatPlace Place;
        public readonly double Down, X, Y;
        public Seated(SeatPlace place, double down, double x, double y) { Place = place; Down = down; X = x; Y = y; }
    }

    /// <summary>Where a member on that place of a piece is drawn, or null for no seat, or a place it has not.</summary>
    public static SeatPlace? PlaceOn(string map, Piece? piece, Furnishing? kind, double place)
    {
        SeatPlan? seat = kind?.Seat;
        if (piece == null || seat == null || !Js.IsInteger(place) || place < 0 || place >= seat.Places.Count)
        {
            return null;
        }

        SeatPlace there = new SeatPlace();
        there.Map = map;
        there.X = piece.X + seat.Places[Js.Int(place)];
        there.Y = piece.Y + piece.Height - 1 - seat.Lift;
        there.Front = Bases.DepthOf(piece);
        there.Behind = seat.Behind;
        return there;
    }

    /// <summary>That member sits there, or gets up with null.</summary>
    public static void Seat(string userId, SeatPlace? place)
    {
        Held? was = s_held.Get(userId);
        if (place != null)
        {
            if (was == null || !was.On || !IsSame(was.Place, place))
            {
                s_held.Set(userId, new Held(place, Js.Now()));
            }
        }
        else if (was != null && was.On)
        {
            was.On = false;
            was.Since = Js.Now();
        }
    }

    private static bool IsSame(SeatPlace a, SeatPlace b) => a.Map == b.Map && a.X == b.X && a.Y == b.Y;

    /// <summary>Forgets everyone but those: they left the map.</summary>
    public static void Only(Rows<string> userIds)
    {
        Rows<string> ids = s_held.Keys();
        for (int i = 0; i < ids.Count; i++)
        {
            if (!userIds.Has(ids[i]))
            {
                s_held.Drop(ids[i]);
            }
        }
    }

    /// <summary>Whether that member sits.</summary>
    public static bool Sits(string userId)
    {
        Held? one = s_held.Get(userId);
        return one != null && one.On;
    }

    private static Seated? Now(string userId, string? mapId, double x, double y)
    {
        Held? entry = s_held.Get(userId);
        if (entry == null || entry.Place.Map != mapId)
        {
            return null;
        }

        double part = Math.Min(1, Math.Max(0, (Js.Now() - entry.Since) / GlideMs));
        if (!entry.On && part == 1)
        {
            s_held.Drop(userId);
            return null;
        }

        double down = entry.On ? part : 1 - part;
        SeatPlace place = entry.Place;
        return new Seated(place, down, x + ((place.X - x) * down), y + ((place.Y - y) * down));
    }

    /// <summary>Where a member who stands at x, y is drawn: there, or on their seat.</summary>
    public static Spot SeatedAt(string userId, string mapId, double x, double y)
    {
        Seated? at = Now(userId, mapId, x, y);
        return at == null ? new Spot { X = x, Y = y } : new Spot { X = at.X, Y = at.Y };
    }

    /// <summary>
    /// Adds a member who sits to what the engine is about to draw, in its
    /// order. False for one who does not. `leaving` is for the player, whose
    /// step takes them off the seat as it starts.
    /// </summary>
    public static bool DrawSeated(Rows<Drawable> drawables, string userId, string mapId, double x, double y, bool leaving, Action<double, double> body, Action<double, double> name)
    {
        if (leaving)
        {
            Seat(userId, null);
        }

        Seated? at = Now(userId, mapId, x, y);
        if (at == null)
        {
            return false;
        }

        bool behind = at.Place.Behind, there = at.Down >= 0.5;
        double front = at.Place.Front;
        drawables.Add(new Drawable(there ? front + (behind ? -Apart : Apart) : at.Y + 1, () => body(at.X, at.Y)));
        // The back of the seat would cover their name
        if (there && behind)
        {
            drawables.Add(new Drawable(front + Apart, () => name(at.X, at.Y)));
        }

        return true;
    }
}
