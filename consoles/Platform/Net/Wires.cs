using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Village;

/// <summary>The connections of this console, encrypted: Wire/wire.c, which has a thread of its own. Nothing here waits.</summary>
internal static unsafe class Wires
{
    private const string Library = "wire";
    public const int Opening = 0, Open = 1, Ended = 2, Failed = 3;
    /// <summary>Why one failed: the console's clock is wrong, and no certificate is of its day.</summary>
    public const int Clock = 3;

    [DllImport(Library)] private static extern int wire_start(byte* roots, int size);
    [DllImport(Library)] private static extern void wire_stop();
    [DllImport(Library)] private static extern int wire_open(byte* host, int port, int secure);
    [DllImport(Library)] private static extern int wire_state(int wire);
    [DllImport(Library)] private static extern int wire_error(int wire);
    [DllImport(Library)] private static extern int wire_detail(int wire);
    [DllImport(Library)] private static extern int wire_send(int wire, byte* bytes, int size);
    [DllImport(Library)] private static extern int wire_read(int wire, byte* to, int size);
    [DllImport(Library)] private static extern void wire_close(int wire);
    [DllImport(Library)] private static extern int wire_random(byte* to, int size);
    [DllImport(Library)] private static extern void wire_accept(byte* key, int size, byte* to);

    private static bool s_started;

    /// <summary>Starts the network. `roots`: the certificates trusted, PEM. False, and there is none, when the console has none to give.</summary>
    public static bool Start(byte[] roots)
    {
        byte[] ended = new byte[roots.Length + 1];
        roots.CopyTo(ended, 0);
        fixed (byte* from = ended)
        {
            int said = wire_start(from, ended.Length);
            s_started = said == 0;
            if (said != 0)
            {
                Stage.Say("network: not started, " + said);
            }
        }

        return s_started;
    }

    public static void Stop()
    {
        if (s_started)
        {
            wire_stop();
        }

        s_started = false;
    }

    public static int OpenTo(string host, int port, bool secure)
    {
        byte[] name = Encoding.ASCII.GetBytes(host + "\0");
        fixed (byte* from = name)
        {
            return s_started ? wire_open(from, port, secure ? 1 : 0) : -1;
        }
    }

    public static int StateOf(int wire) => wire < 0 ? Failed : wire_state(wire);
    public static int ErrorOf(int wire) => wire < 0 ? 0 : wire_error(wire);

    /// <summary>For a log: never what was sent.</summary>
    public static string WhyOf(int wire) => wire < 0 ? "no connection" : "error " + wire_error(wire) + ", " + wire_detail(wire);

    public static bool Send(int wire, ReadOnlySpan<byte> bytes)
    {
        fixed (byte* from = bytes)
        {
            return wire >= 0 && wire_send(wire, from, bytes.Length) != 0;
        }
    }

    public static int Read(int wire, Span<byte> to)
    {
        fixed (byte* room = to)
        {
            return wire < 0 ? 0 : wire_read(wire, room, to.Length);
        }
    }

    public static void Close(int wire)
    {
        if (wire >= 0)
        {
            wire_close(wire);
        }
    }

    /// <summary>Bytes nobody can guess.</summary>
    public static void Chance(Span<byte> to)
    {
        fixed (byte* room = to)
        {
            if (wire_random(room, to.Length) == 0)
            {
                throw new InvalidOperationException("This console gives no chance.");
            }
        }
    }

    /// <summary>What a server answers to that key of a WebSocket.</summary>
    public static string Accept(string key)
    {
        byte[] letters = Encoding.ASCII.GetBytes(key);
        byte* sum = stackalloc byte[20];
        fixed (byte* from = letters)
        {
            wire_accept(from, letters.Length, sum);
        }

        return Convert.ToBase64String(new ReadOnlySpan<byte>(sum, 20));
    }
}

/// <summary>Bytes that came and are not read yet.</summary>
internal sealed class Inbox
{
    private byte[] _bytes = new byte[2048];
    private int _from, _size;

    public ReadOnlySpan<byte> There => _bytes.AsSpan(_from, _size);
    public int Size => _size;

    /// <summary>Takes what came by that wire since, some of it at once. Whether there was any.</summary>
    public bool Fill(int wire)
    {
        const int Least = 2048, Most = 65536;
        int all = 0;
        while (all < Most)
        {
            if (_bytes.Length - _from - _size < Least)
            {
                if (_size + Least > _bytes.Length)
                {
                    Array.Resize(ref _bytes, _bytes.Length * 2);
                }

                Array.Copy(_bytes, _from, _bytes, 0, _size);
                _from = 0;
            }

            int came = Wires.Read(wire, _bytes.AsSpan(_from + _size));
            if (came == 0)
            {
                break;
            }

            _size += came;
            all += came;
        }

        return all > 0;
    }

    public void Skip(int many)
    {
        _from += many;
        _size -= many;
        if (_size == 0)
        {
            _from = 0;
            if (_bytes.Length > 65536)
            {
                _bytes = new byte[2048];
            }
        }
    }

    public void Clear() => Skip(_size);

    /// <summary>The head of an answer, up to its empty line: read off, or null while it is not whole.</summary>
    public string[]? Head()
    {
        const int Longest = 32768;
        int end = There.IndexOf("\r\n\r\n"u8);
        if (end < 0)
        {
            return _size > Longest ? throw new FormatException("No end to the head of an answer.") : null;
        }

        string[] lines = Encoding.Latin1.GetString(There.Slice(0, end)).Split("\r\n");
        Skip(end + 4);
        return lines;
    }
}

/// <summary>All that goes on, one step further each frame.</summary>
internal static class Net
{
    private static readonly List<Func<bool>> s_going = new List<Func<bool>>();

    /// <summary>Called each turn of the game until it gives false.</summary>
    public static void Follow(Func<bool> turn)
    {
        Stage.Beside = Turn;
        s_going.Add(turn);
    }

    private static void Turn()
    {
        for (int i = 0; i < s_going.Count; i++)
        {
            if (!s_going[i]())
            {
                s_going.RemoveAt(i--);
            }
        }
    }
}
