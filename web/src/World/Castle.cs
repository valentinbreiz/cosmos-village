using System;
using Transpose;

namespace Village;

/// <summary>
/// The abandoned castle (castle.js): its door, which a hand opens to whoever
/// comes near, the mist of its yard, and the moon through the windows of its
/// last room. On any other map, and with no artwork, nothing is drawn.
///
/// All of it is in the artwork's own pixels, sixteen a tile. The mist moves by
/// whole pixels a few times a second: it is put together again only then, and
/// laid on the screen in between.
/// </summary>
public static class Castle
{
    private const double Grid = 16;
    private const string Itself = "buildings.castle", GreatWall = "castle.wall";

    private static readonly WorldQuery s_still = WorldPage.LessMovement();

    // --- the door ---

    // Where it is on the picture of the castle and its side, in pixels, and from how many tiles it opens
    private const double DoorX = 304, DoorY = 351, DoorSide = 64, Near = 5.5;
    private const string Unlock = "castle.door.unlock", Open = "castle.door.open", Swirl = "castle.door.swirl", Shut = "castle.door.shut";

    /// <summary>Whether the player is near it, null before they ever were, and since when.</summary>
    private static bool? s_near;
    private static double s_since;

    /// <summary>One picture of the door: of which part, and its number there.</summary>
    private sealed class DoorPicture
    {
        public readonly Frames Part;
        public readonly double N;
        public DoorPicture(Frames part, double n) { Part = part; N = n; }
    }

    /// <summary>Which of its pictures: a hand unlocks it, it opens, and what is behind it turns; and it shuts behind whoever leaves.</summary>
    private static DoorPicture DoorAt(object frames, double spent)
    {
        Frames unlock = WorldPage.Field<Frames>(frames, Unlock);
        if (s_near == null)
        {
            return new DoorPicture(unlock, 0);
        }

        if (s_near == false)
        {
            Frames shut = WorldPage.Field<Frames>(frames, Shut);
            double n = Math.Floor(spent / shut.Ms);
            return n < shut.Count ? new DoorPicture(shut, n) : new DoorPicture(unlock, 0);
        }

        if (spent < unlock.Count * unlock.Ms)
        {
            return new DoorPicture(unlock, Math.Floor(spent / unlock.Ms));
        }

        spent -= unlock.Count * unlock.Ms;
        Frames open = WorldPage.Field<Frames>(frames, Open);
        if (spent < open.Count * open.Ms)
        {
            return new DoorPicture(open, Math.Floor(spent / open.Ms));
        }

        spent -= open.Count * open.Ms;
        Frames swirl = WorldPage.Field<Frames>(frames, Swirl);
        return new DoorPicture(swirl, s_still.Matches ? 0 : Math.Floor(spent / swirl.Ms) % swirl.Count);
    }

    private static bool HasDoor(object? frames)
    {
        return frames != null && Js.Field<Frames>(frames, Unlock) != null && Js.Field<Frames>(frames, Open) != null
            && Js.Field<Frames>(frames, Swirl) != null && Js.Field<Frames>(frames, Shut) != null;
    }

    /// <summary>
    /// The engine, once it drew a building of the map shown: x and y are those
    /// of its picture. `frames`: what the manifest says moves, a plain object of Frames by key.
    /// </summary>
    public static void DrawDoor(Canvas ctx, Building building, object? frames, Sprite sprite, double x, double y, double px, Person? player, double now)
    {
        if (building.SpriteKey != Itself || player == null || !HasDoor(frames))
        {
            return;
        }

        double middle = building.X + (building.Width / 2) - 0.5, foot = building.Y + building.Height;
        bool near = Js.Hypot(player.RenderX - middle, player.RenderY - foot) < Near;
        if (near != (s_near == true))
        {
            s_near = near;
            s_since = now;
        }

        DoorPicture shown = DoorAt(WorldPage.There(frames), now - s_since);
        Frames part = shown.Part;
        double tile = sprite.Sw / sprite.TilesWide, unit = px / Grid;
        ctx.DrawImage(sprite.Image, (part.X + (shown.N * part.Step)) * tile, part.Y * tile, DoorSide, DoorSide,
            x + (DoorX * unit), y + (DoorY * unit), DoorSide * unit, DoorSide * unit);
    }

    // --- the mist ---

    // The ground it lies on, in tiles from the castle's; and the size of its sheets
    private const double MistX = -8, MistY = -2, MistWidth = 58, MistHeight = 34;
    private const double SheetWidth = 640, SheetHeight = 320;

    /// <summary>A sheet of the mist, repeated beside itself: how long it takes to move by a pixel (ms), and which way.</summary>
    [ObjectLiteral]
    private sealed class Drift
    {
        public double Seed, Ms, Way, From;
    }

    private const double FirstMs = 90;
    private static readonly Rows<Drift> s_drifts = Rows.Of(new Drift { Seed = 11, Ms = FirstMs, Way = -1, From = 0 }, new Drift { Seed = 47, Ms = 180, Way = 1, From = -130 });
    private static Rows<Surface>? s_banks;
    private static Surface? s_veil;
    private static WorldSheet? s_bed;
    private static double s_laid = -1.0;

    // It covers the window: with no graphics card that is a third of a picture's
    // time. Where most of them take longer than this, it goes away until the page
    // is opened again. A longer gap is a tab one came back to
    private const double SlowMs = 34, GapMs = 250, Patience = 90;
    private static double s_last, s_slow;

    /// <summary>The sum of three, cut to 32 bits: a + b of C# is a call for each + here.</summary>
    [Template("(({a} + {b} + {c}) | 0)")] private static extern int Sum(int a, int b, int c);

    private static double Dice(double x, double y, double n)
    {
        int h = Sum(Js.Imul(Js.Int(x), 374761393), Js.Imul(Js.Int(y), 668265263), Js.Imul(Js.Int(n), 974634777));
        int k = Js.Imul(h ^ (h >>> 13), 1274126177);
        return Js.Unsigned(k ^ (k >>> 16)) / 4294967296;
    }

    [Template("{data}.set([{r}, {g}, {b}, {a}], {at})")] private static extern void SetPixel(Bytes data, double at, double r, double g, double b, double a);

    private static double Soft(double k) => k * k * (3 - (2 * k));

    /// <summary>Smooth between points `cell` apart, longer than it is high, and whole at the edges of the sheet.</summary>
    private static double Noise(double x, double y, double cell, double n)
    {
        double u = x / (cell * 2), v = y / cell, i = Math.Floor(u), j = Math.Floor(v), a = Soft(u - i), b = Soft(v - j);
        double across = SheetWidth / (cell * 2), down = SheetHeight / cell;
        double left = i % across, right = (i + 1) % across, top = j % down, low = (j + 1) % down;
        return (((Dice(left, top, n) * (1 - a)) + (Dice(right, top, n) * a)) * (1 - b)) + (((Dice(left, low, n) * (1 - a)) + (Dice(right, low, n) * a)) * b);
    }

    /// <summary>One sheet of it, in three thicknesses: whole pixels, no blur. The noise is the same each time.</summary>
    private static Surface SheetOf(double seed)
    {
        WorldSheet sheet = new WorldSheet(SheetWidth, SheetHeight);
        Pixels image = sheet.Ctx.CreateImageData(SheetWidth, SheetHeight);
        Bytes data = image.Data;
        double at = 0;
        for (int y = 0; y < SheetHeight; y++)
        {
            double odd = (y & 1) * 2.0;
            for (int x = 0; x < SheetWidth; x++)
            {
                double k = (Noise(x, y, 80, seed) * 0.5) + (Noise(x, y, 40, seed + 1) * 0.28) + (Noise(x, y, 20, seed + 2) * 0.15) + (Noise(x, y, 10, seed + 3) * 0.07)
                    + (((((x & 1) + odd) / 3) - 0.5) * 0.03);
                SetPixel(data, at, 206, 214, 232, k > 0.64 ? 74 : k > 0.56 ? 50 : k > 0.48 ? 25 : 0);
                at += 4;
            }
        }

        sheet.Ctx.PutImageData(image, 0, 0);
        return sheet.Canvas;
    }

    /// <summary>Where it lies: an oval, cut by rows, that thins out in steps.</summary>
    private static Surface VeilOf(double wide, double high)
    {
        WorldSheet sheet = new WorldSheet(wide, high);
        Canvas ctx = sheet.Ctx;
        ctx.FillStyle = "rgba(0, 0, 0, 0.17)";
        for (int row = 0; row < high; row++)
        {
            for (int n = 1; n <= 6; n++)
            {
                double v = ((row / high) - 0.56) / (0.44 * n / 6), half = Math.Abs(v) < 1 ? Math.Sqrt(1 - (v * v)) * wide * n / 12 : 0;
                ctx.FillRect(Js.Round((wide / 2) - half), row, Js.Round(half * 2), 1);
            }
        }

        return sheet.Canvas;
    }

    /// <summary>The mist as it is at that moment, put together again when one of its sheets moved.</summary>
    private static Surface MistAt(double now)
    {
        const double wide = MistWidth * Grid, high = MistHeight * Grid;
        double moment = s_still.Matches ? 0 : Math.Floor(now / FirstMs);
        s_banks ??= Rows.Of(SheetOf(s_drifts[0].Seed), SheetOf(s_drifts[1].Seed));
        s_veil ??= VeilOf(wide, high);
        s_bed ??= new WorldSheet(wide, high);
        if (moment == s_laid)
        {
            return s_bed.Canvas;
        }

        s_laid = moment;
        Canvas ctx = s_bed.Ctx;
        ctx.GlobalCompositeOperation = "source-over";
        ctx.ClearRect(0, 0, wide, high);
        for (int n = 0; n < s_drifts.Count; n++)
        {
            Drift sheet = s_drifts[n];
            double gone = sheet.Way * Math.Floor(moment * FirstMs / sheet.Ms), across = (((gone % SheetWidth) + SheetWidth) % SheetWidth) - SheetWidth;
            for (double top = sheet.From; top < high; top += SheetHeight)
            {
                for (double left = across; left < wide; left += SheetWidth)
                {
                    ctx.DrawAt(s_banks[n], left, top);
                }
            }
        }

        ctx.GlobalCompositeOperation = "destination-in";
        ctx.DrawAt(s_veil, 0, 0);
        return s_bed.Canvas;
    }

    /// <summary>Whether this machine is too slow for it, told by the time between two pictures of the yard.</summary>
    private static bool TooSlow(double now)
    {
        double spent = now - s_last;
        s_last = now;
        if (s_slow < Patience && spent < GapMs)
        {
            s_slow = Math.Max(0, s_slow + (spent > SlowMs ? 1.0 : -1.0));
        }

        return s_slow >= Patience;
    }

    /// <summary>A picture in the artwork's pixels, laid on the ground at that tile: only the part of it the window shows.</summary>
    private static void Lay(Canvas ctx, Surface picture, double x, double y, double px, double cameraX, double cameraY, double width, double height)
    {
        double unit = px / Grid, left = (x * px) - cameraX, top = (y * px) - cameraY;
        double fromX = Math.Max(0, Math.Floor(-left / unit)), fromY = Math.Max(0, Math.Floor(-top / unit));
        double toX = Math.Min(picture.Width, Math.Ceiling((width - left) / unit)), toY = Math.Min(picture.Height, Math.Ceiling((height - top) / unit));
        if (toX <= fromX || toY <= fromY)
        {
            return;
        }

        ctx.ImageSmoothingEnabled = false;
        ctx.DrawImage(picture, fromX, fromY, toX - fromX, toY - fromY, left + (fromX * unit), top + (fromY * unit), (toX - fromX) * unit, (toY - fromY) * unit);
    }

    /// <summary>The engine, once the light is on: the mist over the yard. Not while one builds: one sees what one builds.</summary>
    public static void DrawMist(Canvas ctx, Map map, double px, double cameraX, double cameraY, double width, double height, bool building, double now)
    {
        Building? castle = building ? null : CastleOf(map);
        if (castle == null)
        {
            return;
        }

        double x = castle.X + MistX, y = castle.Y + MistY;
        if (x * px > cameraX + width || y * px > cameraY + height || (x + MistWidth) * px < cameraX || (y + MistHeight) * px < cameraY)
        {
            return;
        }

        if (TooSlow(now))
        {
            return;
        }

        ctx.Save();
        Lay(ctx, MistAt(now), x, y, px, cameraX, cameraY, width, height);
        ctx.Restore();
    }

    private static Building? CastleOf(Map map)
    {
        Rows<Building>? buildings = map.Buildings;
        if (buildings == null)
        {
            return null;
        }

        for (int i = 0; i < buildings.Count; i++)
        {
            if (buildings[i].SpriteKey == Itself)
            {
                return buildings[i];
            }
        }

        return null;
    }

    // --- the moon through the windows ---

    // The windows of the great wall, by their middle and in tiles from its left
    // (castle_pictures.py), and how far what comes through them goes. No light
    // goes through a wall: it stops at the width of that one
    private static readonly Rows<double> s_windows = Rows.Of(2.25, 6.75, 11.25, 24.75, 29.25, 33.75);
    private const double RaysWidth = 36, RaysHeight = 16, RaysAbove = 3.75, Slant = 0.42;
    private const int Dust = 54;

    /// <summary>The pieces of a map -> the great wall among them, or null.</summary>
    private static readonly Notes<Rows<Piece>, Piece?> s_walls = new Notes<Rows<Piece>, Piece?>();
    private static Surface? s_rays;

    /// <summary>What comes in: a ray for each window, that thins out in steps as it goes down.</summary>
    private static Surface RaysOf()
    {
        const double wide = RaysWidth * Grid, high = RaysHeight * Grid, top = 1.2 * Grid;
        WorldSheet sheet = new WorldSheet(wide, high);
        Pixels image = sheet.Ctx.CreateImageData(wide, high);
        Bytes data = image.Data;
        double at = 0;
        for (int y = 0; y < high; y++)
        {
            for (int x = 0; x < wide; x++)
            {
                double k = 0, down = y - top, half = 9 + (down * 0.07);
                for (int n = 0; n < s_windows.Count; n++)
                {
                    double off = Math.Abs(x - (s_windows[n] * Grid) - (down * Slant));
                    if (down >= 0 && off <= half)
                    {
                        k = Math.Max(k, (1 - (down / (high - top))) * (off > half * 0.6 ? 0.55 : 1));
                    }
                }

                double steps = Math.Floor((k * 6) + ((x + (double)y) % 2 * 0.5)) / 6 * 0.62;
                SetPixel(data, at, 118 * steps, 146 * steps, 226 * steps, 255);
                at += 4;
            }
        }

        sheet.Ctx.PutImageData(image, 0, 0);
        return sheet.Canvas;
    }

    private static Piece? WallOf(Rows<Piece> pieces)
    {
        if (!s_walls.Has(pieces))
        {
            s_walls.Set(pieces, pieces.Find(item => item.DefinitionKey == GreatWall));
        }

        return s_walls.Get(pieces);
    }

    /// <summary>The engine, once the light is on: the moon in the room that has that wall, and the dust that turns in it.</summary>
    public static void DrawMoonlight(Canvas ctx, Map map, double px, double cameraX, double cameraY, double width, double height, double now)
    {
        Rows<Piece>? pieces = map.Decorations;
        if (pieces == null || map.MapKind != "Interior")
        {
            return;
        }

        Piece? wall = WallOf(pieces);
        if (wall == null)
        {
            return;
        }

        double left = wall.X, top = wall.Y - RaysAbove, unit = px / Grid;
        if (left * px > cameraX + width || top * px > cameraY + height || (left + RaysWidth) * px < cameraX || (top + RaysHeight) * px < cameraY)
        {
            return;
        }

        s_rays ??= RaysOf();
        ctx.Save();
        ctx.GlobalCompositeOperation = "screen";
        Lay(ctx, s_rays, left, top, px, cameraX, cameraY, width, height);
        ctx.GlobalCompositeOperation = "source-over";
        if (s_still.Matches)
        {
            now = 0;
        }

        for (int n = 0; n < Dust; n++)
        {
            double down = (((n * 0.618) + (now / (30000 + (n * 300.0)))) % 1 * ((RaysHeight * Grid) - 40)) + 20;
            double across = (s_windows[n % 6] * Grid) + (down * Slant) + (Math.Sin((n * 2.4) + (now / (4200 + (n * 70.0)))) * 9);
            if (across > RaysWidth * Grid)
            {
                continue;
            }

            ctx.FillStyle = "rgba(214, 226, 255, " + Js.Text(0.24 + (0.2 * Math.Sin(n + (now / 1100)))) + ")";
            ctx.FillRect((left * px) - cameraX + (Js.Round(across) * unit), (top * px) - cameraY + (Js.Round(down) * unit), unit, unit);
        }

        ctx.Restore();
    }
}
