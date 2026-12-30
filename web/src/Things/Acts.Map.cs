using System;

namespace Village;

// On the map: what stays where it is done
public static partial class Acts
{
    private static readonly Rows<string> s_earth = Rows.Of("#b98a5e", "#8f6040", "#5a3b30");
    // What falls of each flower
    private static readonly Table<string, Rows<string>> s_petals = Petals();

    private static Table<string, Rows<string>> Petals()
    {
        Table<string, Rows<string>> petals = new Table<string, Rows<string>>();
        petals.Set("flower.pink", Rows.Of("#f490b8", "#ffd84a"));
        petals.Set("flower.red", Rows.Of("#e2453c", "#ffb0a0"));
        petals.Set("flower.white", Rows.Of("#ffffff", "#ffd84a"));
        petals.Set("sunflower", Rows.Of("#ffd84a", "#f0a030"));
        return petals;
    }

    /// <summary>Where the map is on the canvas while it is drawn: one for each drawing.</summary>
    private sealed class Stage
    {
        private readonly Rows<Drawable> _drawables;
        private readonly Canvas _ctx;
        private readonly double _px, _cameraX, _cameraY;

        public Stage(Rows<Drawable> drawables, Canvas ctx, double px, double cameraX, double cameraY)
        {
            _drawables = drawables; _ctx = ctx; _px = px; _cameraX = cameraX; _cameraY = cameraY;
        }

        /// <summary>Drawn at that depth, from there, as the middle of a member of that size who stands at x, y.</summary>
        public void Add(double sort, double x, double y, double scale, Action<ActPen> then)
        {
            _drawables.Add(new Drawable(sort, () => then(new ActPen(_ctx, ((x + MiddleX) * _px) - _cameraX, ((y + MiddleY + (0.36 * (1 - scale))) * _px) - _cameraY, _px / Tile * scale))));
        }
    }

    /// <summary>The engine, at each drawing of what stands on a map: what is done there is added to it, in its order.</summary>
    public static void DrawOnMap(Rows<Drawable> drawables, Canvas ctx, string map, double px, double cameraX, double cameraY, double? now = null)
    {
        double moment = now ?? Js.Now();
        string here = Js.TextOf(map);
        Stage stage = new Stage(drawables, ctx, px, cameraX, cameraY);
        if (s_acts.Count > 0)
        {
            Rows<string> ids = s_acts.Keys();
            for (int i = 0; i < ids.Count; i++)
            {
                Busy? one = ActOf(ids[i], moment);
                if (one != null && one.Map == here)
                {
                    LayAct(stage, ids[i], one, moment);
                }
            }
        }

        for (int i = 0; i < s_blooms.Count; i++)
        {
            Blooming one = s_blooms[i];
            double t = moment - one.Since;
            if (one.Map == here && t < BloomMs)
            {
                stage.Add(one.Y + 1.05, one.X, one.Y, 1, pen => DrawBloom(pen, one, t));
            }
        }
    }

    private static void LayAct(Stage stage, string id, Busy one, double now)
    {
        double t = now - one.Since, over = one.Y;
        for (int i = 0; i < one.To.Count; i++)
        {
            over = Math.Max(over, one.To[i][1]);
        }

        over = Math.Max(over, one.Cast != null ? one.Cast.Y - 1 : 0) + 1.06;
        switch (one.Do)
        {
            case "fish":
                stage.Add(over, one.X, one.Y, Items.SizeOf(id), pen => DrawFishing(pen, one, now));
                break;
            case "grill":
                stage.Add(over, one.X, one.Y, 1, pen => DrawGrilling(pen, one, now));
                break;
            case "dig":
                stage.Add(over, one.X, one.Y, 1, pen => DrawDug(pen, one, t));
                break;
            case "plant":
                stage.Add(over, one.X, one.Y, 1, pen => DrawPlanted(pen, one, t));
                break;
            case "water":
                stage.Add(over, one.X, one.Y, 1, pen => DrawWatered(pen, one, t));
                break;
            case "fill":
                stage.Add(over, one.X, one.Y, 1, pen => DrawFilled(pen, one, t));
                break;
            case "open":
                stage.Add(Math.Max(over, (one.Piece != null ? one.Piece.Y : 0) + (one.Piece != null ? one.Piece.Height : 0) + 0.1), one.X, one.Y, 1, pen => DrawOpened(pen, one, t));
                break;
        }
    }

    /// <summary>A place, on the ground, from the middle of who does it.</summary>
    private static Spot FromOf(Busy one, double x, double y) => Spot.Of((x - one.X) * Tile, ((y - one.Y) * Tile) + 6);

    private static Spot FirstPlaceOf(Busy one)
    {
        Rows<double>? to = one.To[0];
        return to != null ? FromOf(one, to[0], to[1]) : FromOf(one, one.X, one.Y);
    }

    private static void DrawDug(ActPen pen, Busy one, double t)
    {
        Spot at = FirstPlaceOf(one);
        for (double n = 0; n < 3; n++)
        {
            pen.Spray(at.X, at.Y, t - (StrokeMs * (n + 0.4)), s_earth, many: 9, ms: 460, wide: 11, high: 12, seed: 60 + (n * 13), size: 1.8);
        }

        if (one.Got == null)
        {
            return;
        }

        double p = ActPen.Part(t, (3 * StrokeMs) - 80, DigMs + 120);
        if (p > 0 && t < DigMs)
        {
            pen.Toss(one.Got, at.X, at.Y, 0, ShownAt, ActPen.Slow(ActPen.Part(t, (3 * StrokeMs) - 80, DigMs)), 8);
        }
        else
        {
            ShowUp(pen, one.Got, t - DigMs);
        }
    }

    private static void DrawPlanted(ActPen pen, Busy one, double t)
    {
        Spot at = FirstPlaceOf(one);
        double p = ActPen.Part(t, 80, PlantedMs);
        if (p < 1)
        {
            pen.Toss(one.Key, ActPen.Mix(5, at.X, 0.3), -2.0, at.X, at.Y - 4, p, 5);
        }

        pen.Spray(at.X, at.Y + 1, t - PlantedMs + 40, s_earth, many: 8, ms: 340, wide: 8, high: 6, seed: 90);
    }

    private static void DrawWatered(ActPen pen, Busy one, double t)
    {
        double mouthX = PoursLeft(one) ? -13.0 : 13.0, mouthY = -5.0;
        for (int place = 0; place < one.To.Count; place++)
        {
            Spot at = FromOf(one, one.To[place][0], one.To[place][1]);
            for (double n = 0; n < 24; n++)
            {
                double p = (t - 210 - (n * 23)) / 260;
                if (p < 0 || p >= 1)
                {
                    continue;
                }

                double x = ActPen.Mix(mouthX, at.X + ((ActPen.Chance(n + (place * 20.0)) * 8) - 4), p), y = ActPen.Mix(mouthY, at.Y, p) - (5.0 * 4 * p * (1 - p));
                pen.Dot(Js.Round(x), Js.Round(y), n % 3 != 0 ? 2 : 1, 2, ActPen.Water[Js.Int(n % 3)]);
            }

            for (double n = 0; n < 3; n++)
            {
                pen.Spray(at.X, at.Y, t - 480 - (n * 150), ActPen.Water, many: 6, ms: 260, wide: 7, high: 5, seed: 120 + (n * 5) + place);
            }
        }
    }

    private static void DrawFilled(ActPen pen, Busy one, double t)
    {
        Spot at = SpotOf(one, 0, 0.35), near = ReachTo(at, Math.Min(22, Js.Hypot(at.X, at.Y)));
        pen.Spray(near.X, near.Y, t - (FillMs * 0.42), ActPen.Water, many: 14, ms: 480, wide: 9, high: 11, seed: 150, size: 1.6);
    }

    private static void DrawOpened(ActPen pen, Busy one, double t)
    {
        Spot door = DoorOf(one);
        if (t < 380)
        {
            pen.Toss(one.Key, 0, 0, door.X, door.Y, ActPen.Slow(t / 380), 6);
        }
        else if (t < 850)
        {
            pen.Thing(one.Key, door.X, door.Y, 90 * ActPen.Part(t, 450, 700));
        }

        pen.Sparkle(door.X, door.Y, t - 640, 420, 8, 8);
        if (one.Got == null)
        {
            return;
        }

        if (t >= 700 && t < OpenMs)
        {
            pen.Toss(one.Got, door.X, door.Y, 0, ShownAt, ActPen.Slow(ActPen.Part(t, 700, OpenMs)), 9);
        }

        ShowUp(pen, one.Got, t - OpenMs);
    }

    private static void DrawBloom(ActPen pen, Blooming one, double t)
    {
        pen.Spray(0, 2, t, s_petals.Get(one.Key) ?? ActPen.Sparks, many: 14, ms: 800, wide: 14, high: 15, seed: 170, size: 1.5);
        pen.Sparkle(0, 0, t, 900, 10, 8);
    }
}
