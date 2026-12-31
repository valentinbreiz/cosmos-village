using System;

namespace Village;

/// <summary>Letters: upright ones from the ink sheet, a quad each, any other as the shape it is.</summary>
internal sealed partial class SdlCanvas
{
    /// <summary>The font set, or the first one a canvas has.</summary>
    private Face Written
    {
        get
        {
            if (!ReferenceEquals(_faceOf, Set.Font) || _face == null)
            {
                _faceOf = Set.Font;
                _face = _artist.Letters.FaceOf(Set.Font) ?? _artist.Letters.FaceOf("10px sans-serif")!;
            }

            return _face;
        }
    }

    public override Measure MeasureText(string text) => _artist.Letters.Of(text, Written);

    public override void FillText(string text, double x, double y) => Write(text, x, y, _fill, 0);

    public override void StrokeText(string text, double x, double y) => Write(text, x, y, _stroke, Set.LineWidth / 2);

    private void Write(string text, double x, double y, uint colour, double half)
    {
        if (text.Length == 0 || !double.IsFinite(x + y) || !Dip(colour))
        {
            return;
        }

        Face face = Written;
        Letters letters = _artist.Letters;
        if (Set.TextAlign is not ("start" or "left"))
        {
            double width = letters.Of(text, face).Width;
            x -= Set.TextAlign == "center" ? width / 2 : width;
        }

        y += Set.TextBaseline switch
        {
            "top" => face.EmAscent,
            "middle" => face.EmAscent - (face.Size / 2),
            "hanging" => face.Ascent * 0.8,
            "bottom" => face.EmAscent - face.Size,
            "ideographic" => -face.Descent,
            _ => 0,
        };

        bool isUpright = IsUpright && Set.A > 0 && Math.Abs(Set.A - Set.D) < 1e-9;
        double pen = 0;
        int light = Letters.LightOf(colour);
        int before = -1, last = -1;
        for (int at = 0; at < text.Length;)
        {
            int letter = Letters.Next(text, ref at), glyph = letters.GlyphOf(face, letter, out int font);
            last = letter == ' ' ? -1 : last;
            pen += font == last ? letters.PairOf(font, before, glyph) * face.Size : 0;
            if (!isUpright || !Stamp(letters, font, glyph, face.Size * Set.A, AtX(x + pen, y), AtY(x + pen, y), half * Set.A, light))
            {
                Draw(letters, font, glyph, face.Size, x + pen, y, half);
            }

            pen += letters.StepOf(font, glyph) * face.Size;
            (before, last) = (glyph, letter == ' ' ? -1 : font);
        }
    }

    /// <summary>A glyph of the sheet at that place, to a quarter of a pixel across and on a whole row. False when it is not one of the sheet.</summary>
    private bool Stamp(Letters letters, int font, int glyph, double size, double x, double y, double half, int light)
    {
        if (x > _print.Width + (size * 2) || y > _print.Height + (size * 2) || x < -size * 3 || y < -size * 2)
        {
            return true;
        }

        int quarters = Letters.IsOfPixels(font, size) ? (int)Math.Floor(x + 0.5) * Letters.Between : (int)Math.Floor((x * Letters.Between) + 0.5);
        int left = quarters >> 2, row = (int)Math.Floor(y + 0.5);
        if (letters.Find(font, glyph, size, quarters & 3, half, Set.LineJoin, light, out Letters.Glyph found, out bool isLarge))
        {
            _brush.Letter(left + found.Left, row + found.Top, found.Width, found.Height, found.X, found.Y);
        }

        return !isLarge;
    }

    private void Draw(Letters letters, int font, int glyph, double size, double x, double y, double half)
    {
        _shape.Clear();
        letters.Draw(_shape, font, glyph, size, AtX(x, y), AtY(x, y), Set.A, Set.B, Set.C, Set.D);
        if (_shape.Contours == 0)
        {
            return;
        }

        if (half > 0)
        {
            _brush.Stroke(_shape, _artist.Nib, half, Set.A, Set.B, Set.C, Set.D, Set.LineJoin, Set.LineCap, false);
        }
        else
        {
            _brush.Fill(_shape, false);
        }
    }
}
