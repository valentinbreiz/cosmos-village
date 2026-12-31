using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Village;

/// <summary>A font as a canvas is asked for one, read once.</summary>
internal sealed class Face
{
    public double Size;
    /// <summary>In the order they are looked into, for a letter the first one has not: numbers of Letters.</summary>
    public int First, Second, Third;
    /// <summary>What the browser gives the first line of it, in pixels.</summary>
    public double Ascent, Descent, EmAscent;
}

/// <summary>
/// The letters: which fonts there are, how wide a text is, and each glyph in use
/// on the ink sheet, by its font, its size, how far between two pixels it begins,
/// and how wide the line around it is.
/// </summary>
internal sealed class Letters
{
    private const int Regular = 0, Bold = 1, PixelFont = 2, Fonts = 3;
    private const int Places = 4096, MostFaces = 256, MostTexts = 2048;
    /// <summary>In how many places a glyph may begin between two pixels: as Skia.</summary>
    public const int Between = 4;

    /// <summary>
    /// How a letter covers a pixel, made to look as thick in white as in black: a
    /// row of 256 for each of eight lights of its colour. The sums are Skia's, with
    /// the gamma and the contrast Chromium has on Linux.
    /// </summary>
    private static readonly byte[] s_tones = MakeTones();
    private const double Gamma = 1.2, Contrast = 0.2;

    private static byte[] MakeTones()
    {
        byte[] tones = new byte[8 * 256];
        for (int light = 0; light < 8; light++)
        {
            // Three bits, spread over a whole byte
            double source = ((light << 5) | (light << 2) | (light >> 1)) / 255.0, under = 1 - source;
            double linearSource = Math.Pow(source, Gamma), linearUnder = Math.Pow(under, Gamma), contrast = Contrast * linearUnder;
            for (int i = 0; i < 256; i++)
            {
                double much = i / 255.0;
                much += (1 - much) * contrast * much;
                double seen = Math.Pow((linearSource * much) + (linearUnder * (1 - much)), 1 / Gamma);
                tones[(light * 256) + i] = (byte)Math.Clamp(Math.Round(255 * (Math.Abs(source - under) < 1 / 256.0 ? much : (seen - under) / (source - under))), 0, 255);
            }
        }

        return tones;
    }

    /// <summary>Which of the eight a colour is.</summary>
    public static int LightOf(uint colour)
    {
        double red = Math.Pow((colour & 255) / 255.0, Gamma), green = Math.Pow(((colour >> 8) & 255) / 255.0, Gamma), blue = Math.Pow(((colour >> 16) & 255) / 255.0, Gamma);
        return (int)Math.Round(255 * Math.Pow((0.2126 * red) + (0.7152 * green) + (0.0722 * blue), 1 / Gamma)) >> 5;
    }

    /// <summary>A glyph on the sheet. Left and Top: from the pixel it is written at, on the baseline.</summary>
    public struct Glyph
    {
        internal ulong Key;
        public short X, Y, Width, Height, Left, Top;
    }

    private readonly struct Text : IEquatable<Text>
    {
        private readonly string _words;
        private readonly Face _face;

        public Text(string words, Face face) { (_words, _face) = (words, face); }

        public bool Equals(Text other) => ReferenceEquals(_face, other._face) && _words == other._words;
        public override bool Equals(object? other) => other is Text text && Equals(text);
        public override int GetHashCode() => _words.GetHashCode() ^ _face.Size.GetHashCode() ^ (_face.First * 7919);
    }

    private readonly SdlArtist _artist;
    private readonly Ttf[] _fonts = new Ttf[Fonts];
    private readonly Fit[] _fits = new Fit[Fonts];
    private readonly Dictionary<string, Face?> _faces = new Dictionary<string, Face?>();
    private readonly Dictionary<Text, Measure> _texts = new Dictionary<Text, Measure>();
    private readonly Glyph[] _glyphs = new Glyph[Places];
    private int _glyphCount, _turn;
    private readonly Outline _outline = new Outline();

    public Letters(SdlArtist artist, string folder)
    {
        _artist = artist;
        string[] names = { "LiberationSans-Regular.ttf", "LiberationSans-Bold.ttf", "FusionPixel.ttf" };
        for (int i = 0; i < Fonts; i++)
        {
            _fonts[i] = new Ttf(File.ReadAllBytes(Path.Combine(folder, names[i])));
            _fits[i] = new Fit(_fonts[i]);
        }
    }

    // --- fonts ---

    /// <summary>The font of that text (`600 11px sans-serif`), or null when it is not one: the canvas then keeps its own.</summary>
    public Face? FaceOf(string font)
    {
        if (!_faces.TryGetValue(font, out Face? face))
        {
            if (_faces.Count == MostFaces)
            {
                _faces.Clear();
            }

            face = Parse(font.AsSpan().Trim());
            _faces.Add(font, face);
        }

        return face;
    }

    private Face? Parse(ReadOnlySpan<char> text)
    {
        int weight = 400;
        double size = -1;
        while (size < 0)
        {
            int end = text.IndexOf(' ');
            if (end < 0)
            {
                return null;
            }

            ReadOnlySpan<char> word = text.Slice(0, end);
            text = text.Slice(end).TrimStart();
            int line = word.IndexOf('/');
            ReadOnlySpan<char> high = line < 0 ? word : word.Slice(0, line);
            if (high.EndsWith("px", StringComparison.OrdinalIgnoreCase))
            {
                if (!double.TryParse(high.Slice(0, high.Length - 2), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out size) || size < 0)
                {
                    return null;
                }
            }
            else if (int.TryParse(word, NumberStyles.None, CultureInfo.InvariantCulture, out int number) && number is >= 1 and <= 1000)
            {
                weight = number;
            }
            else if (word.Equals("bold", StringComparison.OrdinalIgnoreCase))
            {
                weight = 700;
            }
            else if (!word.Equals("normal", StringComparison.OrdinalIgnoreCase) && !word.Equals("italic", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
        }

        // Of var(), a canvas knows nothing: the whole font is refused
        if (text.Length == 0 || text.IndexOfAny('(', ')') >= 0)
        {
            return null;
        }

        int sans = weight >= 600 ? Bold : Regular;
        bool isPixel = false;
        while (text.Length > 0)
        {
            int comma = text.IndexOf(',');
            ReadOnlySpan<char> family = (comma < 0 ? text : text.Slice(0, comma)).Trim().Trim("\"'");
            text = comma < 0 ? default : text.Slice(comma + 1);
            isPixel = family.Equals("Fusion Pixel", StringComparison.OrdinalIgnoreCase);
            if (isPixel || family.Equals("sans-serif", StringComparison.OrdinalIgnoreCase) || family.Equals("system-ui", StringComparison.OrdinalIgnoreCase) || family.Equals("Liberation Sans", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }
        }

        Face face = new Face { Size = size, First = isPixel ? PixelFont : sans, Second = isPixel ? sans : PixelFont, Third = sans == Bold ? Regular : Bold };
        Ttf first = _fonts[face.First];
        double scale = size / first.UnitsPerEm;
        (face.Ascent, face.Descent) = (Math.Floor((first.Ascent * scale) + 0.5), Math.Floor((first.Descent * scale) + 0.5));
        // In 64ths of a pixel, as the browser lays out
        face.EmAscent = Math.Floor((first.EmAscent * size * 64) + 0.5) / 64;
        return face;
    }

    // --- one letter after the other ---

    /// <summary>The next letter of a text, spaces of any kind as a space.</summary>
    public static int Next(string text, ref int at)
    {
        int letter = text[at++];
        if (char.IsHighSurrogate((char)letter) && at < text.Length && char.IsLowSurrogate(text[at]))
        {
            return char.ConvertToUtf32((char)letter, text[at++]);
        }

        return letter is >= 9 and <= 13 ? ' ' : letter;
    }

    /// <summary>Which glyph of which font a letter is. Glyph 0, a box, when no font has it.</summary>
    public int GlyphOf(Face face, int letter, out int font)
    {
        font = face.First;
        int glyph = _fonts[font].GlyphOf(letter);
        if (glyph != 0)
        {
            return glyph;
        }

        glyph = _fonts[face.Second].GlyphOf(letter);
        if (glyph != 0)
        {
            font = face.Second;
            return glyph;
        }

        glyph = _fonts[face.Third].GlyphOf(letter);
        font = glyph != 0 ? face.Third : font;
        return glyph;
    }

    /// <summary>How far the pen goes from a glyph to the next, for a font of one pixel.</summary>
    public double StepOf(int font, int glyph) => (double)_fonts[font].AdvanceOf(glyph) / _fonts[font].UnitsPerEm;

    /// <summary>How much nearer a glyph is after that one, or further.</summary>
    public double PairOf(int font, int before, int glyph) => (double)_fonts[font].PairOf(before, glyph) / _fonts[font].UnitsPerEm;

    public Measure Of(string text, Face face)
    {
        Text key = new Text(text, face);
        if (!_texts.TryGetValue(key, out Measure? measure))
        {
            if (_texts.Count == MostTexts)
            {
                _texts.Clear();
            }

            measure = new Measure(WidthOf(text, face));
            _texts.Add(key, measure);
        }

        return measure;
    }

    public double WidthOf(string text, Face face)
    {
        double width = 0;
        int before = -1, last = -1;
        for (int at = 0; at < text.Length;)
        {
            int letter = Next(text, ref at), glyph = GlyphOf(face, letter, out int font);
            last = letter == ' ' ? -1 : last;
            width += StepOf(font, glyph) + (font == last ? PairOf(font, before, glyph) : 0);
            // A browser takes word by word: nothing is nearer to a space than it is wide
            (before, last) = (glyph, letter == ' ' ? -1 : font);
        }

        return width * face.Size;
    }

    // --- on the sheet ---

    /// <summary>
    /// A glyph on the sheet, drawn there the first time. `half`: of the line around
    /// it, 0 for the letter itself; `light`: of its colour (LightOf). False when there is nothing to draw, or when it
    /// is too large for the sheet (`isLarge`): it is then drawn as any shape.
    /// </summary>
    public bool Find(int font, int glyph, double size, int between, double half, string join, int light, out Glyph found, out bool isLarge)
    {
        isLarge = false;
        found = default;
        long high = (long)Math.Round(size * 64), wide = (long)Math.Round(half * 64);
        if (size > 160 || half > 40)
        {
            isLarge = true;
            return false;
        }

        if (_turn != _artist.Ink.Turn || _glyphCount > Places * 3 / 4)
        {
            Array.Clear(_glyphs);
            (_glyphCount, _turn) = (0, _artist.Ink.Turn);
        }

        ulong key = 1UL << 63 | (ulong)font << 60 | (ulong)glyph << 40 | (ulong)high << 24 | (ulong)wide << 8 | (ulong)(join == "round" ? 1 : join == "bevel" ? 2 : 0) << 5 | (ulong)light << 2 | (uint)between;
        ulong sum = key * 0x9e3779b97f4a7c15;
        int place = (int)(sum >> 52) & (Places - 1);
        while (_glyphs[place].Key != 0)
        {
            if (_glyphs[place].Key == key)
            {
                found = _glyphs[place];
                return found.Width > 0;
            }

            place = (place + 1) & (Places - 1);
        }

        Glyph made = Make(font, glyph, size, between, half, join, light);
        made.Key = key;
        if (_turn != _artist.Ink.Turn)
        {
            // The sheet was full, and is another now: this glyph is the first on it
            Array.Clear(_glyphs);
            (_glyphCount, _turn) = (0, _artist.Ink.Turn);
            place = (int)(sum >> 52) & (Places - 1);
        }

        _glyphs[place] = made;
        _glyphCount++;
        found = made;
        return made.Width > 0;
    }

    private Glyph Make(int font, int glyph, double size, int between, double half, string join, int light)
    {
        Ttf its = _fonts[font];
        Coverage coverage = _artist.Coverage;
        its.Load(glyph);
        _fits[font].Set(its, size / its.UnitsPerEm);
        _outline.Clear();
        its.Draw(_outline, _fits[font], size / its.UnitsPerEm, (double)between / Between, 0, 1, 0, 0, 1);
        coverage.Clear();
        if (half > 0)
        {
            for (int i = 0; i < _outline.Contours; i++)
            {
                _artist.Nib.Lay(coverage, _outline, i, half, 1, 0, 0, 1, join, "butt");
            }
        }
        else
        {
            coverage.Add(_outline);
        }

        Glyph made = default;
        if (coverage.FromX > coverage.ToX)
        {
            return made;
        }

        int left = (int)Math.Floor(coverage.FromX), top = (int)Math.Floor(coverage.FromY), right = (int)Math.Ceiling(coverage.ToX), bottom = (int)Math.Ceiling(coverage.ToY);
        int width = right - left, height = bottom - top;
        if (!_artist.Ink.Fits(width, height) || !coverage.Open(left, top, right, bottom, false))
        {
            return made;
        }

        _artist.Ink.Place(width, height, out int x, out int y);
        for (int row = 0; row < height; row++)
        {
            ReadOnlySpan<byte> much = coverage.Row(), tones = s_tones.AsSpan(light * 256, 256);
            Span<byte> to = _artist.Ink.Row(x, y + row, width);
            for (int i = 0; i < width; i++)
            {
                to[i] = tones[much[i]];
            }
        }

        (made.X, made.Y, made.Width, made.Height, made.Left, made.Top) = ((short)x, (short)y, (short)width, (short)height, (short)left, (short)top);
        return made;
    }

    /// <summary>The outline of a glyph added to a path, at a place and under a transform.</summary>
    public void Draw(Outline to, int font, int glyph, double size, double x, double y, double a, double b, double c, double d)
    {
        Ttf its = _fonts[font];
        its.Load(glyph);
        _fits[font].Plain(size / its.UnitsPerEm);
        its.Draw(to, _fits[font], size / its.UnitsPerEm, x, y, a, b, c, d);
    }

    /// <summary>Whether a font is made of whole pixels at that size: it is then written upon whole pixels only.</summary>
    public static bool IsOfPixels(int font, double size) => font == PixelFont && size % 12 == 0;
}
