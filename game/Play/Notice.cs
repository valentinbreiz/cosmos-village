using System;

namespace Village;

/// <summary>What is said to the player for a moment, or for as long as it is so.</summary>
public sealed class Notice
{
    /// <summary>How long a word of what went wrong stays.</summary>
    private const double SaidMs = 4500;

    private readonly Func<bool> _stays;
    private readonly Action _changed;
    private int? _timer;

    /// <summary>`stays`: whether it is not to go by itself now.</summary>
    public Notice(Func<bool> stays, Action changed)
    {
        _stays = stays;
        _changed = changed;
    }

    public string Words { get; private set; } = "";
    public bool IsWrong { get; private set; }
    public bool IsShown => _stays() || _timer != null;

    public void Say(string words, bool wrong = true)
    {
        StopTimer();
        Words = words;
        IsWrong = wrong;
        if (!_stays())
        {
            _timer = Js.Later(
                () =>
                {
                    _timer = null;
                    _changed();
                },
                SaidMs);
        }

        _changed();
    }

    public void Hush()
    {
        StopTimer();
        _changed();
    }

    private void StopTimer()
    {
        Js.Forget(_timer);
        _timer = null;
    }
}
