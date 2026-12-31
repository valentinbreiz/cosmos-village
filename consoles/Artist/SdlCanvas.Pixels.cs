using System;

namespace Village;

/// <summary>Pixels put there and read back, under no transform, clip or blend; and the two blends the processor works out from them.</summary>
internal sealed partial class SdlCanvas
{
    public override void PutImageData(Pixels pixels, double x, double y)
    {
        int left = (int)x, top = (int)y;
        if (!double.IsFinite(x + y) || !Ready())
        {
            return;
        }

        Write(pixels.Data.Data, pixels.Width, pixels.Height, left, top, true);
    }

    /// <summary>Pixels upon the print, whatever was there. `isPlain`: their colours are not multiplied by their alpha yet.</summary>
    private void Write(byte[] pixels, int width, int height, int left, int top, bool isPlain)
    {
        _artist.DrawOutReaders(_print);
        _print.Version++;
        bool isOpaque = true;
        for (int i = 0; i < _print.Parts.Length; i++)
        {
            ref Print.Part part = ref _print.Parts[i];
            int l = Math.Max(left, part.FromX), t = Math.Max(top, part.FromY), r = Math.Min(left + width, part.ToX), b = Math.Min(top + height, part.ToY);
            if (l >= r || t >= b)
            {
                continue;
            }

            // What was drawn before is under it: SDL would write the pixels first, then draw
            _artist.DrawOut(part.Plate);
            Sdl.SDL_FlushRenderer(_artist.Renderer);
            byte[] room = _artist.Room((r - l) * (b - t) * 4);
            for (int row = t; row < b; row++)
            {
                pixels.AsSpan((((row - top) * width) + l - left) * 4, (r - l) * 4).CopyTo(room.AsSpan((row - t) * (r - l) * 4));
            }

            isOpaque &= !isPlain || Alphas.Multiply(room.AsSpan(0, (r - l) * (b - t) * 4));
            part.Plate.Upload(l + part.OnX, t + part.OnY, r - l, b - t, room);
        }

        bool isAll = left <= 0 && top <= 0 && left + width >= _print.Width && top + height >= _print.Height;
        _print.IsOpaque = isOpaque && (isAll || _print.IsOpaque);
    }

    public override Pixels GetImageData(double x, double y, double width, double height)
    {
        Pixels pixels = new Pixels((int)width, (int)height);
        Read(pixels.Data.Data, pixels.Width, pixels.Height, (int)x, (int)y);
        Alphas.Divide(pixels.Data.Data);
        return pixels;
    }

    /// <summary>What is on the print there, colours multiplied by their alpha. Nothing outside of it.</summary>
    private void Read(byte[] pixels, int width, int height, int left, int top)
    {
        if (!_print.IsBlank)
        {
            _artist.Paint(_print);
        }

        for (int i = 0; i < _print.Parts.Length && !_print.IsBlank; i++)
        {
            ref Print.Part part = ref _print.Parts[i];
            int l = Math.Max(left, part.Left), t = Math.Max(top, part.Top), r = Math.Min(left + width, part.Right), b = Math.Min(top + height, part.Bottom);
            if (l < r && t < b)
            {
                _artist.DrawOut(part.Plate);
                _artist.ReadBack(part.Plate, l + part.OnX, t + part.OnY, r - l, b - t, pixels, (((t - top) * width) + l - left) * 4, width * 4);
            }
        }
    }

    // --- color and soft-light ---

    /// <summary>
    /// A rectangle under one of the blends no GPU has: what is there is read back,
    /// worked out and put again. For what is prepared once, never for a frame.
    /// </summary>
    private void BlendRect(double x, double y, double width, double height)
    {
        ClipShape? clip = Set.Clip as ClipShape;
        double alpha = (_fill >> 24) * Set.GlobalAlpha / 255;
        if (!Ready() || alpha <= 0 || !IsUpright)
        {
            return;
        }

        double x0 = AtX(x, y), y0 = AtY(x, y), x1 = AtX(x + width, y + height), y1 = AtY(x + width, y + height);
        int left = (int)Math.Clamp(Math.Floor(Math.Min(x0, x1) + 0.5), clip?.Left ?? 0, clip?.Right ?? _print.Width), top = (int)Math.Clamp(Math.Floor(Math.Min(y0, y1) + 0.5), clip?.Top ?? 0, clip?.Bottom ?? _print.Height);
        int right = (int)Math.Clamp(Math.Floor(Math.Max(x0, x1) + 0.5), left, clip?.Right ?? _print.Width), bottom = (int)Math.Clamp(Math.Floor(Math.Max(y0, y1) + 0.5), top, clip?.Bottom ?? _print.Height);
        if (left >= right || top >= bottom)
        {
            return;
        }

        byte[] pixels = new byte[(right - left) * (bottom - top) * 4];
        Read(pixels, right - left, bottom - top, left, top);
        Span<double> source = stackalloc double[3] { (_fill & 255) / 255.0, ((_fill >> 8) & 255) / 255.0, ((_fill >> 16) & 255) / 255.0 }, target = stackalloc double[3], made = stackalloc double[3];
        for (int i = 0; i < pixels.Length; i += 4)
        {
            double under = pixels[i + 3] / 255.0;
            for (int n = 0; n < 3; n++)
            {
                target[n] = under > 0 ? Math.Min(1, pixels[i + n] / 255.0 / under) : 0;
            }

            if (_blend == Blend.Colour)
            {
                Blends.Colour(source, target, made);
            }
            else
            {
                for (int n = 0; n < 3; n++)
                {
                    made[n] = Blends.SoftLight(source[n], target[n]);
                }
            }

            for (int n = 0; n < 3; n++)
            {
                double colour = (alpha * (1 - under) * source[n]) + (alpha * under * made[n]) + ((1 - alpha) * under * target[n]);
                pixels[i + n] = (byte)Math.Clamp(Math.Round(colour * 255), 0, 255);
            }

            pixels[i + 3] = (byte)Math.Round((alpha + (under * (1 - alpha))) * 255);
        }

        bool wasOpaque = _print.IsOpaque;
        Write(pixels, right - left, bottom - top, left, top, false);
        _print.IsOpaque = wasOpaque;
    }
}
