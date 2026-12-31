using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;

namespace Village;

/// <summary>What a server answered: all of it is there.</summary>
internal sealed class HttpAnswer
{
    private readonly List<(string Name, string Value)> _headers;
    private readonly byte[] _body;

    public HttpAnswer(int status, List<(string, string)> headers, byte[] body)
    {
        Status = status;
        _headers = headers;
        _body = body;
    }

    public int Status { get; }
    public bool Ok => Status is >= 200 and < 300;

    public string? Header(string name) => Http.HeaderOf(_headers, name);
    public async Task<object?> Json() => Village.Json.Read(_body);
    public async Task<string> Text() => Encoding.UTF8.GetString(_body);
    public async Task<PastedFile> Blob() => new PastedFile(_body, Header("Content-Type") ?? "");
}

/// <summary>What came of an address: a picture, by its bytes.</summary>
public sealed class PastedFile
{
    internal readonly byte[] Data;
    public PastedFile(byte[] data, string type) { Data = data; Type = type; }
    public string Type { get; }
    public double Size => Data.Length;
}

/// <summary>`fetch`, over HTTP/1.1. A connection is kept for the next question to the same server, two at most.</summary>
internal static class Http
{
    /// <summary>The largest answer: one could not keep more on a 3DS.</summary>
    private const int LargestBody = 2 << 20;
    private const double UsualMs = 30000, KeptMs = 60000;
    private const int LinesEach = 2;

    private static readonly List<Line> s_lines = new List<Line>();

    /// <summary>A question on its way.</summary>
    private sealed class Asked
    {
        public readonly TaskCompletionSource<HttpAnswer> Source = new TaskCompletionSource<HttpAnswer>();
        public byte[] Bytes = Array.Empty<byte>();
        public double Until;
        /// <summary>A GET: asked twice, it does nothing twice.</summary>
        public bool IsHarmless, WasAskedAgain;
    }

    public static string? HeaderOf(List<(string Name, string Value)> headers, string name)
    {
        foreach ((string Name, string Value) one in headers)
        {
            if (string.Equals(one.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return one.Value;
            }
        }

        return null;
    }

    /// <summary>The number of an answer and its headers, from the lines of its head.</summary>
    public static int ReadHead(string[] lines, List<(string, string)> headers)
    {
        string first = lines[0];
        if (!first.StartsWith("HTTP/1.", StringComparison.Ordinal) || first.Length < 12 || !int.TryParse(first.AsSpan(9, 3), NumberStyles.None, CultureInfo.InvariantCulture, out int status))
        {
            throw new FormatException("No answer of HTTP.");
        }

        for (int i = 1; i < lines.Length; i++)
        {
            int colon = lines[i].IndexOf(':');
            if (colon > 0)
            {
                headers.Add((lines[i].Substring(0, colon), lines[i].Substring(colon + 1).Trim()));
            }
        }

        return status;
    }

    public static Task<HttpAnswer> Fetch(WebAddress to, HttpOptions options)
    {
        if (!to.IsSecure && !NetPage.IsHere(to.Hostname))
        {
            throw new InvalidOperationException("Only what is encrypted is asked.");
        }

        string method = options.Method ?? "GET";
        StringBuilder head = new StringBuilder();
        head.Append(method).Append(' ').Append(to.Target).Append(" HTTP/1.1\r\nHost: ").Append(to.Host).Append("\r\nUser-Agent: ").Append(NetPage.Program).Append("\r\nAccept: */*\r\n");
        if (options.Headers != null)
        {
            Rows<string> names = Js.Keys(options.Headers);
            for (int i = 0; i < names.Count; i++)
            {
                string value = Js.TextOf(Js.Field<object>(options.Headers, names[i]));
                // A line of its own in there would be another header
                if (value.AsSpan().IndexOfAnyExceptInRange(' ', '~') >= 0)
                {
                    throw new FormatException("No header: " + names[i] + ".");
                }

                head.Append(names[i]).Append(": ").Append(value).Append("\r\n");
            }
        }

        byte[] body = options.Body == null ? Array.Empty<byte>() : Encoding.UTF8.GetBytes((string)options.Body);
        if (method != "GET")
        {
            head.Append("Content-Length: ").Append(body.Length.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
        }

        head.Append("\r\n");
        Asked asked = new Asked { Until = options.Signal is double until ? until : Stage.Now() + UsualMs, IsHarmless = method == "GET" };
        byte[] first = Encoding.ASCII.GetBytes(head.ToString());
        asked.Bytes = new byte[first.Length + body.Length];
        first.CopyTo(asked.Bytes, 0);
        body.CopyTo(asked.Bytes, first.Length);
        LineTo(to).Waiting.Add(asked);
        return asked.Source.Task;
    }

    private static Line LineTo(WebAddress to)
    {
        Line? best = null;
        int many = 0;
        foreach (Line line in s_lines)
        {
            if (line.Host == to.Hostname && line.Port == to.Port && line.IsSecure == to.IsSecure)
            {
                many++;
                if (best == null || line.Busy < best.Busy)
                {
                    best = line;
                }
            }
        }

        if (best == null || (best.Busy > 0 && many < LinesEach))
        {
            best = new Line(to);
            s_lines.Add(best);
            Net.Follow(best.Turn);
        }

        return best;
    }

    /// <summary>One connection, and the questions that wait for it.</summary>
    private sealed class Line
    {
        public readonly string Host;
        public readonly int Port;
        public readonly bool IsSecure;
        public readonly List<Asked> Waiting = new List<Asked>();
        public int Busy => Waiting.Count + (_now == null ? 0 : 1);

        private readonly Inbox _in = new Inbox();
        private int _wire = -1;
        /// <summary>It answered something already.</summary>
        private bool _isKnown;
        private double _idleSince = Stage.Now();
        // Of the question asked
        private Asked? _now;
        private bool _began;
        private int _status;
        private List<(string, string)> _headers = new List<(string, string)>();
        private byte[] _body = Array.Empty<byte>();
        private int _size;
        /// <summary>The bytes to come: of the whole, or of the chunk. -1: until the end.</summary>
        private int _left;
        private bool _isChunked, _isLast;

        public Line(WebAddress to)
        {
            Host = to.Hostname;
            Port = to.Port;
            IsSecure = to.IsSecure;
        }

        public bool Turn()
        {
            double now = Stage.Now();
            for (int i = 0; i < Waiting.Count; i++)
            {
                if (now > Waiting[i].Until)
                {
                    Asked late = Waiting[i];
                    Waiting.RemoveAt(i--);
                    late.Source.TrySetException(new TimeoutException("No answer in time."));
                }
            }

            if (_now == null && Waiting.Count > 0)
            {
                Begin(Waiting[0]);
                Waiting.RemoveAt(0);
            }

            if (_now == null)
            {
                if (now - _idleSince < KeptMs)
                {
                    return true;
                }

                HangUp();
                s_lines.Remove(this);
                return false;
            }

            try
            {
                Listen(_now);
            }
            catch (Exception error)
            {
                Fail(error);
            }

            if (_now != null && now > _now.Until)
            {
                Fail(new TimeoutException("No answer in time."));
            }

            return true;
        }

        private void Begin(Asked asked)
        {
            if (Wires.StateOf(_wire) is not (Wires.Open or Wires.Opening) || _in.Size > 0)
            {
                HangUp();
                _wire = Wires.OpenTo(Host, Port, IsSecure);
            }

            _now = asked;
            _began = false;
            _status = 0;
            if (!Wires.Send(_wire, asked.Bytes))
            {
                Fail(new InvalidOperationException("Not sent."));
            }
        }

        private void HangUp()
        {
            Wires.Close(_wire);
            _wire = -1;
            _isKnown = false;
            _in.Clear();
        }

        private void Fail(Exception error)
        {
            Asked? asked = _now;
            if (asked == null)
            {
                return;
            }

            if (Wires.ErrorOf(_wire) != 0)
            {
                Stage.Say("network: " + Host + ", " + Wires.WhyOf(_wire));
                NetPage.LastError = Wires.ErrorOf(_wire);
            }

            // A server lets go of a connection it keeps when it likes
            bool again = _isKnown && !_began && asked.IsHarmless && !asked.WasAskedAgain && Stage.Now() < asked.Until;
            HangUp();
            _now = null;
            _idleSince = Stage.Now();
            if (again)
            {
                asked.WasAskedAgain = true;
                Waiting.Insert(0, asked);
                return;
            }

            asked.Source.TrySetException(error);
        }

        private void Listen(Asked asked)
        {
            // The end is looked for first: what came before it is then all there
            bool over = Wires.StateOf(_wire) >= Wires.Ended;
            while (_in.Fill(_wire))
            {
                _began = true;
                if (Read())
                {
                    Finish(asked);
                    return;
                }
            }

            if (!over)
            {
                return;
            }

            if (_status != 0 && _left == -1 && Wires.StateOf(_wire) == Wires.Ended)
            {
                Finish(asked);
                return;
            }

            throw new InvalidOperationException("The connection was lost.");
        }

        /// <summary>Whether the answer is whole.</summary>
        private bool Read()
        {
            while (_status == 0)
            {
                string[]? lines = _in.Head();
                if (lines == null)
                {
                    return false;
                }

                _headers = new List<(string, string)>();
                int status = ReadHead(lines, _headers);
                if (status is >= 100 and < 200)
                {
                    continue;   // more is to come
                }

                _status = status;
                _size = 0;
                _body = Array.Empty<byte>();
                _isLast = false;
                _isChunked = (HeaderOf(_headers, "Transfer-Encoding") ?? "").Contains("chunked", StringComparison.OrdinalIgnoreCase);
                string? length = HeaderOf(_headers, "Content-Length");
                _left = status is 204 or 304 ? 0 : _isChunked ? 0 : length == null ? -1 : LengthOf(length, NumberStyles.None);
                if (status is 204 or 304)
                {
                    _isChunked = false;
                }
            }

            return _isChunked ? ReadChunks() : ReadBody();
        }

        private static int LengthOf(ReadOnlySpan<char> text, NumberStyles style) =>
            int.TryParse(text, style, CultureInfo.InvariantCulture, out int length) && length is >= 0 and <= LargestBody ? length : throw new FormatException("Too long an answer.");

        private bool ReadBody()
        {
            int many = _left < 0 ? _in.Size : Math.Min(_left, _in.Size);
            Take(many);
            if (_left > 0)
            {
                _left -= many;
            }

            return _left == 0;
        }

        private void Take(int many)
        {
            if (_size + many > LargestBody)
            {
                throw new FormatException("Too long an answer.");
            }

            if (_size + many > _body.Length)
            {
                Array.Resize(ref _body, Math.Max(_size + many, _left > 0 && !_isChunked ? _size + _left : Math.Min(LargestBody, _body.Length * 2)));
            }

            _in.There.Slice(0, many).CopyTo(_body.AsSpan(_size));
            _size += many;
            _in.Skip(many);
        }

        /// <summary>Each chunk: how long it is, a line's end, itself, a line's end. The last is of none, then come lines nobody reads and an empty one.</summary>
        private bool ReadChunks()
        {
            while (true)
            {
                if (_left > 0)
                {
                    // The two bytes after it are of it
                    int many = Math.Min(_left - 2, _in.Size);
                    if (many > 0)
                    {
                        Take(many);
                        _left -= many;
                    }

                    if (_left > 2 || _in.Size < 2)
                    {
                        return false;
                    }

                    _in.Skip(2);
                    _left = 0;
                }

                int end = _in.There.IndexOf("\r\n"u8);
                if (end < 0)
                {
                    return _in.Size > 4096 ? throw new FormatException("No chunk.") : false;
                }

                string line = Encoding.Latin1.GetString(_in.There.Slice(0, end));
                _in.Skip(end + 2);
                if (_isLast)
                {
                    if (line == "")
                    {
                        return true;
                    }

                    continue;
                }

                int size = LengthOf(line.AsSpan(0, line.IndexOf(';') < 0 ? line.Length : line.IndexOf(';')).Trim(), NumberStyles.AllowHexSpecifier);
                _isLast = size == 0;
                _left = size == 0 ? 0 : size + 2;
            }
        }

        private void Finish(Asked asked)
        {
            if (_body.Length != _size)
            {
                Array.Resize(ref _body, _size);
            }

            HttpAnswer answer = new HttpAnswer(_status, _headers, _body);
            bool closes = _left == -1 || (HeaderOf(_headers, "Connection") ?? "").Contains("close", StringComparison.OrdinalIgnoreCase);
            _now = null;
            _isKnown = true;
            _body = Array.Empty<byte>();
            _idleSince = Stage.Now();
            NetPage.LastError = 0;
            if (closes)
            {
                HangUp();
            }

            // One that sends elsewhere is not followed: with a token, or a password, never
            if (_status is >= 300 and < 400 && _status != 304)
            {
                asked.Source.TrySetException(new InvalidOperationException("The server sends elsewhere."));
                return;
            }

            asked.Source.TrySetResult(answer);
        }
    }
}
