using System;

namespace Village;

/// <summary>The ways of globalCompositeOperation, and those the artist adds for itself.</summary>
internal enum Blend : byte
{
    Over, Lighter, Multiply, Screen, Lighten, SourceIn, SourceOut, SourceAtop, UnderIt, KeepIn, KeepOut, KeepAtop, Xor, Copy,
    /// <summary>Worked out by the processor.</summary>
    Colour, SoftLight,
    /// <summary>Whole pixels put back to nothing: any renderer can do that, not all can take away by an alpha.</summary>
    Erase,
    /// <summary>What multiply still adds where the target is not opaque.</summary>
    MultiplyRest,
    /// <summary>Lighten with something that is not opaque: in three steps, beside the target (Plate.Flush).</summary>
    LightenPart,
    /// <summary>What lighten in part still has to do where the target is not opaque: its alpha.</summary>
    LightenRest,
    /// <summary>The first of those steps: what is lighter in the source than in the target.</summary>
    LighterBy,
}

/// <summary>
/// The blend modes of the GPU, for colours multiplied by their alpha. A renderer
/// may refuse one (SDL's of the Vita takes none of one's own): the nearest that
/// all of them have stands for it. For screen that is a sum, too bright where the
/// two are. For lighten, the source laid over the target, but hiding only a part
/// of it: a little too bright in the dark, and hardly a hole in the light.
/// </summary>
internal static class Blends
{
    private const int Count = (int)Blend.LighterBy + 1;
    private static readonly uint[] s_modes = new uint[Count];

    /// <summary>Whether that renderer can keep the lighter of two, and take one from the other: lighten needs both.</summary>
    public static bool CanLighten { get; private set; }

    /// <summary>How much of what is under it a lighten hides, where it is laid over it.</summary>
    public static float Veil => CanLighten ? 1 : 0.6f;

    public static uint Mode(Blend way) => s_modes[(int)way];

    /// <summary>Asks the renderer what it can do, with a texture of its own to try on.</summary>
    public static void Learn(nint texture)
    {
        Set(texture, Blend.Over, Sdl.One, Sdl.OneMinusSourceAlpha, Sdl.Plus, Sdl.BlendOver);
        Set(texture, Blend.Lighter, Sdl.One, Sdl.One, Sdl.Plus, Sdl.BlendAdd);
        Set(texture, Blend.Screen, Sdl.One, Sdl.OneMinusSourceColour, Sdl.Plus, Sdl.BlendAdd);
        bool hasLargest = Set(texture, Blend.Lighten, Sdl.One, Sdl.One, Sdl.Largest, Sdl.BlendOver);
        Set(texture, Blend.SourceIn, Sdl.TargetAlpha, Sdl.Zero, Sdl.Plus, Sdl.BlendNone);
        Set(texture, Blend.SourceOut, Sdl.OneMinusTargetAlpha, Sdl.Zero, Sdl.Plus, Sdl.BlendNone);
        Set(texture, Blend.SourceAtop, Sdl.TargetAlpha, Sdl.OneMinusSourceAlpha, Sdl.Plus, Sdl.BlendOver);
        Set(texture, Blend.UnderIt, Sdl.OneMinusTargetAlpha, Sdl.One, Sdl.Plus, Sdl.BlendOver);
        Set(texture, Blend.KeepIn, Sdl.Zero, Sdl.SourceAlpha, Sdl.Plus, Sdl.BlendMultiply);
        Set(texture, Blend.KeepOut, Sdl.Zero, Sdl.OneMinusSourceAlpha, Sdl.Plus, Sdl.BlendOver);
        Set(texture, Blend.KeepAtop, Sdl.OneMinusTargetAlpha, Sdl.SourceAlpha, Sdl.Plus, Sdl.BlendOver);
        Set(texture, Blend.Xor, Sdl.OneMinusTargetAlpha, Sdl.OneMinusSourceAlpha, Sdl.Plus, Sdl.BlendOver);
        Set(texture, Blend.MultiplyRest, Sdl.OneMinusTargetAlpha, Sdl.One, Sdl.Plus, Sdl.BlendAdd);
        s_modes[(int)Blend.Copy] = s_modes[(int)Blend.Erase] = Sdl.BlendNone;
        s_modes[(int)Blend.Multiply] = Sdl.BlendMultiply;
        // The alpha of what is beside the target stays 0, so that adding it changes no alpha
        uint lighterBy = Sdl.SDL_ComposeCustomBlendMode(Sdl.One, Sdl.SourceAlpha, Sdl.Minus, Sdl.Zero, Sdl.Zero, Sdl.Plus);
        CanLighten = hasLargest && Sdl.SDL_SetTextureBlendMode(texture, lighterBy) != 0;
        s_modes[(int)Blend.LighterBy] = lighterBy;
        s_modes[(int)Blend.Lighten] = CanLighten ? s_modes[(int)Blend.Lighten] : Sdl.BlendOver;
        s_modes[(int)Blend.LightenPart] = CanLighten ? s_modes[(int)Blend.Lighter] : Sdl.BlendOver;
        uint rest = Sdl.SDL_ComposeCustomBlendMode(Sdl.Zero, Sdl.One, Sdl.Plus, Sdl.OneMinusTargetAlpha, Sdl.One, Sdl.Plus);
        s_modes[(int)Blend.LightenRest] = Sdl.SDL_SetTextureBlendMode(texture, rest) != 0 ? rest : Sdl.BlendAdd;
    }

    private static bool Set(nint texture, Blend way, int source, int target, int operation, uint otherwise)
    {
        uint mode = Sdl.SDL_ComposeCustomBlendMode(source, target, operation, source == Sdl.TargetColour ? Sdl.TargetAlpha : source, target == Sdl.OneMinusSourceColour ? Sdl.OneMinusSourceAlpha : target, operation);
        bool isTaken = Sdl.SDL_SetTextureBlendMode(texture, mode) != 0;
        s_modes[(int)way] = isTaken ? mode : otherwise;
        return isTaken;
    }

    /// <summary>The way of that name, or false: a browser then keeps the one it had.</summary>
    public static bool Read(string name, out Blend way)
    {
        way = name switch
        {
            "source-over" => Blend.Over,
            "lighter" => Blend.Lighter,
            "multiply" => Blend.Multiply,
            "screen" => Blend.Screen,
            "lighten" => Blend.Lighten,
            "source-in" => Blend.SourceIn,
            "source-out" => Blend.SourceOut,
            "source-atop" => Blend.SourceAtop,
            "destination-over" => Blend.UnderIt,
            "destination-in" => Blend.KeepIn,
            "destination-out" => Blend.KeepOut,
            "destination-atop" => Blend.KeepAtop,
            "xor" => Blend.Xor,
            "copy" => Blend.Copy,
            "color" => Blend.Colour,
            "soft-light" => Blend.SoftLight,
            _ => Blend.LighterBy,
        };
        return way != Blend.LighterBy;
    }

    /// <summary>Whether it changes the canvas where nothing is drawn too: all that is outside is gone.</summary>
    public static bool IsWhole(Blend way) => way is Blend.Copy or Blend.SourceIn or Blend.SourceOut or Blend.KeepIn or Blend.KeepAtop;

    /// <summary>Whether an opaque target may be left with holes in it.</summary>
    public static bool MayOpen(Blend way) => IsWhole(way) || way is Blend.KeepOut or Blend.Xor;

    // --- by the processor, one pixel at a time: colours from 0 to 1, not multiplied ---

    /// <summary>The colour of one, the light of the other (the formulas of the W3C's Compositing and Blending).</summary>
    public static void Colour(ReadOnlySpan<double> source, ReadOnlySpan<double> target, Span<double> made)
    {
        double lack = Light(target) - Light(source);
        made[0] = source[0] + lack;
        made[1] = source[1] + lack;
        made[2] = source[2] + lack;
        double light = Light(made), least = Math.Min(made[0], Math.Min(made[1], made[2])), most = Math.Max(made[0], Math.Max(made[1], made[2]));
        for (int i = 0; i < 3; i++)
        {
            if (least < 0)
            {
                made[i] = light + ((made[i] - light) * light / (light - least));
            }

            if (most > 1)
            {
                made[i] = light + ((made[i] - light) * (1 - light) / (most - light));
            }
        }
    }

    private static double Light(ReadOnlySpan<double> colour) => (0.3 * colour[0]) + (0.59 * colour[1]) + (0.11 * colour[2]);

    public static double SoftLight(double source, double target)
    {
        if (source <= 0.5)
        {
            return target - ((1 - (2 * source)) * target * (1 - target));
        }

        double curve = target <= 0.25 ? ((((16 * target) - 12) * target) + 4) * target : Math.Sqrt(target);
        return target + (((2 * source) - 1) * (curve - target));
    }
}
