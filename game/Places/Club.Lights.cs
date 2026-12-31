using System;

namespace Village;

/// <summary>
/// The two pictures of the light are worked out here, pixel by pixel, and not drawn by the canvas: as
/// hundreds of small rectangles, one took a slow machine longer than it is shown. Light adds up, and
/// stops at white.
/// </summary>
public static partial class Club
{
    /// <summary>A picture being worked out: its pixels as an ImageData has them.</summary>
    internal sealed class Pixmap
    {
        public readonly Bytes Data;
        public readonly int Wide, High;
        public Pixmap(Bytes data, double wide, double high) { Data = data; Wide = Js.Int(wide); High = Js.Int(high); }
    }

    /// <summary>Where a lamp points at, on the floor, in tiles, and its colour.</summary>
    private sealed class Ray
    {
        public readonly double X, ToX, ToY;
        public readonly Rows<double> Colour;
        public Ray(double x, double toX, double toY, Rows<double> colour) { X = x; ToX = toX; ToY = toY; Colour = colour; }
    }

    private static Ray Aim(Lantern lamp, Moment time)
    {
        double swing = (time.Turn * lamp.Turns) + lamp.From;
        double toX = Math.Max(2, Math.Min(WallX - 1.4, 6 + (Wave(swing) * 3.8) + ((lamp.X - 6) * 0.25)));
        double toY = lamp.Deep - 2.2 + (Wave((swing * 2) + 0.25) * 1.8);
        double bar = time.At / 4, k = Math.Max(0, (bar % 1 * 4) - 3);
        int first = Js.Int(bar);
        return new Ray(lamp.X, toX, toY, Mix(s_colours[lamp.Colours[first % 4]], s_colours[lamp.Colours[(first + 1) % 4]], k));
    }

    /// <summary>Adds a colour to a row of a picture, between two columns, no further than `from` and `to`.</summary>
    private static void Add(Pixmap picture, double left, double y, double width, Rows<double> colour, double strength, double from, double to)
    {
        if (y < 0 || y >= picture.High)
        {
            return;
        }

        Bytes data = picture.Data;
        double r = colour[0] * strength, g = colour[1] * strength, b = colour[2] * strength;
        // Not an `int`: adding to one costs a call here, and this is the inside of everything
        double row = y * picture.Wide, end = (row + Math.Min(to, left + width)) * 4;
        for (double i = (row + Math.Max(from, left)) * 4; i < end; i += 4)
        {
            data[Js.Int(i)] += r;
            data[Js.Int(i + 1)] += g;
            data[Js.Int(i + 2)] += b;
        }
    }

    /// <summary>An ellipse in whole pixels, brighter towards its middle.</summary>
    private static void Pool(Pixmap picture, double cx, double cy, double rx, double ry, Rows<double> colour, double strength, double from, double to)
    {
        double middle = Js.Round(cx), centre = Js.Round(cy);
        Disc(picture, middle, centre, rx, ry, 1, colour, strength * 0.35, from, to);
        Disc(picture, middle, centre, rx, ry, 0.72, colour, strength * 0.3, from, to);
        Disc(picture, middle, centre, rx, ry, 0.42, colour, strength * 0.35, from, to);
    }

    private static void Disc(Pixmap picture, double middle, double centre, double rx, double ry, double size, Rows<double> colour, double strength, double from, double to)
    {
        double high = Js.Round(ry * size);
        for (double row = -high; row <= high; row++)
        {
            double half = Js.Round(rx * size * Math.Sqrt(Math.Max(0, 1 - Math.Pow(row / (high + 0.5), 2))));
            Add(picture, middle - half, centre + row, half * 2, colour, strength, from, to);
        }
    }

    /// <summary>A beam in whole pixels, from a lamp to where it points: fainter as it goes, in steps, and brighter in its middle.</summary>
    private static void Beam(Pixmap picture, double fromX, double fromY, double toX, double toY, double wide, Rows<double> colour, double strength, double from, double to)
    {
        double top = Js.Round(fromY), end = Js.Round(toY);
        for (double row = top; row < end; row++)
        {
            double k = (row - top) / (end - top);
            double middle = fromX + ((toX - fromX) * k), faint = Math.Ceiling((1 - (k * 0.8)) * 10) / 20;
            for (double size = 1; size >= 0.5; size -= 0.5)
            {
                double half = Math.Max(1, (1.5 + (wide * k)) * size), left = Js.Round(middle - half);
                Add(picture, left, row, Math.Max(1, Js.Round(middle + half) - left), colour, strength * faint, from, to);
            }
        }
    }

    private static readonly Rows<Rows<double>> s_spots = Rows.Of(Rows.Of(255.0, 255.0, 255.0), Rows.Of(255.0, 170.0, 225.0), Rows.Of(165.0, 225.0, 255.0));
    /// <summary>The rings of the mirror ball's spots: how far (tiles), how many.</summary>
    private static readonly Rows<Rows<double>> s_rings = Rows.Of(Rows.Of(2.4, 7.0), Rows.Of(4.4, 11.0), Rows.Of(6.6, 15.0), Rows.Of(9.0, 19.0), Rows.Of(11.6, 23.0));

    /// <summary>The same dark everywhere, and no light yet: whole pixels at once.</summary>
    private static void Whole(Pixmap picture, double r, double g, double b)
    {
        Bytes one = new Bytes(4);
        one[0] = r;
        one[1] = g;
        one[2] = b;
        one[3] = 255;
        new WholePixels(picture.Data).Fill(new WholePixels(one)[0]);
    }

    /// <summary>The two pictures of a moment: what the light lets one see of the room (seen), and what is seen of the light itself (glow).</summary>
    private static void PaintLights(Pixmap seen, Pixmap glow, Rows<Piece> decorations, double much, Rows<double> dark, Moment time)
    {
        int wide = seen.Wide, down = Above * Grid;
        Rows<Ray> lamps = new Rows<Ray>();
        for (int i = 0; i < s_lamps.Count; i++)
        {
            lamps.Add(Aim(s_lamps[i], time));
        }

        Whole(seen, dark[0], dark[1], dark[2]);
        Whole(glow, 0, 0, 0);

        for (int y = 0; y < FloorHeight; y++)
        {
            for (int x = 0; x < FloorWidth; x++)
            {
                Glow? shown = Shade(x, y, time);
                Rows<double> light = shown != null ? Mix(s_dark, Mix(shown.Colour, s_white, 0.5), shown.Lit) : s_dark;
                for (int row = 0; row < Grid; row++)
                {
                    Add(seen, (FloorX + x) * Grid, ((FloorY + y) * Grid) + down + row, Grid, light, much * 0.7, 0, wide);
                }
            }
        }

        // No beam goes through the walls of the room
        double from = 11, to = (WallX * Grid) + 4;
        for (int i = 0; i < lamps.Count; i++)
        {
            Ray lamp = lamps[i];
            double hangsX = lamp.X * Grid, hangsY = (RigY * Grid) + down, pointsX = lamp.ToX * Grid, pointsY = (lamp.ToY * Grid) + down;
            Beam(seen, hangsX, hangsY, pointsX, pointsY, 15, lamp.Colour, much * 0.5, from, to);
            Pool(seen, pointsX, pointsY, 24, 13, lamp.Colour, much * 0.9, from, to);
            Beam(glow, hangsX, hangsY, pointsX, pointsY, 15, lamp.Colour, much * 0.3, from, to);
            Pool(glow, pointsX, pointsY, 24, 13, lamp.Colour, much * 0.22, from, to);
        }

        MirrorBall(seen, glow, much, time.Turn);
        Speakers(seen, glow, decorations, much, time);

        // The lamps themselves
        Rows<double> black = Rows.Of(20.0, 18.0, 34.0);
        for (int i = 0; i < lamps.Count; i++)
        {
            Ray lamp = lamps[i];
            double left = Js.Round(lamp.X * Grid), top = Js.Round(RigY * Grid) + down;
            Put(glow, left - 3, top - 5, 6, 5, black, much);
            Put(glow, left - 1, top - 8, 2, 3, black, much);
            Put(glow, left - 2, top - 1, 4, 2, Mix(lamp.Colour, s_white, 0.55), much);
        }
    }

    /// <summary>The spots of the mirror ball, on rings around it that turn one way, then the other.</summary>
    private static void MirrorBall(Pixmap seen, Pixmap glow, double much, double turn)
    {
        int wide = seen.Wide;
        double right = ((double)wide / Grid) - 0.6, bottom = ((double)seen.High / Grid) - Above - 0.6, down = Above * Grid;
        for (int index = 0; index < s_rings.Count; index++)
        {
            double radius = s_rings[index][0], count = s_rings[index][1];
            for (int n = 0; n < count; n++)
            {
                double angle = ((n / count) + ((index % 2 != 0 ? -1.0 : 1.0) * turn * (3 / count))) * Math.PI * 2;
                double x = 6 + (Math.Cos(angle) * radius * 1.25), y = 6.4 + (Math.Sin(angle) * radius * 0.85);
                // Inside the house, its walls included
                if (x < 0.6 || x > right || y < -0.9 || y > bottom)
                {
                    continue;
                }

                double left = Js.Round(x * Grid), top = Js.Round(y * Grid) + down;
                Rows<double> colour = s_spots[(n + index) % 3];
                for (int row = -1; row <= 1; row++)
                {
                    Add(seen, left - 1, top + row, 3, colour, much * 0.6, 0, wide);
                    Add(glow, row != 0 ? left : left - 1, top + row, row != 0 ? 1 : 3, colour, much * 0.3, 0, wide);
                }

                // The middle of its cross is lit twice
                Add(glow, left, top, 1, colour, much * 0.3, 0, wide);
            }
        }
    }

    /// <summary>The speakers breathe with the beat, a glow around each cone. What has a screen of its own is seen in the dark.</summary>
    private static void Speakers(Pixmap seen, Pixmap glow, Rows<Piece> decorations, double much, Moment time)
    {
        double thump = Math.Pow(Math.Max(0, 1 - (time.Into * 1.6)), 2), wide = seen.Wide;
        for (int i = 0; i < decorations.Count; i++)
        {
            Piece item = decorations[i];
            double left = item.X * Grid, top = (item.Y * Grid) + (Above * Grid);
            if (Js.Starts(item.DefinitionKey, "recreation.arcade."))
            {
                Pool(seen, left + 8, top - 1, 9, 13, Rows.Of(215.0, 235.0, 255.0), much, 0, wide);
                Pool(seen, left + 8, top + 18, 13, 6, Rows.Of(90.0, 150.0, 220.0), much * 0.7, 0, wide);
                Pool(glow, left + 8, top - 2, 7, 5, Rows.Of(120.0, 200.0, 255.0), much * 0.3, 0, wide);
            }

            if (item.DefinitionKey != "music.speaker")
            {
                continue;
            }

            Pool(glow, left + 8, top + 8, 5, 4, time.Turn < 0.5 ? s_pink : s_violet, much * (0.15 + (0.35 * thump)), 0, wide);
            Pool(glow, left + 8, top - 4, 5, 4, s_cyan, much * (0.1 + (0.25 * thump)), 0, wide);
        }
    }

    /// <summary>A block of one colour, in the place of what light was there.</summary>
    private static void Put(Pixmap glow, double left, double top, double width, double height, Rows<double> colour, double much)
    {
        Bytes data = glow.Data;
        for (double y = top; y < top + height; y++)
        {
            double end = ((y * glow.Wide) + left + width) * 4;
            for (double i = ((y * glow.Wide) + left) * 4; i < end; i += 4)
            {
                data[Js.Int(i)] = colour[0] * much;
                data[Js.Int(i + 1)] = colour[1] * much;
                data[Js.Int(i + 2)] = colour[2] * much;
            }
        }
    }
}
