using System;
using System.Runtime.InteropServices;

namespace Village;

/// <summary>The part of SDL3 the artist draws with. The window, the buttons and the end of a frame are the program's.</summary>
internal static unsafe class Sdl
{
    private const string Library = "SDL3";

    /// <summary>Red, green, blue and alpha, a byte each, in that order in memory.</summary>
    public const uint Rgba = 0x16762004;
    public const int AccessStatic = 0, AccessTarget = 2;
    public const int Nearest = 0, Linear = 1;
    public const int Clamp = 1;

    // What every renderer has to have, all of them for colours already multiplied by their alpha
    public const uint BlendNone = 0, BlendOver = 0x10, BlendAdd = 0x20, BlendMultiply = 8;

    // The factors and the operations of a blend of one's own
    public const int Zero = 1, One = 2, OneMinusSourceColour = 4, SourceAlpha = 5, OneMinusSourceAlpha = 6, TargetColour = 7, TargetAlpha = 9, OneMinusTargetAlpha = 10;
    public const int Plus = 1, Minus = 2, Largest = 5;

    [DllImport(Library)] public static extern byte* SDL_GetError();
    [DllImport(Library)] public static extern uint SDL_ComposeCustomBlendMode(int sourceColour, int targetColour, int colourOperation, int sourceAlpha, int targetAlpha, int alphaOperation);
    [DllImport(Library)] public static extern byte SDL_GetCurrentRenderOutputSize(nint renderer, int* width, int* height);
    [DllImport(Library)] public static extern nint SDL_CreateTexture(nint renderer, uint format, int access, int width, int height);
    [DllImport(Library)] public static extern void SDL_DestroyTexture(nint texture);
    [DllImport(Library)] public static extern byte SDL_UpdateTexture(nint texture, Rect* rect, void* pixels, int pitch);
    [DllImport(Library)] public static extern byte SDL_SetTextureScaleMode(nint texture, int mode);
    [DllImport(Library)] public static extern byte SDL_SetTextureBlendMode(nint texture, uint mode);
    [DllImport(Library)] public static extern byte SDL_SetRenderTarget(nint renderer, nint texture);
    [DllImport(Library)] public static extern byte SDL_SetRenderClipRect(nint renderer, Rect* rect);
    [DllImport(Library)] public static extern byte SDL_SetRenderTextureAddressMode(nint renderer, int across, int down);
    [DllImport(Library)] public static extern byte SDL_SetRenderDrawColor(nint renderer, byte red, byte green, byte blue, byte alpha);
    [DllImport(Library)] public static extern byte SDL_RenderClear(nint renderer);
    [DllImport(Library)] public static extern byte SDL_RenderGeometry(nint renderer, nint texture, Vertex* vertices, int vertexCount, int* indices, int indexCount);
    [DllImport(Library)] public static extern Image* SDL_RenderReadPixels(nint renderer, Rect* rect);
    [DllImport(Library)] public static extern Image* SDL_ConvertSurface(Image* surface, uint format);
    [DllImport(Library)] public static extern void SDL_DestroySurface(Image* surface);
    [DllImport(Library)] public static extern byte SDL_FlushRenderer(nint renderer);

#if CTR
    // What the SDL of a 3DS (Ctr/sdl.c) does better when it is told more
    [DllImport(Library)] private static extern byte village_update_unseen(nint texture, Rect* rect, void* pixels, int pitch);
    [DllImport(Library)] private static extern byte village_load(Vertex* vertices, int count);
    [DllImport(Library)] private static extern byte village_draw(nint texture, int* indices, int count);

    /// <summary>Pixels for a place no drawing reads: nothing to wait for.</summary>
    public static byte UpdateUnseen(nint texture, Rect* rect, void* pixels, int pitch) => village_update_unseen(texture, rect, pixels, pitch);

    /// <summary>The vertices of the drawings to come: sent once, not with each.</summary>
    public static void Load(Vertex* vertices, int count) => Check(village_load(vertices, count) != 0, "the corners");

    public static byte Draw(nint renderer, nint texture, Vertex* vertices, int vertexCount, int* indices, int indexCount) => village_draw(texture, indices, indexCount);
#else
    public static byte UpdateUnseen(nint texture, Rect* rect, void* pixels, int pitch) => SDL_UpdateTexture(texture, rect, pixels, pitch);

    public static void Load(Vertex* vertices, int count) { }

    public static byte Draw(nint renderer, nint texture, Vertex* vertices, int vertexCount, int* indices, int indexCount) => SDL_RenderGeometry(renderer, texture, vertices, vertexCount, indices, indexCount);
#endif

    /// <summary>Stops there with SDL's reason when a call failed.</summary>
    public static void Check(bool worked, string what)
    {
        if (!worked)
        {
            throw new InvalidOperationException(what + ": " + Marshal.PtrToStringUTF8((nint)SDL_GetError()));
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Rect
    {
        public int X, Y, Width, Height;
    }

    /// <summary>An SDL_Vertex. Its colour is multiplied by its alpha already, as all there is on a texture.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct Vertex
    {
        public float X, Y, Red, Green, Blue, Alpha, U, V;
    }

    /// <summary>The head of an SDL_Surface.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct Image
    {
        public uint Flags, Format;
        public int Width, Height, Pitch;
        public byte* Pixels;
    }
}
