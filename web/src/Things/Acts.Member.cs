using System;

namespace Village;

/// <summary>
/// How a member holds what they hold, while they do something: where their hand
/// is, or both, from their middle, what is in it, null for nothing, by how much
/// that is turned and about what, and how much of it is eaten.
/// </summary>
internal sealed class Pose
{
    public readonly double HandX, HandY, Turn, Eaten;
    public readonly string? Key;
    public readonly Spot? About;
    public bool Both, Book;
    public double OtherX, OtherY;
    public Acts.RodPose? Rod;

    public Pose(double handX, double handY, string? key, double turn = 0, double eaten = 0, Spot? about = null)
    {
        HandX = handX; HandY = handY; Key = key; Turn = turn; Eaten = eaten; About = about;
    }
}

// With a member: their hand, what it holds, and what happens around them
public static partial class Acts
{
    // What falls of each food
    private static readonly Table<string, Rows<string>> s_crumbs = Crumbs();
    private static readonly Rows<string> s_shrinks = Rows.Of("#ff9a80", "#ffffff", "#e2453c");
    private static readonly Spot s_brim = Spot.Of(8, 5);

    private static Table<string, Rows<string>> Crumbs()
    {
        Table<string, Rows<string>> crumbs = new Table<string, Rows<string>>();
        crumbs.Set("apple", Rows.Of("#f6e3b4", "#e2453c"));
        crumbs.Set("orange", Rows.Of("#ffb347", "#f08a24"));
        crumbs.Set("bread", Rows.Of("#f0c070", "#b97a3a"));
        crumbs.Set("donut", Rows.Of("#f490b8", "#e0a860"));
        crumbs.Set("mushroom", Rows.Of("#f3e6cf", "#a8683c"));
        crumbs.Set("mushrooms.red", Rows.Of("#e2453c", "#ffffff"));
        crumbs.Set("fish.grilled", Rows.Of("#e09a52", "#7d4326"));
        return crumbs;
    }

    /// <summary>How they hold what they hold, or null for as ever. `on` is what they have in their hand, `hand` where that is.</summary>
    private static Pose? PoseOf(Busy one, double now, string? on, Rows<double> hand)
    {
        double t = now - one.Since;
        switch (one.Do)
        {
            case "eat":
            case "shrink":
                return t < EatMs ? Eating(one, t, hand) : null;
            case "dig":
                return t < 3 * StrokeMs ? Digging(one, t) : null;
            case "plant":
                return t < PlantedMs ? Planting(one, ActPen.Part(t, 0, 200), hand) : null;
            case "water":
                return Watering(one, t, hand);
            case "fill":
                return Filling(one, t, hand);
            case "throw":
                return Throwing(one, t, on, hand);
            case "fish":
            {
                RodPose rod = RodOf(one, now);
                Pose pose = new Pose(rod.HandX, rod.HandY, null);
                pose.Rod = rod;
                return pose;
            }

            case "grill":
                return !one.Over ? Pointing(FireOf(one), 4, 7, t) : null;
            case "read":
            {
                Pose pose = new Pose(-7.0, 4, null);
                pose.Both = true;
                pose.OtherX = 7;
                pose.OtherY = 4;
                pose.Book = true;
                return pose;
            }

            case "open":
                return t < 850 ? Pointing(DoorOf(one), 4, 8, t) : null;
            default:
                return null;
        }
    }

    /// <summary>The hand goes towards a place, from so far of their middle to so far.</summary>
    private static Pose Pointing(Spot at, double from, double to, double t)
    {
        Spot hand = ReachTo(at, ActPen.Mix(from, to, Math.Sin(ActPen.Part(t, 0, 200) * Math.PI / 2)));
        return new Pose(hand.X, hand.Y, null);
    }

    /// <summary>Up to the mouth, three bites, or three sips.</summary>
    private static Pose Eating(Busy one, double t, Rows<double> hand)
    {
        double up = ActPen.Part(t, 0, 160), bites = Math.Min(3, Math.Floor(t / 280)), chew = Math.Sin(t / 280 * Math.PI * 2);
        bool drinks = !s_crumbs.Has(one.Key);
        return new Pose(
            ActPen.Mix(hand[0], 5, up),
            ActPen.Mix(hand[1], 4, up) + (up < 1 ? 0 : chew * 0.7),
            bites > 2 && !drinks ? null : one.Key,
            drinks ? -35.0 * up * (0.6 + (0.4 * Math.Max(0, chew))) : 0,
            drinks ? 0 : 0.28 + (bites * 0.17) - (bites != 0 ? 0 : 0.28));
    }

    private static Pose Digging(Busy one, double t)
    {
        Rows<double>? to = one.To[0];
        Way way = to != null ? WayTo(one, to[0], to[1]) : WayTo(one, one.X, one.Y + 1);
        double ux = way.Far != 0 ? way.Dx : 0.5, uy = way.Far != 0 ? way.Dy : 0.87, p = t % StrokeMs / StrokeMs;
        // Down fast, then up with the earth
        double deep = p < 0.4 ? p / 0.4 : 1 - ((p - 0.4) / 0.6);
        double side = ux < -0.3 ? -1.0 : 1.0, startX = (ux * 4) + (side * (Math.Abs(ux) < 0.5 ? 5 : 1)), startY = (uy * 3) - 2;
        return new Pose(startX + (ux * 5 * deep), startY + (uy * 5 * deep), "shovel", (Math.Atan2(uy, ux) * 180 / Math.PI) + 48 + (side * (1 - deep) * -42.0));
    }

    /// <summary>The hand goes down to where it is planted.</summary>
    private static Pose Planting(Busy one, double p, Rows<double> hand)
    {
        Rows<double>? to = one.To[0];
        Way way = to != null ? WayTo(one, to[0], to[1]) : WayTo(one, one.X, one.Y + 1);
        return new Pose(ActPen.Mix(hand[0], way.Dx * 9, p), ActPen.Mix(hand[1], (way.Dy * 9) + 2, p), null);
    }

    /// <summary>Whether they pour to the left: the flowers they water are there.</summary>
    private static bool PoursLeft(Busy one)
    {
        Spot? middle = MiddleOf(one.To);
        Way way = middle != null ? WayTo(one, middle.X, middle.Y) : WayTo(one, one.X + 1, one.Y);
        return way.Dx < -0.05;
    }

    private static Pose Watering(Busy one, double t, Rows<double> hand)
    {
        double side = PoursLeft(one) ? -1.0 : 1.0;
        double over = ActPen.Part(t, 60, 260) - ActPen.Part(t, WaterMs - 200, WaterMs);
        return new Pose(ActPen.Mix(hand[0], side * 6, over), ActPen.Mix(hand[1], -8.0, over), t < WaterMs - 330 ? "bucket.full" : "bucket", side * 118 * over, 0, s_brim);
    }

    private static Pose Filling(Busy one, double t, Rows<double> hand)
    {
        double dx = 0, dy = -1.0;
        if (one.Piece != null)
        {
            Way way = WayTo(one, one.Piece.X + (one.Piece.Width / 2) - 0.5, one.Piece.Y + 0.4);
            dx = way.Dx;
            dy = way.Dy;
        }

        double reached = Math.Sin(ActPen.Part(t, 0, FillMs) * Math.PI);
        return new Pose(ActPen.Mix(hand[0], (dx * 14) + 2, reached), ActPen.Mix(hand[1], dy * 16, reached), t < FillMs * 0.5 ? "bucket" : "bucket.full", dx * 40 * reached);
    }

    private static Pose Throwing(Busy one, double t, string? on, Rows<double> hand)
    {
        Rows<double>? to = one.To[0];
        Way way = to != null ? WayTo(one, to[0], to[1]) : WayTo(one, one.X, one.Y);
        double dx = way.Dx, dy = way.Dy;
        if (way.Far == 0)
        {
            // Against a wall it lands at their feet: they throw it the way they look
            Spot ahead = WayOf(one.F);
            dx = ahead.X;
            dy = ahead.Y;
        }

        double p = t / ThrowMs, reached = p < 0.3 ? -p : 1.2 * Math.Sin(ActPen.Part(p, 0.3, 1) * Math.PI);
        return new Pose(hand[0] + (dx * 6 * reached), hand[1] + (dy * 6 * reached), on);
    }

    private static Spot? MiddleOf(Rows<Rows<double>> places)
    {
        if (places.Count == 0)
        {
            return null;
        }

        double x = 0, y = 0;
        for (int i = 0; i < places.Count; i++)
        {
            x += places[i][0];
            y += places[i][1];
        }

        return Spot.Of(x / places.Count, y / places.Count);
    }

    /// <summary>An open book, whose pages turn.</summary>
    private static void DrawBook(ActPen pen, double t)
    {
        const double y = 1;
        pen.Dot(-7.0, y - 1, 15, 8, Dark);
        pen.Dot(-6.0, y, 13, 6, "#a3523c");
        pen.Dot(-6.0, y, 6, 5, "#fdf6e4");
        pen.Dot(1, y, 6, 5, "#fdf6e4");
        pen.Dot(0, y, 1, 6, "#d8c9a8");
        for (double row = 1; row <= 3; row += 2)
        {
            pen.Dot(-5.0, y + row, 4, 1, "#b9ab90");
            pen.Dot(2, y + row, 4, 1, "#b9ab90");
        }

        // One page goes over from the right to the left
        double p = t % 900 / 420;
        if (p >= 1)
        {
            return;
        }

        double wide = Js.Round(Math.Cos(p * Math.PI) * 6), lift = Js.Round(Math.Sin(p * Math.PI) * 3), high = lift > 1 ? 6 : 5;
        if (wide > 0)
        {
            pen.Dot(1, y - lift, wide, high, "#ffffff");
        }
        else
        {
            pen.Dot(wide, y - lift, Math.Max(1, -wide), high, "#ece0c4");
        }
    }

    /// <summary>The lights around whoever got better at something: `t` since it is said.</summary>
    public static void DrawRise(Canvas ctx, double pixel, double centerX, double centerY, double t)
    {
        ActPen pen = new ActPen(ctx, centerX, centerY, pixel);
        pen.Sparkle(0, 0, t, 900, 11, 10, 7);
        pen.Sparkle(0, 0, t - 500, 900, 14, 8, 19);
    }

    /// <summary>
    /// The engine, after it drew a member and what they wear: what is in their
    /// hand and what happens around them, from their middle. False when they do
    /// nothing: they are then drawn as ever. `hand`: where one holds a thing,
    /// `ring`: the colour of theirs.
    /// </summary>
    public static bool DrawOnMember(Canvas ctx, string id, double pixel, double centerX, double centerY, string? on, Rows<double> hand, string ring, double? now = null)
    {
        double moment = now ?? Js.Now();
        Busy? one = ActOf(id, moment);
        if (one == null)
        {
            return false;
        }

        ActPen pen = new ActPen(ctx, centerX, centerY, pixel);
        double t = moment - one.Since;
        Pose? pose = PoseOf(one, moment, on, hand);
        if (pose == null)
        {
            if (on != null)
            {
                Items.Hold(pen, ctx, new Pose(hand[0], hand[1], on), pixel, centerX, centerY, ring);
            }
        }
        else
        {
            if (pose.Rod != null)
            {
                DrawRod(pen, pose.Rod);
            }

            if (pose.Book)
            {
                DrawBook(pen, t);
            }

            Items.Hold(pen, ctx, pose, pixel, centerX, centerY, ring);
        }

        if (one.Do == "eat" || one.Do == "shrink")
        {
            DrawCrumbs(pen, one, t);
        }
        else if (one.Do == "make")
        {
            DrawMaking(pen, one, t);
        }

        return true;
    }

    private static void DrawCrumbs(ActPen pen, Busy one, double t)
    {
        Rows<string>? colours = s_crumbs.Get(one.Key);
        if (colours != null)
        {
            for (double n = 0; n < 3; n++)
            {
                pen.Spray(1, 4, t - (280 * (n + 0.75)), colours, many: 5, ms: 380, wide: 6, high: 5, seed: 40 + (n * 9));
            }
        }
        else
        {
            // What one drinks smokes
            for (double n = 0; n < 4; n++)
            {
                double p = (t + (n * 230)) % 800 / 800;
                pen.Dot(Js.Round(3 + (Math.Sin((p * 6) + (n * 2)) * 1.6)), Js.Round(-3.0 - (p * 9)), 1, 1, "#ffffff", 0.8 * (1 - p));
            }
        }

        if (one.Do == "shrink")
        {
            pen.Sparkle(0, 0, t - EatMs + 150, 400, 9, 9, colours: s_shrinks);
        }
    }

    /// <summary>A stick and a rope go around each other over their head, closer and closer, and are what they make.</summary>
    private static void DrawMaking(ActPen pen, Busy one, double t)
    {
        double p = ActPen.Part(t, 0, MakeMs), far = 10 * (1 - (p * p)), turn = p * 540;
        if (p >= 1)
        {
            ShowUp(pen, one.Got ?? one.Key, t - MakeMs);
            return;
        }

        for (double n = 0; n < 2; n++)
        {
            double angle = (turn * Math.PI / 180) + (n * Math.PI);
            pen.Thing(n == 0 ? "stick" : "rope", Math.Cos(angle) * far, ShownAt + (Math.Sin(angle) * far * 0.6));
        }
    }
}
