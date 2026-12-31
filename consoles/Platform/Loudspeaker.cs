using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Threading.Tasks;
using Transpose.Core;

namespace Village;

/// <summary>A sound that was read, ready to be played: 16 bits a sample, those of a moment beside each other.</summary>
public sealed class Clip
{
    public readonly int Rate, Channels;
    private readonly byte[] _file;
    private readonly int _from, _size;

    private Clip(byte[] file, int from, int size, int rate, int channels) { (_file, _from, _size, Rate, Channels) = (file, from, size, rate, channels); }

    public ReadOnlySpan<byte> Samples => _file.AsSpan(_from, _size);

    /// <summary>In seconds.</summary>
    public double Duration => _size / (2.0 * Channels * Rate);

    /// <summary>Reads a wav, whose bytes it keeps.</summary>
    internal static Clip Of(byte[] file)
    {
        ReadOnlySpan<byte> all = file;
        if (all.Length < 12 || !all.StartsWith("RIFF"u8) || !all.Slice(8).StartsWith("WAVE"u8))
        {
            throw new FormatException("No wav.");
        }

        int rate = 0, channels = 0, at = 12;
        while (at + 8 <= all.Length)
        {
            // One written as it was made does not know how long it is: it goes to the end
            ReadOnlySpan<byte> name = all.Slice(at, 4);
            int size = (int)Math.Min(BinaryPrimitives.ReadUInt32LittleEndian(all.Slice(at + 4)), (uint)(all.Length - at - 8));
            at += 8;
            if (name.SequenceEqual("fmt "u8) && size >= 16)
            {
                ReadOnlySpan<byte> how = all.Slice(at);
                int kind = BinaryPrimitives.ReadUInt16LittleEndian(how), bits = BinaryPrimitives.ReadUInt16LittleEndian(how.Slice(14));
                channels = BinaryPrimitives.ReadUInt16LittleEndian(how.Slice(2));
                rate = BinaryPrimitives.ReadInt32LittleEndian(how.Slice(4));
                if (kind != 1 || bits != 16 || channels is not (1 or 2) || rate is < 4000 or > 96000)
                {
                    throw new FormatException("A wav of another kind.");
                }
            }
            else if (name.SequenceEqual("data"u8) && rate != 0)
            {
                size -= size % (2 * channels);
                return size > 0 ? new Clip(file, at, size, rate, channels) : throw new FormatException("A wav with nothing in it.");
            }

            at += size + (size & 1);
        }

        throw new FormatException("A wav without a sound.");
    }
}

/// <summary>What sounds come out of is made by it: SDL on a console, a list of them in the tests.</summary>
public interface ISounds
{
    /// <summary>Begins that one, beside the others. `volume`: 1 as it was made, less for lower.</summary>
    ISound Play(Clip clip, double volume);
}

/// <summary>One being played, until it is disposed of.</summary>
public interface ISound : IDisposable
{
    bool IsOver { get; }
}

/// <summary>What stands for a browser's mixer (web/src/Platform/Loudspeaker.cs). Nobody has to touch a console first.</summary>
public sealed class Loudspeaker
{
    private const double LookMs = 100;
    private readonly double _volume;
    private readonly Action _changed;
    private readonly List<Playing> _playing = new List<Playing>();

    private sealed class Playing
    {
        public readonly ISound Sound;
        public readonly double Until;
        public readonly TaskCompletionSource<bool> Source = new TaskCompletionSource<bool>();
        public Playing(ISound sound, double until) { Sound = sound; Until = until; }
    }

    public Loudspeaker(double volume, Action changed)
    {
        _volume = volume;
        _changed = changed;
    }

    /// <summary>Whether there is sound on this console.</summary>
    public bool IsReady => Stage.Sounds != null;
    public bool IsPlaying => _playing.Count > 0;
    public object? Out => null;

    /// <summary>Reads a wav.</summary>
    public async Task<Clip> Read(es5.ArrayBuffer wav) => Clip.Of(wav.Data);

    /// <summary>Plays that, until it ended.</summary>
    public Task Play(Clip clip)
    {
        ISound sound;
        try
        {
            sound = Stage.Sounds!.Play(clip, _volume);
        }
        catch (Exception error)
        {
            // Whoever asked goes on without it: only here is it known why
            Stage.Say("sound: " + error.Message);
            throw;
        }

        // One that never ends is not taken as being said for good
        Playing playing = new Playing(sound, Stage.Now() + (clip.Duration * 1000) + 2000);
        _playing.Add(playing);
        if (_playing.Count == 1)
        {
            Stage.Later(Look, LookMs, false);
        }

        _changed();
        return playing.Source.Task;
    }

    /// <summary>Which of them ended.</summary>
    private void Look()
    {
        double now = Stage.Now();
        foreach (Playing one in _playing.ToArray())
        {
            if (one.Sound.IsOver || now > one.Until)
            {
                End(one);
            }
        }

        if (_playing.Count > 0)
        {
            Stage.Later(Look, LookMs, false);
        }
    }

    private void End(Playing one)
    {
        one.Sound.Dispose();
        _playing.Remove(one);
        _changed();
        one.Source.TrySetResult(true);
    }

    /// <summary>What is being played stops.</summary>
    public void Hush()
    {
        foreach (Playing one in _playing.ToArray())
        {
            End(one);
        }
    }
}
