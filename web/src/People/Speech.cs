using System;
using System.Threading.Tasks;
using Transpose;
using Transpose.Core;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>
/// Lines said aloud (speech.js): what is written in the room of a map, read by a
/// voice, and what the old tree answers.
///
/// The sound is made on the server and comes through the live server: one wav per
/// line, in the voice that server gives its writer. Here it is only played, each
/// line as soon as its sound is there: none waits for another, and lines that come
/// close together are said over one another.
///
/// A browser plays no sound on a page nobody has touched yet: the first key or
/// click starts it, and what was written before that is not said. Whether lines
/// are read is the member's choice, kept in this browser.
/// </summary>
public sealed class Speech
{
    /// <summary>Of lines that come together, how many are said: the last ones.</summary>
    public const int Together = 3;
    /// <summary>Where the choice is kept: "off", or nothing.</summary>
    public const string ChoiceKey = "village.speech";
    private const double Volume = 0.8;

    private readonly Func<string, string, Task<es5.ArrayBuffer?>?> _ask;
    private readonly Action? _change;
    private bool _wanted;
    /// <summary>Made at the first key or click.</summary>
    private Dom.AudioContext? _context;
    /// <summary>What every line is played into.</summary>
    private Dom.GainNode? _out;
    /// <summary>The lines being played, each a source of its own.</summary>
    private readonly Group<Dom.AudioBufferSourceNode> _voices = new Group<Dom.AudioBufferSourceNode>();

    /// <summary>How many lines were asked for, said, passed over, or failed.</summary>
    [ObjectLiteral]
    public sealed class Tally
    {
        [Name("asked")] public double Asked;
        [Name("said")] public double Said;
        [Name("passed")] public double Passed;
        [Name("failed")] public double Failed;
    }

    /// <summary>What the browser gives that the bindings do not say as it is needed here.</summary>
    private static class Browser
    {
        [Template("localStorage.getItem({key})")] public static extern string? Kept(string key);
        [Template("localStorage.setItem({key}, {value})")] public static extern void Keep(string key, string value);
        [Template("localStorage.removeItem({key})")] public static extern void Drop(string key);
        /// <summary>The class of AudioContext, or null.</summary>
        [Template("(globalThis.AudioContext ?? globalThis.webkitAudioContext)")] public static extern object? Kind();
        [Template("new ({kind})()")] public static extern Dom.AudioContext Make(object kind);
        [Template("{context}.state")] public static extern string State(Dom.AudioContext context);
        [Template("({context}.onstatechange = {then})")] public static extern void OnState(Dom.AudioContext context, Action then);
        /// <summary>A browser that does not want to yet says so by an error, which is nothing.</summary>
        [Template("{context}.resume().catch(() => {})")] public static extern void Resume(Dom.AudioContext context);
        /// <summary>A sound that could not be asked for is none. A promise, as Decode: what `await` takes as it is, without a Task around it.</summary>
        [Template("Transpose.toPromise({asked}).catch(() => null)")] public static extern Task<es5.ArrayBuffer?> OrNone(Task<es5.ArrayBuffer?>? asked);
        [Template("{context}.decodeAudioData({wav})")] public static extern Task<Dom.AudioBuffer> Decode(Dom.AudioContext context, es5.ArrayBuffer wav);
        [Template("({source}.onended = {then})")] public static extern void OnEnded(Dom.AudioBufferSourceNode source, Action then);
        [Template("globalThis.addEventListener?.({name}, {then}, true)")] public static extern void Listen(string name, Action then);
    }

    /// <summary>
    /// `ask(who, text)` asks for the sound of a line by that writer: its wav, or null.
    /// `change()`: something a page shows changed, as on, off, a line started or ended.
    /// </summary>
    public Speech(Func<string, string, Task<es5.ArrayBuffer?>?> ask, Action? change = null)
    {
        _ask = ask;
        _change = change;
        _wanted = Kept() != "off";
        Action wake = () => Wake();
        Browser.Listen("pointerdown", wake);
        // The end of a touch: a browser does not count its start as one
        Browser.Listen("pointerup", wake);
        Browser.Listen("keydown", wake);
    }

    /// <summary>Whether lines are read.</summary>
    [Name("on")] public bool On { get => _wanted; }
    /// <summary>Whether the browser lets the page play sound yet.</summary>
    [Name("ready")] public bool Ready { get => _context != null && Browser.State(_context) == "running"; }
    [Name("saying")] public bool Saying { get => _voices.Count > 0; }
    /// <summary>A new object literal has no field until it is given one: hence the zeros.</summary>
    [Name("counts")] public readonly Tally Counts = new Tally { Asked = 0, Said = 0, Passed = 0, Failed = 0 };
    /// <summary>What every line is played into, for whoever measures it.</summary>
    [Name("out")] public Dom.GainNode? Out { get => _out; }

    private static string? Kept()
    {
        try
        {
            return Browser.Kept(ChoiceKey);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private void Changed()
    {
        _change?.Invoke();
    }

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
            _out.gain.value = Volume;
            _out.connect(_context.destination);
            Browser.OnState(_context, () => Changed());
            Changed();
        }

        if (Browser.State(_context) == "suspended")
        {
            Browser.Resume(_context);
        }
    }

    /// <summary>Plays a sound, until it ended.</summary>
    private Task Play(Dom.AudioBuffer sound)
    {
        TaskCompletionSource<bool> played = new TaskCompletionSource<bool>();
        Dom.AudioBufferSourceNode source = Js.As<Dom.AudioContext>(_context).createBufferSource();
        int timer = 0;
        Action ended = () =>
        {
            Js.Forget(timer);
            _voices.Drop(source);
            Changed();
            played.TrySetResult(true);
        };
        source.buffer = sound;
        source.connect(Js.As<Dom.GainNode>(_out));
        Browser.OnEnded(source, ended);
        // A browser that stops the sound says nothing of it: the line is not taken as being said for good
        timer = Js.Later(ended, (sound.duration * 1000) + 2000);
        _voices.Add(source);
        source.start();
        Changed();
        return played.Task;
    }

    /// <summary>Says a line by that writer, as soon as its sound is there.</summary>
    [Name("say")] public void Say(string who, string text)
    {
        if (!_wanted || !Ready)
        {
            Counts.Passed++;
            return;
        }

        Counts.Asked++;
        _ = SayOnce(_ask(who, text));
    }

    private async Task SayOnce(Task<es5.ArrayBuffer?>? asked)
    {
        try
        {
            es5.ArrayBuffer? wav = await Browser.OrNone(asked);
            if (wav == null || !_wanted)
            {
                Counts.Passed++;
                return;
            }

            Dom.AudioBuffer sound = await Browser.Decode(Js.As<Dom.AudioContext>(_context), wav);
            if (!_wanted)
            {
                return;
            }

            await Play(sound);
            Counts.Said++;
        }
        catch (Exception)
        {
            Counts.Failed++;
        }
    }

    /// <summary>Lines are read from now on, or no longer: what is being said stops.</summary>
    [Name("turn")] public void Turn(bool on)
    {
        _wanted = on;
        try
        {
            if (on)
            {
                Browser.Drop(ChoiceKey);
            }
            else
            {
                Browser.Keep(ChoiceKey, "off");
            }
        }
        catch (Exception)
        {
            // A browser that keeps nothing: the choice lasts as long as the page
        }

        if (!on)
        {
            Rows<Dom.AudioBufferSourceNode> saying = _voices.Items();
            for (int i = 0; i < saying.Count; i++)
            {
                try
                {
                    saying[i].stop();
                }
                catch (Exception)
                {
                    // Already ended
                }
            }
        }

        Changed();
    }
}
