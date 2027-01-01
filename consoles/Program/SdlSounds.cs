using System;
using System.Runtime.InteropServices;

namespace Village;

/// <summary>
/// Sounds through SDL, on a thread of its own: each is a stream, which SDL puts at the rate of the console and mixes with the
/// others. On a 3DS 3ds/sdl.c answers, and the DSP does it.
/// </summary>
internal sealed unsafe class SdlSounds : ISounds
{
    private const string Library = "SDL3";
    private const uint InitAudio = 0x10, Playback = 0xFFFFFFFF;
    /// <summary>16 bits a sample, the lowest first.</summary>
    private const int Format = 0x8010;

    [StructLayout(LayoutKind.Sequential)]
    private struct Spec { public int Format, Channels, Rate; }

    [DllImport(Library)] private static extern byte SDL_InitSubSystem(uint flags);
    [DllImport(Library)] private static extern uint SDL_OpenAudioDevice(uint device, Spec* spec);
    [DllImport(Library)] private static extern nint SDL_CreateAudioStream(Spec* from, Spec* to);
    [DllImport(Library)] private static extern byte SDL_SetAudioStreamGain(nint stream, float gain);
    [DllImport(Library)] private static extern byte SDL_PutAudioStreamData(nint stream, byte* data, int size);
    [DllImport(Library)] private static extern byte SDL_FlushAudioStream(nint stream);
    [DllImport(Library)] private static extern byte SDL_BindAudioStream(uint device, nint stream);
    [DllImport(Library)] private static extern int SDL_GetAudioStreamQueued(nint stream);
    [DllImport(Library)] private static extern void SDL_DestroyAudioStream(nint stream);

    private readonly uint _device;
    private readonly Action<string> _log;

    private SdlSounds(uint device, Action<string> log) { (_device, _log) = (device, log); }

    private static string Why => Marshal.PtrToStringUTF8((nint)SdlWindow.SDL_GetError()) ?? "";

    /// <summary>What there is of sound here, or null, with the reason in the log: one plays all the same.</summary>
    public static SdlSounds? Open(Action<string> log)
    {
        uint device = SDL_InitSubSystem(InitAudio) != 0 ? SDL_OpenAudioDevice(Playback, null) : 0;
        log(device != 0 ? "sound: there is" : "sound: none, " + Why);
        return device != 0 ? new SdlSounds(device, log) : null;
    }

    public ISound Play(Clip clip, double volume)
    {
        Spec spec = new Spec { Format = Format, Channels = clip.Channels, Rate = clip.Rate };
        // It takes no sample without a format to give them in: the device puts its own there
        nint stream = SDL_CreateAudioStream(&spec, &spec);
        ReadOnlySpan<byte> samples = clip.Samples;
        bool plays = stream != 0;
        fixed (byte* from = samples)
        {
            // All of it, then that it is all: the last moments are not held back for more
            plays = plays && SDL_SetAudioStreamGain(stream, (float)volume) != 0 && SDL_PutAudioStreamData(stream, from, samples.Length) != 0 && SDL_FlushAudioStream(stream) != 0 && SDL_BindAudioStream(_device, stream) != 0;
        }

        if (!plays)
        {
            string why = Why;
            if (stream != 0)
            {
                SDL_DestroyAudioStream(stream);
            }

            throw new InvalidOperationException("No sound: " + why);
        }

        _log(FormattableString.Invariant($"sound: one of {clip.Duration:F2} s, at {clip.Rate} a second"));
        return new Sound(stream);
    }

    private sealed class Sound : ISound
    {
        private readonly nint _stream;
        public Sound(nint stream) { _stream = stream; }
        public bool IsOver => SDL_GetAudioStreamQueued(_stream) <= 0;
        public void Dispose() => SDL_DestroyAudioStream(_stream);
    }
}
