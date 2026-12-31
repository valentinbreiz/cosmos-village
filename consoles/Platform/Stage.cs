using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Village;

/// <summary>What one draws with is made by it: SDL on a console, a pen that writes down what is drawn in the tests.</summary>
public interface IArtist
{
    /// <summary>What draws on that surface. Asked once for each.</summary>
    Canvas PenFor(Surface surface);

    /// <summary>Reads a PNG into that photo.</summary>
    void Develop(Photo photo, byte[] png);
}

/// <summary>
/// What stands for the browser around the game: its clock, its dice, its
/// files, the frames, the events. All of the game runs on the one thread that
/// calls Turn and Frame; what was waited for goes on there too.
/// </summary>
public static class Stage
{
    private sealed class Queue : SynchronizationContext
    {
        public readonly ConcurrentQueue<(SendOrPostCallback Then, object? With)> Waiting = new ConcurrentQueue<(SendOrPostCallback, object?)>();

        public override void Post(SendOrPostCallback d, object? state) => Waiting.Enqueue((d, state));

        public override SynchronizationContext CreateCopy() => this;
    }

    private sealed class Timer
    {
        public int Id;
        public double At, Every;
        public Action Then = null!;
    }

    private static readonly Queue s_queue = new Queue();
    private static readonly List<Timer> s_timers = new List<Timer>();
    private static List<(double Id, Action<double> Then)> s_frames = new List<(double, Action<double>)>(), s_now = new List<(double, Action<double>)>();
    private static readonly List<(object Target, string Type, Delegate Then)> s_listeners = new List<(object, string, Delegate)>();
    private static readonly long s_begun = System.Diagnostics.Stopwatch.GetTimestamp();
    private static readonly Random s_random = new Random();
    private static int s_last;

    /// <summary>The window: what hears the keys.</summary>
    public static readonly object Window = new object();

    /// <summary>Milliseconds since the start.</summary>
    public static Func<double> Now = () => System.Diagnostics.Stopwatch.GetElapsedTime(s_begun).TotalMilliseconds;
    /// <summary>Milliseconds since 1970.</summary>
    public static Func<double> Date = () => (DateTime.UtcNow - DateTime.UnixEpoch).TotalMilliseconds;
    public static Func<double> Random = () => s_random.NextDouble();
    /// <summary>The artwork was taken out of its package, and folded (Artist/Stock.cs), when the program was built.</summary>
    public static bool IsFolded;

#if CTR
    // The .NET of a 3DS has no console
    public static Action<string> Say = _ => { };
#else
    public static Action<string> Say = Console.WriteLine;
#endif
    public static IArtist Artist = null!;
    /// <summary>What sounds come out of, or null where there is no sound.</summary>
    public static ISounds? Sounds;
    /// <summary>A file of the game by its name ("scene.json", "media/x"), or null.</summary>
    public static Func<string, Task<byte[]?>> Files = _ => Task.FromResult<byte[]?>(null);
    /// <summary>What goes on beside the game, a step further each turn: the network, once somebody asked for it.</summary>
    public static Action? Beside;
    public static bool LessMovement, IsHidden;
    /// <summary>Where the screen is and how large, in units of the canvas, and how many of its pixels one is.</summary>
    public static Bounds Box = new Bounds(0, 0, 1280, 720);
    public static double Ratio = 1;
    /// <summary>The canvas one sees.</summary>
    public static Surface Screen = null!;

    /// <summary>To be called first, on the thread of the game.</summary>
    public static void Open()
    {
        SynchronizationContext.SetSynchronizationContext(s_queue);
        Screen = new Surface(Box.Width, Box.Height);
    }

    // --- later ---

    public static void Soon(Action then) => s_queue.Waiting.Enqueue((_ => then(), null));

    public static int Later(Action then, double ms, bool again)
    {
        double wait = Math.Max(0, ms);
        s_timers.Add(new Timer { Id = ++s_last, At = Now() + wait, Every = again ? Math.Max(1, wait) : -1, Then = then });
        return s_last;
    }

    public static void Forget(int id) => s_timers.RemoveAll(timer => timer.Id == id);

    /// <summary>Whatever was waited for and is there, then the timers whose time has come.</summary>
    public static void Turn()
    {
        Beside?.Invoke();
        Run();
        if (s_timers.Count == 0)
        {
            return;
        }

        double now = Now();
        for (int i = 0; i < s_timers.Count; i++)
        {
            Timer timer = s_timers[i];
            if (timer.At > now)
            {
                continue;
            }

            if (timer.Every > 0)
            {
                timer.At = now + timer.Every;
            }
            else
            {
                s_timers.RemoveAt(i--);
            }

            Guard(timer.Then);
        }

        Run();
    }

    private static void Run()
    {
        // What it does may add more: all of it is of this turn, as promises are
        while (s_queue.Waiting.TryDequeue(out (SendOrPostCallback Then, object? With) one))
        {
            try
            {
                one.Then(one.With);
            }
            catch (Exception error)
            {
                Say("error: " + error);
            }
        }
    }

    private static void Guard(Action then)
    {
        try
        {
            then();
        }
        catch (Exception error)
        {
            Say("error: " + error);
        }
    }

    // --- the frames ---

    public static double NextFrame(Action<double> then)
    {
        s_frames.Add((++s_last, then));
        return s_last;
    }

    public static void ForgetFrame(double id) => s_frames.RemoveAll(frame => frame.Id == id);

    /// <summary>One frame: whoever asked for it draws. `stamp` is its time, as Now() has it.</summary>
    public static void Frame(double stamp)
    {
        // Whoever asks while they draw is for the next one
        (s_frames, s_now) = (s_now, s_frames);
        for (int i = 0; i < s_now.Count; i++)
        {
            Action<double> then = s_now[i].Then;
            try
            {
                then(stamp);
            }
            catch (Exception error)
            {
                Say("error: " + error);
            }
        }

        s_now.Clear();
        Run();
    }

    // --- the events ---

    public static void Listen(object target, string type, object then) => s_listeners.Add((target, type, (Delegate)then));

    public static void Unlisten(object target, string type, object then) => s_listeners.RemoveAll(one => one.Target == target && one.Type == type && one.Then == (Delegate)then);

    /// <summary>Tells whoever listens: "resize" and "blur" with nothing, a key, a pointer or the wheel with what it is.</summary>
    public static void Fire<T>(object target, string type, T what)
    {
        foreach ((object Target, string Type, Delegate Then) one in s_listeners.ToArray())
        {
            if (one.Target != target || one.Type != type)
            {
                continue;
            }

            Guard(() =>
            {
                if (one.Then is Action alone)
                {
                    alone();
                }
                else
                {
                    ((Action<T>)one.Then)(what);
                }
            });
        }
    }
}
