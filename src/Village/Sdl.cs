using System.Runtime.InteropServices;

namespace Village;

/// <summary>The part of SDL3 the game uses.</summary>
internal static unsafe class Sdl
{
    private const string Library = "SDL3";

    public const uint InitVideo = 0x20;
    public const uint InitGamepad = 0x2000;
    public const ulong WindowOpenGl = 2;
    public const uint EventQuit = 0x100;
    public const uint EventGamepadAdded = 0x653;
    public const uint PixelsRgba = 0x16762004;
    public const uint PixelsRgbx = 0x16561804;
    public const int AccessStatic = 0;
    public const int AccessTarget = 2;
    public const int ScaleNearest = 0;
    public const int ScaleLinear = 1;
    public const uint BlendNone = 0;
    public const uint BlendOver = 1;
    public const uint BlendAdd = 2;
    public const uint BlendMultiply = 4;

    [DllImport(Library)] public static extern void SDL_SetMainReady();
    [DllImport(Library)] public static extern byte SDL_Init(uint flags);
    [DllImport(Library)] public static extern void SDL_Quit();
    [DllImport(Library)] public static extern byte* SDL_GetError();
    [DllImport(Library)] public static extern nint SDL_CreateWindow(byte* title, int width, int height, ulong flags);
    [DllImport(Library)] public static extern nint SDL_CreateRenderer(nint window, byte* name);
    [DllImport(Library)] public static extern byte* SDL_GetRendererName(nint renderer);
    [DllImport(Library)] public static extern byte SDL_SetRenderVSync(nint renderer, int interval);
    [DllImport(Library)] public static extern byte SDL_GetCurrentRenderOutputSize(nint renderer, int* width, int* height);
    [DllImport(Library)] public static extern nint SDL_CreateTexture(nint renderer, uint format, int access, int width, int height);
    [DllImport(Library)] public static extern byte SDL_UpdateTexture(nint texture, SdlRect* rect, void* pixels, int pitch);
    [DllImport(Library)] public static extern byte SDL_SetTextureScaleMode(nint texture, int mode);
    [DllImport(Library)] public static extern byte SDL_SetTextureBlendMode(nint texture, uint mode);
    [DllImport(Library)] public static extern byte SDL_SetRenderTarget(nint renderer, nint texture);
    [DllImport(Library)] public static extern byte SDL_SetRenderDrawColor(nint renderer, byte red, byte green, byte blue, byte alpha);
    [DllImport(Library)] public static extern byte SDL_RenderClear(nint renderer);
    [DllImport(Library)] public static extern byte SDL_RenderGeometry(nint renderer, nint texture, Vertex* vertices, int vertexCount, int* indices, int indexCount);
    [DllImport(Library)] public static extern byte SDL_RenderPresent(nint renderer);
    [DllImport(Library)] public static extern byte SDL_PollEvent(SdlEvent* next);
    [DllImport(Library)] public static extern nint SDL_OpenGamepad(uint id);
    [DllImport(Library)] public static extern byte SDL_GetGamepadButton(nint gamepad, int button);
    [DllImport(Library)] public static extern short SDL_GetGamepadAxis(nint gamepad, int axis);
    [DllImport(Library)] public static extern ulong SDL_GetTicksNS();

    /// <summary>Stops the game with SDL's reason when a call failed.</summary>
    public static void Check(bool worked, string what)
    {
        if (!worked)
        {
            throw new InvalidOperationException($"{what}: {Marshal.PtrToStringUTF8((nint)SDL_GetError())}");
        }
    }
}

[StructLayout(LayoutKind.Sequential)]
internal struct SdlRect
{
    public int X, Y, Width, Height;
}

/// <summary>An SDL_Vertex.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct Vertex
{
    public float X, Y, Red, Green, Blue, Alpha, U, V;
}

/// <summary>An SDL_Event: its type, and the joystick of the events that have one.</summary>
[StructLayout(LayoutKind.Explicit, Size = 128)]
internal struct SdlEvent
{
    [FieldOffset(0)] public uint Type;
    [FieldOffset(16)] public uint Which;
    [FieldOffset(0)] private readonly ulong _aligned;
}

/// <summary>The buttons of a gamepad, by their place: South is Cross on a Vita.</summary>
internal static class Pad
{
    public const int South = 0, East = 1, West = 2, North = 3, Back = 4, Start = 6;
    public const int LeftShoulder = 9, RightShoulder = 10, Up = 11, Down = 12, Left = 13, Right = 14;
    public const int AxisX = 0, AxisY = 1;
}
