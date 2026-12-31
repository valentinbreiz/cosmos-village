using System;

namespace Village;

/// <summary>
/// The worms (fauna-worm.js): the earth they come out of and go back into.
///
/// The pack has a worm that crawls and nothing of how it gets there. A little
/// heap of earth is laid over it where it goes in or out, and that is all: it
/// crawls from under it, or the heap closes over it.
/// </summary>
internal sealed class Worm : AnimalScript
{
    private const double Grid = 16;
    /// <summary>The earth is that of the shovel (acts.js).</summary>
    private const string Light = "#b98a5e", Earth = "#8f6040", Dark = "#5a3b30";
    /// <summary>How long the earth is seen where one goes in away from its hole, in seconds, and how long it takes to close.</summary>
    private const double SeenFor = 0.9, Closes = 0.3;
    /// <summary>How far from its hole the heap is still whole, and where the last of it is gone, in pixels.</summary>
    private const double WholeAt = 10, GoneAt = 22;

    /// <summary>The heap, wide enough for a worm: its rows from its top down, of which only the lowest may be there. `Y` is not used.</summary>
    private static readonly Rows<Rows<Dab>> s_heap = Rows.Of(
        Rows.Of(new Dab(-3.0, 0, 2, 1, Earth), new Dab(0, 0, 3, 1, Earth), new Dab(1, 0, 1, 1, Light)),
        Rows.Of(new Dab(-4.0, 0, 9, 1, Earth), new Dab(-3.0, 0, 1, 1, Light), new Dab(0, 0, 1, 1, Dark), new Dab(2, 0, 1, 1, Light)),
        Rows.Of(new Dab(-5.0, 0, 11, 1, Earth), new Dab(-4.0, 0, 2, 1, Dark), new Dab(-1.0, 0, 1, 1, Light), new Dab(1, 0, 2, 1, Dark), new Dab(-7.0, 0, 1, 1, Dark), new Dab(7, 0, 1, 1, Earth)));

    /// <summary>One that is picked up goes in one's bag, without the hearts of an animal that is petted.</summary>
    internal Worm() : base(true, 0)
    {
    }

    private static double Away(Rows<double> a, Rows<double> b) => Js.Hypot(b[0] - a[0], b[1] - a[1]);

    /// <summary>Where it is drawn, and in state.Heap the earth over it.</summary>
    public override void Place(AnimalSeen state, Animal one, double page)
    {
        double at = Animals.Clock();
        AnimalKind kind = Animals.KindOf(one);
        AnimalState now = Animals.StateAt(one, at), life = Animals.LifeAt(one, at);
        Rows<double> from = now.From, to = now.To;
        // The rain stopped while it was gone: it stays in the ground
        if (now.Doing == "back" && kind.Unseen.Has(life.Doing))
        {
            state.Pose = "";
            return;
        }

        // It looks where it went, at rest too
        AnimalState last = now.Doing == "back" ? now : life;
        bool left = last.To[0] < last.From[0];
        state.Way = left ? "left" : "right";
        state.Pose = "worm." + one.Look + ".crawl." + state.Way;
        // How far a picture is from the middle of its frame and from the bottom of it,
        // in pixels: the pack has no two alike, and a worm would jump as it turns round
        bool first = one.Look == "1";
        double across = first ? left ? 1 : 0 : left ? -2.0 : 1, low = first && !left ? 0 : 5;
        if (now.Doing == "flee")
        {
            // It does not run home: it goes in right there
            double since = now.Part * Away(from, to) / kind.Dash;
            if (since > SeenFor)
            {
                state.Pose = "";
                return;
            }

            state.X = from[0];
            state.Y = from[1];
            state.Heap = Rows.Of(-across, -low, Math.Ceiling(s_heap.Count * Math.Min(1, since / Closes)));
        }
        else
        {
            double away = Grid * Away(now.At, one.Home);
            bool hole = now.Doing == "back" || (now.Doing == "go" && (Away(from, one.Home) == 0 || Away(to, one.Home) == 0));
            if (hole && away < GoneAt)
            {
                state.Heap = Rows.Of((Grid * (one.Home[0] - state.X)) - across, (Grid * (one.Home[1] - state.Y)) - low,
                    Math.Ceiling(s_heap.Count * Math.Min(1, (GoneAt - away) / (GoneAt - WholeAt))));
            }
        }

        // It lies still where it stops: the pack only has it crawling
        if (now.Doing == "rest")
        {
            state.Frame = 0;
        }

        state.X += across / Grid;
        state.Y += low / Grid;
    }

    /// <summary>The heap, its lowest rows first when there are not all of them.</summary>
    public override void Over(AnimalPen pen, AnimalSeen state, Animal one, double now)
    {
        Rows<double>? heap = state.Heap;
        if (heap == null)
        {
            return;
        }

        double x = heap[0], y = heap[1], rows = heap[2];
        for (int n = 0; n < rows; n++)
        {
            Rows<Dab> row = s_heap[Js.Int(s_heap.Count - rows + n)];
            for (int i = 0; i < row.Count; i++)
            {
                pen.Dot(x + row[i].X, y + n - rows, row[i].W, 1, row[i].Colour);
            }
        }
    }
}
