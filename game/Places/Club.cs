using System;

namespace Village;

/// <summary>
/// The lights of the club (club.js): what the Studio becomes while music plays there. The room goes
/// dark, the floor before the wall of speakers lights up tile by tile, lamps above the speakers sweep
/// it with beams, and a mirror ball sends its spots around the house.
///
/// The engine asks here twice: for the floor, once the ground is drawn and before whatever stands on
/// it, and for the light, once everything stands. The light is a small picture, sixteen pixels a tile
/// as the artwork has, that multiplies what is drawn: a lamp shows the room in its colour instead of
/// being painted over it.
///
/// Everything is worked out from the time since the track began, and from nothing else: two pages told
/// the same moment show the same lights. They keep a beat of their own, not the music's: a page cannot
/// hear what YouTube's player plays. No tile changes more than twice a second, and nothing flashes as a
/// whole: more than three flashes a second can harm someone with epilepsy.
/// </summary>
public static partial class Club
{
    /// <summary>One beat (ms), and after how many the lights are back where they began.</summary>
    public const double BeatMs = 500;
    public const int LoopBeats = 32;
    /// <summary>How long the room takes to go dark, and to be lit again (ms).</summary>
    public const double FadeMs = 1500;
    /// <summary>How long one drawing of the lights is kept (ms): twenty a second, as pixel art moves, whatever the screen does.</summary>
    public const double PictureMs = 50;

    /// <summary>Pixels of the artwork in a tile.</summary>
    private const int Grid = 16;
    /// <summary>Tiles above the map its back wall is drawn on.</summary>
    private const int Above = 2;
    // The floor that lights up, in tiles of the Studio: before the speakers
    public const int FloorX = 2, FloorY = 2, FloorWidth = 8, FloorHeight = 9;
    /// <summary>The partition: no beam goes past it.</summary>
    private const int WallX = 11;
    /// <summary>The height the lamps hang at, on the back wall.</summary>
    private const double RigY = -0.7;

    private static readonly Rows<double> s_dark = Rows.Of(66.0, 58.0, 112.0);
    /// <summary>A tile of the floor that is off.</summary>
    private static readonly Rows<double> s_glass = Rows.Of(46.0, 40.0, 82.0);
    /// <summary>What the engine draws around the inside of a house.</summary>
    private static readonly Rows<double> s_around = Rows.Of(16.0, 26.0, 32.0);
    private static readonly Rows<double> s_white = Rows.Of(255.0, 255.0, 255.0);
    private static readonly Rows<double> s_pink = Rows.Of(255.0, 44.0, 150.0), s_cyan = Rows.Of(32.0, 214.0, 255.0), s_violet = Rows.Of(140.0, 76.0, 255.0),
        s_amber = Rows.Of(255.0, 170.0, 40.0), s_green = Rows.Of(60.0, 255.0, 150.0);
    private static readonly Rows<Rows<double>> s_colours = Rows.Of(s_pink, s_cyan, s_violet, s_amber, s_green);

    /// <summary>Where a lamp hangs, how it swings (turns in a loop, where it starts) and its colours, one after the other.</summary>
    private sealed class Lantern
    {
        public readonly double X, Turns, From, Deep;
        public readonly Rows<int> Colours;
        public Lantern(double x, double turns, double from, double deep, Rows<int> colours) { X = x; Turns = turns; From = from; Deep = deep; Colours = colours; }
    }

    private static readonly Rows<Lantern> s_lamps = Rows.Of(
        new Lantern(1.6, 3, 0.00, 8.5, Rows.Of(0, 2, 1, 3)),
        new Lantern(3.8, 4, 0.35, 10.0, Rows.Of(1, 0, 4, 2)),
        new Lantern(6.0, 2, 0.15, 11.0, Rows.Of(2, 3, 0, 1)),
        new Lantern(8.2, 4, 0.85, 10.0, Rows.Of(3, 1, 2, 0)),
        new Lantern(10.4, 3, 0.50, 8.5, Rows.Of(4, 2, 3, 1)));

    /// <summary>The music of a map: since when, on the clock of performance.now(), when the room began to go dark, and when it ended or null.</summary>
    private sealed class Party
    {
        public readonly string Map;
        public readonly double Lit;
        public double Began;
        public double? Ended;
        public Party(string map, double began, double lit) { Map = map; Began = began; Lit = lit; }
    }

    private static Party? s_party;

    /// <summary>Music plays on a map since `began`, on the clock of performance.now().</summary>
    public static void Light(string map, double began, double? now = null)
    {
        double at = now ?? Js.Now();
        string id = Js.TextOf(map);
        if (s_party != null && s_party.Map == id && s_party.Ended == null)
        {
            s_party.Began = began;
            return;
        }

        s_party = new Party(id, began, at);
    }

    /// <summary>The music stopped: the room is lit again.</summary>
    public static void Unlight(double? now = null)
    {
        if (s_party != null && s_party.Ended == null)
        {
            s_party.Ended = now ?? Js.Now();
        }
    }

    /// <summary>How dark a map is, 0 as ever and 1 in the middle of a track.</summary>
    public static double Level(string map, double? now = null)
    {
        Party? party = s_party;
        if (party == null || party.Map != Js.TextOf(map))
        {
            return 0;
        }

        double at = now ?? Js.Now();
        double up = Math.Min(1, (at - party.Lit) / FadeMs);
        double down = party.Ended == null ? 1 : 1 - ((at - Js.As<double>(party.Ended)) / FadeMs);
        return Math.Max(0, Math.Min(up, down));
    }

    private static string Rgb(Rows<double> colour)
    {
        return "rgba(" + Js.Text(Js.Round(colour[0])) + ", " + Js.Text(Js.Round(colour[1])) + ", " + Js.Text(Js.Round(colour[2])) + ", 1)";
    }

    private static Rows<double> Mix(Rows<double> from, Rows<double> to, double k)
    {
        return Rows.Of(from[0] + ((to[0] - from[0]) * k), from[1] + ((to[1] - from[1]) * k), from[2] + ((to[2] - from[2]) * k));
    }

    private static double Wave(double k) => Math.Sin(k * Math.PI * 2);

    /// <summary>Which beat it is, and how far into it, on a loop of LoopBeats.</summary>
    private sealed class Moment
    {
        public readonly double At, Into, Turn;
        public readonly int Step;
        public Moment(double at) { At = at; Step = Js.Int(at); Into = at % 1; Turn = at / LoopBeats; }
    }

    private static Moment Beat(double now, double began)
    {
        return new Moment((((now - began) / BeatMs % LoopBeats) + LoopBeats) % LoopBeats);
    }

    /// <summary>The colour of a tile of the floor at a step, or null for one that is off.</summary>
    public static Rows<double>? Tile(int x, int y, int step)
    {
        int n = step % LoopBeats;
        if (n < 8)
        {
            // Squares that open from the middle
            int ring = Js.Int(Math.Max(Math.Abs(x - 3.5), Math.Abs(y - 4.0)));
            return (ring - n + 64) % 2 != 0 ? null : s_colours[(ring + 64 - n) % 4];
        }

        if (n < 16)
        {
            // A chequered floor that turns over, one colour melting into the next across it
            return (x + y + n) % 2 != 0 ? null : Mix(s_cyan, s_pink, (x + y) / 15.0);
        }

        if (n < 24)
        {
            // Stripes that cross it
            int stripe = (x + y - n + 64) % 4;
            return stripe == 3 ? null : s_colours[(stripe + 1) % 4];
        }

        // Two halves that answer each other
        bool side = (x < 4) == (n % 2 == 0);
        return side ? Mix(s_violet, s_amber, y / 8.0) : null;
    }

    /// <summary>A tile that is lit: its colour, and how much.</summary>
    private sealed class Glow
    {
        public readonly Rows<double> Colour;
        public readonly double Lit;
        public Glow(Rows<double> colour, double lit) { Colour = colour; Lit = lit; }
    }

    /// <summary>A tile between two steps: it takes its new colour in the first third of a beat. Null for one that is off.</summary>
    private static Glow? Shade(int x, int y, Moment time)
    {
        Rows<double>? before = Tile(x, y, time.Step + LoopBeats - 1), after = Tile(x, y, time.Step);
        double k = Math.Min(1, time.Into * 3);
        double lit = (before != null ? 1 - k : 0) + (after != null ? k : 0);
        Rows<double>? first = before ?? after, last = after ?? before;
        return lit == 0 || first == null || last == null ? null : new Glow(Mix(first, last, k), lit);
    }

    /// <summary>A canvas kept under a name, and the pixels one writes by hand on it.</summary>
    private sealed class Sheet
    {
        public readonly Surface Canvas;
        public readonly Canvas Ctx;
        public Pixels? Image;
        public Sheet(Surface canvas) { Canvas = canvas; Ctx = canvas.Pen(); }
    }

    private static readonly Table<string, Sheet> s_sheets = new Table<string, Sheet>();

    private static Sheet SheetOf(string name, double width, double height)
    {
        Sheet? kept = s_sheets.Get(name);
        if (kept == null || kept.Canvas.Width != width || kept.Canvas.Height != height)
        {
            kept = new Sheet(PlacesPage.HasOffscreen() ? PlacesPage.Offscreen(width, height) : Surface.Make(width, height));
            s_sheets.Set(name, kept);
        }

        return kept;
    }

    // What the sheets show: drawn again when it is another moment, or another look of the room
    private static string s_shownFloor = "", s_shownLights = "";

    /// <summary>The moment the lights are drawn at: the same one for a while.</summary>
    private static double PictureAt(double began, double now) => began + (Math.Floor((now - began) / PictureMs) * PictureMs);

    /// <summary>What a sheet shows, as words: another moment, or another look of the room, has others.</summary>
    private static string KeyOf(Map map, double much, double at)
    {
        return map.Id + "," + Js.Text(map.Width) + "," + Js.Text(map.Height) + "," + Js.Text(at) + "," + Js.Text(Js.Round(much * 40));
    }

    /// <summary>The floor, over the ground and under whatever stands (drawClubFloor).</summary>
    public static void DrawFloor(Canvas ctx, Map map, double px, double cameraX, double cameraY, double now)
    {
        Party? party = s_party;
        double much = Level(map.Id, now);
        if (party == null || much == 0)
        {
            return;
        }

        double began = party.Began, at = PictureAt(began, now);
        string key = KeyOf(map, much, at);
        bool old = s_shownFloor != key;
        s_shownFloor = key;
        Sheet floor = SheetOf("floor", FloorWidth * Grid, FloorHeight * Grid);
        if (old)
        {
            PaintFloor(floor.Ctx, floor.Canvas, Beat(at, began));
        }

        ctx.Save();
        ctx.ImageSmoothingEnabled = false;
        ctx.GlobalAlpha = much * 0.94;
        ctx.DrawTo(floor.Canvas, Js.Round((FloorX * px) - cameraX), Js.Round((FloorY * px) - cameraY), Js.Round(FloorWidth * px), Js.Round(FloorHeight * px));
        ctx.Restore();
    }

    private static void PaintFloor(Canvas floor, Surface canvas, Moment time)
    {
        floor.ClearRect(0, 0, canvas.Width, canvas.Height);
        for (int y = 0; y < FloorHeight; y++)
        {
            for (int x = 0; x < FloorWidth; x++)
            {
                int left = x * Grid, top = y * Grid;
                floor.FillStyle = "#17142b";
                floor.FillRect(left, top, Grid, Grid);
                Glow? shown = Shade(x, y, time);
                Rows<double> colour = shown != null ? Mix(s_glass, shown.Colour, 0.78 * shown.Lit) : s_glass;
                floor.FillStyle = Rgb(colour);
                floor.FillRect(left + 1, top + 1, Grid - 2, Grid - 2);
                // A tile of glass: light along its top and left edges, and a glint
                floor.FillStyle = Rgb(Mix(colour, s_white, 0.35));
                floor.FillRect(left + 1, top + 1, Grid - 2, 1);
                floor.FillRect(left + 1, top + 1, 1, Grid - 2);
                floor.FillRect(left + 3, top + 3, 3, 1);
                floor.FillRect(left + 3, top + 3, 1, 3);
            }
        }
    }

    /// <summary>The dark and the lights, over whatever stands (drawClubLights). `people`: where each one is, as the engine moves them.</summary>
    public static void DrawLights(Canvas ctx, Map map, double px, double cameraX, double cameraY, double width, double height, Rows<Person> people, double now)
    {
        Party? party = s_party;
        double much = Level(map.Id, now);
        if (party == null || much == 0)
        {
            return;
        }

        double began = party.Began, at = PictureAt(began, now);
        string key = KeyOf(map, much, at);
        bool old = s_shownLights != key;
        s_shownLights = key;
        double wide = map.Width * Grid, high = (map.Height + Above) * Grid;
        Rows<double> dark = Mix(s_white, s_dark, much);
        Sheet room = SheetOf("room", wide, high), glow = SheetOf("glow", wide, high);
        if (old)
        {
            room.Image ??= room.Ctx.CreateImageData(wide, high);
            glow.Image ??= glow.Ctx.CreateImageData(wide, high);
            PaintLights(new Pixmap(room.Image.Data, wide, high), new Pixmap(glow.Image.Data, wide, high), map.Decorations ?? new Rows<Piece>(), much, dark, Beat(at, began));
            room.Ctx.PutImageData(room.Image, 0, 0);
            glow.Ctx.PutImageData(glow.Image, 0, 0);
        }

        // Whoever is there keeps enough light to be known by, and their name
        // read. They move at every picture of the screen, so this is not kept
        Sheet seen = SheetOf("seen", wide, high);
        seen.Ctx.GlobalCompositeOperation = "copy";
        seen.Ctx.GlobalAlpha = 1;
        seen.Ctx.DrawAt(room.Canvas, 0, 0);
        seen.Ctx.GlobalCompositeOperation = "lighten";
        seen.Ctx.GlobalAlpha = much;
        Surface own = OwnLight();
        for (int i = 0; i < people.Count; i++)
        {
            Person person = people[i];
            seen.Ctx.DrawAt(own, Js.Round((person.RenderX + 0.5) * Grid) - OwnX, Js.Round(person.RenderY * Grid) + (Above * Grid) - OwnY);
        }

        double x0 = Js.Round(-cameraX), y0 = Js.Round((-Above * px) - cameraY);
        double x1 = Js.Round((map.Width * px) - cameraX), y1 = Js.Round((map.Height * px) - cameraY);
        ctx.Save();
        ctx.ImageSmoothingEnabled = false;
        ctx.GlobalCompositeOperation = "multiply";
        ctx.DrawTo(seen.Canvas, x0, y0, x1 - x0, y1 - y0);
        // As dark around the room as in it, or the picture's edge would show.
        // The engine has one colour there
        ctx.GlobalCompositeOperation = "source-over";
        ctx.FillStyle = Rgb(Rows.Of(s_around[0] * dark[0] / 255, s_around[1] * dark[1] / 255, s_around[2] * dark[2] / 255));
        ctx.FillRect(0, 0, width, y0);
        ctx.FillRect(0, y1, width, height - y1);
        ctx.FillRect(0, y0, x0, y1 - y0);
        ctx.FillRect(x1, y0, width - x1, y1 - y0);
        ctx.GlobalCompositeOperation = "screen";
        ctx.DrawTo(glow.Canvas, x0, y0, x1 - x0, y1 - y0);
        ctx.Restore();
    }

    // The light around one member: its size, and where in it the top of the middle of their tile is
    private const int OwnWidth = 37, OwnHeight = 37, OwnX = 18, OwnY = 6;

    /// <summary>A dim ring, their name, and the round token the engine draws (drawCharacter). Drawn once.</summary>
    private static Surface OwnLight()
    {
        Sheet? kept = s_sheets.Get("own");
        if (kept != null)
        {
            return kept.Canvas;
        }

        Sheet own = SheetOf("own", OwnWidth, OwnHeight);
        Ring(own.Ctx, 0.55, 18, 13, Rows.Of(92.0, 83.0, 143.0));
        Ring(own.Ctx, 0.6, 14, 9, Rows.Of(142.0, 132.0, 188.0));
        Ring(own.Ctx, 0.35, 7, 7, Rows.Of(244.0, 240.0, 255.0));
        return own.Canvas;
    }

    private static void Ring(Canvas ctx, double lower, double rx, int ry, Rows<double> light)
    {
        double cy = Js.Round(lower * Grid) + OwnY;
        ctx.FillStyle = Rgb(light);
        for (int row = -ry; row <= ry; row++)
        {
            double half = Js.Round(rx * Math.Sqrt(1 - Math.Pow(row / (ry + 0.5), 2)));
            ctx.FillRect(OwnX - half, cy + row, half * 2, 1);
        }
    }
}
