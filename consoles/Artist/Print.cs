using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Village;

/// <summary>How large a texture may be on this machine: to be set before the artist is made.</summary>
public static class Textures
{
    /// <summary>The widest and the highest: 1024 on a 3DS. A larger picture is cut into parts.</summary>
    public static int Most = 2048;
    /// <summary>Whether each side has to be a power of two, as on a 3DS.</summary>
    public static bool OnlyPowersOfTwo;
    /// <summary>
    /// A 3DS has 64 MB for all, 6 of them that the GPU can draw on: the artwork is then kept folded (Stock), the large
    /// surfaces as what they were painted with (Recipe), and only the parts in use as pixels (Patches).
    /// </summary>
    public static bool KeepsLittle;
    /// <summary>Then: how many pages of 1024 by 1024 the artwork in use may take, and of 512 by 512 the grounds, which are drawn on.</summary>
    public static int ArtworkPages = 2, GroundPages = 2;

    internal static int Side(int size) => OnlyPowersOfTwo ? Math.Max(8, (int)System.Numerics.BitOperations.RoundUpToPowerOf2((uint)size)) : size;
}

/// <summary>
/// What the artist keeps of a picture: its pixels on one plate, on a piece of a
/// plate shared with others when it is small, or on several when it is large.
/// </summary>
internal sealed class Print
{
    /// <summary>Parts lie over one another by that much, so that smoothing sees no seam.</summary>
    private const int Border = 2;

    public struct Part
    {
        public Plate Plate;
        /// <summary>What of the picture is taken from this part.</summary>
        public int Left, Top, Right, Bottom;
        /// <summary>What of the picture is on it, the borders with it.</summary>
        public int FromX, FromY, ToX, ToY;
        /// <summary>What to add to a place in the picture to have it on the plate.</summary>
        public int OnX, OnY;
        /// <summary>The stamp of the plate when it was last drawn on.</summary>
        public int Written;

        public readonly bool IsWaiting => Plate.Slot >= 0 && Written == Plate.Stamp;
    }

    public int Width, Height;
    public Part[] Parts = Array.Empty<Part>();
    /// <summary>The slots of the plates whose waiting drawings read it.</summary>
    public ulong Readers;
    /// <summary>Nothing was ever drawn on it, or it was given a size since: drawing it draws nothing.</summary>
    public bool IsBlank = true;
    /// <summary>No hole in it anywhere, as far as one knows without looking.</summary>
    public bool IsOpaque;
    /// <summary>Counts what changes it, for the smaller ones made of it.</summary>
    public int Version;
    public SharedPage? Page;
    /// <summary>In the place of its parts: what makes them, for a picture too large for the machine.</summary>
    public Store? Store;
    /// <summary>The picture it is of: once nobody has it any more, the print goes too.</summary>
    public GCHandle Owner;

    /// <summary>The same at a half, a quarter... of its size, each made when it is asked for.</summary>
    public Print?[]? Smaller;
    public int SmallerVersion;

    public Print(int width, int height)
    {
        Width = width;
        Height = height;
    }

    /// <summary>Plates of its own, as many as its size asks for.</summary>
    public void Cut(SdlArtist artist, bool isTarget)
    {
        int most = Textures.Most, step = most - (2 * Border);
        int columns = Width <= most ? 1 : (Width + step - 1) / step, rows = Height <= most ? 1 : (Height + step - 1) / step;
        Parts = new Part[columns * rows];
        for (int i = 0; i < Parts.Length; i++)
        {
            int column = i % columns, row = i / columns;
            Part part = new Part { Left = column * step, Top = row * step, Written = -1 };
            part.Right = column == columns - 1 ? Width : part.Left + step;
            part.Bottom = row == rows - 1 ? Height : part.Top + step;
            part.FromX = Math.Max(0, part.Left - Border);
            part.FromY = Math.Max(0, part.Top - Border);
            part.ToX = Math.Min(Width, part.Right + Border);
            part.ToY = Math.Min(Height, part.Bottom + Border);
            part.OnX = -part.FromX;
            part.OnY = -part.FromY;
            part.Plate = new Plate(artist, Textures.Side(part.ToX - part.FromX), Textures.Side(part.ToY - part.FromY), isTarget);
            Parts[i] = part;
        }
    }

    /// <summary>A place on a plate shared with others.</summary>
    public void Settle(SharedPage page, int x, int y)
    {
        Page = page;
        Parts = new[] { new Part { Plate = page.Plate, Right = Width, Bottom = Height, ToX = Width, ToY = Height, OnX = x, OnY = y, Written = -1 } };
    }
}

/// <summary>
/// A plate many small surfaces share, so that they are drawn in one call. Each
/// has a place whose sides are rounded up; one given back is for the next of
/// the same size.
/// </summary>
internal sealed class SharedPage
{
    /// <summary>A surface of more pixels than that has a plate of its own.</summary>
    private const int LargestArea = 48000, Step = 16;

    private struct Shelf
    {
        public int Top, High, Used;
    }

    private readonly List<Shelf> _shelves = new List<Shelf>();
    private readonly List<Sdl.Rect> _free = new List<Sdl.Rect>();
    private int _used;

    public readonly Plate Plate;

    public SharedPage(Plate plate)
    {
        Plate = plate;
        // The first place is white: what has a colour only then goes in the same call
        Take(Step, Step, out _, out _);
    }

    public static bool Suits(int width, int height) => width * height <= LargestArea && width <= Textures.Most / 2 && height <= Textures.Most / 2;

    private static int Rounded(int size) => (size + Step - 1) / Step * Step;

    public bool Take(int width, int height, out int x, out int y)
    {
        int wide = Rounded(width), high = Rounded(height);
        for (int i = _free.Count - 1; i >= 0; i--)
        {
            Sdl.Rect free = _free[i];
            if (free.Width == wide && free.Height == high)
            {
                _free.RemoveAt(i);
                (x, y) = (free.X, free.Y);
                return true;
            }
        }

        for (int i = 0; i < _shelves.Count; i++)
        {
            Shelf shelf = _shelves[i];
            if (shelf.High == high && shelf.Used + wide <= Plate.Width)
            {
                (x, y) = (shelf.Used, shelf.Top);
                shelf.Used += wide;
                _shelves[i] = shelf;
                return true;
            }
        }

        (x, y) = (0, _used);
        if (_used + high > Plate.Height || wide > Plate.Width)
        {
            return false;
        }

        _shelves.Add(new Shelf { Top = _used, High = high, Used = wide });
        _used += high;
        return true;
    }

    public void Give(int x, int y, int width, int height) => _free.Add(new Sdl.Rect { X = x, Y = y, Width = Rounded(width), Height = Rounded(height) });
}
