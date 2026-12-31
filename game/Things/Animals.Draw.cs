using System;

namespace Village;

/// <summary>How the animals are seen: what each looks like at a moment, and its drawing.</summary>
public static partial class Animals
{
    /// <summary>Where the foot of an animal is, in its tile, and the depth it is drawn at: as what lies about (items.js).</summary>
    private const double Foot = 0.85, Depth = 0.92;
    private const double HeartsMs = 1500;
    /// <summary>Over all that stands: half of what a number holds whole.</summary>
    private const double Above = 9007199254740991.0 / 2;

    private static Picture? s_picture;
    /// <summary>Animal -> [left, top, width, height] on the canvas, as last drawn.</summary>
    private static readonly Table<string, Rows<double>> s_drawnAt = new Table<string, Rows<double>>();
    /// <summary>Animal -> what was last done with it.</summary>
    private static readonly Table<string, Done> s_deeds = new Table<string, Done>();

    private static readonly Rows<double> s_heartsAt = Rows.Of(-6.0, 3.0, -2.0);
    private static readonly string s_heart = "#e2453c", s_shine = "#ff9a80";

    private sealed class Done
    {
        public readonly Tended Deed;
        public readonly double Since;
        public Done(Tended deed, double since) { Deed = deed; Since = since; }
    }

    /// <summary>The picture they are cut from, once it is there: the atlas.</summary>
    public static void ShowAnimals(Picture? image)
    {
        s_picture = image;
    }

    /// <summary>Somebody did something with one: it is seen.</summary>
    public static void TendedAnimal(Tended deed, double? now = null)
    {
        double at = now ?? Js.Now();
        if (s_every.Has(deed.Animal))
        {
            s_deeds.Set(deed.Animal, new Done(Js.Copy(deed), at));
        }
    }

    internal static bool IsGoing(string doing) => doing == "go" || doing == "flee" || doing == "come" || doing == "back";

    /// <summary>The way it goes or looks, of those its pictures have.</summary>
    private static string WayOf(Animal one, AnimalKind kind, AnimalState state)
    {
        Rows<string>? ways = kind.Ways;
        if (ways == null || ways.Count == 0)
        {
            return "";
        }

        double across = state.To[0] - state.From[0], down = state.To[1] - state.From[1];
        if (IsGoing(state.Doing) && (across != 0 || down != 0))
        {
            string side = across < 0 ? "left" : "right", along = down < 0 ? "up" : "down";
            bool level = Math.Abs(across) >= Math.Abs(down);
            string first = level ? side : along, second = level ? along : side;
            return ways.Has(first) ? first : ways.Has(second) ? second : ways[0];
        }

        return ways[Js.Int(Math.Floor(Sky.Chance(state.N, one.Seed + 2) * ways.Count))];
    }

    /// <summary>An animal as it is drawn at this moment, or null when it is not seen.</summary>
    public static AnimalSeen? Look(Animal one, double? when = null, double? page = null)
    {
        double at = when ?? Clock(), now = page ?? Js.Now();
        AnimalKind kind = KindOf(one);
        AnimalState state = StateAt(one, at);
        string doing = state.Doing;
        if (kind.Unseen.Has(doing))
        {
            return null;
        }

        double high = state.At[2];
        bool goes = IsGoing(doing);
        if (goes)
        {
            double far = Far(state.From, state.To);
            if (kind.Lift != 0)
            {
                high += Math.Min(kind.Lift, far / 2) * Math.Sin(Math.PI * state.Part);
            }
            else if (kind.Hop != 0)
            {
                high += 0.35 * kind.Hop * Math.Abs(Math.Sin(Math.PI * state.Part * Math.Max(1, Js.Round(far / kind.Hop))));
            }
        }

        string way = WayOf(one, kind, state);
        string named = Js.Field<string>(kind.Poses, doing) ?? (goes ? Js.Field<string>(kind.Poses, "go") : null) ?? Raw.Sure(Js.Field<string>(kind.Poses, "rest"));
        AnimalSeen seen = new AnimalSeen(state.At[0], state.At[1], high, doing, state.Part, way, Raw.Put(Raw.Put(named, "{look}", one.Look), "{way}", way));
        AnimalScript? script = s_scripts.Get(one.Kind);
        if (script != null)
        {
            script.Place(seen, one, now);
        }

        return seen.Pose != "" ? seen : null;
    }

    private static AnimalPose? PoseOf(AnimalSeen seen) => Js.Field<AnimalPose>(s_poses, seen.Pose);

    /// <summary>How high on the map the top of its picture is, in tiles: what it says is read over that.</summary>
    public static double TopOf(AnimalSeen seen)
    {
        AnimalPose pose = Raw.Sure(PoseOf(seen));
        return seen.Y + Foot - seen.High - ((pose.Size[1] - pose.Box[1]) / s_grid);
    }

    /// <summary>Those one sees on a map.</summary>
    public static Rows<AnimalSight> AnimalsOf(string map, double? when = null, double? page = null)
    {
        double at = when ?? Clock(), now = page ?? Js.Now();
        Rows<AnimalSight> sights = new Rows<AnimalSight>();
        Rows<Animal>? there = s_byMap.Get(map);
        for (int i = 0; there != null && i < there.Count; i++)
        {
            AnimalSeen? seen = Look(there[i], at, now);
            if (seen != null)
            {
                sights.Add(new AnimalSight(there[i], seen));
            }
        }

        return sights;
    }

    /// <summary>Where one was last drawn on the canvas, [left, top, width, height] in pixels, or null: for a test to read.</summary>
    public static Rows<double>? BoxOf(string id) => s_drawnAt.Get(id);

    /// <summary>The one drawn at that point of the map, in tiles, the nearest of two, or null. A small one is easier to touch than it is large.</summary>
    public static Animal? AnimalAt(string map, double x, double y)
    {
        double nearest = double.PositiveInfinity;
        Animal? best = null;
        Rows<AnimalSight> sights = AnimalsOf(map);
        for (int i = 0; i < sights.Count; i++)
        {
            AnimalSeen seen = sights[i].Seen;
            AnimalPose? pose = PoseOf(seen);
            if (pose == null)
            {
                continue;
            }

            double left = pose.Box[0], top = pose.Box[1], right = pose.Box[2], bottom = pose.Box[3], wide = pose.Size[0], high = pose.Size[1];
            double middle = seen.X + 0.5 + ((((left + right) / 2) - (wide / 2)) / s_grid), foot = seen.Y + Foot - seen.High - ((high - bottom) / s_grid);
            double across = Math.Max(0.35, (right - left) / s_grid / 2), tall = Math.Max(0.6, (bottom - top) / s_grid);
            if (Math.Abs(x - middle) > across || y > foot + 0.15 || y < foot - tall - 0.1)
            {
                continue;
            }

            double away = Js.Hypot(x - middle, y - foot + (tall / 2));
            if (away < nearest)
            {
                nearest = away;
                best = sights[i].One;
            }
        }

        return best;
    }

    /// <summary>Three hearts that go up, one after another.</summary>
    private static void Hearts(AnimalPen pen, double tall, double since)
    {
        for (int n = 0; n < 3; n++)
        {
            double t = since - (n * 220.0);
            if (t < 0 || t > 900)
            {
                continue;
            }

            double x = s_heartsAt[n], y = Js.Round(-tall - 4 - (t / 90)), alpha = t > 600 ? (900 - t) / 300 : 1;
            pen.Dot(x, y, 2, 1, s_heart, alpha);
            pen.Dot(x + 3, y, 2, 1, s_heart, alpha);
            pen.Dot(x, y + 1, 5, 1, s_heart, alpha);
            pen.Dot(x + 1, y + 2, 3, 1, s_heart, alpha);
            pen.Dot(x + 2, y + 3, 1, 1, s_heart, alpha);
            pen.Dot(x, y, 1, 1, s_shine, alpha);
        }
    }

    /// <summary>
    /// The engine, at each drawing of what stands on a map: the animals there
    /// are added to it, each in its order, and over all that stands while it
    /// flies.
    /// </summary>
    public static void LayAnimals(Rows<Drawable> drawables, Canvas ctx, string map, double px, double cameraX, double cameraY, double width, double height)
    {
        double now = Js.Now(), pixel = px / s_grid;
        s_drawnAt.Clear();
        Rows<AnimalSight> sights = AnimalsOf(map, Clock(), now);
        for (int i = 0; i < sights.Count; i++)
        {
            Animal one = sights[i].One;
            AnimalSeen seen = sights[i].Seen;
            AnimalPose? pose = PoseOf(seen);
            if (pose == null)
            {
                continue;
            }

            double middle = ((seen.X + 0.5) * px) - cameraX, ground = ((seen.Y + Foot) * px) - cameraY, foot = ground - (seen.High * px);
            if (middle < -3.0 * px || middle > width + (3 * px) || ground < -px || foot - (3 * px) > height)
            {
                continue;
            }

            double wide = pose.Size[0], high = pose.Size[1];
            bool flies = seen.High > 0.05;
            double x0 = pose.Box[0], y0 = pose.Box[1], x1 = pose.Box[2], y1 = pose.Box[3];
            s_drawnAt.Set(one.Id, Rows.Of(middle + ((x0 - (wide / 2)) * pixel), foot + ((y0 - high) * pixel), (x1 - x0) * pixel, (y1 - y0) * pixel));
            drawables.Add(new Drawable(flies && KindOf(one).On == "air" ? Above + seen.Y : seen.Y + Depth, () => DrawOne(ctx, one, seen, pose, px, middle, ground, foot, now)));
        }
    }

    private static void DrawOne(Canvas ctx, Animal one, AnimalSeen seen, AnimalPose pose, double px, double middle, double ground, double foot, double now)
    {
        double grid = s_grid, pixel = px / grid, wide = pose.Size[0], high = pose.Size[1];
        AnimalScript? script = s_scripts.Get(one.Kind);
        ctx.Save();
        ctx.GlobalAlpha = seen.Alpha;
        AnimalPen pen = new AnimalPen(ctx, middle, foot, pixel, seen.Alpha);
        // Its shadow stays on the ground
        if (seen.High > 0.05 && IsGoing(seen.Doing))
        {
            ctx.BeginPath();
            ctx.Ellipse(middle, ground, px * 0.22, px * 0.07, 0, 0, Math.PI * 2);
            ctx.FillStyle = "rgba(0, 0, 0, 0.2)";
            ctx.Fill();
        }

        if (script != null)
        {
            script.Under(pen, seen, one, now);
        }

        double frame = seen.Frame ?? Math.Floor((now + (one.Seed % 5000)) / pose.Ms) % pose.Count;
        if (pose.Strokes != null)
        {
            Rows<Dab> strokes = pose.Strokes[Js.Int(frame)];
            for (int i = 0; i < strokes.Count; i++)
            {
                Dab run = strokes[i];
                pen.Dot(run.X - (wide / 2), run.Y - high, run.W, 1, run.Colour);
            }
        }
        else if (s_picture != null && pose.At != null)
        {
            ctx.ImageSmoothingEnabled = false;
            ctx.DrawImage(s_picture, (pose.At[0] + (frame * ((wide / grid) + 1))) * grid, pose.At[1] * grid, wide, high,
                Js.Round(middle - (wide * pixel / 2)), Js.Round(foot - (high * pixel)), wide * pixel, high * pixel);
        }
        else
        {
            ctx.BeginPath();
            ctx.Arc(middle, foot - (px * 0.2), px * 0.18, 0, Math.PI * 2);
            ctx.FillStyle = "#7a6a8c";
            ctx.Fill();
        }

        if (script != null)
        {
            script.Over(pen, seen, one, now);
        }

        Done? done = s_deeds.Get(one.Id);
        double since = done != null ? now - done.Since : double.PositiveInfinity;
        AnimalScript? own = script != null && script.Tends ? script : null;
        if (done != null && since >= 0 && since < (own != null ? own.Lasts : HeartsMs))
        {
            if (own != null)
            {
                own.Tend(pen, seen, one, done.Deed, since);
            }
            else
            {
                Hearts(pen, high - pose.Box[1], since);
            }
        }

        ctx.Restore();
    }
}
