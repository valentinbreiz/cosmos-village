using System;
using Transpose;

namespace Village;

/// <summary>Walking up to a piece, and what is said when one cannot sit.</summary>
public sealed partial class Objects
{
    /// <summary>A step is a quarter of a tile.</summary>
    private static readonly Rows<Step> s_steps = Rows.Of(new Step("down", 0, 0.25), new Step("left", -0.25, 0), new Step("right", 0.25, 0), new Step("up", 0, -0.25));

    /// <summary>Why one did not sit, by what the server said.</summary>
    private static readonly Table<string, string> s_notSat = Reasons();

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

    private static Table<string, string> Reasons()
    {
        Table<string, string> words = new Table<string, string>();
        words.Set("taken", "Somebody was faster: that seat is taken.");
        words.Set("far", "You cannot get to it from here.");
        words.Set("unknown", "That piece is no longer there.");
        words.Set("lost", "The village lost sight of you: take a step, then try again.");
        words.Set("slow down", "Too fast: wait a moment.");
        words.Set("unreachable", "No answer: try again in a moment.");
        return words;
    }

    [Template("{words}.get({name})")] private static extern string Said(Table<string, string> words, string? name);

    private static string NotSat(string? error) => Said(s_notSat, error) ?? Said(s_notSat, "unreachable");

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
        ObjectsPlace here = _options.Where();
        double x = here.X, y = here.Y;
        Group<string> away = Away(_options.Scene.Maps.Find(item => item.Id == here.Map));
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
        _options.Change?.Invoke();
    }

    /// <summary>One step nearer, or what one came for. The way is looked for once, and again when the furniture moved.</summary>
    private void Advance()
    {
        Errand? going = _errand;
        Box? piece = going != null && _options.Where().Map == going.Map ? going.Find() : null;
        if (going == null || piece == null)
        {
            Head(null);
            return;
        }

        ObjectsPlace at = _options.Where();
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
            Say(Said(s_notSat, "far"));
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

    private void Go(Piece piece, string map, double reach, Action<Piece> then)
    {
        Walk(map, () => _options.Piece(map, piece.Id), reach, there => then(Js.As<Piece>(there)));
    }
}
