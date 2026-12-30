using System;
using Transpose;

namespace Village;

/// <summary>
/// What one sees of the sky from the ground (weather.js): the night and what
/// lights it, the rain, the lightning, and what the wind carries. The engine
/// asks here three times: once the ground is drawn, for the puddles and the
/// drops that hit it; for each house, for its lit windows; and once everything
/// stands, for the light and what falls.
///
/// All of it is worked out in the artwork's own pixels, sixteen a tile, fixed
/// to the ground and not to the window, then put on the screen at once.
/// Nothing of it is drawn inside the houses, nor while one builds: one sees
/// what one builds. But for a room the scene says is dark, the dungeon of the
/// castle: it is lit by its lamps alone, and by what each one carries there.
///
/// Here: the ground. Weather.Light.cs: the light. Weather.Air.cs: what falls and what flies.
/// </summary>
public static partial class Weather
{
    /// <summary>Pixels of the artwork in a tile.</summary>
    private const double Grid = 16;
    /// <summary>The side of a sheet of rain, repeated over the window.</summary>
    private const double Side = 128;

    private static readonly WorldQuery s_still = WorldPage.LessMovement();
    /// <summary>What is drawn once and kept, and the sheets that serve again at each picture, by name.</summary>
    private static readonly Table<string, WorldSheet> s_sheets = new Table<string, WorldSheet>();
    /// <summary>Whether the last map drawn is under the sky.</summary>
    private static bool s_open;

    /// <summary>A canvas of that name, kept from one picture to the next. Its size only grows, or the window's edge would make one at each step.</summary>
    private static WorldSheet SheetOf(string name, double width, double height)
    {
        WorldSheet? kept = s_sheets.Get(name);
        if (kept == null || kept.Canvas.Width < width || kept.Canvas.Height < height)
        {
            kept = Keep(name, Math.Ceiling(width / 64) * 64, Math.Ceiling(height / 64) * 64);
        }

        return kept;
    }

    /// <summary>A new canvas of that name: whoever asks for it draws on it once.</summary>
    private static WorldSheet Keep(string name, double width, double height)
    {
        WorldSheet made = new WorldSheet(width, height);
        s_sheets.Set(name, made);
        return made;
    }

    private static string Rgb(double r, double g, double b)
    {
        return "rgb(" + Js.Text(Js.Round(r)) + ", " + Js.Text(Js.Round(g)) + ", " + Js.Text(Js.Round(b)) + ")";
    }

    private static string RgbOf(Rows<double> colour) => Rgb(colour[0], colour[1], colour[2]);

    private static double InTurn(double value, double size) => ((value % size) + size) % size;

    /// <summary>The window in the artwork's pixels: the first one it shows, how many, and where that is on the canvas.</summary>
    private sealed class View
    {
        public readonly double Unit, Left, Top, Wide, High, X, Y;

        public View(double px, double cameraX, double cameraY, double width, double height)
        {
            double unit = px / Grid, left = Math.Floor(cameraX / unit), top = Math.Floor(cameraY / unit);
            Unit = unit;
            Left = left;
            Top = top;
            Wide = Math.Ceiling(width / unit) + 2;
            High = Math.Ceiling(height / unit) + 2;
            X = (left * unit) - cameraX;
            Y = (top * unit) - cameraY;
        }
    }

    /// <summary>Every place of a view a sheet is laid at, in the artwork's pixels of that view. (x, y): a place of the ground that is one of its corners.</summary>
    private static void Lay(View window, double x, double y, Action<double, double> draw)
    {
        double wide = window.Wide, high = window.High, first = -InTurn(window.Left - x, Side);
        for (double row = -InTurn(window.Top - y, Side); row < high; row += Side)
        {
            for (double column = first; column < wide; column += Side)
            {
                draw(column, row);
            }
        }
    }

    // --- the ground ---

    // The drops that hit the ground: how many on a sheet over a turn of so many pictures, each shown so long (ms)
    private const int Hits = 150, HitPictures = 32;
    private const double HitMs = 85;

    // A drop that hits the ground, as boxes to fill: a point, a crown, a ring,
    // then nothing. Few are seen at once, and filling them costs less than a
    // picture as large as the window
    private static readonly Rows<Rows<Box>> s_crown = Rows.Of(
        Rows.Of(Box.Of(0, 0, 1, 1)),
        Rows.Of(Box.Of(-1, -1, 1, 1), Box.Of(1, -1, 1, 1), Box.Of(0, 0, 1, 1)),
        Rows.Of(Box.Of(-2, -1, 1, 1), Box.Of(2, -1, 1, 1), Box.Of(-1, 0, 3, 1)),
        Rows.Of(Box.Of(-2, 0, 1, 1), Box.Of(2, 0, 1, 1)));
    private static readonly Rows<double> s_crownAlpha = Rows.Of(0.9, 0.8, 0.5, 0.3);
    /// <summary>The boxes of a sheet at each picture of the turn, by the age of the drop. Worked out at the first rain.</summary>
    private static Rows<Rows<Rows<Box>>>? s_splashes;

    private static Rows<Rows<Rows<Box>>> Splashes()
    {
        Rows<Rows<Rows<Box>>> all = new Rows<Rows<Rows<Box>>>();
        for (int picture = 0; picture < HitPictures; picture++)
        {
            Rows<Rows<Box>> ages = new Rows<Rows<Box>>();
            for (int age = 0; age < s_crown.Count; age++)
            {
                ages.Add(SplashesOf(picture, age));
            }

            all.Add(ages);
        }

        return all;
    }

    private static Rows<Box> SplashesOf(int picture, int age)
    {
        Rows<Box> boxes = s_crown[age], all = new Rows<Box>();
        for (int n = 0; n < Hits; n++)
        {
            if (InTurn(picture - Math.Floor(Sky.Chance(n, 10) * HitPictures), HitPictures) != age)
            {
                continue;
            }

            double x = Math.Floor(Sky.Chance(n, 11) * Side), y = Math.Floor(Sky.Chance(n, 12) * Side);
            for (int i = 0; i < boxes.Count; i++)
            {
                Box box = boxes[i];
                all.Add(Box.Of(x + box.X, y + box.Y, box.Width, box.Height));
            }
        }

        return all;
    }

    // The puddles: of four shapes, by rows (from, wide), at three sizes as the ground gets wet
    private static readonly Rows<Rows<Rows<double>>> s_shapes = Rows.Of(
        Rows.Of(Rows.Of(4.0, 7.0), Rows.Of(2.0, 13.0), Rows.Of(0.0, 18.0), Rows.Of(1.0, 18.0), Rows.Of(3.0, 14.0), Rows.Of(6.0, 7.0)),
        Rows.Of(Rows.Of(6.0, 6.0), Rows.Of(3.0, 14.0), Rows.Of(1.0, 19.0), Rows.Of(0.0, 21.0), Rows.Of(2.0, 17.0), Rows.Of(5.0, 9.0), Rows.Of(7.0, 4.0)),
        Rows.Of(Rows.Of(2.0, 8.0), Rows.Of(0.0, 14.0), Rows.Of(0.0, 15.0), Rows.Of(2.0, 11.0), Rows.Of(4.0, 5.0)),
        Rows.Of(Rows.Of(8.0, 9.0), Rows.Of(5.0, 15.0), Rows.Of(1.0, 21.0), Rows.Of(0.0, 23.0), Rows.Of(1.0, 20.0), Rows.Of(4.0, 12.0)));

    private static Surface Puddle(int shape, double size)
    {
        string name = "puddle" + Js.Text(shape) + Js.Text(size);
        WorldSheet? kept = s_sheets.Get(name);
        if (kept != null)
        {
            return kept.Canvas;
        }

        WorldSheet made = Keep(name, 26, 9);
        Canvas ctx = made.Ctx;
        Rows<Rows<double>> rows = s_shapes[shape];
        double less = 2 - size;
        for (int y = 0; y < rows.Count; y++)
        {
            double from = rows[y][0], wide = rows[y][1];
            if (y < less || y >= rows.Count - less || wide - (4 * less) < 2)
            {
                continue;
            }

            ctx.FillStyle = "rgba(84, 112, 150, 0.62)";
            ctx.FillRect(from + (2 * less), y, wide - (4 * less), 1);
            // The sky in it, near its upper edge, and its lower edge darker than the ground
            if (y == less + 1)
            {
                ctx.FillStyle = "rgba(206, 226, 244, 0.75)";
                ctx.FillRect(from + (2 * less) + 3, y, Math.Max(2, Math.Floor((wide - (4 * less)) / 3)), 1);
            }
        }

        return made.Canvas;
    }

    /// <summary>A place where water stays: its tile, its shape, how wet the ground is before it shows, and how far it is from the tile's corner.</summary>
    private sealed class Hollow
    {
        public readonly double X, Y, At, Dx, Dy;
        public readonly int Shape;

        public Hollow(double x, double y, int shape, double at, double dx, double dy)
        {
            X = x;
            Y = y;
            Shape = shape;
            At = at;
            Dx = dx;
            Dy = dy;
        }
    }

    /// <summary>The hollows of a ground, worked out when it had so many tiles.</summary>
    private sealed class Paved
    {
        public readonly int Many;
        public readonly Rows<Hollow> Places;
        public Paved(int many, Rows<Hollow> places) { Many = many; Places = places; }
    }

    private static readonly Notes<Rows<Piece>, Paved> s_paved = new Notes<Rows<Piece>, Paved>();

    /// <summary>Where water stays: on what is paved, never over its edge.</summary>
    private static Rows<Hollow> Hollows(Map map)
    {
        Rows<Piece>? ground = map.GroundTiles;
        if (ground == null)
        {
            return new Rows<Hollow>();
        }

        Paved? kept = s_paved.Get(ground);
        if (kept != null && kept.Many == ground.Count)
        {
            return kept.Places;
        }

        Group<string> stone = new Group<string>();
        Rows<Piece> stones = new Rows<Piece>();
        for (int i = 0; i < ground.Count; i++)
        {
            Piece tile = ground[i];
            string at = Js.Text(tile.X) + "," + Js.Text(tile.Y);
            if (tile.DefinitionKey == "floor.limestone" && !stone.Has(at))
            {
                stone.Add(at);
                stones.Add(tile);
            }
        }

        Rows<Hollow> places = new Rows<Hollow>();
        for (int i = 0; i < stones.Count; i++)
        {
            double x = stones[i].X, y = stones[i].Y, n = (x * 517) + y;
            if (Sky.Chance(n, 20) < 0.1 && stone.Has(Js.Text(x + 1) + "," + Js.Text(y)))
            {
                places.Add(new Hollow(x, y, Js.Int(Sky.Chance(n, 21) * 4), 0.25 + (Sky.Chance(n, 22) * 0.55), Math.Floor(Sky.Chance(n, 23) * 7), Math.Floor(Sky.Chance(n, 24) * 7)));
            }
        }

        s_paved.Set(ground, new Paved(ground.Count, places));
        return places;
    }

    /// <summary>The engine: the ground of the map is drawn, and nothing that stands on it.</summary>
    public static void DrawWet(Canvas ctx, Map map, double px, double cameraX, double cameraY, double width, double height, bool building, double now)
    {
        s_open = map.MapKind != "Interior" && !building;
        if (!s_open)
        {
            return;
        }

        SkyState sky = Sky.Now();
        double wet = sky.Wet, falls = Math.Min(1, sky.Rain + sky.Storm);
        if (wet < 0.02 && falls == 0)
        {
            return;
        }

        View window = new View(px, cameraX, cameraY, width, height);
        double unit = window.Unit, left = window.Left, top = window.Top, wide = window.Wide, high = window.High, x0 = window.X, y0 = window.Y;
        ctx.Save();
        ctx.ImageSmoothingEnabled = false;
        Rows<Hollow> places = Hollows(map);
        for (int i = 0; i < places.Count; i++)
        {
            Hollow place = places[i];
            double size = Math.Min(2, Math.Floor((wet - place.At) / 0.08));
            double to = (place.X * Grid) + place.Dx - left, down = (place.Y * Grid) + place.Dy - top;
            if (size >= 0 && to > -26.0 && down > -9.0 && to < wide && down < high)
            {
                ctx.DrawTo(Puddle(place.Shape, size), x0 + (to * unit), y0 + (down * unit), 26 * unit, 9 * unit);
            }
        }

        if (falls != 0)
        {
            ctx.FillStyle = "#e3f0fb";
            s_splashes ??= Splashes();
            Rows<Rows<Box>> ages = s_splashes[Js.Int(Math.Floor(now / HitMs) % HitPictures)];
            for (int age = 0; age < ages.Count; age++)
            {
                Rows<Box> boxes = ages[age];
                ctx.GlobalAlpha = Math.Min(1, (0.6 * sky.Rain) + sky.Storm) * s_crownAlpha[age];
                Lay(window, 0, 0, (column, row) =>
                {
                    for (int i = 0; i < boxes.Count; i++)
                    {
                        Box box = boxes[i];
                        ctx.FillRect(x0 + ((column + box.X) * unit), y0 + ((row + box.Y) * unit), box.Width * unit, box.Height * unit);
                    }
                });
            }
        }

        ctx.Restore();
    }

    /// <summary>
    /// The engine: everything stands. `people`: where each one is, as the engine
    /// moves them. `lamps`: what the manifest says gives light, a plain object of Lamp by key.
    /// </summary>
    public static void DrawSky(Canvas ctx, Map map, double px, double cameraX, double cameraY, double width, double height, Rows<Person> people, object? lamps, double now)
    {
        if (s_open)
        {
            SkyState over = Sky.Now();
            View window = new View(px, cameraX, cameraY, width, height);
            if (s_still.Matches)
            {
                over.Flash = 0;
            }

            if (over.Dark > 0.004 || over.Flash != 0)
            {
                DrawLight(ctx, map, window, lamps ?? NoLamps(), people, over.Light, over.Dark, over.Flash, now);
            }

            DrawCarried(ctx, window, over, now);
            if (over.Rain != 0 || over.Storm != 0)
            {
                DrawRain(ctx, window, over, now);
            }

            if (over.Flash != 0)
            {
                ctx.Save();
                ctx.GlobalAlpha = 0.16 * over.Flash;
                ctx.FillStyle = "#ffffff";
                ctx.FillRect(0, 0, width, height);
                ctx.Restore();
            }
        }
        else if (map.Light != null)
        {
            DrawLight(ctx, map, new View(px, cameraX, cameraY, width, height), lamps ?? NoLamps(), people, map.Light, 1, 0, now);
        }

        s_lived.Clear();
    }

    [Template("({})")] private static extern object NoLamps();
}
