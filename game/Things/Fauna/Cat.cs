using System;

namespace Village;

/// <summary>
/// What the pictures of the cat do not say (fauna-cat.js): which way it looks
/// and how fast its legs go, when it sits, that it purrs, and what is left of
/// the fish.
/// </summary>
internal sealed class Cat : AnimalScript
{
    /// <summary>
    /// How far it goes on one picture of its walk, in tiles, whether it strolls or runs: at a stroll each lasts a tenth
    /// of a second, as LimeZu shows them. And how many there are.
    /// </summary>
    private const double Step = 5.0 / 32, Steps = 6;
    /// <summary>It walks everywhere. Further than that at once it was not looked at meanwhile, or found no way: it comes into sight.</summary>
    private const double Jump = 1.5, Comes = 400;
    /// <summary>How long it stands before it sits down: whoever it follows may walk on.</summary>
    private const double Sits = 350;
    /// <summary>It is long when it eats: it steps back that much, in tiles, or its head would be under who fed it. And how long that takes.</summary>
    private const double Back = 0.5, StepsBack = 250;
    /// <summary>Bones, and the outline of its picture.</summary>
    private const string Pale = "#f6f1e4", Dark = "#3a3a50";
    /// <summary>One breath, and what comes of it: a small z, then a larger one.</summary>
    private const double Breath = 4800;

    // Letters of a few pixels
    private static readonly Rows<Dab> s_small = Rows.Of(new Dab(0, 0, 4, 1, Dark), new Dab(2, 1, 1, 1, Dark), new Dab(1, 2, 1, 1, Dark), new Dab(0, 3, 4, 1, Dark));
    private static readonly Rows<Dab> s_large = Rows.Of(new Dab(0, 0, 5, 1, Dark), new Dab(3, 1, 1, 1, Dark), new Dab(2, 2, 1, 1, Dark), new Dab(1, 3, 1, 1, Dark), new Dab(0, 4, 5, 1, Dark));
    private static readonly Rows<Dab> s_bones = Rows.Of(new Dab(0, 1, 8, 1, Pale), new Dab(0, 0, 1, 1, Pale), new Dab(0, 2, 1, 1, Pale), new Dab(2, 0, 1, 3, Pale),
        new Dab(4, 0, 1, 3, Pale), new Dab(6, 0, 2, 3, Pale), new Dab(8, 1, 1, 1, Pale), new Dab(6, 0, 1, 1, Dark));

    private readonly Table<string, Known> _known = new Table<string, Known>();

    /// <summary>A cat as it was last seen.</summary>
    private sealed class Known
    {
        /// <summary>Where and when, and since when it is in sight.</summary>
        public double X, Y, At;
        public readonly double Since;
        /// <summary>How far it walked, when it last did, and how far back it stepped.</summary>
        public double Trod, Moved, Back;
        /// <summary>Which way it went.</summary>
        public string Way = "down";
        public Known(double since) { Since = since; }
    }

    /// <summary>As long as it stays over its meal (live.py).</summary>
    internal Cat() : base(true, 4000)
    {
    }

    public override void Place(AnimalSeen state, Animal one, double now)
    {
        double x = state.X, y = state.Y;
        string doing = state.Doing;
        Known? was = _known.Get(one.Id);
        double before = was != null ? was.At : now, far = was != null ? Js.Hypot(x - was.X, y - was.Y) : double.PositiveInfinity;
        Known it;
        if (was == null || far > Jump)
        {
            it = new Known(now);
            _known.Set(one.Id, it);
        }
        else
        {
            it = was;
            it.Trod += far;
        }

        it.X = x;
        it.Y = y;
        it.At = now;
        state.Alpha = Math.Min(1, (now - it.Since) / Comes);
        if (Goes(doing))
        {
            it.Way = state.Way;
            it.Moved = now;
            state.Frame = Math.Floor(it.Trod / Step) % Steps;
        }
        else
        {
            state.Way = it.Way;
        }

        // It goes on looking where it went: at who called it. It sits, and eats, seen from the side alone: before or behind, it stands
        string side = it.Way == "left" ? "left" : "right";
        if (doing == "rest" || (doing == "called" && it.Way == side && now - it.Moved >= Sits))
        {
            state.Pose = "cat.sit." + side;
        }
        else if (doing == "called" && it.Way == side)
        {
            state.Pose = "cat.walk." + side;
            state.Frame = 0;
        }
        else if (doing == "called")
        {
            state.Pose = "cat.idle." + it.Way;
        }

        if (doing == "fed")
        {
            state.Pose = "cat.eat." + side;
        }

        double back = doing != "fed" ? 0 : it.Way == "left" ? Back : -Back, most = Math.Max(0, now - before) / StepsBack * Back;
        it.Back += Math.Max(-most, Math.Min(most, back - it.Back));
        state.X += it.Back;
    }

    /// <summary>The shadow under it. Its foot is three pixels over the last row of its pictures (animals.py, cat).</summary>
    public override void Under(AnimalPen pen, AnimalSeen state, Animal one, double now)
    {
        if (Js.Holds(state.Pose, "up") || Js.Holds(state.Pose, "down"))
        {
            pen.Dot(-6.0, -3.0, 10, 2, Dark, 0.25);
        }
        else
        {
            pen.Dot(-9.0, -4.0, 18, 2, Dark, 0.25);
        }
    }

    public override void Over(AnimalPen pen, AnimalSeen state, Animal one, double now)
    {
        if (state.Doing != "sleep")
        {
            return;
        }

        double t = (now + (one.Seed % Breath)) % Breath;
        Letter(pen, s_small, t, 12, -16.0);
        Letter(pen, s_large, t - 1100, 17, -23.0);
    }

    /// <summary>A z that goes up, that old.</summary>
    private static void Letter(AnimalPen pen, Rows<Dab> shape, double age, double x, double y)
    {
        if (age < 0 || age > 2600)
        {
            return;
        }

        double up = Math.Floor(age / 900), alpha = age > 2100 ? 0.45 : 0.9;
        for (int i = 0; i < shape.Count; i++)
        {
            Dab dab = shape[i];
            pen.Dot(x + dab.X, y + dab.Y - up, dab.W, dab.H, dab.Colour, alpha);
        }
    }

    /// <summary>The bones, before its paws on the side of its mouth: further they would be under who fed it.</summary>
    private static void Bones(AnimalPen pen, AnimalSeen state)
    {
        double left = state.Pose == "cat.eat.right" ? 1 : state.Pose == "cat.eat.left" ? -10.0 : -5.0;
        pen.Dot(left, 1, 9, 1, Dark, 0.3);
        for (int i = 0; i < s_bones.Count; i++)
        {
            Dab bone = s_bones[i];
            pen.Dot(left + bone.X, bone.Y - 2, bone.W, bone.H, bone.Colour);
        }
    }

    /// <summary>Its purr, by its head: what it says is over it already, and hides what is there.</summary>
    private static void Purr(AnimalPen pen, double since, AnimalSeen state)
    {
        if (since > 2700)
        {
            return;
        }

        double t = since % 900, high = state.Pose == "cat.sleep" ? 13 : 19;
        bool left = Js.Holds(state.Pose, "left");
        if (t < 750)
        {
            Wave(pen, left, 12, -high, 3, 0.9);
        }

        if (t > 250 && t < 750)
        {
            Wave(pen, left, 15, -high - 1, 5, 0.6);
        }
    }

    private static void Wave(AnimalPen pen, bool left, double x, double y, double tall, double alpha)
    {
        double near = left ? -x - 1 : x, far = left ? -x - 2 : x + 1;
        pen.Dot(near, y, 1, 1, Dark, alpha);
        pen.Dot(far, y + 1, 1, tall, Dark, alpha);
        pen.Dot(near, y + tall + 1, 1, 1, Dark, alpha);
    }

    public override void Tend(AnimalPen pen, AnimalSeen state, Animal one, Tended deed, double since)
    {
        if (deed.Do == "feed")
        {
            Bones(pen, state);
        }
        else
        {
            Purr(pen, since, state);
        }
    }
}
