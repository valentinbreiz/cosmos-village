using System;
using System.Linq;
using System.Collections.Generic;
using System.Numerics;

namespace Village;

/// <summary>
/// Draws the game with SDL's renderer. What the canvases are asked waits, each
/// plate with its own, until somebody needs it: the screen is then drawn in one
/// go, after all that is drawn on it.
/// </summary>
public sealed unsafe partial class SdlArtist : IArtist
{
    private const int Slots = 64, PageSide = 1024, LookedAtEachFrame = 24, StripRows = 64;

    private readonly Plate?[] _waiting = new Plate?[Slots];
    private ulong _taken;
    private Plate? _aimed;
    private bool _isAimed;
    private Plate? _beside;
    private readonly List<SharedPage> _pages = new List<SharedPage>();
    private readonly List<Print> _prints = new List<Print>();
    private int _looked;
    private readonly Sdl.Vertex[] _corners = new Sdl.Vertex[4];
    private readonly int[] _square = { 0, 1, 2, 0, 2, 3 };
    /// <summary>Corners of triangles laid some at a time, and their order, which is the one they are in.</summary>
    private readonly Sdl.Vertex[] _some = new Sdl.Vertex[96];
    private readonly int[] _order = Enumerable.Range(0, 96).ToArray();

    internal readonly nint Renderer;
    internal readonly Coverage Coverage = new Coverage();
    internal readonly Nib Nib = new Nib();
    internal readonly Outline Dashed = new Outline();
    internal readonly Ink Ink;
    internal readonly Ramps Ramps;
    internal readonly Letters Letters;
    internal readonly Brush Brush;
    /// <summary>The indices of a call whose drawings came apart.</summary>
    internal int[] Gathered = new int[1024];
    /// <summary>
    /// What the largest plate that was given up waited in, for the next one: a panel that opens and closes would have
    /// arrays too large to be moved made each time, and a 3DS gives the runtime more and more of its memory for them.
    /// </summary>
    internal Sdl.Vertex[] SpareVertices = Array.Empty<Sdl.Vertex>();
    internal int[] SpareIndices = Array.Empty<int>();

    /// <summary>The artwork in use, and the grounds, where little is kept (Textures.KeepsLittle).</summary>
    private Patches? _artwork, _grounds;
    /// <summary>Which frame it is.</summary>
    internal int Turn { get; private set; }

    // Since the last frame was shown
    internal int DrawCalls, Triangles, TargetChanges, TexturesMade, BytesUploaded, PartsMade;

    /// <summary>Counters of the last frame, and of what was prepared before it.</summary>
    public int LastDrawCalls { get; private set; }
    public int LastTriangles { get; private set; }
    public int LastTargetChanges { get; private set; }
    public int LastTexturesMade { get; private set; }
    public int LastBytesUploaded { get; private set; }
    public int LastPartsMade { get; private set; }
    /// <summary>The memory of all textures there are now.</summary>
    public long TextureBytes { get; internal set; }

    /// <summary>`renderer`: an SDL_Renderer, of a window that is open. `fontsFolder`: where the TTF files are.</summary>
    public SdlArtist(nint renderer, string fontsFolder)
    {
        Renderer = renderer;
        // Said once: else SDL looks at every corner of every call for one that repeats its texture
        Sdl.SDL_SetRenderTextureAddressMode(renderer, Sdl.Clamp, Sdl.Clamp);
        Ink = new Ink(this);
        Blends.Learn(Ink.Plate.Texture);
        Ramps = new Ramps(Ink);
        Letters = new Letters(this, fontsFolder);
        Brush = new Brush(this);
    }

    public override string ToString() =>
        LastDrawCalls + " calls, " + LastTriangles + " triangles, " + LastTargetChanges + " targets, " + LastTexturesMade + " textures made, " + LastBytesUploaded + " bytes sent" + (Textures.KeepsLittle ? ", " + LastPartsMade + " parts made" : "");

    // --- the frame ---

    /// <summary>Before the game draws a frame.</summary>
    public void Begin()
    {
        Turn++;
        for (int i = 0; i < LookedAtEachFrame && _prints.Count > 0; i++)
        {
            _looked = _looked + 1 < _prints.Count ? _looked + 1 : 0;
            EmptyIfLeft(_looked);
        }
    }

    /// <summary>Gives back what that print has when nobody has its picture any more.</summary>
    private void EmptyIfLeft(int index)
    {
        Print print = _prints[index];
        if (print.Owner.Target == null)
        {
            print.Owner.Free();
            _prints[index] = _prints[_prints.Count - 1];
            _prints.RemoveAt(_prints.Count - 1);
            Empty(print);
        }
    }

    /// <summary>There is no room for one more texture: those of the pictures nobody has any more go now, however long that takes.</summary>
    internal void MakeRoom()
    {
        GC.Collect();
        for (int i = _prints.Count - 1; i >= 0; i--)
        {
            EmptyIfLeft(i);
        }
    }

    /// <summary>After it: all is drawn out, and the screen is ready to be presented.</summary>
    public void Show()
    {
        Print? screen = Stage.Screen?.Backing as Print;
        for (int i = 0; i < Slots; i++)
        {
            if (_waiting[i] != null && (screen == null || !IsOf(screen, _waiting[i]!)))
            {
                DrawOut(_waiting[i]!);
            }
        }

        DrawOutAll();
        int width, height;
        Aim(null);
        Sdl.Check(Sdl.SDL_GetCurrentRenderOutputSize(Renderer, &width, &height) != 0, "the size of the screen");
        Sdl.SDL_SetRenderDrawColor(Renderer, 0, 0, 0, 255);
        Sdl.SDL_RenderClear(Renderer);
        if (screen != null && !screen.IsBlank)
        {
            Present(screen, (float)width / screen.Width, (float)height / screen.Height);
        }

        Sdl.SDL_FlushRenderer(Renderer);
        (LastDrawCalls, LastTriangles, LastTargetChanges, LastTexturesMade, LastBytesUploaded, LastPartsMade) = (DrawCalls, Triangles, TargetChanges, TexturesMade, BytesUploaded, PartsMade);
        (DrawCalls, Triangles, TargetChanges, TexturesMade, BytesUploaded, PartsMade) = (0, 0, 0, 0, 0, 0);
    }

    private static bool IsOf(Print print, Plate plate)
    {
        for (int i = 0; i < print.Parts.Length; i++)
        {
            if (print.Parts[i].Plate == plate)
            {
                return true;
            }
        }

        return false;
    }

    private void Present(Print screen, float across, float down)
    {
        for (int i = 0; i < screen.Parts.Length; i++)
        {
            ref Print.Part part = ref screen.Parts[i];
            Plate plate = part.Plate;
            float u0 = (float)(part.Left + part.OnX) / plate.Width, v0 = (float)(part.Top + part.OnY) / plate.Height;
            float u1 = (float)(part.Right + part.OnX) / plate.Width, v1 = (float)(part.Bottom + part.OnY) / plate.Height;
            plate.Set(Blend.Copy, across != 1 || down != 1);
            Square(plate, part.Left * across, part.Top * down, part.Right * across, part.Bottom * down, u0, v0, u1, v1);
        }
    }

    // --- what waits, and in which order it is drawn out ---

    /// <summary>That plate has something waiting from now on.</summary>
    internal void Wake(Plate plate)
    {
        if (plate.Slot >= 0)
        {
            return;
        }

        if (_taken == ulong.MaxValue)
        {
            DrawOutAll();
        }

        plate.Slot = BitOperations.TrailingZeroCount(~_taken);
        _taken |= 1UL << plate.Slot;
        _waiting[plate.Slot] = plate;
    }

    /// <summary>
    /// What waits on `by` will read that print. If the print itself still waits, it
    /// is drawn out just before; at once when it waits for others in its turn, so
    /// that two plates never wait for one another.
    /// </summary>
    internal void Read(Plate by, Print of)
    {
        for (int i = 0; i < of.Parts.Length; i++)
        {
            Plate its = of.Parts[i].Plate;
            if (!of.Parts[i].IsWaiting)
            {
                continue;
            }

            if (its.ReadsWaiting || by.IsAwaited)
            {
                DrawOut(its);
            }
            else
            {
                its.IsAwaited = true;
                by.ReadsWaiting = true;
            }
        }

        Wake(by);
        ulong mine = 1UL << by.Slot;
        if ((of.Readers & mine) == 0)
        {
            of.Readers |= mine;
            by.Reads.Add(of);
        }
    }

    internal void DrawOut(Plate plate)
    {
        if (plate.Slot < 0)
        {
            return;
        }

        if (plate.ReadsWaiting)
        {
            for (int i = 0; i < plate.Reads.Count; i++)
            {
                Print read = plate.Reads[i];
                for (int n = 0; n < read.Parts.Length; n++)
                {
                    if (read.Parts[n].IsWaiting && read.Parts[n].Plate != plate)
                    {
                        DrawOut(read.Parts[n].Plate);
                    }
                }
            }
        }

        Ink.Send();
        plate.Flush();
        _taken &= ~(1UL << plate.Slot);
        _waiting[plate.Slot] = null;
        plate.Slot = -1;
    }

    /// <summary>A print is about to change: whoever still has to read it as it was does so now.</summary>
    internal void DrawOutReaders(Print print)
    {
        while (print.Readers != 0)
        {
            int slot = BitOperations.TrailingZeroCount(print.Readers);
            Plate? reader = _waiting[slot];
            if (reader == null)
            {
                print.Readers &= ~(1UL << slot);
                continue;
            }

            DrawOut(reader);
        }
    }

    internal void DrawOutAll()
    {
        for (int i = 0; i < Slots; i++)
        {
            if (_waiting[i] != null)
            {
                DrawOut(_waiting[i]!);
            }
        }
    }

    /// <summary>What is drawn from now on goes on that plate, or without one on the screen.</summary>
    internal void Aim(Plate? plate)
    {
        if (_isAimed && _aimed == plate)
        {
            return;
        }

        (_aimed, _isAimed) = (plate, true);
        Sdl.Check(Sdl.SDL_SetRenderTarget(Renderer, plate == null ? 0 : plate.Texture) != 0, "a target");
        TargetChanges++;
    }

    /// <summary>A plate to work on beside another, at least as large.</summary>
    internal Plate Beside(int width, int height)
    {
        if (_beside == null || _beside.Width < width || _beside.Height < height)
        {
            (width, height) = (Math.Max(width, _beside?.Width ?? 0), Math.Max(height, _beside?.Height ?? 0));
            _beside?.Destroy();
            _beside = new Plate(this, Textures.Side(width), Textures.Side(height), true);
        }

        return _beside;
    }

    /// <summary>These pixels of a plate at the same place of the one aimed at, now.</summary>
    internal void Lay(Plate plate, Blend way, int left, int top, int right, int bottom)
    {
        plate.Set(way, false);
        Square(plate, left, top, right, bottom, (float)left / plate.Width, (float)top / plate.Height, (float)right / plate.Width, (float)bottom / plate.Height);
    }

    /// <summary>The pixels of a plate that these triangles cover, at the same place of the one aimed at, now.</summary>
    internal void LayWhere(Plate plate, Sdl.Vertex[] vertices, ReadOnlySpan<int> indices)
    {
        fixed (Sdl.Vertex* corners = _some)
        fixed (int* order = _order)
        {
            for (int from = 0; from < indices.Length; from += _some.Length)
            {
                int count = Math.Min(_some.Length, indices.Length - from);
                for (int i = 0; i < count; i++)
                {
                    ref Sdl.Vertex corner = ref vertices[indices[from + i]];
                    corners[i] = new Sdl.Vertex { X = corner.X, Y = corner.Y, Red = 1, Green = 1, Blue = 1, Alpha = 1, U = corner.X / plate.Width, V = corner.Y / plate.Height };
                }

                Sdl.Check(Sdl.SDL_RenderGeometry(Renderer, plate.Texture, corners, count, order, count) != 0, "a drawing");
                DrawCalls++;
                Triangles += count / 3;
            }
        }
    }

    private void Square(Plate plate, float x0, float y0, float x1, float y1, float u0, float v0, float u1, float v1)
    {
        Sdl.Vertex corner = new Sdl.Vertex { X = x0, Y = y0, Red = 1, Green = 1, Blue = 1, Alpha = 1, U = u0, V = v0 };
        _corners[0] = corner;
        (corner.X, corner.U) = (x1, u1);
        _corners[1] = corner;
        (corner.Y, corner.V) = (y1, v1);
        _corners[2] = corner;
        (corner.X, corner.U) = (x0, u0);
        _corners[3] = corner;
        fixed (Sdl.Vertex* corners = _corners)
        fixed (int* square = _square)
        {
            Sdl.Check(Sdl.SDL_RenderGeometry(Renderer, plate.Texture, corners, 4, square, 6) != 0, "a drawing");
        }

        DrawCalls++;
        Triangles += 2;
    }

    private byte[] _room = Array.Empty<byte>();

    /// <summary>Room for pixels on their way to a texture, for the time of a call.</summary>
    internal byte[] Room(int size)
    {
        if (_room.Length < size)
        {
            _room = new byte[size];
        }

        return _room;
    }

    /// <summary>Pixels of a plate, on which nothing waits, into an array: from `at`, a row each `pitch` bytes.</summary>
    internal void ReadBack(Plate plate, int x, int y, int width, int height, Span<byte> to, int at, int pitch)
    {
        Aim(plate);
        Sdl.Rect from = new Sdl.Rect { X = x, Y = y, Width = width, Height = height };
        Sdl.Image* image = Sdl.SDL_RenderReadPixels(Renderer, &from);
        Sdl.Check(image != null, "the pixels of a target");
        if (image->Format != Sdl.Rgba)
        {
            // SDL's software renderer has its own order of red, green and blue
            Sdl.Image* other = Sdl.SDL_ConvertSurface(image, Sdl.Rgba);
            Sdl.SDL_DestroySurface(image);
            Sdl.Check(other != null, "the pixels of a target");
            image = other;
        }

        try
        {
            if (image->Width != width || image->Height != height)
            {
                throw new InvalidOperationException("the pixels of a target are not as they were asked");
            }

            for (int row = 0; row < height; row++)
            {
                new ReadOnlySpan<byte>(image->Pixels + (row * image->Pitch), width * 4).CopyTo(to.Slice(at + (row * pitch)));
            }
        }
        finally
        {
            Sdl.SDL_DestroySurface(image);
        }
    }
}
