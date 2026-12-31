using System;
using System.Collections.Generic;

namespace Village;

/// <summary>
/// What a large surface was painted with, in the place of its pixels: the ground
/// of a map is some thousand pictures side by side, of which the screen shows a
/// corner. Only whole pixels, colours and pieces of the artwork can be told so; for
/// anything else the surface is painted for good (SdlArtist.Paint).
/// </summary>
internal sealed class Recipe : Store
{
    /// <summary>What many have in common: from which picture, how large, how smooth; or which colour.</summary>
    private struct Manner
    {
        public Print? From;
        /// <summary>How much of it there was, when it is a recipe too.</summary>
        public int Upto;
        public double Across, Down;
        public uint Colour;
        public double Alpha;
        public bool IsSmooth;
    }

    private struct Deed
    {
        /// <summary>The piece of the picture, or how large the rectangle of a colour is.</summary>
        public short FromX, FromY, Wide, High;
        public short X, Y;
        public ushort Manner;
    }

    private const int MostManners = 256;

    private readonly SdlArtist _artist;
    private Deed[] _deeds = new Deed[64];
    private readonly List<Manner> _manners = new List<Manner>();
    private int _count;
    /// <summary>The deeds of each part, one part after the other, and where each begins. For as many deeds as _sorted.</summary>
    private int[] _of = Array.Empty<int>();
    private readonly int[] _starts;
    private int _sorted;

    public Recipe(SdlArtist artist, int width, int height) : base(width, height)
    {
        _artist = artist;
        _starts = new int[Places.Length + 1];
    }

    // --- told ---

    /// <summary>A rectangle of one colour over what there is. False when it cannot be told.</summary>
    public bool Rectangle(double x, double y, double width, double height, uint colour, double alpha) =>
        Add(0, 0, width, height, x, y, new Manner { Across = 1, Down = 1, Colour = colour, Alpha = alpha });

    /// <summary>A piece of the artwork, or of another recipe, over what there is.</summary>
    public bool Picture(Print from, double sx, double sy, double sw, double sh, double x, double y, double across, double down, bool isSmooth, double alpha) =>
        from.Store != null && from.Store != this
        && Add(sx, sy, sw, sh, x, y, new Manner { From = from, Upto = from.Store is Recipe its ? its._count : 0, Across = across, Down = down, Alpha = alpha, IsSmooth = isSmooth });

    private bool Add(double fromX, double fromY, double wide, double high, double x, double y, in Manner manner)
    {
        if (!(IsShort(fromX) && IsShort(fromY) && IsShort(wide) && IsShort(high) && IsShort(x) && IsShort(y)))
        {
            return false;
        }

        int its = _manners.Count - 1;
        while (its >= 0 && !IsSame(_manners[its], manner))
        {
            its--;
        }

        if (its < 0)
        {
            if (_manners.Count == MostManners)
            {
                return false;
            }

            its = _manners.Count;
            _manners.Add(manner);
        }

        if (_count == _deeds.Length)
        {
            Array.Resize(ref _deeds, _count * 2);
        }

        _deeds[_count++] = new Deed { FromX = (short)fromX, FromY = (short)fromY, Wide = (short)wide, High = (short)high, X = (short)x, Y = (short)y, Manner = (ushort)its };
        if (_sorted != 0)
        {
            // Some parts were made of what there was before
            _sorted = 0;
            _artist.Forget(this);
        }

        return true;
    }

    private static bool IsShort(double x) => x is > short.MinValue and < short.MaxValue && x == (short)x;

    private static bool IsSame(in Manner one, in Manner other) =>
        one.From == other.From && one.Upto == other.Upto && one.Colour == other.Colour && one.Alpha == other.Alpha && one.Across == other.Across && one.Down == other.Down && one.IsSmooth == other.IsSmooth;

    public void Clear()
    {
        _count = 0;
        _sorted = 0;
        _manners.Clear();
        _artist.Forget(this);
    }

    // --- painted ---

    public override void Make(int part, Patches.Page page, int x, int y, bool isUnseen)
    {
        Plate plate = page.Shared.Plate;
        Print view = new Print(Whole, Whole) { IsBlank = false };
        view.Settle(page.Shared, x, y);
        Brush brush = _artist.Brush;
        brush.On(view, Blend.KeepOut, null);
        brush.Dip(0xff000000, 1);
        brush.Rect(0, 0, Whole, Whole);
        Sort();
        Paint(view, part, -LeftOf(part), -TopOf(part), _count);
        page.Print.Parts[0].Written = plate.Stamp;
        page.Print.Version++;
    }

    private void Paint(Print on, int part, int x, int y, int upto)
    {
        Sort();
        for (int i = _starts[part]; i < _starts[part + 1] && _of[i] < upto; i++)
        {
            Do(_deeds[_of[i]], on, part, x, y);
        }
    }

    /// <summary>All of it on a surface that has its size.</summary>
    public void Paint(Print on)
    {
        for (int i = 0; i < _count; i++)
        {
            Do(_deeds[i], on, -1, 0, 0);
        }
    }

    /// <summary>One deed, on something that begins at (-x, -y) of this surface.</summary>
    private void Do(in Deed deed, Print on, int part, int x, int y)
    {
        Brush brush = _artist.Brush;
        Manner manner = _manners[deed.Manner];
        double left = deed.X + x, top = deed.Y + y;
        if (manner.From == null)
        {
            brush.On(on, Blend.Over, null);
            if (brush.Dip(manner.Colour, manner.Alpha))
            {
                brush.Rect(left, top, left + deed.Wide, top + deed.High);
            }

            return;
        }

        if (manner.From.Store is Recipe its)
        {
            // The forest's floor under all the rest: its own deeds, in the place of a picture of them
            bool isAlike = deed.X == 0 && deed.Y == 0 && deed.FromX == 0 && deed.FromY == 0 && manner.Across == 1 && manner.Down == 1 && manner.Alpha == 1 && its.Columns == Columns && its.Rows == Rows;
            if (isAlike && part >= 0)
            {
                its.Paint(on, part, x, y, manner.Upto);
                return;
            }

            if (isAlike)
            {
                its.Paint(on);
                return;
            }

            throw new InvalidOperationException("a ground laid on another at another size");
        }

        brush.On(on, Blend.Over, null);
        brush.Picture(manner.From, deed.FromX, deed.FromY, deed.Wide, deed.High, manner.Across, 0, 0, manner.Down, left - (deed.FromX * manner.Across), top - (deed.FromY * manner.Down), manner.IsSmooth, false, manner.Alpha);
    }

    /// <summary>Whether that picture can be laid whole on this surface.</summary>
    public bool Takes(Print from, double sx, double sy, double x, double y, double across, double down, double alpha) =>
        from.Store is not Recipe its || (sx == 0 && sy == 0 && x == 0 && y == 0 && across == 1 && down == 1 && alpha == 1 && its.Width == Width && its.Height == Height);

    /// <summary>Which deeds are seen on which part.</summary>
    private void Sort()
    {
        if (_sorted == _count)
        {
            return;
        }

        // Counted first, then written down: twice the same round
        Array.Clear(_starts);
        for (int round = 0; round < 2; round++)
        {
            for (int i = 0; i < _count; i++)
            {
                ref Deed deed = ref _deeds[i];
                Manner manner = _manners[deed.Manner];
                int first = ColumnOf(deed.X - Border), last = ColumnOf(deed.X + (deed.Wide * manner.Across) + Border), low = RowOf(deed.Y + (deed.High * manner.Down) + Border);
                for (int row = RowOf(deed.Y - Border); row <= low; row++)
                {
                    for (int column = first; column <= last; column++)
                    {
                        int part = (row * Columns) + column;
                        if (round == 0)
                        {
                            _starts[part + 1]++;
                        }
                        else
                        {
                            _of[_starts[part]++] = i;
                        }
                    }
                }
            }

            if (round == 0)
            {
                for (int part = 0; part < Places.Length; part++)
                {
                    _starts[part + 1] += _starts[part];
                }

                _of = new int[_starts[Places.Length]];
            }
        }

        // Each start has gone to where the next begins
        for (int part = Places.Length; part > 0; part--)
        {
            _starts[part] = _starts[part - 1];
        }

        _starts[0] = 0;
        _sorted = _count;
    }

    private int ColumnOf(double x) => Math.Clamp((int)Math.Floor(x / Step), 0, Columns - 1);
    private int RowOf(double y) => Math.Clamp((int)Math.Floor(y / Step), 0, Rows - 1);
}
