using System;

namespace Village;

// The rod, the line and the fish, and what is grilled over a fire
public static partial class Acts
{
    // Where a thing somebody shows is held up: over their head, and the hat on it
    private const double ShownAt = -19;
    // The rod is so many pixels long
    private const double Rod = 13;
    // A fish is turned over the fire so often, and is done after so long
    private const double TurnMs = 750, DoneMs = 1700;

    private const string Line = "#f4f7ff", Dark = "#3a3a50";
    private static readonly Rows<string> s_fire = Rows.Of("#ffd84a", "#ff9a2e", "#fff6c8");

    /// <summary>How a rod is held: by which hand, and the pixels it goes through, the last of which is its tip.</summary>
    internal sealed class RodPose
    {
        public readonly double HandX, HandY;
        public readonly Rows<Spot> Joints;
        public readonly Spot Tip;
        public RodPose(double handX, double handY, Rows<Spot> joints) { HandX = handX; HandY = handY; Joints = joints; Tip = joints[joints.Count - 1]; }
    }

    /// <summary>The way from a member to a place, one long, and how far it is, in pixels of the artwork.</summary>
    private sealed class Way
    {
        public readonly double Dx, Dy, Far;
        public Way(double dx, double dy, double far) { Dx = dx; Dy = dy; Far = far; }
    }

    private static Way WayTo(Busy one, double x, double y)
    {
        double dx = (x - one.X) * Tile, dy = (y - one.Y) * Tile, far = Js.Hypot(dx, dy);
        return far < 1 ? new Way(0, 0, 0) : new Way(dx / far, dy / far, far);
    }

    /// <summary>What they got, if anything, up over their head: `t` since it got there.</summary>
    private static void ShowUp(ActPen pen, string? key, double t)
    {
        if (key == null || t < 0 || t >= ShowMs)
        {
            return;
        }

        pen.Sparkle(0, ShownAt, t, ShowMs, 10);
        pen.Thing(key, 0, ShownAt - (2 * Math.Sin(ActPen.Part(t, 0, 200) * Math.PI)), alpha: t > ShowMs - 160 ? (ShowMs - t) / 160 : 1);
    }

    /// <summary>Of a piece of furniture, what one does something at, from the middle of who does it.</summary>
    private static Spot SpotOf(Busy one, double inX, double inY)
    {
        Box? piece = one.Piece;
        return piece == null ? Spot.Of(0, -Tile) : Spot.Of((piece.X + (piece.Width / 2) + inX - one.X - MiddleX) * Tile, (piece.Y + inY - one.Y - MiddleY) * Tile);
    }

    private static Spot FireOf(Busy one) => SpotOf(one, 0, -0.3);

    private static Spot DoorOf(Busy one) => SpotOf(one, -0.5, 0.35);

    /// <summary>Where a hand is that points to a place, `far` from the middle of who does.</summary>
    private static Spot ReachTo(Spot at, double far)
    {
        double along = Js.Hypot(at.X, at.Y);
        if (along == 0)
        {
            along = 1;
        }

        return Spot.Of(at.X / along * far, at.Y / along * far);
    }

    // --- the rod ---

    /// <summary>How the rod is held at that moment: on which side, at which angle (degrees, 0 to the front, -90 up), and how bent.</summary>
    private static RodPose RodOf(Busy one, double now)
    {
        double t = now - one.Since, side = one.Cast != null && one.Cast.X < one.X + MiddleX - 0.3 ? -1.0 : 1.0;
        double breath = Math.Sin(t / 700) * 1.5;
        double angle, bend = 6;
        if (t < BackMs)
        {
            angle = ActPen.Mix(-55.0, -125.0, ActPen.Slow(t / BackMs));
        }
        else if (t < BackMs + 160)
        {
            angle = ActPen.Mix(-125.0, -20.0, (t - BackMs) / 160);
        }
        else
        {
            angle = ActPen.Mix(-20.0, -42.0, ActPen.Part(t, BackMs + 160, BackMs + CastMs)) + breath;
        }

        if (one.Over)
        {
            double e = now - one.Ended, pulled = one.Got != null ? 1 : 0.4;
            if (e < BiteMs)
            {
                angle = ActPen.Mix(-42.0, -52.0, e / BiteMs);
                bend = 6 + (44 * pulled * ActPen.Part(e, 0, 120));
            }
            else
            {
                angle = ActPen.Mix(-52.0, -95.0, ActPen.Slow(ActPen.Part(e, BiteMs, BiteMs + 260)));
                bend = ActPen.Mix(6 + (44 * pulled), 0, ActPen.Part(e, BiteMs, BiteMs + 200));
            }
        }

        double x = side * 7, y = 3;
        Rows<Spot> joints = new Rows<Spot>();
        for (double n = 0; n <= Rod; n++)
        {
            joints.Add(Spot.Of(x, y));
            double way = (angle + (bend * (n / Rod))) * Math.PI / 180;
            x += Math.Cos(way) * side;
            y += Math.Sin(way);
        }

        return new RodPose(side * 7, 3, joints);
    }

    private static void DrawRod(ActPen pen, RodPose rod)
    {
        Rows<Spot> joints = rod.Joints;
        for (int n = 0; n < joints.Count; n++)
        {
            pen.Dot(Js.Round(joints[n].X) - 1, Js.Round(joints[n].Y) - 1, 3, 3, Dark);
        }

        for (int n = 0; n < joints.Count; n++)
        {
            pen.Dot(Js.Round(joints[n].X), Js.Round(joints[n].Y), 1, 1, n < 3 ? "#f3e6cf" : n > Rod - 3 ? "#e2453c" : n % 4 == 3 ? "#6d4632" : "#d9a866");
        }
    }

    private static void DrawLine(ActPen pen, double x0, double y0, double x1, double y1, double sag)
    {
        double many = Math.Ceiling(Js.Hypot(x1 - x0, y1 - y0) * 1.6);
        for (double n = 0; n <= many; n++)
        {
            double p = n / many;
            pen.Dot(ActPen.Mix(x0, x1, p), ActPen.Mix(y0, y1, p) + (sag * 4 * p * (1 - p)), 0.55, 0.55, Line, 0.9);
        }
    }

    private static void DrawFloat(ActPen pen, double x, double y, double sunk = 0)
    {
        double left = Js.Round(x) - 1, top = Js.Round(y) - 3 + sunk;
        pen.Dot(left - 1, top, 5, Math.Max(0, 4 - sunk), Dark, sunk < 4 ? 1 : 0);
        if (sunk < 3)
        {
            pen.Dot(left, top, 3, 2, "#e2453c");
        }

        if (sunk < 2)
        {
            pen.Dot(left, top + 2, 3, 1, "#ffffff");
        }

        if (sunk < 3)
        {
            pen.Dot(left, top, 1, 1, "#ff9a80");
        }
    }

    /// <summary>The line, the float, the fish: from the middle of who fishes.</summary>
    private static void DrawFishing(ActPen pen, Busy one, double now)
    {
        if (one.Cast == null)
        {
            return;
        }

        Spot tip = RodOf(one, now).Tip;
        double toX = (one.Cast.X - one.X - MiddleX) * Tile, toY = (one.Cast.Y - one.Y - MiddleY) * Tile;
        if (!one.Over || now - one.Ended < BiteMs)
        {
            DrawWaiting(pen, one, now, tip, toX, toY);
        }
        else if (one.Got != null)
        {
            DrawCaught(pen, one.Got, now - one.Ended - BiteMs, tip, toX, toY);
        }
        else
        {
            DrawLost(pen, now - one.Ended - BiteMs, tip, toX, toY);
        }
    }

    /// <summary>The line is thrown, lies in the water, and something bites, or pulls it under.</summary>
    private static void DrawWaiting(ActPen pen, Busy one, double now, Spot tip, double toX, double toY)
    {
        double t = now - one.Since;
        const double landed = BackMs + CastMs;
        if (t < BackMs + 90)
        {
            DrawLine(pen, tip.X, tip.Y, tip.X, tip.Y + 4, 0);
            DrawFloat(pen, tip.X, tip.Y + 7);
            return;
        }

        if (t < landed)
        {
            double p = ActPen.Part(t, BackMs + 90, landed);
            double atX = ActPen.Mix(tip.X, toX, p), atY = ActPen.Mix(tip.Y, toY, p) - (22.0 * 4 * p * (1 - p) * 0.5);
            DrawLine(pen, tip.X, tip.Y, atX, atY, -3.0);
            DrawFloat(pen, atX, atY);
            return;
        }

        double w = t - landed;
        pen.Spray(toX, toY, w, ActPen.Water, wide: 6, high: 8, seed: 11);
        pen.Ripple(toX, toY, w);
        // The water goes up and down, and now and then something touches the line
        double nibble = w % 2300;
        bool touched = w > 1200 && nibble > 1500 && nibble < 1900;
        pen.Ripple(toX, toY, nibble - 1500, 700, 6);
        double bite = !one.Over ? 0 : now - one.Ended, low;
        if (one.Over)
        {
            low = Math.Min(5, bite / 25);
            pen.Ripple(toX, toY, bite, 500, 9);
            pen.Spray(toX, toY, bite, ActPen.Water, many: 10, ms: 380, wide: 7, high: 8, seed: 23);
        }
        else
        {
            low = touched ? 1 + Math.Sin((nibble - 1500) / 400 * Math.PI * 4) : Math.Sin(w / 420) > 0.3 ? 1 : 0;
        }

        DrawLine(pen, tip.X, tip.Y, toX, toY - 3 + low, one.Over ? 0 : 5);
        DrawFloat(pen, toX, toY, Js.Round(low));
    }

    /// <summary>The fish comes out of the water and up to whoever caught it: `e` since it does.</summary>
    private static void DrawCaught(ActPen pen, string got, double e, Spot tip, double toX, double toY)
    {
        double p = ActPen.Part(e, 0, LeapMs);
        pen.Spray(toX, toY, e, ActPen.Water, many: 16, ms: 520, wide: 10, high: 15, seed: 31, size: 1.6);
        pen.Ripple(toX, toY, e, 800, 11);
        if (p >= 1)
        {
            ShowUp(pen, got, e - LeapMs);
            return;
        }

        double atX = ActPen.Mix(toX, 0, p), atY = ActPen.Mix(toY, ShownAt, p) - (14.0 * 4 * p * (1 - p));
        DrawLine(pen, tip.X, tip.Y, atX, atY, 0);
        // Its head to the rod, and it struggles
        pen.Thing(got, atX, atY, Math.Sin(e / 45) * 22);
        for (double n = 1; n < 5; n++)
        {
            double q = p - (n * 0.07);
            if (q > 0)
            {
                pen.Dot(Js.Round(ActPen.Mix(toX, 0, q)), Js.Round(ActPen.Mix(toY, ShownAt, q) - (14.0 * 4 * q * (1 - q))) + 5 + (n * 2), 1, 1, ActPen.Water[Js.Int(n % 3)], 0.9 - (n * 0.15));
            }
        }
    }

    /// <summary>It got away: a shadow that leaves, and the line comes back.</summary>
    private static void DrawLost(ActPen pen, double e, Spot tip, double toX, double toY)
    {
        double p = ActPen.Part(e, 0, ReelMs), away = toX < 0 ? -1.0 : 1.0, shade = 0.55 * (1 - p);
        double shadowX = toX + (away * (4 + (26 * ActPen.Slow(p)))), shadowY = Js.Round(toY + 2 + (3 * p));
        pen.Dot(Js.Round(shadowX), shadowY, 6, 2, "#1f4f7a", shade);
        pen.Dot(Js.Round(shadowX - (3 * away)), shadowY, 2, 2, "#1f4f7a", shade);
        double atX = ActPen.Mix(toX, tip.X, p), atY = ActPen.Mix(toY, tip.Y + 6, p) - (8.0 * 4 * p * (1 - p));
        DrawLine(pen, tip.X, tip.Y, atX, atY, 2 * (1 - p));
        DrawFloat(pen, atX, atY);
    }

    // --- over the fire ---

    private static void DrawGrilling(ActPen pen, Busy one, double now)
    {
        double t = now - one.Since;
        Spot fire = FireOf(one);
        if (one.Over)
        {
            double e = now - one.Ended, home = ActPen.Part(e, 0, HomeMs);
            if (home < 1)
            {
                pen.Toss(one.Got ?? "fish.grilled", fire.X, fire.Y, 0, ShownAt, home, 6);
            }
            else
            {
                ShowUp(pen, one.Got, e - HomeMs);
            }

            return;
        }

        double reached = ActPen.Slow(ActPen.Part(t, 0, 300)), atX = ActPen.Mix(0, fire.X, reached), atY = ActPen.Mix(2, fire.Y, reached);
        Spot hand = ReachTo(fire, 7);
        pen.Along(hand.X, hand.Y, atX, atY, (x, y, n) => pen.Dot(x, y, 1, 1, n % 4 != 0 ? "#9a6a42" : "#6d4632"));
        if (t < 300)
        {
            pen.Thing(one.Key, atX, atY);
            return;
        }

        // Turned over: thinner, then the other side
        double turned = ActPen.Part(t % TurnMs, TurnMs - 200, TurnMs), tall = Math.Max(0.2, Math.Abs(Math.Cos(turned * Math.PI)));
        double much = ActPen.Part(t, 300, DoneMs);
        for (double n = 0; n < 5; n++)
        {
            double p = (t + (n * 420)) % 1300 / 1300, wide = 1 + Js.Round(p * 2);
            pen.Dot(Js.Round(atX - 3 + (ActPen.Chance(n + 5) * 6) + (Math.Sin((p * 5) + n) * 2)), Js.Round(atY - 5 - (p * 17)), wide, wide, "#f2f2f2", 0.55 * (1 - p) * much);
        }

        for (double n = 0; n < 4; n++)
        {
            double p = (t + (n * 260)) % 700 / 700;
            pen.Dot(Js.Round(atX + (((ActPen.Chance(n + (Math.Floor((t + (n * 260)) / 700) * 5)) * 2) - 1) * 8 * p)), Js.Round(atY + 7 - (p * 13)), 1, 1, s_fire[Js.Int(n % 3)], 1 - p);
        }

        pen.Thing(t < DoneMs ? one.Key : "fish.grilled", atX, atY, tall: tall);
    }
}
