using System;

namespace Village;

/// <summary>
/// The player sent up to something, a step at a time (objects.js): a piece of
/// furniture, a heap, an animal that moves meanwhile. The way goes around what
/// blocks, and around the doors, which would take them elsewhere.
/// </summary>
public sealed class Walker
{
    /// <summary>A step is a quarter of a tile.</summary>
    private static readonly Rows<Step> s_steps = Rows.Of(new Step("down", 0, 0.25), new Step("left", -0.25, 0), new Step("right", 0.25, 0), new Step("up", 0, -0.25));

    private readonly Engine _engine;
    private readonly Rows<Map> _maps;
    private readonly Func<LivePlace> _where;
    private readonly Action _changed, _lost;
    /// <summary>Where one is walking to.</summary>
    private Errand? _errand;

    /// <summary>One step: which way, and where it leads. Of s_steps, how far.</summary>
    private sealed class Step
    {
        public readonly string Direction;
        public readonly double X, Y;
        public Step(string direction, double x, double y) { Direction = direction; X = x; Y = y; }
    }

    /// <summary>A place the search has reached, and where from.</summary>
    private sealed class Reached
    {
        public readonly double X, Y;
        public readonly Reached? From;
        public readonly string? Direction;
        public Reached(double x, double y, Reached? from, string? direction) { X = x; Y = y; From = from; Direction = direction; }
    }

    private sealed class Errand
    {
        public readonly string Map;
        public readonly Func<Box?> Find;
        public readonly double Reach;
        public readonly Action<Box> Then;
        public double Steps = 1600;
        /// <summary>The steps left, or null to look for them.</summary>
        public Rows<Step>? Way;
        public Errand(string map, Func<Box?> find, double reach, Action<Box> then) { Map = map; Find = find; Reach = reach; Then = then; }
    }

    /// <summary>`where`: where the player stands. `changed`: they go somewhere, or no longer. `lost`: there is no way there.</summary>
    public Walker(Engine engine, Rows<Map> maps, Func<LivePlace> where, Action changed, Action lost)
    {
        _engine = engine;
        _maps = maps;
        _where = where;
        _changed = changed;
        _lost = lost;
    }

    public bool IsGoing => _errand != null;

    public void Stop() => Head(null);

    /// <summary>The player made a step.</summary>
    public void Moved()
    {
        if (_errand != null)
        {
            Advance();
        }
    }

    /// <summary>Something on the map moved: the way is looked for again.</summary>
    public void LookAgain()
    {
        if (_errand != null)
        {
            _errand.Way = null;
        }
    }

    private static string KeyOf(double x, double y) => Js.Text(x) + "," + Js.Text(y);

    /// <summary>The tiles that take one elsewhere, a door or a mat: walked around.</summary>
    private static Group<string> Away(Map map)
    {
        Group<string> away = new Group<string>();
        Rows<Portal>? portals = map.Portals;
        for (int i = 0; portals != null && i < portals.Count; i++)
        {
            away.Add(KeyOf(portals[i].X, portals[i].Y));
        }

        Rows<Building>? buildings = map.Buildings;
        for (int i = 0; buildings != null && i < buildings.Count; i++)
        {
            Rows<Spot?> tiles = buildings[i].EntranceTiles ?? Rows.Of(buildings[i].EntranceTile);
            for (int n = 0; n < tiles.Count; n++)
            {
                Spot? tile = tiles[n];
                if (tile != null)
                {
                    away.Add(KeyOf(tile.X, tile.Y));
                }
            }
        }

        return away;
    }

    private static double Outside(double at, double from, double size) => Math.Max(Math.Max(from - at, at - (from + size - 1)), 0);

    /// <summary>The way to a place within reach of a piece, each step with where it leads: none when there already, null when there is no way.</summary>
    private Rows<Step>? WayTo(Box piece, double reach)
    {
        LivePlace here = _where();
        double x = here.X, y = here.Y;
        Group<string> away = Away(_maps.Find(item => item.Id == here.Map));
        // But for the one they stand on, which does nothing before they are off
        // it: whoever just came in is on the mat
        Spot own = Bases.TileAt(x, y);
        away.Drop(KeyOf(own.X, own.Y));
        Group<string> seen = new Group<string>();
        seen.Add(KeyOf(x, y));
        Rows<Reached> queue = Rows.Of(new Reached(x, y, null, null));
        Reached? best = null;
        double nearest = double.PositiveInfinity;
        for (int i = 0; i < queue.Count; i++)
        {
            Reached tile = queue[i];
            double distance = Outside(tile.X, piece.X, piece.Width) + Outside(tile.Y, piece.Y, piece.Height);
            // The nearest of all first, then the shortest way
            if (distance <= reach && distance < nearest)
            {
                best = tile;
                nearest = distance;
            }

            if (distance <= 1)
            {
                break;
            }

            for (int n = 0; n < s_steps.Count; n++)
            {
                Step step = s_steps[n];
                Reached next = new Reached(tile.X + step.X, tile.Y + step.Y, tile, step.Direction);
                string key = KeyOf(next.X, next.Y);
                if (seen.Has(key))
                {
                    continue;
                }

                seen.Add(key);
                Spot on = Bases.TileAt(next.X, next.Y);
                if (!away.Has(KeyOf(on.X, on.Y)) && _engine.Walkable(next.X, next.Y))
                {
                    queue.Add(next);
                }
            }
        }

        if (best == null)
        {
            return null;
        }

        Rows<Step> way = new Rows<Step>();
        for (Reached tile = best; tile.From != null; tile = tile.From)
        {
            way.Add(new Step(tile.Direction ?? "", tile.X, tile.Y));
        }

        return way.Reverse();
    }

    /// <summary>They go there, or nowhere any more with null.</summary>
    private void Head(Errand? there)
    {
        if (_errand == there)
        {
            return;
        }

        _errand = there;
        _changed();
    }

    /// <summary>One step nearer, or what one came for. The way is looked for once, and again when the furniture moved.</summary>
    private void Advance()
    {
        Errand? going = _errand;
        Box? piece = going != null && _where().Map == going.Map ? going.Find() : null;
        if (going == null || piece == null)
        {
            Head(null);
            return;
        }

        LivePlace at = _where();
        Rows<Step>? way = going.Way;
        // That step was made
        if (way != null && way.Count > 0 && way[0].X == at.X && way[0].Y == at.Y)
        {
            way.Cut(0, 1);
        }

        Step? next = way != null && way.Count > 0 ? way[0] : null;
        bool goesOn = next != null && Math.Abs(next.X - at.X) + Math.Abs(next.Y - at.Y) == 0.25 && _engine.Walkable(next.X, next.Y);
        if (!goesOn)
        {
            way = going.Way = WayTo(piece, going.Reach);
        }

        if (way != null && way.Count == 0)
        {
            Head(null);
            going.Then(piece);
            return;
        }

        if (way == null || going.Steps-- <= 0)
        {
            Head(null);
            _lost();
            return;
        }

        // Refused while a step is still being made: once it is, Moved() goes on
        _engine.Step(way[0].Direction);
    }

    /// <summary>Up to what find() gives, as long as it does: a piece, or anything with a place and a size in tiles.</summary>
    public void Walk(string map, Func<Box?> find, double reach, Action<Box> then)
    {
        Head(new Errand(map, find, reach, then));
        Advance();
    }
}
