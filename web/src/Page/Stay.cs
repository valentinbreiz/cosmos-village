using System;
using Transpose;
using Transpose.Core;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>What a phone shows of what plays, as MediaMetadata takes it.</summary>
[ObjectLiteral]
public sealed class StayCard
{
    [Name("title")] public string Title = "";
    [Name("artist")] public string Artist = "";
    [Name("artwork")] public Rows<StayPicture> Artwork = new Rows<StayPicture>();
}

[ObjectLiteral]
public sealed class StayPicture
{
    [Name("src")] public string Src = "";
    [Name("sizes")] public string Sizes = "";
    [Name("type")] public string Type = "";
}

/// <summary>What the page is kept awake with.</summary>
public sealed class StayOptions
{
    /// <summary>What the phone shows of it.</summary>
    public Func<StayCard> About = null;
    /// <summary>The member pressed pause there: they leave the village.</summary>
    public Action? Out;
    /// <summary>And came back to the page, or pressed play.</summary>
    public Action? Back;
    /// <summary>Something a page shows changed.</summary>
    public Action? Change;
    /// <summary>What plays, or null for the hum.</summary>
    public Func<Dom.HTMLAudioElement>? Make;
}

/// <summary>
/// The page kept awake on a phone, while its member is in another app (stay.js).
///
/// A phone puts a page one has left to sleep after a minute or two: its
/// connection goes dead, the member is out of the village, and no line of the
/// room is said any more. A page that plays sound is left awake, as a music
/// player is. So this one plays a sound nobody hears: a hum of 40 Hz, a
/// thousandth as loud as it could be. Not silence, which Firefox takes for no
/// sound at all.
///
/// It starts with a touch, muted, because Chromium starts no sound on a page
/// one has left. Muted, it takes nothing from the music of another app. That
/// music stops when the member leaves the page and the hum is let out: a
/// phone has one app play at a time.
///
/// The phone shows it as it shows music, with a pause button. That one takes
/// the member out of the village, until they come back to the page.
///
/// Whether the page stays awake is the member's choice, kept in this browser.
/// </summary>
public sealed class Stay
{
    /// <summary>Where the choice is kept: "off", or nothing.</summary>
    public const string ChoiceKey = "village.stay";
    /// <summary>Samples a second.</summary>
    private const double Rate = 8000;
    /// <summary>Under five, a browser takes it for a mere noise, and shows no player.</summary>
    private const double Seconds = 12;
    /// <summary>Whole turns in Seconds: the end meets the start.</summary>
    private const double Pitch = 40;
    /// <summary>Of 32767.</summary>
    private const double Level = 30;

    private readonly StayOptions _options;
    private readonly MediaKeys? _media;
    private bool _wanted;
    /// <summary>The member is in the village, from this page.</summary>
    private bool _inside;
    /// <summary>Made at the first touch.</summary>
    private Dom.HTMLAudioElement? _sound;
    /// <summary>They left by the pause button.</summary>
    private bool _out;

    /// <summary>The buttons a phone shows of what plays: navigator.mediaSession.</summary>
    [External, Name("Object")]
    private sealed class MediaKeys
    {
        private extern MediaKeys();
        [Template("globalThis.navigator?.mediaSession")] public static extern MediaKeys? Find();
        [Template("!!globalThis.MediaMetadata")] public static extern bool HasCards();
        [Template("({this}.metadata = new MediaMetadata({card}))")] public extern void Show(StayCard card);
        [Template("({this}.metadata = null)")] public extern void Clear();
        [Name("setActionHandler")] public extern void SetActionHandler(string name, Action? then);
    }

    /// <summary>Bytes one writes one by one, the low ones first: a DataView.</summary>
    [External, Name("DataView")]
    private sealed class Wave
    {
        [Template("new DataView(new ArrayBuffer({size}))")] public extern Wave(double size);
        [Name("buffer")] public extern es5.ArrayBuffer Buffer { get; }
        [Name("setUint8")] public extern void Byte(double at, double value);
        [Template("{this}.setUint16({at}, {value}, true)")] public extern void Short(double at, double value);
        [Template("{this}.setUint32({at}, {value}, true)")] public extern void Long(double at, double value);
        [Template("{this}.setInt16({at}, {value}, true)")] public extern void Sample(double at, double value);
    }

    [Template("new Audio(URL.createObjectURL(new Blob([{wave}], { type: \"audio/wav\" })))")] private static extern Dom.HTMLAudioElement Player(es5.ArrayBuffer wave);
    [Template("{sound}.play().catch(() => {})")] private static extern void PlayOn(Dom.HTMLAudioElement sound);
    [Template("({sound}.onplaying = {sound}.onpause = {then})")] private static extern void Follow(Dom.HTMLAudioElement sound, Action then);
    [Template("document.addEventListener(\"visibilitychange\", {then})")] private static extern void WhenSeen(Action then);
    [Template("(document.visibilityState === \"visible\")")] private static extern bool IsShown();
    [Template("localStorage.getItem({key})")] private static extern string? Read(string key);
    [Template("localStorage.setItem({key}, {value})")] private static extern void Write(string key, string value);
    [Template("localStorage.removeItem({key})")] private static extern void Erase(string key);

    public Stay(StayOptions options)
    {
        _options = options;
        _wanted = Kept() != "off";
        _media = MediaKeys.Find();
        WhenSeen(() =>
        {
            if (IsShown())
            {
                Back();
            }
            else
            {
                Left();
            }
        });
        // The end of a touch: a browser does not count its start as one
        Rows<string> touches = Rows.Of("pointerup", "click", "keydown");
        for (int i = 0; i < touches.Count; i++)
        {
            PanelDom.ListenAll(touches[i], _ => Touched(), true);
        }
    }

    private static string? Kept()
    {
        try
        {
            return Read(ChoiceKey);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>The hum, as the bytes of a wav.</summary>
    public static es5.ArrayBuffer Hum()
    {
        double many = Rate * Seconds;
        Wave data = new Wave(44 + (many * 2));
        Letters(data, 0, "RIFF");
        data.Long(4, 36 + (many * 2));
        Letters(data, 8, "WAVEfmt ");
        data.Long(16, 16);
        data.Short(20, 1); // plain samples
        data.Short(22, 1); // one channel
        data.Long(24, Rate);
        data.Long(28, Rate * 2);
        data.Short(32, 2);
        data.Short(34, 16);
        Letters(data, 36, "data");
        data.Long(40, many * 2);
        for (int i = 0; i < many; i++)
        {
            data.Sample(44 + (i * 2), Js.Round(Level * Math.Sin(2 * Math.PI * Pitch * i / Rate)));
        }

        return data.Buffer;
    }

    private static void Letters(Wave data, double at, string text)
    {
        Rows<string> letters = Js.Letters(text);
        for (int i = 0; i < letters.Count; i++)
        {
            data.Byte(at + i, Js.Code(letters[i]));
        }
    }

    private void Play()
    {
        // Refused, it is tried again at the next touch
        if (_sound != null)
        {
            PlayOn(_sound);
        }
    }

    private void Touched()
    {
        if (!_inside || !_wanted || (_sound != null && !_sound.paused))
        {
            return;
        }

        if (_sound == null)
        {
            _sound = _options.Make != null ? _options.Make() : Player(Hum());
            _sound.loop = true;
            Follow(_sound, () => _options.Change?.Invoke());
        }

        _sound.muted = IsShown();
        Play();
    }

    /// <summary>What the phone's own buttons do, or nothing any more.</summary>
    private void Buttons(bool on)
    {
        Rows<string> names = Rows.Of("pause", "stop", "play");
        for (int i = 0; i < names.Count; i++)
        {
            string name = names[i];
            try
            {
                _media?.SetActionHandler(name, on ? () => Pressed(name) : null);
            }
            catch (Exception)
            {
                // A button this browser does not know
            }
        }
    }

    private void Pressed(string name)
    {
        if (name == "play")
        {
            Play();
            if (_out)
            {
                _out = false;
                _options.Back?.Invoke();
            }
        }
        else
        {
            _sound?.pause();
            if (!_out)
            {
                _out = true;
                _options.Out?.Invoke();
            }
        }
    }

    private void Left()
    {
        if (_sound == null || !_inside || !_wanted)
        {
            return;
        }

        if (_media != null && MediaKeys.HasCards())
        {
            _media.Show(_options.About());
        }

        Buttons(true);
        _sound.muted = false;
        if (_sound.paused)
        {
            Play();
        }

        _options.Change?.Invoke();
    }

    private void Back()
    {
        if (_sound == null)
        {
            return;
        }

        _sound.muted = true;
        Buttons(false);
        _media?.Clear();
        // Another app had the sound, or it was paused
        if (_sound.paused && _inside && _wanted)
        {
            Play();
        }

        if (_out)
        {
            _out = false;
            _options.Back?.Invoke();
        }

        _options.Change?.Invoke();
    }

    /// <summary>The member is in the village: the next touch is what lets the page stay awake.</summary>
    [Name("begin")]
    public void Begin()
    {
        _inside = true;
    }

    /// <summary>They are no longer, or from elsewhere: the page may sleep.</summary>
    [Name("end")]
    public void End()
    {
        _inside = false;
        _sound?.pause();
        Buttons(false);
        _options.Change?.Invoke();
    }

    /// <summary>The page stays awake from now on, or no longer.</summary>
    [Name("turn")]
    public void Turn(bool next)
    {
        _wanted = next;
        try
        {
            if (_wanted)
            {
                Erase(ChoiceKey);
            }
            else
            {
                Write(ChoiceKey, "off");
            }
        }
        catch (Exception)
        {
            // A browser that keeps nothing: the choice lasts as long as the page
        }

        if (_wanted)
        {
            Touched();
        }
        else
        {
            _sound?.pause();
        }

        _options.Change?.Invoke();
    }

    [Name("on")] public bool On => _wanted;

    /// <summary>Whether the page is out of sight and held awake.</summary>
    [Name("awake")] public bool Awake => _sound != null && !_sound.paused && !IsShown();

    /// <summary>What is played, for whoever looks into it.</summary>
    [Name("sound")] public Dom.HTMLAudioElement? Sound => _sound;
}
