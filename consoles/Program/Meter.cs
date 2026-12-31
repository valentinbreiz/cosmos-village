using System;

namespace Village;

/// <summary>Every five seconds or so: how long the frames took, how many came late, what the garbage collector was given. A slow frame is told of by itself.</summary>
internal sealed class Meter
{
    private const int Every = 300;
    /// <summary>More than that from one frame to the next, and one was missed.</summary>
    private const double Late = 25;
    /// <summary>One sees it: two frames missed in a row.</summary>
    private const double Slow = 50;
    private const int MostTold = 40;

    private readonly Action<string> _log;
    private int _frames, _late, _collected, _all, _told, _collectedBefore, _older, _whole;
    private double _game, _draw, _show, _worst, _before, _since;
    private long _bytes;

    public Meter(Action<string> log)
    {
        _log = log;
        _collected = _collectedBefore = GC.CollectionCount(0);
        (_older, _whole) = (GC.CollectionCount(1), GC.CollectionCount(2));
        _bytes = GC.GetAllocatedBytesForCurrentThread();
    }

    /// <summary>When the frame began, when the game had drawn it, when SDL had it all, when the screen had taken it.</summary>
    public void Frame(double began, double drawn, double sent, double shown, SdlArtist artist)
    {
        if (_since == 0)
        {
            _since = began;
        }

        if (_before != 0 && began - _before > Late)
        {
            _late++;
        }

        _before = began;
        _all++;
        int collected = GC.CollectionCount(0);
        if (shown - began > Slow && _told < MostTold)
        {
            _told++;
            _log($"SLOW frame {_all}: game {drawn - began:F1}, SDL {sent - drawn:F1}, screen {shown - sent:F1} ms, {collected - _collectedBefore} collections, {artist}");
        }

        _collectedBefore = collected;
        _game += drawn - began;
        _draw += sent - drawn;
        _show += shown - sent;
        _worst = Math.Max(_worst, shown - began);
        if (++_frames < Every)
        {
            return;
        }

        long bytes = GC.GetAllocatedBytesForCurrentThread();
        _log($"METER {Every * 1000 / (shown - _since):F1} images/s, {_late} late, game {_game / Every:F2} + SDL {_draw / Every:F2} + screen {_show / Every:F2} ms, worst {_worst:F1}, {(bytes - _bytes) / Every / 1024} KB each, {collected - _collected} collections, {GC.CollectionCount(1) - _older} and {GC.CollectionCount(2) - _whole} of older ones, {artist}");
        (_older, _whole) = (GC.CollectionCount(1), GC.CollectionCount(2));
        _since = Stage.Now();
        _bytes = GC.GetAllocatedBytesForCurrentThread();
        _collected = collected;
        (_frames, _late, _game, _draw, _show, _worst) = (0, 0, 0, 0, 0, 0);
        _before = 0;
    }
}
