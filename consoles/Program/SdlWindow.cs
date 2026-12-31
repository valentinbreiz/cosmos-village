using System;
using System.Runtime.InteropServices;

namespace Village;

/// <summary>The part of SDL3 the program itself uses: the window, the gamepad, the fingers. What draws is in Artist/Sdl.cs.</summary>
internal static unsafe class SdlWindow
{
    private const string Library = "SDL3";

    public const uint InitVideo = 0x20, InitGamepad = 0x2000;
    public const ulong OpenGl = 2;
    public const uint Quit = 0x100, GamepadAdded = 0x653, GamepadRemoved = 0x654, FingerDown = 0x700, FingerUp = 0x701, FingerMotion = 0x702, FingerCanceled = 0x703;

    [DllImport(Library)] public static extern void SDL_SetMainReady();
    [DllImport(Library)] public static extern byte SDL_SetHint(byte* name, byte* value);
    [DllImport(Library)] public static extern byte SDL_Init(uint flags);
    [DllImport(Library)] public static extern void SDL_Quit();
    [DllImport(Library)] public static extern byte* SDL_GetError();
    [DllImport(Library)] public static extern nint SDL_CreateWindow(byte* title, int width, int height, ulong flags);
    [DllImport(Library)] public static extern nint SDL_CreateRenderer(nint window, byte* name);
    [DllImport(Library)] public static extern byte* SDL_GetRendererName(nint renderer);
    [DllImport(Library)] public static extern byte SDL_SetRenderVSync(nint renderer, int interval);
    [DllImport(Library)] public static extern byte SDL_GetCurrentRenderOutputSize(nint renderer, int* width, int* height);
    [DllImport(Library)] public static extern byte SDL_RenderPresent(nint renderer);
    [DllImport(Library)] public static extern byte SDL_PollEvent(Event* next);
    [DllImport(Library)] public static extern nint SDL_OpenGamepad(uint id);
    [DllImport(Library)] public static extern void SDL_CloseGamepad(nint gamepad);
    [DllImport(Library)] public static extern byte SDL_GetGamepadButton(nint gamepad, int button);
    [DllImport(Library)] public static extern short SDL_GetGamepadAxis(nint gamepad, int axis);

    /// <summary>Stops the game with SDL's reason when a call failed.</summary>
    public static void Check(bool worked, string what)
    {
        if (!worked)
        {
            throw new InvalidOperationException($"{what}: {Marshal.PtrToStringUTF8((nint)SDL_GetError())}");
        }
    }

    /// <summary>An SDL_Event: its type, then what a gamepad's and a finger's have.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 128)]
    public struct Event
    {
        [FieldOffset(0)] public uint Type;
        [FieldOffset(16)] public uint Which;
        [FieldOffset(24)] public ulong Finger;
        /// <summary>Where the finger is, from 0 to 1.</summary>
        [FieldOffset(32)] public float X;
        [FieldOffset(36)] public float Y;
        [FieldOffset(0)] private readonly ulong _aligned;
    }
}
