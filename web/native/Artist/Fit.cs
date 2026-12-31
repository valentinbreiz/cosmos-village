using System;

namespace Village;

/// <summary>
/// The heights of a glyph in pixels, its flat parts moved to whole rows: small
/// letters are else a blur. The rules are those of FreeType's light autohinter,
/// which browsers use on Linux, simplified: the heights all letters share (the
/// baseline, that of an x, of a capital, of an l, the foot of a p) go to a whole
/// row, bars keep how thick they are, and what is between follows. Nothing moves
/// across.
/// </summary>
internal sealed class Fit
{
    private const int MostEdges = 48;

    /// <summary>A height many letters share: that of the flat ones, and of the round ones, which go a little over.</summary>
    private struct Zone
    {
        public int Flat, Round;
        public double Pixels;
        public bool IsTop;
    }

    private struct Edge
    {
        public int Height, Mate;
        public bool IsTop, IsFixed, IsMoved;
        public double Pixels;
        public int From, To;
    }

    private readonly Zone[] _zones = new Zone[5];
    private int _zoneCount;
    /// <summary>Of a round x; and how far from a height letters share still is at it.</summary>
    private readonly int _heightOfX, _reach;

    private double _scale;
    private readonly Edge[] _edges = new Edge[MostEdges];
    private int _count;

    public Fit(Ttf font)
    {
        // Flat, then round, of each
        AddZone(font, 'x', 'o', true);
        _heightOfX = _zoneCount > 0 ? _zones[0].Round : 0;
        _reach = font.UnitsPerEm / 40;
        AddZone(font, 'H', 'O', true);
        AddZone(font, 'l', 'f', true);
        AddZone(font, 'x', 'o', false);
        AddZone(font, 'p', 'g', false);
    }

    private void AddZone(Ttf font, char flat, char round, bool isTop)
    {
        int a = End(font, flat, isTop), b = End(font, round, isTop);
        if (a != int.MinValue && b != int.MinValue)
        {
            _zones[_zoneCount++] = new Zone { Flat = a, Round = isTop ? Math.Max(a, b) : Math.Min(a, b), IsTop = isTop };
        }
    }

    private static int End(Ttf font, char letter, bool isTop)
    {
        font.Load(font.GlyphOf(letter));
        int end = int.MinValue;
        for (int i = 0; font.Contours > 0 && i <= font.Ends[font.Contours - 1]; i++)
        {
            end = end == int.MinValue || (isTop ? font.Y[i] > end : font.Y[i] < end) ? font.Y[i] : end;
        }

        return end;
    }

    /// <summary>For a letter made large, or turned: no height moves.</summary>
    public void Plain(double scale) => (_scale, _count) = (scale, 0);

    /// <summary>For the glyph the font has read last, at `scale` pixels to a unit.</summary>
    public void Set(Ttf font, double scale)
    {
        // All of it grows or shrinks so that an x is a whole number of rows
        double tall = Math.Round(_heightOfX * scale * 64), whole = Math.Floor((tall + 40) / 64) * 64;
        _scale = tall > 0 && whole > 0 ? scale * whole / tall : scale;
        _count = 0;
        for (int i = 0; i < _zoneCount; i++)
        {
            _zones[i].Pixels = Math.Floor((_zones[i].Flat * _scale) + 0.5);
        }

        FindEdges(font);
        FindBars();
        PlaceEdges();
    }

    /// <summary>The flat parts: points that follow one another at one height. The inside of a letter is on the right of its outline.</summary>
    private void FindEdges(Ttf font)
    {
        int from = 0, least = font.UnitsPerEm / 24;
        for (int contour = 0; contour < font.Contours; contour++)
        {
            int end = font.Ends[contour], count = end - from + 1;
            for (int i = 0; i < count && count > 2; i++)
            {
                int at = from + i, before = from + ((i + count - 1) % count);
                if (Math.Abs(font.Y[before] - font.Y[at]) <= 2)
                {
                    continue;
                }

                // One begins here: as far as it goes
                int steps = 0, last = at;
                while (steps < count && Math.Abs(font.Y[from + ((i + steps + 1) % count)] - font.Y[at]) <= 2)
                {
                    steps++;
                    last = from + ((i + steps) % count);
                }

                int across = font.X[last] - font.X[at];
                if (Math.Abs(across) >= least)
                {
                    AddEdge(font.Y[at], across > 0, Math.Min(font.X[at], font.X[last]), Math.Max(font.X[at], font.X[last]));
                }
            }

            from = end + 1;
        }
    }

    private void AddEdge(int height, bool isTop, int from, int to)
    {
        int at = 0;
        while (at < _count && _edges[at].Height < height)
        {
            at++;
        }

        for (int i = Math.Max(0, at - 1); i < Math.Min(_count, at + 1); i++)
        {
            ref Edge near = ref _edges[i];
            if (Math.Abs(near.Height - height) <= 4 && near.IsTop == isTop)
            {
                (near.From, near.To) = (Math.Min(near.From, from), Math.Max(near.To, to));
                return;
            }
        }

        if (_count == MostEdges)
        {
            return;
        }

        Array.Copy(_edges, at, _edges, at + 1, _count - at);
        _edges[at] = new Edge { Height = height, IsTop = isTop, Mate = -1, From = from, To = to };
        _count++;
    }

    /// <summary>A bar: a flat part with the inside under it, and the nearest one below with the inside over it.</summary>
    private void FindBars()
    {
        for (int i = 0; i < _count; i++)
        {
            if (!_edges[i].IsTop)
            {
                continue;
            }

            for (int n = i - 1; n >= 0; n--)
            {
                if (!_edges[n].IsTop && _edges[n].Mate < 0 && _edges[n].From < _edges[i].To && _edges[n].To > _edges[i].From)
                {
                    _edges[i].Mate = n;
                    _edges[n].Mate = i;
                    break;
                }
            }
        }
    }

    private void PlaceEdges()
    {
        // First what is at a height all letters share, and the other side of its bar
        int anchor = -1;
        for (int i = 0; i < _count; i++)
        {
            _edges[i].IsFixed = InZone(ref _edges[i]);
        }

        for (int i = 0; i < _count; i++)
        {
            ref Edge edge = ref _edges[i];
            if (edge.IsFixed && !edge.IsMoved)
            {
                anchor = anchor < 0 ? i : anchor;
                if (edge.Mate >= 0 && !_edges[edge.Mate].IsFixed)
                {
                    ref Edge mate = ref _edges[edge.Mate];
                    (mate.Pixels, mate.IsFixed, mate.IsMoved) = (edge.Pixels + Place(mate.Height) - Place(edge.Height), true, true);
                }
            }
        }

        // Then the bars between: moved as the first one was, then to the nearest whole row
        for (int i = 0; i < _count; i++)
        {
            ref Edge edge = ref _edges[i];
            if (edge.IsFixed || edge.Mate < i)
            {
                continue;
            }

            ref Edge mate = ref _edges[edge.Mate];
            double thick = Place(mate.Height) - Place(edge.Height), moved = anchor < 0 ? 0 : _edges[anchor].Pixels - Place(_edges[anchor].Height);
            edge.Pixels = Bar(Place(edge.Height) + moved, thick);
            mate.Pixels = edge.Pixels + thick;
            edge.IsFixed = mate.IsFixed = true;
            anchor = anchor < 0 ? i : anchor;
        }

        // What has no mate follows its neighbours; no height may pass another
        int kept = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_edges[i].IsFixed && (kept == 0 || (_edges[i].Height > _edges[kept - 1].Height && _edges[i].Pixels >= _edges[kept - 1].Pixels)))
            {
                _edges[kept++] = _edges[i];
            }
        }

        _count = kept;
    }

    /// <summary>Whether a flat part is at a height all letters share: it goes to the row of it.</summary>
    private bool InZone(ref Edge edge)
    {
        double nearest = Math.Min(_reach * _scale, 0.5);
        bool isIn = false;
        for (int i = 0; i < _zoneCount; i++)
        {
            ref Zone zone = ref _zones[i];
            double over = Math.Abs(zone.Round - zone.Flat) * _scale;
            if (edge.IsTop != zone.IsTop || over > 0.75)
            {
                continue;
            }

            double far = Math.Abs(edge.Height - zone.Flat) * _scale;
            if (far < nearest)
            {
                (nearest, edge.Pixels, isIn) = (far, zone.Pixels, true);
            }

            // Round letters go over the line only once half a pixel of it would be seen
            far = Math.Abs(edge.Height - zone.Round) * _scale;
            if (far < nearest && over >= 0.5)
            {
                (nearest, edge.Pixels, isIn) = (far, zone.Pixels + (zone.IsTop ? 0.5 : -0.5), true);
            }
        }

        return isIn;
    }

    /// <summary>The foot of a bar that thick whose foot was there: in 64ths of a pixel, where FreeType counts, for ties to end as its.</summary>
    private static double Bar(double foot, double thick)
    {
        int low = (int)Math.Round(foot * 64), high = (int)Math.Round(thick * 64);
        if (high >= 96)
        {
            int down = Whole(low), up = Whole(low + high) - high;
            return (Math.Abs(down - low) < Math.Abs(up - low) ? down : up) / 64.0;
        }

        int middle = low + (high >> 1), row = Whole(middle), less = high <= 64 ? 32 : 38, more = 64 - less;
        row += Math.Abs(middle - (row - less)) < Math.Abs(middle - (row + more)) ? -less : more;
        return (row - (high / 2)) / 64.0;
    }

    private double Place(int height) => Math.Round(height * _scale * 64) / 64;

    private static int Whole(int place) => (place + 32) & ~63;

    /// <summary>That height, in pixels over the baseline.</summary>
    public double Of(int height)
    {
        if (_count == 0)
        {
            return height * _scale;
        }

        int at = 0;
        while (at < _count && _edges[at].Height < height)
        {
            at++;
        }

        if (at == 0 || at == _count)
        {
            ref Edge end = ref _edges[at == 0 ? 0 : _count - 1];
            return end.Pixels + ((height - end.Height) * _scale);
        }

        ref Edge under = ref _edges[at - 1], over = ref _edges[at];
        return under.Pixels + ((over.Pixels - under.Pixels) * (height - under.Height) / (over.Height - under.Height));
    }
}
