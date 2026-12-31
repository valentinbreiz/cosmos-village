using System;
using System.Collections.Generic;

namespace Village;

/// <summary>
/// What a machine with little memory has of a large picture in the place of its
/// pixels: enough to make any part of it again. Parts are squares, each with a
/// border of its neighbours', so that smoothing sees no seam.
/// </summary>
internal abstract class Store
{
    public const int Border = 2, Whole = 128, Step = Whole - (2 * Border);

    public readonly int Width, Height, Columns, Rows;
    /// <summary>The place of each part among the patches, plus one; 0 for a part that is not there.</summary>
    public readonly short[] Places;

    protected Store(int width, int height)
    {
        (Width, Height) = (width, height);
        (Columns, Rows) = ((width + Step - 1) / Step, (height + Step - 1) / Step);
        Places = new short[Columns * Rows];
    }

    /// <summary>Where that part begins in the picture, its border with it.</summary>
    protected int LeftOf(int part) => (part % Columns * Step) - Border;
    protected int TopOf(int part) => (part / Columns * Step) - Border;

    /// <summary>
    /// Makes a part, border included, at (x, y) of a page. `isUnseen`: nobody has
    /// read that place for two frames, the GPU is done with it too.
    /// </summary>
    public abstract void Make(int part, Patches.Page page, int x, int y, bool isUnseen);
}

/// <summary>The parts of such pictures there are now, on a page or two: the one not used for the longest gives its place to the next.</summary>
internal sealed class Patches
{
    internal sealed class Page
    {
        /// <summary>All of it, to be read from; and the same, to draw on a piece without touching the rest.</summary>
        public readonly Print Print;
        public readonly SharedPage Shared;

        public Page(SdlArtist artist, int width, int height, bool isTarget)
        {
            Plate plate = new Plate(artist, width, height, isTarget);
            Shared = new SharedPage(plate);
            Print = new Print(width, height) { IsBlank = false };
            Print.Parts = new[] { new Print.Part { Plate = plate, Right = width, Bottom = height, ToX = width, ToY = height, Written = -1 } };
        }
    }

    private struct Place
    {
        public Store? Of;
        public int Part, Used;
    }

    private readonly SdlArtist _artist;
    private readonly int _width, _height, _most, _each;
    private readonly bool _isTarget;
    private readonly List<Page> _pages = new List<Page>();
    private Place[] _places = Array.Empty<Place>();

    public Patches(SdlArtist artist, int width, int height, int most, bool isTarget)
    {
        (_artist, _width, _height, _most, _isTarget) = (artist, width, height, most, isTarget);
        _each = (width / Store.Whole) * (height / Store.Whole);
    }

    /// <summary>The page that part is on, and where: made now if it was not there.</summary>
    public Print Need(Store store, int part, out int x, out int y)
    {
        int at = store.Places[part] - 1;
        if (at < 0)
        {
            at = Free(out bool isUnseen);
            Where(at, out x, out y);
            // Whoever is asked for meanwhile, to make this one, does not take its place
            _places[at] = new Place { Of = store, Part = part, Used = int.MaxValue };
            store.Places[part] = (short)(at + 1);
            _artist.PartsMade++;
            store.Make(part, _pages[at / _each], x, y, isUnseen);
        }

        _places[at].Used = _artist.Turn;
        Where(at, out x, out y);
        return _pages[at / _each].Print;
    }

    private void Where(int at, out int x, out int y)
    {
        int columns = _width / Store.Whole, on = at % _each;
        (x, y) = (on % columns * Store.Whole, on / columns * Store.Whole);
    }

    private int Free(out bool isUnseen)
    {
        int oldest = -1;
        for (int i = 0; i < _places.Length; i++)
        {
            if (oldest < 0 || _places[i].Used < _places[oldest].Used)
            {
                oldest = i;
            }
        }

        // The GPU may still draw the frame before this one
        isUnseen = oldest >= 0 && _places[oldest].Used < _artist.Turn - 1;
        if (!isUnseen && _pages.Count < _most)
        {
            oldest = _places.Length;
            _pages.Add(new Page(_artist, _width, _height, _isTarget));
            Array.Resize(ref _places, _places.Length + _each);
            for (int i = oldest; i < _places.Length; i++)
            {
                _places[i].Used = int.MinValue;
            }

            isUnseen = true;
        }

        if (!isUnseen)
        {
            // All of them are of this picture or of the last: what waits to read that one does so first
            _artist.DrawOutAll();
        }

        ref Place place = ref _places[oldest];
        if (place.Of != null)
        {
            place.Of.Places[place.Part] = 0;
            place.Of = null;
        }

        return oldest;
    }

    /// <summary>Nobody wants that picture any more.</summary>
    public void Forget(Store store)
    {
        for (int i = 0; i < _places.Length; i++)
        {
            if (_places[i].Of == store)
            {
                store.Places[_places[i].Part] = 0;
                _places[i].Of = null;
            }
        }
    }
}
