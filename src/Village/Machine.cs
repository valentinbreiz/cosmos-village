namespace Village;

/// <summary>What the game has to know of the console it runs on.</summary>
/// <param name="WorldPath">The file tools/pack-village.py writes.</param>
/// <param name="StartPath">For trials: where one starts, the hour and the weather.</param>
/// <param name="Width">The size of the screen, in pixels.</param>
/// <param name="Height">The size of the screen, in pixels.</param>
/// <param name="Zoom">Pixels of the screen to one of the artwork: 1, 2 or 3, which the token is drawn for.</param>
/// <param name="WindowFlags">What SDL has to know of the window before it makes it.</param>
/// <param name="Help">What each button does, with the names they have there.</param>
/// <param name="Log">Writes a line where a developer reads it.</param>
internal sealed record Machine(string WorldPath, string StartPath, int Width, int Height, int Zoom, ulong WindowFlags, string Help, Action<string> Log)
{
    /// <summary>The pixels of the ground: without their alpha where memory is short.</summary>
    public uint GroundPixels { get; init; } = Sdl.PixelsRgba;

    /// <summary>Opens a second screen, which then takes the words. Answers what SDL draws on.</summary>
    public Func<nint>? OpenPanel { get; init; }

    /// <summary>What the last picture took of the GPU, in tenths of a millisecond, on a console that tells.</summary>
    public Func<int>? GpuTime { get; init; }
}
