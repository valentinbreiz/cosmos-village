using System;
using System.Collections.Generic;
using System.Buffers.Binary;
using System.IO;
using System.Text;
using Transpose.Core;

namespace Village;

/// <summary>The WebSocket of a browser, for the one connection of the village to its live server.</summary>
internal sealed class LiveSocket
{
    private const int Continued = 0, Words = 1, Data = 2, Closing = 8, Ping = 9, Pong = 10;
    private const int Longest = 4 << 20;
    /// <summary>The server asks every 25 seconds whether one is there: after three in vain, it is not.</summary>
    private const double SilentMs = 80000;
    private const double OpeningMs = 30000, FarewellMs = 2000;

    private readonly WebAddress _to;
    private readonly string _key;
    private readonly int _wire;
    private readonly Inbox _in = new Inbox();
    private readonly double _since = Stage.Now();
    private double _heard = Stage.Now(), _closed;
    private MemoryStream? _parts;
    private int _kind;

    /// <summary>0: opening, 1: open, 2: closing, 3: closed.</summary>
    public int ReadyState { get; private set; }
    public string BinaryType { get; set; } = "";
    public Action? OnOpen { get; set; }
    public Action<LiveEvent>? OnMessage { get; set; }
    public Action? OnClose { get; set; }

    public LiveSocket(string address)
    {
        _to = new WebAddress(address);
        if (!_to.IsSecure && !NetPage.IsHere(_to.Hostname))
        {
            throw new InvalidOperationException("Only what is encrypted is asked.");
        }

        Span<byte> chance = stackalloc byte[16];
        Wires.Chance(chance);
        _key = Convert.ToBase64String(chance);
        _wire = Wires.OpenTo(_to.Hostname, _to.Port, _to.IsSecure);
        // The server takes the pages of its site, and this is the same village
        Wires.Send(_wire, Encoding.ASCII.GetBytes("GET " + _to.Target + " HTTP/1.1\r\nHost: " + _to.Host + "\r\nUser-Agent: " + NetPage.Program
            + "\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Version: 13\r\nSec-WebSocket-Key: " + _key
            + "\r\nOrigin: " + (_to.IsSecure ? "https://" : "http://") + _to.Host + "\r\n\r\n"));
        Net.Follow(Turn);
    }

    public void Send(string text)
    {
        if (ReadyState == 1)
        {
            Write(Words, Encoding.UTF8.GetBytes(text));
        }
    }

    public void Close()
    {
        if (ReadyState >= 2)
        {
            return;
        }

        if (ReadyState == 1)
        {
            Write(Closing, new byte[] { 1000 >> 8, 1000 & 255 });
        }

        _closed = Stage.Now();
        ReadyState = 2;
    }

    /// <summary>One frame, whole. What a client sends is mixed with four bytes of chance.</summary>
    private void Write(int kind, ReadOnlySpan<byte> bytes)
    {
        int head = bytes.Length < 126 ? 2 : bytes.Length < 65536 ? 4 : 10;
        byte[] frame = new byte[head + 4 + bytes.Length];
        frame[0] = (byte)(0x80 | kind);
        frame[1] = (byte)(0x80 | (head == 2 ? bytes.Length : head == 4 ? 126 : 127));
        if (head == 4)
        {
            BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(2), (ushort)bytes.Length);
        }
        else if (head == 10)
        {
            BinaryPrimitives.WriteInt64BigEndian(frame.AsSpan(2), bytes.Length);
        }

        Span<byte> mask = frame.AsSpan(head, 4);
        Wires.Chance(mask);
        for (int i = 0; i < bytes.Length; i++)
        {
            frame[head + 4 + i] = (byte)(bytes[i] ^ mask[i & 3]);
        }

        Wires.Send(_wire, frame);
    }

    private bool Turn()
    {
        try
        {
            double now = Stage.Now();
            bool over = Wires.StateOf(_wire) >= Wires.Ended;
            while (_in.Fill(_wire))
            {
                _heard = now;
                if (!Read())
                {
                    return End();
                }
            }

            if (over || now - _heard > SilentMs || (ReadyState == 0 && now - _since > OpeningMs) || (ReadyState == 2 && now - _closed > FarewellMs))
            {
                return End();
            }

            return true;
        }
        catch (Exception error)
        {
            Stage.Say("live: " + error.Message);
            return End();
        }
    }

    private bool End()
    {
        if (Wires.ErrorOf(_wire) != 0)
        {
            Stage.Say("live: " + Wires.WhyOf(_wire));
        }

        Wires.Close(_wire);
        ReadyState = 3;
        OnClose?.Invoke();
        return false;
    }

    /// <summary>False once the server said goodbye.</summary>
    private bool Read()
    {
        if (ReadyState == 0)
        {
            string[]? lines = _in.Head();
            if (lines == null)
            {
                return true;
            }

            List<(string, string)> headers = new List<(string, string)>();
            int status = Http.ReadHead(lines, headers);
            if (status != 101 || Http.HeaderOf(headers, "Sec-WebSocket-Accept") != Wires.Accept(_key))
            {
                Stage.Say("live: refused, " + status);
                return false;
            }

            ReadyState = 1;
            OnOpen?.Invoke();
        }

        while (_in.Size >= 2)
        {
            ReadOnlySpan<byte> there = _in.There;
            int kind = there[0] & 15, length = there[1] & 127, head = length == 126 ? 4 : length == 127 ? 10 : 2;
            bool isLast = (there[0] & 0x80) != 0;
            if ((there[0] & 0x70) != 0 || (there[1] & 0x80) != 0)
            {
                throw new FormatException("No frame of a server.");
            }

            if (there.Length < head)
            {
                return true;
            }

            long size = head == 2 ? length : head == 4 ? BinaryPrimitives.ReadUInt16BigEndian(there.Slice(2)) : BinaryPrimitives.ReadInt64BigEndian(there.Slice(2));
            if (size is < 0 or > Longest || (kind >= Closing && (size > 125 || !isLast)))
            {
                throw new FormatException("Too long a message.");
            }

            if (there.Length < head + size)
            {
                return true;
            }

            byte[] bytes = there.Slice(head, (int)size).ToArray();
            _in.Skip(head + (int)size);
            if (!Take(kind, isLast, bytes))
            {
                return false;
            }
        }

        return true;
    }

    private bool Take(int kind, bool isLast, byte[] bytes)
    {
        switch (kind)
        {
            case Ping:
                Write(Pong, bytes);
                return true;
            case Pong:
                return true;
            case Closing:
                if (ReadyState == 1)
                {
                    Write(Closing, bytes.AsSpan(0, Math.Min(2, bytes.Length)));
                }

                return false;
            case Words:
            case Data:
                if (_parts != null)
                {
                    throw new FormatException("A message in the middle of another.");
                }

                _kind = kind;
                if (isLast)
                {
                    Tell(bytes);
                    return true;
                }

                _parts = new MemoryStream();
                _parts.Write(bytes);
                return true;
            case Continued when _parts != null:
                _parts.Write(bytes);
                if (_parts.Length > Longest)
                {
                    throw new FormatException("Too long a message.");
                }

                if (isLast)
                {
                    byte[] all = _parts.ToArray();
                    _parts = null;
                    Tell(all);
                }

                return true;
            default:
                throw new FormatException("No frame of a server.");
        }
    }

    private void Tell(byte[] bytes)
    {
        // One that is closing hears nothing more
        if (ReadyState != 1)
        {
            return;
        }

        try
        {
            OnMessage?.Invoke(new LiveEvent { Data = _kind == Words ? Encoding.UTF8.GetString(bytes) : new es5.ArrayBuffer(bytes) });
        }
        catch (Exception error)
        {
            // What was said is lost, not the connection
            Stage.Say("error: " + error);
        }
    }
}

/// <summary>What the connection asks of a page and of its window: a console shows the village, or does not run it.</summary>
internal static class LivePage
{
    public static void Listen(string type, Action<LiveEvent> then) { }
    public static void Unlisten(string type, Action<LiveEvent> then) { }
    public static void ListenPage(string type, Action then) { }
    public static void UnlistenPage(string type, Action then) { }
    public static bool IsShown() => !Stage.IsHidden;
    public static bool Draws() => true;
    public static void NextFrame(Action then) => Stage.NextFrame(_ => then());
    public static bool IsBuffer(object? data) => data is es5.ArrayBuffer;
    public static double FirstNumber(es5.ArrayBuffer buffer) => BinaryPrimitives.ReadUInt32BigEndian(buffer.Data);
}
