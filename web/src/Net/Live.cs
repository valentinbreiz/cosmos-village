using System;
using System.Threading.Tasks;
using Transpose;
using Transpose.Core;

namespace Village;

/// <summary>
/// The others (goLive of live.js): the page's connection to the village's live
/// server (live.py), which tells every member where the members on their map stand.
///
/// The server is shown who the member is with an OpenID token (Account.OpenId),
/// never with their access token. It then sends ids and tiles, nothing more: the
/// name and the picture of each id are asked of the homeserver here, as the
/// member's own are.
///
/// One member has one connection: opened in a second tab, the village moves there,
/// and this one says so and stays quiet rather than take it back.
///
/// Nothing here touches the page, except for knowing whether it is shown.
/// Live.Hear.cs has what the server says, Live.Asks.cs what is asked of it.
/// </summary>
public sealed partial class Live
{
    /// <summary>Before the second try, the third... and then the last one, again and again.</summary>
    private static readonly Rows<double> s_retryMs = Rows.Of(1000.0, 2000.0, 5000.0, 10000.0, 30000.0);
    private const int ProfilesAtOnce = 4;
    private const int ProfilesKept = 400;
    /// <summary>A step of the player, in tiles...</summary>
    private const double Step = 0.25;
    /// <summary>...and how many are kept while the server is told where they are: two seconds of sprint, under what it takes at once.</summary>
    private const int TrailLength = 48;

    /// <summary>Whether the server has the player where they are: no, it was just told where, yes.</summary>
    private const int Nowhere = 0, Asking = 1, There = 2;

    private readonly Session _session;
    private readonly string _address;
    private readonly LiveHandlers _on;
    /// <summary>User id -> what the engine draws of them.</summary>
    private readonly Table<string, LivePerson> _people = new Table<string, LivePerson>();
    /// <summary>User id -> the map of the building they are in, while the player is outdoors.</summary>
    private readonly Table<string, string> _indoors = new Table<string, string>();
    /// <summary>User id -> their name and picture, asked once.</summary>
    private readonly Table<string, Met> _known = new Table<string, Met>();
    /// <summary>Ids whose profile is still to ask.</summary>
    private readonly Rows<string> _queue = new Rows<string>();
    private int _asking;
    private LiveSocket? _socket;
    /// <summary>The welcome, while connected.</summary>
    private LiveInfo? _info;
    /// <summary>Where the player stands.</summary>
    private LivePlace _last;
    private int _placed = Nowhere;
    /// <summary>The place last told with a hello or a `map`.</summary>
    private LivePlace? _asked;
    /// <summary>The steps made since, or null when they do not all follow from it.</summary>
    private Rows<LiveStep>? _trail;
    /// <summary>The number of that question, which its answer carries.</summary>
    private int _asks;
    private object? _serverMap;
    private int _tries;
    private int? _timer;
    /// <summary>Nothing more to try: replaced, refused, stopped.</summary>
    private bool _over;
    /// <summary>The member went out, and the page is still there: `Wake` brings them back.</summary>
    private bool _resting;
    private string _state = "connecting";
    private bool _pending;
    // What the page and the window call: the same ones to add and to take off
    private readonly Action<LiveEvent> _left, _back;
    private readonly Action _seen;

    /// <summary>Somebody met: the name they are drawn under and their picture, and whoever waits for either.</summary>
    private sealed class Met
    {
        public string Name, AvatarUrl = "";
        public readonly TaskCompletionSource<string> Called = new TaskCompletionSource<string>();
        public readonly TaskCompletionSource<string> Face = new TaskCompletionSource<string>();
        public Met(string name) { Name = name; }
    }

    /// <summary>
    /// Starts, and keeps, the connection of a member. `address`: the server's, ws:
    /// or wss:. `start`: where the player stands now.
    /// </summary>
    public Live(Session session, string address, LivePlace start, LiveHandlers? on = null)
    {
        _session = session;
        _address = address;
        _last = Js.Copy(start);
        _on = on ?? new LiveHandlers();
        _left = (e) => Left();
        _back = Back;
        _seen = Seen;
        LivePage.Listen("pagehide", _left);
        LivePage.Listen("pageshow", _back);
        LivePage.ListenPage("visibilitychange", _seen);
        OpenNow();
    }

    private void Tell(string next)
    {
        if (next == _state)
        {
            return;
        }

        _state = next;
        _on.State?.Invoke(_state);
    }

    /// <summary>The list is handed over once a frame at most, however many moved.</summary>
    private void Changed()
    {
        if (_pending)
        {
            return;
        }

        _pending = true;
        if (LivePage.Draws())
        {
            LivePage.NextFrame(Hand);
        }
        else
        {
            Js.Later(Hand, 100);
        }
    }

    private void Hand()
    {
        _pending = false;
        _on.People?.Invoke(_people.Values(), Inside());
    }

    private Rows<LiveIndoors> Inside()
    {
        Rows<LiveIndoors> list = new Rows<LiveIndoors>();
        Rows<string> ids = _indoors.Keys();
        for (int i = 0; i < ids.Count; i++)
        {
            string id = ids[i];
            // Whoever just came out is on the map
            if (!_people.Has(id))
            {
                Met met = Meet(id);
                list.Add(new LiveIndoors { UserId = id, Name = met.Name, AvatarUrl = met.AvatarUrl, Map = Js.As<string>(_indoors.Get(id)) });
            }
        }

        return list;
    }

    /// <summary>False when there is nobody to send it to.</summary>
    private bool Send(object message)
    {
        LiveSocket? socket = _socket;
        if (socket == null || socket.ReadyState != 1)
        {
            return false;
        }

        socket.Send(Js.Json(message));
        return true;
    }

    // --- names and pictures ---

    private Met Meet(string id)
    {
        Met? met = _known.Get(id);
        if (met == null)
        {
            met = new Met(Account.ShownName(null, id));
            _known.Set(id, met);
            _queue.Add(id);
            Ask();
        }

        return met;
    }

    private void Ask()
    {
        while (_asking < ProfilesAtOnce && _queue.Count > 0)
        {
            string id = _queue.Cut(0, 1)[0];
            Met? met = _known.Get(id);
            if (met == null)
            {
                continue;
            }

            _asking++;
            NetPage.Loose(Learn(id, met));
        }
    }

    private async Task Learn(string id, Met met)
    {
        try
        {
            MemberProfile found = await Account.Profile(_session, id);
            met.Name = found.Name;
            met.Called.TrySetResult(found.Name);
            Show(id);
            string? picture = await found.Avatar;
            // Still theirs to show: a profile dropped meanwhile keeps no picture
            if (picture != null && _known.Get(id) == met)
            {
                met.AvatarUrl = picture;
                Show(id);
            }
            else if (picture != null)
            {
                NetPage.LetGo(picture);
            }
        }
        catch
        {
            // They keep the first part of their id for name
        }

        met.Called.TrySetResult(met.Name);
        met.Face.TrySetResult(met.AvatarUrl);
        _asking--;
        Ask();
    }

    private void Show(string id)
    {
        LivePerson? person = _people.Get(id);
        Met? met = _known.Get(id);
        if (met != null && _indoors.Has(id))
        {
            Changed();
        }

        if (person == null || met == null)
        {
            return;
        }

        person.Name = met.Name;
        person.AvatarUrl = met.AvatarUrl;
        Changed();
    }

    /// <summary>A long visit meets many people: those who left are forgotten, their pictures with them.</summary>
    private void Forget()
    {
        if (_known.Count <= ProfilesKept)
        {
            return;
        }

        Rows<string> ids = _known.Keys();
        for (int i = 0; i < ids.Count; i++)
        {
            string id = ids[i];
            Met? met = _known.Get(id);
            if (met == null || _people.Has(id))
            {
                continue;
            }

            if (met.AvatarUrl != "")
            {
                NetPage.LetGo(met.AvatarUrl);
            }

            _known.Drop(id);
            met.Called.TrySetResult(met.Name);
            met.Face.TrySetResult("");
        }
    }

    // --- where the player is ---

    private void SayWhere()
    {
        _placed = Asking;
        _asked = Js.Copy(_last);
        _trail = new Rows<LiveStep>();
        _asks++;
        Send(new LiveSent { T = "map", Map = _last.Map, X = _last.X, Y = _last.Y, F = _last.F, N = _asks });
    }

    /// <summary>The player stands there now: a step, a door, or the first tile.</summary>
    public void At(string map, double x, double y, double f = 0)
    {
        bool step = map == _last.Map && Math.Abs(x - _last.X) <= Step && Math.Abs(y - _last.Y) <= Step;
        _last = LivePlace.Of(map, x, y, f);
        if (_info == null || _socket == null || _socket.ReadyState != 1)
        {
            return;
        }

        // While the server is being told where, its answer is waited for: `here`
        // then says the steps made meanwhile, one by one
        if (_placed == Asking)
        {
            if (step && _trail != null && _trail.Count < TrailLength)
            {
                _trail.Add(LiveStep.Of(x, y, f));
            }
            else
            {
                _trail = null;
            }

            return;
        }

        if (_placed == There && NetPage.Same(map, _serverMap))
        {
            Send(LiveSent.Move(x, y, f));
        }
        else
        {
            SayWhere();
        }
    }

    // --- the connection ---

    private void Again()
    {
        if (_over || _resting || _timer != null)
        {
            return;
        }

        double wait = s_retryMs[Js.Int(Math.Min(_tries, s_retryMs.Count - 1))];
        _tries++;
        _timer = Js.Later(OpenNow, wait * (0.75 + (Js.Random() / 2)));
    }

    private void OpenNow()
    {
        NetPage.Loose(Open());
    }

    private async Task Open()
    {
        _timer = null;
        if (_over || _resting || _socket != null)
        {
            return;
        }

        string? token = await Account.OpenId(_session);
        if (_over || _resting || _socket != null)
        {
            return;
        }

        if (token == null)
        {
            Again();    // the homeserver did not answer, or no longer knows the session
            return;
        }

        LiveSocket made;
        try
        {
            made = new LiveSocket(_address);
        }
        catch
        {
            Again();
            return;
        }

        Hold(made, token);
    }

    private void Hold(LiveSocket made, string token)
    {
        _socket = made;
        made.BinaryType = "arraybuffer";
        made.OnOpen = () =>
        {
            _placed = Asking;
            _asked = Js.Copy(_last);
            _trail = new Rows<LiveStep>();
            _asks++;
            Send(new LiveSent { T = "hello", Token = token, Map = _last.Map, X = _last.X, Y = _last.Y, F = _last.F, N = _asks });
        };
        made.OnMessage = (e) =>
        {
            if (_socket == made)
            {
                Take(e.Data);
            }
        };
        made.OnClose = () =>
        {
            if (_socket != made)
            {
                return;
            }

            Gone();
            if (!_over)
            {
                Tell("offline");
                Again();
            }
        };
    }

    private void Take(object? data)
    {
        // The sound of a line: the number it was asked under, then the wav
        if (LivePage.IsBuffer(data))
        {
            es5.ArrayBuffer sound = Js.As<es5.ArrayBuffer>(data);
            if (sound.byteLength > 4)
            {
                Sound(LivePage.FirstNumber(sound), sound.slice(4));
            }

            return;
        }

        if (!Js.IsString(data))
        {
            return;
        }

        LiveHeard message;
        try
        {
            message = Js.Parse<LiveHeard>(Js.As<string>(data));
        }
        catch
        {
            return;
        }

        if (Js.IsObject(message))
        {
            Hear(message);
        }
    }

    /// <summary>The connection is no more: nobody is known to stand anywhere.</summary>
    private void Gone()
    {
        _socket = null;
        _info = null;
        _placed = Nowhere;
        _serverMap = null;
        Rows<double> sounds = _sounds.Keys();
        for (int i = 0; i < sounds.Count; i++)
        {
            Sound(sounds[i], null);
        }

        Rows<double> questions = _questions.Keys();
        for (int i = 0; i < questions.Count; i++)
        {
            Answered(questions[i], new LiveAnswer { Error = "unreachable" });
        }

        if (_people.Count > 0 || _indoors.Count > 0)
        {
            _people.Clear();
            _indoors.Clear();
            Changed();
        }
    }

    /// <summary>
    /// A page one leaves for another may be kept by the browser, asleep, for the
    /// way back, and its connection with it, which the browser goes on answering
    /// for: the member would stand in the village while they read something else.
    /// So it is closed when the page is left, and opened again if the page comes back.
    /// </summary>
    private void Left()
    {
        NetPage.Forget(_timer);
        _timer = null;
        if (_over || _socket == null)
        {
            return;
        }

        LiveSocket was = _socket;
        Gone();
        was.Close();
        Tell("offline");
    }

    private void Back(LiveEvent e)
    {
        if (Js.Truthy(e.Persisted) && !_over && _socket == null && _timer == null)
        {
            OpenNow();
        }
    }

    /// <summary>Back on a page that was waiting to try again: try now.</summary>
    private void Seen()
    {
        if (LivePage.IsShown() && _timer != null && _socket == null)
        {
            NetPage.Forget(_timer);
            OpenNow();
        }
    }

    /// <summary>The member goes out of the village and the page stays, until `Wake`.</summary>
    public void Rest()
    {
        _resting = true;
        Left();
    }

    public void Wake()
    {
        if (!_resting)
        {
            return;
        }

        _resting = false;
        _tries = 0;
        if (!_over && _socket == null && _timer == null)
        {
            OpenNow();
        }
    }

    /// <summary>Ends it for good.</summary>
    public void Stop()
    {
        _over = true;
        NetPage.Forget(_timer);
        LivePage.UnlistenPage("visibilitychange", _seen);
        LivePage.Unlisten("pagehide", _left);
        LivePage.Unlisten("pageshow", _back);
        _socket?.Close();
    }
}

/// <summary>The connection itself, as the browser has it.</summary>
[External, Name("WebSocket")]
internal sealed class LiveSocket
{
    [Template("new WebSocket({address})")] public extern LiveSocket(string address);
    /// <summary>1: open.</summary>
    [Name("readyState")] public extern int ReadyState { get; }
    [Name("binaryType")] public extern string BinaryType { get; set; }
    [Name("onopen")] public extern Action OnOpen { get; set; }
    [Name("onmessage")] public extern Action<LiveEvent> OnMessage { get; set; }
    [Name("onclose")] public extern Action OnClose { get; set; }
    [Name("send")] public extern void Send(string text);
    [Name("close")] public extern void Close();
}

/// <summary>What the connection asks of the page and of the window, where there is one.</summary>
internal static class LivePage
{
    [Template("globalThis.addEventListener?.({type}, {then})")] public static extern void Listen(string type, Action<LiveEvent> then);
    [Template("globalThis.removeEventListener?.({type}, {then})")] public static extern void Unlisten(string type, Action<LiveEvent> then);
    [Template("globalThis.document?.addEventListener({type}, {then})")] public static extern void ListenPage(string type, Action then);
    [Template("globalThis.document?.removeEventListener({type}, {then})")] public static extern void UnlistenPage(string type, Action then);
    [Template("(globalThis.document?.visibilityState === \"visible\")")] public static extern bool IsShown();
    /// <summary>Whether a next frame will be drawn.</summary>
    [Template("(globalThis.document?.visibilityState === \"visible\" && !!globalThis.requestAnimationFrame)")] public static extern bool Draws();
    [Template("requestAnimationFrame({then})")] public static extern void NextFrame(Action then);
    [Template("({data} instanceof ArrayBuffer)")] public static extern bool IsBuffer(object? data);
    /// <summary>The first four bytes, the highest first.</summary>
    [Template("new DataView({buffer}).getUint32(0)")] public static extern double FirstNumber(es5.ArrayBuffer buffer);
}
