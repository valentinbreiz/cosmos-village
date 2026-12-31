using System;
using Transpose;

namespace Village;

/// <summary>
/// The sky at one instant, as skyAt() of sky.js gives it.
/// `Hour`: of the village, 0 to 24. `Rain`: how much falls gently, 0 to 1. `Storm`: how much falls hard.
/// `Side`: where the wind goes, 1 to the right, -1 to the left, between the two while it turns.
/// `Fall`: where the rain leans, -1 or 1: it does not turn.
/// `Push`: how hard the wind pushes, 1 being all a tree leans on a fine day. `Gusts`: how much it varies.
/// `Wet`: how wet the ground is, 0 to 1. `Shade`: what the weather leaves of the light of the day.
/// `Light`: what is left of the light of noon, [r, g, b] up to 255. `Dark`: how much is missing, near 1 at night.
/// `Flash`: see Sky.FlashAt.
/// </summary>
public sealed class SkyState
{
    public double Hour, Side, Fall, Rain, Storm, Push, Wet, Dark, Flash;
    public Rows<double> Gusts = new Rows<double>(), Shade = new Rows<double>(), Light = new Rows<double>();
}

/// <summary>What a trial wants of the sky instead of the hour's (pretend of sky.js): a moment, or an hour, a weather, a side. What it leaves out is as it is.</summary>
[ObjectLiteral]
public sealed class SkyTrial
{
    /// <summary>A moment, as Date.now() gives it. The rest is then not read, but for `Flash`, which holds a storm's flashes.</summary>
    [Name("at")] public double? At;
    [Name("hour")] public double? Hour;
    [Name("weather")] public int? Weather;
    [Name("side")] public double? Side;
    [Name("wet")] public double? Wet;
    [Name("flash")] public double? Flash;
}

/// <summary>
/// The sky over the village (sky.js): what time it is there, and what the
/// weather does. Everything is worked out from the time and from nothing else:
/// nobody decides it, no message says it, and all the members stand under the
/// same sky. A clock that is wrong is put right by the server's (SetClock).
/// </summary>
public static partial class Sky
{
    /// <summary>How long a day of the village lasts (ms). Not a part of ours: no hour of ours is always its night.</summary>
    public const double DayMs = 6000000;
    /// <summary>How long a weather holds, and how long it takes to turn into the next (ms).</summary>
    public const double SpellMs = 900000, TurnMs = 75000;
    /// <summary>A day of ours, in spells.</summary>
    private const double DaySpells = 96;
    /// <summary>How long the ground takes to be all wet, and to dry (ms).</summary>
    private const double SoakMs = 240000;
    /// <summary>At most one flash of lightning in each of these (ms).</summary>
    private const double BoltMs = 9000;

    public const int Fair = 0, Rain = 1, Storm = 2;
    // How often, before the rain around the storms is counted
    private const double Storms = 0.08, Rains = 0.17;

    /// <summary>What a weather is made of: how much falls (gently, hard), how hard the wind pushes and how much it varies, what it leaves of the light of the day.</summary>
    [ObjectLiteral]
    private sealed class Climate
    {
        public double Rain, Storm, Push;
        public Rows<double> Gusts = new Rows<double>(), Shade = new Rows<double>();
    }

    private static readonly Rows<Climate> s_weathers = Rows.Of(
        new Climate { Rain = 0, Storm = 0, Push = 0.42, Gusts = Rows.Of(0.34, 0.16, 0.08), Shade = Rows.Of(255.0, 255.0, 255.0) },
        new Climate { Rain = 1, Storm = 0, Push = 0.8, Gusts = Rows.Of(0.4, 0.22, 0.12), Shade = Rows.Of(188.0, 200.0, 220.0) },
        new Climate { Rain = 0, Storm = 1, Push = 2.6, Gusts = Rows.Of(0.75, 0.5, 0.4), Shade = Rows.Of(132.0, 144.0, 174.0) });

    // The light at each hour of the village: white is noon, as LimeZu drew it
    private static readonly Rows<double> s_hours = Rows.Of(0.0, 4.5, 6.0, 7.2, 8.6, 17.2, 18.6, 19.8, 20.8, 22.0, 24.0);
    private static readonly Rows<Rows<double>> s_lights = Rows.Of(
        Rows.Of(84.0, 97.0, 166.0), Rows.Of(84.0, 97.0, 166.0), Rows.Of(150.0, 140.0, 186.0), Rows.Of(244.0, 212.0, 194.0), Rows.Of(255.0, 255.0, 255.0),
        Rows.Of(255.0, 255.0, 255.0), Rows.Of(255.0, 230.0, 186.0), Rows.Of(240.0, 184.0, 150.0), Rows.Of(176.0, 142.0, 166.0), Rows.Of(84.0, 97.0, 166.0), Rows.Of(84.0, 97.0, 166.0));

    /// <summary>How far the server's clock is ahead of the page's (ms).</summary>
    private static double s_ahead;
    private static SkyTrial? s_held;
    /// <summary>The sky of the last tenth of a second, asked for by every plant at every picture, and which tenth.</summary>
    private static SkyState? s_seen;
    private static double s_seenAt;
    /// <summary>Where the wind goes in that spell and in the one before: SideOf reads the whole day for it.</summary>
    private static double s_sidesOf = double.NaN, s_side, s_sideBefore;

    /// <summary>What the server's clock said, and the page's at that moment. A second or two apart is nothing.</summary>
    public static void SetClock(double server, double? page = null)
    {
        double here = page ?? Js.Date();
        if (IsFinite(server))
        {
            s_ahead = Math.Abs(server - here) > 2000 ? server - here : 0;
        }
    }

    /// <summary>For trials: see SkyTrial. Null: the sky as it is.</summary>
    public static void Pretend(SkyTrial? what)
    {
        s_held = what;
        s_seen = null;
    }

    /// <summary>A number from 0 to 1 that is always the same for the same two.</summary>
    public static double Chance(double n, double salt)
    {
        // 0x9E3779B1 and 0x85EBCA77, cut to 32 bits: a negative int costs a call each time
        int h = Js.Imul(Js.Int(n), Js.Int(2654435761.0)) ^ Js.Imul(Js.Int(salt + 1), Js.Int(2246822519.0));
        h = Js.Imul(h ^ (h >>> 15), 0x2C1B3C6D);
        h = Js.Imul(h ^ (h >>> 12), 0x297A2D39);
        return Js.Unsigned(h ^ (h >>> 15)) / 4294967296;
    }

    private static int Own(double spell)
    {
        double drawn = Chance(spell, 1);
        return drawn < Storms ? Storm : drawn < Storms + Rains ? Rain : Fair;
    }

    /// <summary>The weather of a spell, by its number since 1970. It rains before a storm, and after it.</summary>
    public static int WeatherOf(double spell)
    {
        int kind = Own(spell);
        return kind == Fair && (Own(spell - 1) == Storm || Own(spell + 1) == Storm) ? Rain : kind;
    }

    /// <summary>
    /// Where the wind goes during a spell: 1 to the right, -1 to the left. It
    /// does not turn while the bad weather lasts, and turns after each storm:
    /// what one blew against the trees, the next one blows away from them. The
    /// first of a day is drawn. The live server works out the same (live.py, `side_of`).
    /// </summary>
    public static double SideOf(double spell)
    {
        double first = spell;
        while (WeatherOf(first) != Fair && WeatherOf(first - 1) != Fair)
        {
            first--;
        }

        double day = Math.Floor(first / DaySpells);
        double side = Chance(day, 2) < 0.5 ? -1.0 : 1.0;
        bool stormy = false;
        for (double n = day * DaySpells; n < first; n++)
        {
            int weather = WeatherOf(n);
            if (weather == Storm)
            {
                stormy = true;
            }

            if (weather != Fair || !stormy)
            {
                continue;
            }

            side = -side;
            stormy = false;
        }

        return side;
    }

    private static double Mix(double from, double to, double k) => from + ((to - from) * k);

    private static Rows<double> MixAll(Rows<double> from, Rows<double> to, double k)
    {
        Rows<double> all = new Rows<double>();
        for (int i = 0; i < from.Count; i++)
        {
            all.Add(Mix(from[i], to[i], k));
        }

        return all;
    }

    private static double Eased(double k) => k * k * (3 - (2 * k));

    /// <summary>The light of an hour of the village, before what the weather takes of it: [r, g, b], up to 255.</summary>
    public static Rows<double> LightAt(double hour)
    {
        int next = 0;
        while (next < s_hours.Count && !(s_hours[next] > hour))
        {
            next++;
        }

        double from = s_hours[next - 1], to = s_hours[next];
        return MixAll(s_lights[next - 1], s_lights[next], (hour - from) / (to - from));
    }

    /// <summary>How much falls at a moment, 0 to 1.</summary>
    private static double Falling(double ms)
    {
        double spell = Math.Floor(ms / SpellMs), k = Math.Min(1, (ms - (spell * SpellMs)) / TurnMs);
        return Mix(WeatherOf(spell - 1) == Fair ? 0 : 1, WeatherOf(spell) == Fair ? 0 : 1, k);
    }

    /// <summary>
    /// A flash of lightning, 0 when there is none, 1 at its brightest. One at a
    /// time, seconds apart: several a second can harm someone with epilepsy.
    /// </summary>
    public static double FlashAt(double ms)
    {
        double bolt = Math.Floor(ms / BoltMs);
        if (Chance(bolt, 3) > 0.45)
        {
            return 0;
        }

        double since = ms - (bolt * BoltMs) - 500 - (Chance(bolt, 4) * (BoltMs - 2500));
        if (since < 0 || since > 1200)
        {
            return 0;
        }

        return (0.55 + (0.45 * Chance(bolt, 5))) * Math.Min(1, since / 50) * Math.Exp(-Math.Max(0, since - 90) / 260);
    }

    /// <summary>The sky at a moment of the server's clock (ms).</summary>
    public static SkyState At(double ms)
    {
        double spell = Math.Floor(ms / SpellMs), k = Eased(Math.Min(1, (ms - (spell * SpellMs)) / TurnMs));
        Climate before = s_weathers[WeatherOf(spell - 1)], after = s_weathers[WeatherOf(spell)];
        SkyState sky = new SkyState();
        sky.Hour = ms / DayMs % 1 * 24;
        if (s_sidesOf != spell)
        {
            s_sidesOf = spell;
            s_side = SideOf(spell);
            s_sideBefore = SideOf(spell - 1);
        }

        sky.Side = Mix(s_sideBefore, s_side, k);
        sky.Fall = WeatherOf(spell) != Fair ? s_side : s_sideBefore;
        sky.Rain = Mix(before.Rain, after.Rain, k);
        sky.Storm = Mix(before.Storm, after.Storm, k);
        sky.Push = Mix(before.Push, after.Push, k);
        sky.Gusts = MixAll(before.Gusts, after.Gusts, k);
        sky.Shade = MixAll(before.Shade, after.Shade, k);
        double soaked = 0;
        for (int n = 0; n < 8; n++)
        {
            soaked += Falling(ms - ((n + 0.5) * SoakMs / 8)) / 8;
        }

        sky.Wet = soaked;
        Lit(sky, ms);
        return sky;
    }

    private static void Lit(SkyState sky, double ms)
    {
        Rows<double> day = LightAt(sky.Hour), light = new Rows<double>();
        double bright = ((day[0] * 0.3) + (day[1] * 0.59) + (day[2] * 0.11)) / 255;
        // Clouds take much of the light of noon and little of the moon's: one has to see where one walks
        for (int i = 0; i < 3; i++)
        {
            light.Add(day[i] * Mix(1, sky.Shade[i] / 255, 0.35 + (0.65 * bright)));
        }

        sky.Light = light;
        sky.Dark = 1 - (((light[0] * 0.3) + (light[1] * 0.59) + (light[2] * 0.11)) / 255);
        sky.Flash = sky.Storm != 0 ? sky.Storm * FlashAt(ms) : 0;
    }

    /// <summary>sky() of sky.js: as it is now. Worked out once for each tenth of a second, the same object until the next, but for its flash.</summary>
    public static SkyState Now()
    {
        double ms = Js.Date() + s_ahead, at = Math.Floor(ms / 100);
        SkyState? seen = s_seen;
        if (seen != null && s_seenAt == at)
        {
            if (seen.Storm != 0 && (s_held == null || s_held.Flash == null))
            {
                seen.Flash = seen.Storm * FlashAt(ms);
            }

            return seen;
        }

        SkyState now = s_held == null ? At(ms) : Held(s_held, ms);
        s_seen = now;
        s_seenAt = at;
        return now;
    }

    /// <summary>The sky a trial wants.</summary>
    private static SkyState Held(SkyTrial held, double ms)
    {
        SkyState now = At(held.At ?? ms);
        if (held.At != null)
        {
            return now;
        }

        if (held.Weather != null)
        {
            Climate weather = s_weathers[held.Weather.Value];
            now.Rain = weather.Rain;
            now.Storm = weather.Storm;
            now.Push = weather.Push;
            now.Gusts = weather.Gusts;
            now.Shade = weather.Shade;
            now.Wet = held.Weather == Fair ? 0 : 1;
        }

        now.Hour = held.Hour ?? now.Hour;
        now.Side = held.Side ?? now.Fall;
        now.Fall = now.Side;
        now.Wet = held.Wet ?? now.Wet;
        Lit(now, ms);
        now.Flash = held.Flash ?? now.Flash;
        return now;
    }
}
