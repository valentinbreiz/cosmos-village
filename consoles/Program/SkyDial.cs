using System;

namespace Village;

/// <summary>The sky the player asks for with the buttons, or the real one.</summary>
internal sealed class SkyDial
{
    private double? _hour;
    private int? _weather;
    private bool _isTurned;

    public bool IsReal => _hour == null && _weather == null;

    /// <summary>Does what was pressed. What the sky is then, in words.</summary>
    public string Turn(Controls.Pressed pressed)
    {
        SkyState sky = Sky.Now();
        _isTurned = true;
        if ((pressed & Controls.Pressed.Sky) != 0)
        {
            // Fair, rain, a storm, then the real sky again, at its own hour
            _weather = _weather == null ? 0 : _weather == 2 ? null : _weather + 1;
            _hour = _weather == null ? null : _hour;
        }

        double turn = ((pressed & Controls.Pressed.Later) != 0 ? 1 : 0) - ((pressed & Controls.Pressed.Earlier) != 0 ? 1 : 0);
        if (turn != 0)
        {
            _hour = (Math.Floor(_hour ?? sky.Hour) + turn + 24) % 24;
        }

        Pretend();
        return IsReal ? "The real sky" : (_weather switch { null => "", 0 => "Fair, ", 1 => "Rain, ", _ => "Storm, " }) + Js.Text(Math.Floor(_hour ?? sky.Hour)) + " h";
    }

    /// <summary>The real sky again, if it was turned with the buttons: what a trial says of it stays.</summary>
    public void LetGo()
    {
        if (_isTurned)
        {
            _isTurned = false;
            _hour = _weather = null;
            Pretend();
        }
    }

    /// <summary>That hour, and 0 for fair, 1 for rain, 2 for a storm.</summary>
    public void Set(double hour, int weather)
    {
        _hour = hour;
        _weather = weather;
        Pretend();
    }

    private void Pretend() => Sky.Pretend(IsReal ? null : new SkyTrial { Hour = _hour, Weather = _weather });
}
