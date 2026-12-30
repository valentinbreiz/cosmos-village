using System;
using System.Threading.Tasks;
using Transpose;

namespace Village;

/// <summary>
/// Opens a room and keeps reading it (watchRoom of rooms.js).
///
/// Each map of the village has a room (rooms.json, which the live server hands to
/// the page). Standing on the map, a member reads that room's last lines, then the
/// new ones as they come, and writes there. What they write is an ordinary message
/// of the room: the chat shows it, and whatever bridges the room carries it on.
///
/// Read with `/messages` only, a page of history and then what came after it, asked
/// again every few seconds. Never with `/sync`: the member's session is the chat's,
/// and a second reader of its sync would take the keys and the messages sent to
/// that device before the chat saw them.
/// </summary>
public sealed class RoomWatch
{
    /// <summary>Lines read when the room opens.</summary>
    private const string History = "30";
    /// <summary>Lines read at once after that.</summary>
    private const string News = "50";
    /// <summary>After an answer that was none.</summary>
    private const double AgainMs = 15000;
    /// <summary>Event ids remembered, so a line is shown once.</summary>
    private const int Log = 200;

    private static readonly string s_filter = NetPage.Encoded(Js.Json(new RoomFilter { Types = Rows.Of("m.room.message"), LazyLoadMembers = true }));

    private readonly Session _session;
    private readonly string _roomId, _room;
    private readonly RoomWatchOptions _on;
    /// <summary>User id -> the name they go by in this room.</summary>
    private readonly Table<string, string> _names;
    /// <summary>Ids of the lines shown, oldest first.</summary>
    private readonly Rows<string> _shown = new Rows<string>();
    /// <summary>Where the next read starts.</summary>
    private string? _from;
    private int? _timer;
    private bool _stopped, _reading, _poked;
    private string _state = "loading";

    [Template("new Map({pairs})")] private static extern Table<string, string> Named(Rows<Rows<string>>? pairs);

    public RoomWatch(Session session, string roomId, RoomWatchOptions? options = null)
    {
        _session = session;
        _roomId = roomId;
        _room = "v3/rooms/" + NetPage.Encoded(roomId);
        _on = options ?? new RoomWatchOptions();
        _names = Named(_on.Known);
        NetPage.Loose(Start());
    }

    public string State => _state;

    private void Tell(string next)
    {
        if (_stopped || next == _state)
        {
            return;
        }

        _state = next;
        _on.State?.Invoke(_state);
    }

    private static Rows<object?> ListOf(object? events)
    {
        return Js.IsArray(events) ? Js.As<Rows<object?>>(events) : new Rows<object?>();
    }

    private void Learn(object? events)
    {
        Rows<object?> list = ListOf(events);
        for (int i = 0; i < list.Count; i++)
        {
            if (!NetPage.IsRecord(list[i]))
            {
                continue;
            }

            RoomEvent one = Js.As<RoomEvent>(list[i]);
            if (NetPage.Same(one.Type, "m.room.member") && Js.IsString(one.StateKey) && NetPage.IsRecord(one.Content))
            {
                string who = Js.As<string>(one.StateKey);
                _names.Set(who, Account.ShownName(one.Content?.DisplayName, who));
            }
        }
    }

    private void Show(Rows<object?> events, bool fresh)
    {
        Rows<RoomLine> list = new Rows<RoomLine>();
        for (int i = 0; i < events.Count; i++)
        {
            RoomLine? said = Rooms.Line(events[i]);
            if (said == null || _shown.Has(said.Id))
            {
                continue;
            }

            _shown.Add(said.Id);
            if (_shown.Count > Log)
            {
                _shown.Cut(0, 1);
            }

            said.Name = _names.Get(said.Sender) ?? Account.ShownName(null, said.Sender);
            said.Mine = said.Sender == _session.UserId;
            list.Add(said);
        }

        if (list.Count > 0)
        {
            _on.Lines?.Invoke(list, fresh);
        }
    }

    private void Later(double wait)
    {
        NetPage.Forget(_timer);
        if (!_stopped)
        {
            _timer = Js.Later(Turn, wait);
        }
    }

    private void Turn()
    {
        NetPage.Loose(Read());
    }

    private string LastPage()
    {
        return _room + "/messages?dir=b&limit=" + History + "&filter=" + s_filter;
    }

    private async Task Start()
    {
        MatrixAnswer answer = await Account.Call(_session, LastPage());
        if (_stopped)
        {
            return;
        }

        if (answer.Status == 403)
        {
            Tell("outside");
            return;
        }

        if (answer.Status == 0 || answer.Status == 429 || answer.Status >= 500)
        {
            Tell("unreachable");
            Later(AgainMs);
            return;
        }

        MatrixBody? body = answer.Body;
        if (answer.Status != 200 || body == null)
        {
            Tell("closed");
            return;
        }

        Learn(body.State);
        _from = Js.IsString(body.Start) ? Js.As<string>(body.Start) : null;
        Show(ListOf(body.Chunk).Copy().Reverse(), false);
        Tell("open");
        Later(_on.Every);
        // Its name, for the page: the list handed out by the server has one
        // too, which this one replaces when the room gives it
        NetPage.Loose(AskTitle());
    }

    private async Task AskTitle()
    {
        MatrixAnswer answer = await Account.Call(_session, _room + "/state/m.room.name");
        string name = Account.OneLine(answer.Body?.Name, 60);
        if (!_stopped && answer.Status == 200 && name != "")
        {
            _on.Title?.Invoke(name);
        }
    }

    private bool IsVisible()
    {
        return _on.Visible == null || _on.Visible();
    }

    private bool IsAwake()
    {
        return _on.Awake != null && _on.Awake();
    }

    private async Task Read()
    {
        if (_stopped)
        {
            return;
        }

        if (_state != "open")
        {
            await Start();
            return;
        }

        if (!IsVisible() && !IsAwake() && !_poked)
        {
            Later(_on.Every);
            return;
        }

        if (_reading)
        {
            _poked = true;
            return;
        }

        _reading = true;
        _poked = false;
        // What came after `_from`; without one, the last page again, where
        // the lines already shown are passed by
        MatrixAnswer answer = await Account.Call(_session, string.IsNullOrEmpty(_from) ? LastPage()
            : _room + "/messages?dir=f&from=" + NetPage.Encoded(Js.As<string>(_from)) + "&limit=" + News + "&filter=" + s_filter);
        _reading = false;
        if (_stopped)
        {
            return;
        }

        MatrixBody? body = answer.Body;
        if (answer.Status == 200 && body != null)
        {
            Learn(body.State);
            Rows<object?> events = ListOf(body.Chunk);
            Show(string.IsNullOrEmpty(_from) ? events.Copy().Reverse() : events, true);
            if (!string.IsNullOrEmpty(_from) && Js.IsString(body.End))
            {
                _from = Js.As<string>(body.End);
            }
        }
        else if (answer.Status == 403)
        {
            Tell("outside");    // put out of the room meanwhile
            return;
        }

        if (_poked)
        {
            await Read();
            return;
        }

        Later(answer.Status != 200 ? AgainMs : IsVisible() || !IsAwake() ? _on.Every : _on.Away);
    }

    private static string Written(object? text)
    {
        return NetPage.Slice(NetPage.Trim(Js.IsString(text) ? Js.As<string>(text) : ""), 0, Rooms.SentLength);
    }

    private async Task<RoomSent> Put(RoomContent content)
    {
        if (_state != "open")
        {
            return new RoomSent(false, null, _state);
        }

        string once = "village." + NetPage.Base36(Js.Date()) + "." + NetPage.Slice(NetPage.Base36(Js.Random()), 2, 10);
        MatrixAnswer answer = await Account.Call(_session, _room + "/send/m.room.message/" + once, "PUT", content);
        object? id = answer.Body?.EventId;
        if (answer.Status == 200 && Js.IsString(id))
        {
            // Shown at once: the next read brings it back and passes it by
            Show(Rows.Of<object?>(new RoomEvent { Type = "m.room.message", EventId = id, Sender = _session.UserId, At = Js.Date(), Content = content }), true);
            return new RoomSent(true, Js.As<string>(id), null);
        }

        return new RoomSent(false, null, answer.Status == 403 ? "forbidden" : answer.Status == 429 ? "slow" : answer.Status == 0 ? "unreachable" : "refused");
    }

    /// <summary>Says something in the room.</summary>
    public async Task<RoomSent> Send(string? text)
    {
        string words = Written(text);
        return words == "" ? new RoomSent(false, null, "empty") : await Put(new RoomContent { MsgType = "m.text", Body = words });
    }

    /// <summary>
    /// Sends a picture the homeserver was handed (Account.Upload), with words or
    /// without: what `Send` gives. The words are the message's `body`, as
    /// Rooms.Line reads them, and the name is there when there are none.
    /// </summary>
    public async Task<RoomSent> SendPicture(HandedPicture picture, string? text)
    {
        PictureInfo info = new PictureInfo { MimeType = picture.Type, Size = picture.Size };
        if (Js.Truthy(picture.Width) && Js.Truthy(picture.Height))
        {
            info.W = picture.Width;
            info.H = picture.Height;
        }

        string words = Written(text);
        return await Put(new RoomContent { MsgType = "m.image", Body = words == "" ? picture.Name : words, FileName = picture.Name, Url = picture.Mxc, Info = info });
    }

    /// <summary>Joins the room, for a member who is not in it: true once in.</summary>
    public async Task<bool> Join()
    {
        MatrixAnswer answer = await Account.Call(_session, "v3/join/" + NetPage.Encoded(_roomId), "POST", NetPage.Nothing<object>());
        if (_stopped || answer.Status != 200)
        {
            return false;
        }

        _state = "loading";
        _on.State?.Invoke(_state);
        await Start();
        return _state == "open";
    }

    /// <summary>Someone just wrote: read now rather than at the next turn.</summary>
    public void Poke()
    {
        if (_stopped || _state != "open")
        {
            return;
        }

        _poked = true;
        NetPage.Forget(_timer);
        Turn();
    }

    public void Stop()
    {
        _stopped = true;
        NetPage.Forget(_timer);
    }
}
