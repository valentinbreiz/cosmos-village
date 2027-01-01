using System;
using System.Threading.Tasks;
using Transpose;
using Transpose.Core;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>A sound that was read, ready to be played.</summary>
[External, Name("AudioBuffer")]
public sealed class Clip
{
    private extern Clip();
    /// <summary>In seconds.</summary>
    [Name("duration")] public extern double Duration { get; }
}

/// <summary>
/// What sounds come out of: the browser's own mixer, where each is played beside the others. A browser plays none on a page
/// nobody has touched yet: the first key or click starts it.
/// </summary>
public sealed class Loudspeaker
{
    private readonly double _volume;
    private readonly Action _changed;
    /// <summary>Made at the first key or click.</summary>
    private Dom.AudioContext? _context;
    /// <summary>What every sound is played into.</summary>
    private Dom.GainNode? _out;
    /// <summary>The sounds being played, each a source of its own.</summary>
    private readonly Group<Dom.AudioBufferSourceNode> _playing = new Group<Dom.AudioBufferSourceNode>();

    /// <summary>What the browser gives that the bindings do not say as it is needed here.</summary>
    private static class Browser
    {
        /// <summary>The class of AudioContext, or null.</summary>
        [Template("(globalThis.AudioContext ?? globalThis.webkitAudioContext)")] public static extern object? Kind();
        [Template("new ({kind})()")] public static extern Dom.AudioContext Make(object kind);
        [Template("{context}.state")] public static extern string State(Dom.AudioContext context);
        [Template("({context}.onstatechange = {then})")] public static extern void OnState(Dom.AudioContext context, Action then);
        /// <summary>A browser that does not want to yet says so by an error, which is nothing.</summary>
        [Template("{context}.resume().catch(() => {})")] public static extern void Resume(Dom.AudioContext context);
        /// <summary>A promise, that `await` takes as it is, without a Task around it.</summary>
        [Template("{context}.decodeAudioData({wav})")] public static extern Task<Clip> Decode(Dom.AudioContext context, es5.ArrayBuffer wav);
        [Template("({source}.buffer = {clip})")] public static extern void Put(Dom.AudioBufferSourceNode source, Clip clip);
        [Template("({source}.onended = {then})")] public static extern void OnEnded(Dom.AudioBufferSourceNode source, Action then);
        [Template("globalThis.addEventListener?.({name}, {then}, true)")] public static extern void Listen(string name, Action then);
    }

    /// <summary>`changed`: whether it plays, or may, is not as it was.</summary>
    public Loudspeaker(double volume, Action changed)
    {
        _volume = volume;
        _changed = changed;
        Action wake = () => Wake();
        Browser.Listen("pointerdown", wake);
        // The end of a touch: a browser does not count its start as one
        Browser.Listen("pointerup", wake);
        Browser.Listen("keydown", wake);
    }

    /// <summary>Whether there is sound: whether the browser lets the page play some yet.</summary>
    public bool IsReady => _context != null && Browser.State(_context) == "running";
    public bool IsPlaying => _playing.Count > 0;
    /// <summary>What every sound is played into, for whoever measures it.</summary>
    public object? Out => _out;

    private void Wake()
    {
        if (_context == null)
        {
            object? kind = Browser.Kind();
            if (kind == null)
            {
                return;
            }

            _context = Browser.Make(kind);
            _out = _context.createGain();
            _out.gain.value = _volume;
            _out.connect(_context.destination);
            Browser.OnState(_context, () => _changed());
            _changed();
        }

        if (Browser.State(_context) == "suspended")
        {
            Browser.Resume(_context);
        }
    }

    /// <summary>Reads a wav.</summary>
    public Task<Clip> Read(es5.ArrayBuffer wav) => Browser.Decode(Js.As<Dom.AudioContext>(_context), wav);

    /// <summary>Plays that, until it ended.</summary>
    public Task Play(Clip clip)
    {
        TaskCompletionSource<bool> played = new TaskCompletionSource<bool>();
        Dom.AudioBufferSourceNode source = Js.As<Dom.AudioContext>(_context).createBufferSource();
        int timer = 0;
        Action ended = () =>
        {
            Js.Forget(timer);
            _playing.Drop(source);
            _changed();
            played.TrySetResult(true);
        };
        Browser.Put(source, clip);
        source.connect(Js.As<Dom.GainNode>(_out));
        Browser.OnEnded(source, ended);
        // A browser that stops the sound says nothing of it: the line is not taken as being said for good
        timer = Js.Later(ended, (clip.Duration * 1000) + 2000);
        _playing.Add(source);
        source.start();
        _changed();
        return played.Task;
    }

    /// <summary>What is being played stops.</summary>
    public void Hush()
    {
        Rows<Dom.AudioBufferSourceNode> playing = _playing.Items();
        for (int i = 0; i < playing.Count; i++)
        {
            try
            {
                playing[i].stop();
            }
            catch (Exception)
            {
                // Already ended
            }
        }
    }
}
