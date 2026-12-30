namespace Village;

internal enum Weather
{
    Fair,
    Rain,
    Storm,
}

/// <summary>
/// The sky over the village: sky.js of the web village, line for line. It is
/// worked out from the time alone, so a console and a browser see the same one.
/// </summary>
internal sealed class Sky
{
    private const double DayMs = 100 * 60_000d;
    private const double SpellMs = 15 * 60_000d;
    private const double TurnMs = 75_000;
    private const int DaySpells = 96;
    private const double SoakMs = 4 * 60_000d;
    private const double BoltMs = 9_000;
    private const double Storms = 0.08;
    private const double Rains = 0.17;

    // Rain, storm, push, three gusts, then what is left of the light: red, green, blue
    private static readonly double[][] s_weathers =
    [
        [0, 0, 0.42, 0.34, 0.16, 0.08, 255, 255, 255],
        [1, 0, 0.8, 0.4, 0.22, 0.12, 188, 200, 220],
        [0, 1, 2.6, 0.75, 0.5, 0.4, 132, 144, 174],
    ];

    // The hour, then its light: red, green, blue
    private static readonly double[][] s_hours =
    [
        [0, 84, 97, 166], [4.5, 84, 97, 166], [6, 150, 140, 186], [7.2, 244, 212, 194], [8.6, 255, 255, 255],
        [17.2, 255, 255, 255], [18.6, 255, 230, 186], [19.8, 240, 184, 150], [20.8, 176, 142, 166], [22, 84, 97, 166], [24, 84, 97, 166],
    ];

    private readonly double[] _mixed = new double[9];
    private int _sideSpell = int.MinValue;
    private double _sideBefore, _sideAfter;
    private int _fall;

    public double Hour { get; private set; }
    public double Rain => _mixed[0];
    public double Storm => _mixed[1];
    public double Push => _mixed[2];
    public double Side { get; private set; }
    public int Fall => _fall;
    public double Wet { get; private set; }
    public double Red { get; private set; }
    public double Green { get; private set; }
    public double Blue { get; private set; }
    public double Dark { get; private set; }
    public double Flash { get; private set; }

    public double Gust(int number) => _mixed[3 + number];

    /// <summary>A number from 0 to 1 that is always the same for the same two.</summary>
    public static double Chance(int number, int salt)
    {
        unchecked
        {
            uint h = ((uint)number * 0x9E3779B1) ^ ((uint)(salt + 1) * 0x85EBCA77);
            h = (h ^ (h >> 15)) * 0x2C1B3C6D;
            h = (h ^ (h >> 12)) * 0x297A2D39;
            return (h ^ (h >> 15)) / 4294967296d;
        }
    }

    private static Weather Own(int spell)
    {
        double drawn = Chance(spell, 1);
        return drawn < Storms ? Weather.Storm : drawn < Storms + Rains ? Weather.Rain : Weather.Fair;
    }

    /// <summary>The weather of a spell, by its number since 1970. It rains before a storm, and after it.</summary>
    public static Weather WeatherOf(int spell)
    {
        Weather kind = Own(spell);
        return kind == Weather.Fair && (Own(spell - 1) == Weather.Storm || Own(spell + 1) == Weather.Storm) ? Weather.Rain : kind;
    }

    private static int SideOf(int spell)
    {
        int first = spell;
        while (WeatherOf(first) != Weather.Fair && WeatherOf(first - 1) != Weather.Fair)
        {
            first--;
        }

        int day = (int)Math.Floor(first / (double)DaySpells);
        int side = Chance(day, 2) < 0.5 ? -1 : 1;
        bool stormy = false;
        for (int n = day * DaySpells; n < first; n++)
        {
            Weather weather = WeatherOf(n);
            if (weather == Weather.Storm)
            {
                stormy = true;
            }

            if (weather != Weather.Fair || !stormy)
            {
                continue;
            }

            side = -side;
            stormy = false;
        }

        return side;
    }

    private static double Mix(double from, double to, double k) => from + ((to - from) * k);

    private static double Falling(double ms)
    {
        int spell = (int)Math.Floor(ms / SpellMs);
        double k = Math.Min(1, (ms - (spell * SpellMs)) / TurnMs);
        return Mix(WeatherOf(spell - 1) == Weather.Fair ? 0 : 1, WeatherOf(spell) == Weather.Fair ? 0 : 1, k);
    }

    /// <summary>A flash of lightning: one at a time, seconds apart, since several a second can harm someone with epilepsy.</summary>
    private static double FlashAt(double ms)
    {
        int bolt = (int)Math.Floor(ms / BoltMs);
        if (Chance(bolt, 3) > 0.45)
        {
            return 0;
        }

        double since = ms - (bolt * BoltMs) - 500 - (Chance(bolt, 4) * (BoltMs - 2500));
        return since is < 0 or > 1200
            ? 0
            : (0.55 + (0.45 * Chance(bolt, 5))) * Math.Min(1, since / 50) * Math.Exp(-Math.Max(0, since - 90) / 260);
    }

    /// <summary>Works the sky out at a moment, in milliseconds since 1970. An hour or a weather given replaces the real one.</summary>
    public void At(double ms, double? hour = null, Weather? weather = null)
    {
        int spell = (int)Math.Floor(ms / SpellMs);
        double k = Math.Min(1, (ms - (spell * SpellMs)) / TurnMs);
        k = k * k * (3 - (2 * k));
        if (spell != _sideSpell)
        {
            _sideSpell = spell;
            _sideBefore = SideOf(spell - 1);
            _sideAfter = SideOf(spell);
            _fall = WeatherOf(spell) != Weather.Fair ? (int)_sideAfter : (int)_sideBefore;
        }

        double[] before = s_weathers[(int)(weather ?? WeatherOf(spell - 1))], after = s_weathers[(int)(weather ?? WeatherOf(spell))];
        for (int n = 0; n < _mixed.Length; n++)
        {
            _mixed[n] = Mix(before[n], after[n], k);
        }

        Side = weather is null ? Mix(_sideBefore, _sideAfter, k) : _fall;
        double soaked = 0;
        for (int n = 0; n < 8; n++)
        {
            soaked += Falling(ms - ((n + 0.5) * SoakMs / 8)) / 8;
        }

        Wet = weather is { } held ? (held == Weather.Fair ? 0 : 1) : soaked;
        Hour = hour ?? ms / DayMs % 1 * 24;

        int next = 1;
        while (s_hours[next][0] <= Hour && next < s_hours.Length - 1)
        {
            next++;
        }

        double[] from = s_hours[next - 1], to = s_hours[next];
        double along = (Hour - from[0]) / (to[0] - from[0]);
        double red = Mix(from[1], to[1], along), green = Mix(from[2], to[2], along), blue = Mix(from[3], to[3], along);
        double bright = ((red * 0.3) + (green * 0.59) + (blue * 0.11)) / 255;
        double clouds = 0.35 + (0.65 * bright);
        Red = red * Mix(1, _mixed[6] / 255, clouds);
        Green = green * Mix(1, _mixed[7] / 255, clouds);
        Blue = blue * Mix(1, _mixed[8] / 255, clouds);
        Dark = 1 - (((Red * 0.3) + (Green * 0.59) + (Blue * 0.11)) / 255);
        Flash = Storm > 0 ? Storm * FlashAt(ms) : 0;
    }

    /// <summary>How hard the wind pushes on a tile, above 0 to the right: wind.js.</summary>
    public float Wind(double seconds, float x, float y)
    {
        double at = seconds - (Side * x * 0.09) - (y * 0.035);
        double blows = Push + (Gust(0) * Math.Sin(at * 1.5)) + (Gust(1) * Math.Sin((at * 3.3) + 1.3)) + (Gust(2) * Math.Sin((at * 6.1) + 4.1));
        return (float)(Side * blows * (0.85 + (0.15 * Math.Sin(at * 0.31))));
    }
}
