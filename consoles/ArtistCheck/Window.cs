using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Village;

/// <summary>A renderer of SDL with no window anybody could see.</summary>
internal static unsafe class Window
{
    private const string Library = "SDL3";
    [DllImport(Library)] private static extern byte SDL_Init(uint flags);
    [DllImport(Library)] private static extern nint SDL_CreateWindow(byte* title, int width, int height, ulong flags);
    [DllImport(Library)] private static extern nint SDL_CreateRenderer(nint window, byte* name);
    [DllImport(Library)] private static extern byte* SDL_GetRendererName(nint renderer);
    [DllImport(Library)] private static extern byte SDL_RenderPresent(nint renderer);
    [DllImport(Library)] private static extern byte* SDL_GetCurrentVideoDriver();

    private static nint s_renderer;

    /// <summary>The directory of the consoles.</summary>
    public static string Root { get; private set; } = "";

    public static nint Open(string name, int width, int height)
    {
        Root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(Root, "ARTIST.md")))
        {
            Root = Path.GetDirectoryName(Root.TrimEnd('/')) ?? throw new InvalidOperationException("consoles is not above the program");
        }

        NativeLibrary.SetDllImportResolver(typeof(Window).Assembly, (library, _, _) => library == Library ? NativeLibrary.Load(Path.Combine(Root, "../kit/sdl3-linux/lib/libSDL3.so")) : 0);
        Sdl.Check(SDL_Init(0x20) != 0, "SDL");
        string driver = Marshal.PtrToStringUTF8((nint)SDL_GetCurrentVideoDriver()) ?? "";
        if (driver != "offscreen")
        {
            throw new InvalidOperationException("not without a window: " + driver);
        }

        nint window;
        fixed (byte* title = "check"u8)
        {
            window = SDL_CreateWindow(title, width, height, 2);
        }

        Sdl.Check(window != 0, "the window");
        nint asked = Marshal.StringToCoTaskMemUTF8(name);
        s_renderer = SDL_CreateRenderer(window, (byte*)asked);
        Sdl.Check(s_renderer != 0, "the renderer");
        Console.WriteLine("renderer: " + Marshal.PtrToStringUTF8((nint)SDL_GetRendererName(s_renderer)) + ", video: " + driver);
        return s_renderer;
    }

    public static void Present() => SDL_RenderPresent(s_renderer);
}
