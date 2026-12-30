using System;
using Transpose;
using Transpose.Core;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>What YouTube's player last said of itself. A number it did not say is NaN, a state null.</summary>
public sealed class PlayerHeard
{
    /// <summary>The video it has.</summary>
    public string? Id;
    public bool Live;
    /// <summary>-1 not started, 0 at its end, 1 plays, 2 paused, 3 loads, 5 ready.</summary>
    public double? State;
    /// <summary>Where it is and how long it is (s), and when it said where it is.</summary>
    public double Time = double.NaN, Duration = double.NaN, At = double.NaN;
}

/// <summary>
/// YouTube's player in `holder` (makePlayer), there only while something is played. It is given what plays
/// as the live server says it.
/// </summary>
public sealed class MusicPlayer
{
    /// <summary>How long the player is given to start before the page says how to help it.</summary>
    private const double StartMs = 9000;
    // The error of a player that stumbled, as when YouTube's servers leave it without an answer: a new one
    // often plays. How many are tried for one video, and how long before each. The other errors are for good
    private const double Stumbled = 5, Tries = 3, RetryMs = 3000;
    // The states YouTube gives its player
    private const double Ended = 0, Paused = 2, Loading = 3;

    private readonly Dom.HTMLElement _holder;
    private readonly Action<double, double> _lasts;
    private readonly Action _change;
    private readonly Func<Dom.HTMLIFrameElement> _make;
    private readonly string _origin;
    private readonly Func<double> _now;

    private double _volume;
    private Dom.HTMLIFrameElement? _frame;
    private PanelTrack? _track;
    /// <summary>The video the frame was made with.</summary>
    private string? _first;
    private double _began, _sent, _said;
    private bool _started;
    private double? _calling, _late;
    private string _trouble = "";
    private double? _triedK;
    private double _triedTimes;
    private PlayerHeard _heard = new PlayerHeard();

    /// <summary>`lasts(k, seconds)`: how long that one is, once, 0 for a live one. `change()`: it plays, stops, or cannot, and Trouble says what.</summary>
    public MusicPlayer(Dom.HTMLElement holder, double volume, Action<double, double> lasts, Action change,
        Func<Dom.HTMLIFrameElement>? make = null, string? origin = null, Func<double>? now = null)
    {
        _holder = holder;
        _volume = volume;
        _lasts = lasts;
        _change = change;
        _make = make ?? (() => PlacesPage.Make<Dom.HTMLIFrameElement>("iframe"));
        _origin = origin ?? Origin();
        _now = now ?? (() => Js.Now());
    }

    [Template("location.origin")]
    private static extern string Origin();

    [Template("{frame}.contentWindow?.postMessage(JSON.stringify({ id: 1, channel: \"village\", event: \"command\", func: {func}, args: {args} }), {site})")]
    private static extern void PostCommand(Dom.HTMLIFrameElement frame, string func, Rows<object> args, string site);

    [Template("{frame}.contentWindow?.postMessage(JSON.stringify({ id: 1, channel: \"village\", event: \"listening\" }), {site})")]
    private static extern void PostListening(Dom.HTMLIFrameElement frame, string site);

    private void Tell(string func, Rows<object> args)
    {
        if (_frame != null)
        {
            PostCommand(_frame, func, args, Music.Site);
        }
    }

    private void Call()
    {
        if (_frame != null)
        {
            PostListening(_frame, Music.Site);
        }
    }

    /// <summary>How far a track is by now (ms). One known to be live is joined where it is: it is nowhere else.</summary>
    private double Into(PanelTrack track) => track.Seconds == 0 ? 0 : Math.Max(0, _now() - _began);

    /// <summary>Has the frame there is play the track, from where it is by now.</summary>
    private void Load(PanelTrack track)
    {
        _sent = _now();
        Tell("loadVideoById", Rows.Of<object>(track.Id, Math.Floor(Into(track) / 1000)));
    }

    private void Wrong(string what)
    {
        if (_trouble == what)
        {
            return;
        }

        _trouble = what;
        _change();
    }

    /// <summary>It is given a while to start: a browser may hold the sound back until one presses play in the player itself.</summary>
    private void Wait()
    {
        PlacesPage.Forget(_late);
        _late = PlacesPage.Later(
            () =>
            {
                if (_frame != null && _trouble == "" && _heard.State != Music.Playing)
                {
                    Wrong(_heard.State == Paused ? "paused" : "silent");
                }
            },
            StartMs);
    }

    private void Failed(object? code, PanelTrack track)
    {
        PlacesPage.Forget(_late);
        if (!Js.IsNumber(code) || Js.As<double>(code) != Stumbled)
        {
            Wrong("refused");
            return;
        }

        if (_triedK != track.K)
        {
            _triedK = track.K;
            _triedTimes = 0;
        }

        if (_triedTimes >= Tries)
        {
            Wrong("broken");
            return;
        }

        _triedTimes++;
        _late = PlacesPage.Later(Again, RetryMs);
        Wrong("stumbled");
    }

    /// <summary>A new player in the place of the one that stumbled.</summary>
    private void Again()
    {
        if (_frame == null || _track == null)
        {
            return;
        }

        _frame.remove();
        _frame = null;
        Start(_track, _began);
    }

    private void Start(PanelTrack next, double when)
    {
        bool same = _frame != null && _track != null;
        // It says which video it has when that changes, and only then
        PlayerHeard heard = new PlayerHeard();
        if (_frame != null && _track != null && _track.Id == next.Id && _heard.Id == next.Id)
        {
            heard.Id = _heard.Id;
            heard.Live = _heard.Live;
            heard.Duration = _heard.Duration;
        }

        _heard = heard;
        _track = next;
        _began = when;
        _started = false;
        _trouble = "";
        if (same)
        {
            Load(next);
        }
        else
        {
            _sent = _now();
            Dom.HTMLIFrameElement frame = _make();
            _frame = frame;
            _first = next.Id;
            frame.title = "YouTube player";
            frame.Allow("autoplay; encrypted-media");
            // As for the videos of the chat (the page)
            frame.Referrer("strict-origin-when-cross-origin");
            frame.Sandbox("allow-scripts allow-same-origin allow-popups allow-popups-to-escape-sandbox allow-presentation");
            frame.src = Music.PlayerFor(next.Id, Into(next), _origin);
            _holder.Append(frame);
            // It answers once its own script runs: called until it does
            PlacesPage.Stop(_calling);
            _calling = PlacesPage.Every(Call, 300);
        }

        Wait();
        _change();
    }

    /// <summary>Plays that one, which began for everyone at `when`. The one it plays already goes on.</summary>
    public void Play(PanelTrack next, double when)
    {
        if (_track != null && _track.K == next.K)
        {
            _began = when;
        }
        else
        {
            Start(next, when);
        }
    }

    public void Stop()
    {
        PlacesPage.Stop(_calling);
        PlacesPage.Forget(_late);
        _calling = null;
        if (_frame != null)
        {
            _frame.remove();
        }

        _frame = null;
        _track = null;
        _heard = new PlayerHeard();
        _trouble = "";
    }

    /// <summary>Whether a message of the window came from there, and from nobody else.</summary>
    [Template("({message}.source === {frame}.contentWindow)")]
    private static extern bool IsFrom(Dom.MessageEvent message, Dom.HTMLIFrameElement frame);

    /// <summary>A message of the window: the player's, or nobody's this one knows.</summary>
    public void Hear(Dom.MessageEvent said)
    {
        if (said.origin != Music.Site || _frame == null || _track == null || !IsFrom(said, _frame))
        {
            return;
        }

        object? message;
        try
        {
            message = Js.Parse<object?>(Js.As<string>(said.data));
        }
        catch
        {
            return;
        }

        if (message == null || !Js.IsObject(message))
        {
            return;
        }

        PanelTrack track = _track;
        if (_calling != null)
        {
            PlacesPage.Stop(_calling);
            _calling = null;
            Tell("addEventListener", Rows.Of<object>("onError"));
            Loud(_volume);
            // It heard nothing until now: neither that another one plays since
            if (_first != track.Id)
            {
                Load(track);
            }
        }

        if (Js.Field<string>(message, "event") == "onError")
        {
            Failed(Js.Field<object>(message, "info"), track);
            return;
        }

        object? info = Js.Field<object>(message, "info");
        if (info == null || !Js.IsObject(info))
        {
            return;
        }

        object? video = Js.Field<object>(info, "videoData");
        if (video != null && Js.IsObject(video) && Js.IsString(Js.Field<object>(video, "video_id")))
        {
            // What it said of the one before is not of this one
            string? id = Js.Field<string>(video, "video_id");
            if (_heard.Id != id)
            {
                _heard = new PlayerHeard();
                _heard.Id = id;
            }

            _heard.Live = Js.Truthy(Js.Field<object>(video, "isLive"));
        }

        Follow(info, track);
    }

    /// <summary>What it says of where it is.</summary>
    private void Follow(object info, PanelTrack track)
    {
        PlayerHeard heard = _heard;
        double? before = heard.State;
        if (Js.IsFinite(Js.Field<object>(info, "duration")))
        {
            heard.Duration = Js.Field<double>(info, "duration");
        }

        if (Js.IsInteger(Js.Field<object>(info, "playerState")))
        {
            heard.State = Js.Field<double>(info, "playerState");
        }

        if (Js.IsFinite(Js.Field<object>(info, "currentTime")))
        {
            heard.Time = Js.Field<double>(info, "currentTime");
            heard.At = _now();
        }

        if (heard.Id != track.Id)
        {
            // Still at the one before, long after it was told
            if (Js.Truthy(heard.Id) && _now() - _sent > Music.AgainMs)
            {
                Load(track);
            }

            return;
        }

        if (_said != track.K && (heard.Live || heard.Duration >= 1))
        {
            _said = track.K;
            _lasts(track.K, heard.Live ? 0 : Math.Ceiling(heard.Duration));
        }

        // It took a moment to load: it is sent after the others at once
        if (heard.State == Music.Playing && !_started)
        {
            _started = true;
            _sent = double.NegativeInfinity;
        }

        double? to = Music.CatchUp(heard, _began, _sent, _now());
        if (to != null)
        {
            _sent = _now();
            Tell("seekTo", Rows.Of<object>(Js.As<double>(to), true));
        }

        if (heard.State == before)
        {
            return;
        }

        if (heard.State == Music.Playing)
        {
            _trouble = "";
            _triedTimes = 0;
            PlacesPage.Forget(_late);
        }
        else if (heard.State == Paused)
        {
            _trouble = "paused";
        }
        else if (heard.State != Loading && heard.State != Ended)
        {
            Wait();
        }

        _change();
    }

    private void Loud(double next)
    {
        _volume = next;
        Tell(_volume > 0 ? "unMute" : "mute", new Rows<object>());
        Tell("setVolume", Rows.Of<object>(_volume));
    }

    /// <summary>How loud it is, from 0 to 100.</summary>
    public double Volume
    {
        get => _volume;
        set => Loud(value);
    }

    public Dom.HTMLIFrameElement? Frame => _frame;

    /// <summary>Why nothing is heard: "refused", "paused", "silent", "stumbled", "broken", or "".</summary>
    public string Trouble => _trouble;

    public bool Playing => _track != null && _heard.Id == _track.Id && _heard.State == Music.Playing;

    /// <summary>How far from the others it is (s), for a test.</summary>
    public double? Apart => _heard.State == Music.Playing && !_heard.Live ? _heard.Time + ((_now() - _heard.At) / 1000) - ((_now() - _began) / 1000) : null;
}
