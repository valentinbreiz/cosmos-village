using System.Runtime.InteropServices;

namespace Village;

/// <summary>
/// Gathers rectangles that share a texture and a blend mode, and hands them to
/// SDL at once. Its memory is taken once: a picture of the screen allocates nothing.
/// </summary>
internal sealed unsafe class Batch
{
    private const int Most = 2048;

    private readonly nint _renderer;
    private readonly Vertex* _vertices = (Vertex*)NativeMemory.Alloc(Most * 4, (nuint)sizeof(Vertex));
    private readonly int* _indices = (int*)NativeMemory.Alloc(Most * 6, sizeof(int));
    private int _count;
    private nint _texture;
    private uint _blend;
    private float _width = 1, _height = 1;

    /// <summary>Rectangles and calls to SDL since <see cref="Begin"/>.</summary>
    public int Quads, Calls;

    public Batch(nint renderer)
    {
        _renderer = renderer;
        for (int n = 0; n < Most; n++)
        {
            int* at = _indices + (n * 6);
            at[0] = n * 4;
            at[1] = at[3] = (n * 4) + 1;
            at[2] = at[5] = (n * 4) + 2;
            at[4] = (n * 4) + 3;
        }
    }

    public void Begin() => Quads = Calls = 0;

    /// <summary>What the next rectangles are cut from, and how they are laid.</summary>
    public void Use(nint texture, float width, float height, uint blend)
    {
        if (texture == _texture && blend == _blend)
        {
            return;
        }

        Flush();
        _texture = texture;
        _blend = blend;
        _width = 1 / width;
        _height = 1 / height;
        Sdl.SDL_SetTextureBlendMode(texture, blend);
    }

    public void Add(float sx, float sy, float sw, float sh, float x, float y, float w, float h, float red = 1, float green = 1, float blue = 1, float alpha = 1)
    {
        if (_count == Most)
        {
            Flush();
        }

        float u0 = sx * _width, v0 = sy * _height, u1 = (sx + sw) * _width, v1 = (sy + sh) * _height;
        Vertex* at = _vertices + (_count++ * 4);
        at[0] = new Vertex { X = x, Y = y, Red = red, Green = green, Blue = blue, Alpha = alpha, U = u0, V = v0 };
        at[1] = new Vertex { X = x + w, Y = y, Red = red, Green = green, Blue = blue, Alpha = alpha, U = u1, V = v0 };
        at[2] = new Vertex { X = x, Y = y + h, Red = red, Green = green, Blue = blue, Alpha = alpha, U = u0, V = v1 };
        at[3] = new Vertex { X = x + w, Y = y + h, Red = red, Green = green, Blue = blue, Alpha = alpha, U = u1, V = v1 };
    }

    public void Flush()
    {
        if (_count == 0)
        {
            return;
        }

        Sdl.Check(Sdl.SDL_RenderGeometry(_renderer, _texture, _vertices, _count * 4, _indices, _count * 6) != 0, "drawing");
        Quads += _count;
        Calls++;
        _count = 0;
    }
}
