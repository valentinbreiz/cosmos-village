using System;

namespace Village;

/// <summary>
/// Puts a colour or a picture on a print, cut to a clip: here what all drawings
/// have in common, down to a quad; in the other files rectangles, shapes and
/// pictures. All places are in pixels of the print.
/// </summary>
internal sealed partial class Brush
{
    private readonly SdlArtist _artist;
    private readonly Coverage _coverage;

    // With what: a colour, or a picture and where it is taken from it for each pixel
    private float _red, _green, _blue, _alpha;
    private Print? _from;
    private Plate? _source;
    private byte _scale;
    private double _ua, _ub, _uc, _va, _vb, _vc;
    private bool _isTurned;
    private double _leastU, _leastV, _mostU, _mostV;
    private const double Far = 1e9;

    // On what
    private Print _to = null!;
    private Blend _way;
    private ClipShape? _clip;
    private ClipShape.Form _form;
    private int _left, _top, _right, _bottom;

    // The part of the print one is at
    private Plate _plate = null!;
    private int _onX, _onY, _partLeft, _partTop, _partRight, _partBottom;
    private int _opLeft, _opTop, _opRight, _opBottom, _batch;
    private float _whiteU, _whiteV;

    public Brush(SdlArtist artist)
    {
        _artist = artist;
        _coverage = artist.Coverage;
    }

    // --- before a drawing ---

    /// <summary>What it will be drawn on. False when the clip lets nothing through.</summary>
    public bool On(Print to, Blend way, ClipShape? clip)
    {
        _to = to;
        _way = way;
        _clip = clip;
        _form = clip == null ? ClipShape.Form.Box : clip.Is;
        to.IsOpaque &= !Blends.MayOpen(way);
        (_left, _top, _right, _bottom) = clip == null ? (0, 0, to.Width, to.Height) : (clip.Left, clip.Top, clip.Right, clip.Bottom);
        return _right > _left && _bottom > _top;
    }

    /// <summary>Whether a drawing within these places could be seen.</summary>
    public bool Sees(double left, double top, double right, double bottom) => left < _right && top < _bottom && right > _left && bottom > _top;

    /// <summary>Which part of a line could be seen, from 0 to 1, when it reaches that far from itself. False when none.</summary>
    public bool Sees(double x, double y, double dx, double dy, double reach, out double from, out double to)
    {
        (from, to) = (0, 1);
        return Within(x, dx, _left - reach, _right + reach, ref from, ref to) && Within(y, dy, _top - reach, _bottom + reach, ref from, ref to);
    }

    private static bool Within(double at, double far, double least, double most, ref double from, ref double to)
    {
        if (far == 0)
        {
            return at >= least && at <= most;
        }

        double one = (least - at) / far, other = (most - at) / far;
        from = Math.Max(from, Math.Min(one, other));
        to = Math.Min(to, Math.Max(one, other));
        return from < to;
    }

    /// <summary>A colour. False when it would change nothing.</summary>
    public bool Dip(uint colour, double alpha)
    {
        float much = (float)((colour >> 24) * alpha / 255.0), part = much / 255;
        (_red, _green, _blue, _alpha) = ((colour & 255) * part, ((colour >> 8) & 255) * part, ((colour >> 16) & 255) * part, much);
        (_from, _source) = (null, null);
        if (_way == Blend.Lighten)
        {
            // White is never darker than what is there: laid over it, it is the same, and any renderer can
            _way = (colour & 0xffffff) == 0xffffff ? Blend.Over : much < 0.999f ? Blend.LightenPart : Blend.Lighten;
            _alpha *= _way == Blend.Over ? 1 : Blends.Veil;
        }

        return much > 0 || Blends.IsWhole(_way);
    }

    private void Fade(double alpha)
    {
        _red = _green = _blue = _alpha = (float)alpha;
        if (_way == Blend.Lighten)
        {
            _way = alpha < 0.999 ? Blend.LightenPart : Blend.Lighten;
            _alpha *= Blends.Veil;
        }
    }

    /// <summary>From one part of a picture. (a, b, c, d, e, f) turn a pixel of the target into a place of the picture.</summary>
    private void Take(Print from, in Print.Part part, byte scale, double a, double b, double c, double d, double e, double f)
    {
        _from = from;
        _source = part.Plate;
        _scale = scale;
        double wide = 1.0 / part.Plate.Width, high = 1.0 / part.Plate.Height;
        (_ua, _ub, _uc) = (a * wide, c * wide, (e + part.OnX) * wide);
        (_va, _vb, _vc) = (b * high, d * high, (f + part.OnY) * high);
        _isTurned = _ub != 0 || _va != 0;
        // A mesh may go further than the picture: held at its corners, all of it would be bent
        (_leastU, _leastV, _mostU, _mostV) = (-Far, -Far, Far, Far);
    }

    /// <summary>The whole number below, or above: without a call, which the processors of these consoles need for Math.Floor. For what fits in an int.</summary>
    private static int Down(double x)
    {
        int cut = (int)x;
        return x < cut ? cut - 1 : cut;
    }

    private static int Up(double x)
    {
        int cut = (int)x;
        return x > cut ? cut + 1 : cut;
    }

    /// <summary>Goes to a part of the print, if a drawing within these places is seen there.</summary>
    private bool Aim(int part, double left, double top, double right, double bottom)
    {
        ref Print.Part at = ref _to.Parts[part];
        _partLeft = Math.Max(_left, at.FromX);
        _partTop = Math.Max(_top, at.FromY);
        _partRight = Math.Min(_right, at.ToX);
        _partBottom = Math.Min(_bottom, at.ToY);
        if (!(left < _partRight && right > _partLeft && top < _partBottom && bottom > _partTop))
        {
            return false;
        }

        _opLeft = Math.Max(_partLeft, Down(Math.Max(left, _partLeft)));
        _opTop = Math.Max(_partTop, Down(Math.Max(top, _partTop)));
        _opRight = Math.Min(_partRight, Up(Math.Min(right, _partRight)));
        _opBottom = Math.Min(_partBottom, Up(Math.Min(bottom, _partBottom)));
        if (_opRight <= _opLeft || _opBottom <= _opTop)
        {
            return false;
        }

        _plate = at.Plate;
        (_onX, _onY, _batch) = (at.OnX, at.OnY, -1);
        if (_to.Readers != 0)
        {
            _artist.DrawOutReaders(_to);
        }

        _artist.Wake(_plate);
        if (_from != null)
        {
            _artist.Read(_plate, _from);
        }

        at.Written = _plate.Stamp;
        _to.Version++;
        return true;
    }

    /// <summary>Multiply and lighten over something not opaque take a second time, for what the first leaves out.</summary>
    private bool Again()
    {
        if (_way is Blend.MultiplyRest or Blend.LightenRest)
        {
            _way = _way == Blend.MultiplyRest ? Blend.Multiply : Blend.LightenPart;
            return false;
        }

        if (_way is not (Blend.Multiply or Blend.LightenPart) || _to.IsOpaque || (_way == Blend.LightenPart && !Blends.CanLighten))
        {
            return false;
        }

        _way = _way == Blend.Multiply ? Blend.MultiplyRest : Blend.LightenRest;
        return true;
    }

    /// <summary>Some blends empty all that is outside of what is drawn: the four sides around it.</summary>
    private void Around(double left, double top, double right, double bottom)
    {
        if (!Blends.IsWhole(_way))
        {
            return;
        }

        Blend way = _way;
        double x0 = Math.Clamp(Math.Floor(left), _left, _right), y0 = Math.Clamp(Math.Floor(top), _top, _bottom), x1 = Math.Clamp(Math.Ceiling(right), x0, _right), y1 = Math.Clamp(Math.Ceiling(bottom), y0, _bottom);
        _way = Blend.KeepOut;
        (_red, _green, _blue, _alpha) = (0, 0, 0, 1);
        (_from, _source) = (null, null);
        Rect(_left, _top, _right, y0);
        Rect(_left, y1, _right, _bottom);
        Rect(_left, y0, x0, y1);
        Rect(x1, y0, _right, y1);
        _way = way;
    }

    private void Join()
    {
        _batch = _plate.Join(_source, _scale, _way, false, default, _opLeft + _onX, _opTop + _onY, _opRight + _onX, _opBottom + _onY);
        Plate source = _plate.SourceOf(_batch);
        (_whiteU, _whiteV) = (source.WhiteU, source.WhiteV);
    }

    // --- whole pixels ---

    /// <summary>Whole pixels, each covered as much, cut to the clip.</summary>
    private void Cell(int left, int top, int right, int bottom, float much)
    {
        left = Math.Max(left, _partLeft);
        top = Math.Max(top, _partTop);
        right = Math.Min(right, _partRight);
        bottom = Math.Min(bottom, _partBottom);
        if (left >= right || top >= bottom)
        {
            return;
        }

        switch (_form)
        {
            case ClipShape.Form.Box:
                Put(left, top, right, bottom, much);
                break;
            case ClipShape.Form.Boxes:
                for (int i = 0; i < _clip!.Count; i++)
                {
                    ref Sdl.Rect box = ref _clip.Boxes[i];
                    int l = Math.Max(left, box.X), t = Math.Max(top, box.Y), r = Math.Min(right, box.X + box.Width), b = Math.Min(bottom, box.Y + box.Height);
                    if (l < r && t < b)
                    {
                        Put(l, t, r, b, much);
                    }
                }

                break;
            case ClipShape.Form.Convex:
                if (_clip!.Holds(left, top, right, bottom))
                {
                    Put(left, top, right, bottom, much);
                }
                else
                {
                    // What is seen has the shape of the clip: that shape, cut to these pixels
                    Fan(_clip.X.AsSpan(0, _clip.Count), _clip.Y.AsSpan(0, _clip.Count), left, top, right, bottom, much);
                }

                break;
            default:
                for (int y = top; y < bottom; y++)
                {
                    Runs(_clip!.MaskRow(y, left, right), left, y, much);
                }

                break;
        }
    }

    /// <summary>A row of pixels, each covered by so much: those alike that follow one another in one quad.</summary>
    private void Runs(ReadOnlySpan<byte> row, int left, int y, float much)
    {
        int from = 0;
        for (int x = 1; x <= row.Length; x++)
        {
            if (x < row.Length && row[x] == row[from])
            {
                continue;
            }

            if (row[from] != 0 || _isEmptyDrawn)
            {
                Put(left + from, y, left + x, y + 1, much * row[from] / 255);
            }

            from = x;
        }
    }

    /// <summary>For the blends that empty what they do not cover.</summary>
    private bool _isEmptyDrawn;

    private void Put(int left, int top, int right, int bottom, float much)
    {
        if (_source == null)
        {
            if (much == 1 && Covers(left, top, right, bottom))
            {
                return;
            }

            if (much == 1 && _way == Blend.KeepOut && _alpha >= 1)
            {
                Erase(left + _onX, top + _onY, right + _onX, bottom + _onY);
                return;
            }

            if (_batch < 0)
            {
                Join();
            }

            Quad(_batch, left + _onX, top + _onY, right + _onX, bottom + _onY, _whiteU, _whiteV, _whiteU, _whiteV, _whiteU, _whiteV, _whiteU, _whiteV, much);
            return;
        }

        if (_batch < 0)
        {
            Join();
        }

        double u0 = (_ua * left) + _uc, u1 = (_ua * right) + _uc, v0 = (_vb * top) + _vc, v1 = (_vb * bottom) + _vc;
        if (!_isTurned)
        {
            Quad(_batch, left + _onX, top + _onY, right + _onX, bottom + _onY, (float)u0, (float)v0, (float)u1, (float)v0, (float)u1, (float)v1, (float)u0, (float)v1, much);
            return;
        }

        double shiftTop = _ub * top, shiftBottom = _ub * bottom, shiftLeft = _va * left, shiftRight = _va * right;
        Quad(_batch, left + _onX, top + _onY, right + _onX, bottom + _onY, (float)(u0 + shiftTop), (float)(v0 + shiftLeft), (float)(u1 + shiftTop), (float)(v0 + shiftRight),
            (float)(u1 + shiftBottom), (float)(v1 + shiftRight), (float)(u0 + shiftBottom), (float)(v1 + shiftLeft), much);
    }

    private void Erase(int left, int top, int right, int bottom)
    {
        int batch = _plate.Join(null, Plate.Either, Blend.Erase, false, default, left, top, right, bottom);
        Plate source = _plate.SourceOf(batch);
        Quad(batch, left, top, right, bottom, source.WhiteU, source.WhiteV, source.WhiteU, source.WhiteV, source.WhiteU, source.WhiteV, source.WhiteU, source.WhiteV, 0);
    }

    /// <summary>
    /// A colour over all of the print, when it hides what was there: the print is
    /// known to be opaque then, or empty, and all of a plate is wiped rather than drawn on.
    /// </summary>
    private bool Covers(int left, int top, int right, int bottom)
    {
        bool isErased = _way == Blend.KeepOut && _alpha >= 1, isHidden = _way is Blend.Over or Blend.Copy && _alpha >= 1;
        if (!isErased && !isHidden)
        {
            return false;
        }

        ref Print.Part part = ref _to.Parts[0];
        if (_to.Parts.Length > 1 || left > 0 || top > 0 || right < _to.Width || bottom < _to.Height)
        {
            return false;
        }

        _to.IsOpaque = isHidden;
        if (_to.Page != null)
        {
            return false;
        }

        _plate.Wipe(isErased ? 0 : 0xff000000 | (uint)MathF.Round(_red * 255) | ((uint)MathF.Round(_green * 255) << 8) | ((uint)MathF.Round(_blue * 255) << 16));
        part.Written = _plate.Stamp;
        return true;
    }

    /// <summary>Four corners, from the left one at the top around by the right.</summary>
    private void Quad(int batch, float x0, float y0, float x1, float y1, float u0, float v0, float u1, float v1, float u2, float v2, float u3, float v3, float much)
    {
        int first = _plate.Room(batch, 4, 6, out int at);
        Span<int> indices = _plate.Indices.AsSpan(at, 6);
        indices[0] = first;
        indices[1] = first + 1;
        indices[2] = first + 2;
        indices[3] = first;
        indices[4] = first + 2;
        indices[5] = first + 3;
        float red = _red * much, green = _green * much, blue = _blue * much, alpha = _alpha * much;
        Span<Sdl.Vertex> corners = _plate.Vertices.AsSpan(first, 4);
        corners[0] = new Sdl.Vertex { X = x0, Y = y0, Red = red, Green = green, Blue = blue, Alpha = alpha, U = u0, V = v0 };
        corners[1] = new Sdl.Vertex { X = x1, Y = y0, Red = red, Green = green, Blue = blue, Alpha = alpha, U = u1, V = v1 };
        corners[2] = new Sdl.Vertex { X = x1, Y = y1, Red = red, Green = green, Blue = blue, Alpha = alpha, U = u2, V = v2 };
        corners[3] = new Sdl.Vertex { X = x0, Y = y1, Red = red, Green = green, Blue = blue, Alpha = alpha, U = u3, V = v3 };
    }
}
