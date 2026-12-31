using System;
using System.Threading.Tasks;
using Transpose;
using Transpose.Core;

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
/// What was written before there is any sound (Loudspeaker) is not said. Whether
/// lines are read is the member's choice, kept in this browser or on this console.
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
    private readonly Loudspeaker _sound;
    private bool _wanted;

    /// <summary>How many lines were asked for, said, passed over, or failed.</summary>
    [ObjectLiteral]
    public sealed class Tally
    {
        [Name("asked")] public double Asked;
        [Name("said")] public double Said;
        [Name("passed")] public double Passed;
        [Name("failed")] public double Failed;
    }

    /// <summary>
    /// `ask(who, text)` asks for the sound of a line by that writer: its wav, or null.
    /// `change()`: something one shows changed, as on, off, a line started or ended.
    /// </summary>
    public Speech(Func<string, string, Task<es5.ArrayBuffer?>?> ask, Action? change = null)
    {
        _ask = ask;
        _change = change;
        _wanted = KeptChoice.IsOn(ChoiceKey);
        _sound = new Loudspeaker(Volume, Changed);
    }

    /// <summary>Whether lines are read.</summary>
    [Name("on")] public bool On { get => _wanted; }
    /// <summary>Whether there is sound yet.</summary>
    [Name("ready")] public bool Ready { get => _sound.IsReady; }
    [Name("saying")] public bool Saying { get => _sound.IsPlaying; }
    /// <summary>A new object literal has no field until it is given one: hence the zeros.</summary>
    [Name("counts")] public readonly Tally Counts = new Tally { Asked = 0, Said = 0, Passed = 0, Failed = 0 };
    /// <summary>What every line is played into, for whoever measures it.</summary>
    [Name("out")] public object? Out { get => _sound.Out; }

    private void Changed()
    {
        _change?.Invoke();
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

    /// <summary>A sound that could not be asked for is none.</summary>
    private static async Task<es5.ArrayBuffer?> OrNone(Task<es5.ArrayBuffer?>? asked)
    {
        try
        {
            return asked == null ? null : await asked;
        }
        catch
        {
            return null;
        }
    }

    private async Task SayOnce(Task<es5.ArrayBuffer?>? asked)
    {
        try
        {
            es5.ArrayBuffer? wav = await OrNone(asked);
            if (wav == null || !_wanted)
            {
                Counts.Passed++;
                return;
            }

            Clip clip = await _sound.Read(wav);
            if (!_wanted)
            {
                return;
            }

            await _sound.Play(clip);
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
        KeptChoice.Turn(ChoiceKey, on);
        if (!on)
        {
            _sound.Hush();
        }

        Changed();
    }
}
