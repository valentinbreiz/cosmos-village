using System;

namespace Village;

/// <summary>Every five seconds or so: how long the frames took, how many came late, what the garbage collector was given.</summary>
internal sealed class Meter
{
    private const int Every = 300;
    /// <summary>More than that from one frame to the next, and one was missed.</summary>
    private const double Late = 25;

    private readonly Action<string> _log;
    private int _frames, _late, _collected;
    private double _total, _worst, _before, _since;
    private long _bytes;

    public Meter(Action<string> log) { _log = log; }

    /// <summary>`began` and `ended`: the work of the processor for that frame, before the screen is waited for.</summary>
    public void Frame(double began, double ended, SdlArtist artist)
    {
        if (_before != 0 && began - _before > Late)
        {
            _late++;
        }

        _before = began;
        double took = ended - began;
        _total += took;
        _worst = Math.Max(_worst, took);
        if (++_frames < Every)
        {
            return;
        }

        long bytes = GC.GetAllocatedBytesForCurrentThread();
        int collected = GC.CollectionCount(0);
        _log($"METER {Every * 1000 / (began - _since):F1} images/s, {_late} late, {_total / Every:F2} ms each, worst {_worst:F2}, {(bytes - _bytes) / Every / 1024} KB each, {collected - _collected} collections, {artist}");
        _since = began;
        _bytes = GC.GetAllocatedBytesForCurrentThread();
        _collected = collected;
        (_frames, _late, _total, _worst) = (0, 0, 0, 0);
        _before = Stage.Now();
    }
}
