using System;
using System.Threading.Tasks;

namespace Village;

/// <summary>
/// The player among the others: a guest, or the member they are once the
/// homeserver said so, and then the connection to the live server.
/// </summary>
public sealed class Company
{
    private readonly Scene _scene;
    private readonly Neighbours _near;
    private readonly string _guestId, _guestName;
    /// <summary>Whose handlers are listened to: the last connection's.</summary>
    private object? _turn;

    /// <summary>The server knows the member.</summary>
    public Action<LiveInfo>? Welcomed;
    /// <summary>Who else is on the map, and from outdoors who is in the buildings.</summary>
    public Action<Rows<LivePerson>, Rows<LiveIndoors>>? Met;
    /// <summary>What became of the connection.</summary>
    public Action? Connected;
    /// <summary>The player's own picture came.</summary>
    public Action? Faced;

    public Company(Scene scene, Neighbours near)
    {
        _scene = scene;
        _near = near;
        Me = scene.Characters.Find(character => character.IsLocalPlayer) ?? null;
        _guestId = Me?.UserId ?? "";
        _guestName = Me?.Name ?? "";
        near.Me = () => Me?.UserId;
    }

    /// <summary>The player as the scene has them. The engine reads their id, name and picture there each time it draws.</summary>
    public Character? Me { get; }

    /// <summary>What the homeserver said of who the player is, once it was asked.</summary>
    public Identity? Account { get; private set; }

    /// <summary>Who they are, once that is a member.</summary>
    public Identity? Member => _near.Member;

    public Live? Live => _near.Live;

    /// <summary>What they walk as, once they do among the others.</summary>
    public Session? Session { get; private set; }

    /// <summary>The welcome, while the server knows them.</summary>
    public LiveInfo? Info => _near.Live?.Info;

    /// <summary>One of LiveStates, or null for a guest.</summary>
    public string? State { get; private set; }

    public bool IsLive => State == LiveStates.Live;

    /// <summary>How many others are on the map.</summary>
    public int People { get; private set; }

    /// <summary>Whether they manage the village. Said again after each welcome.</summary>
    public bool IsManager { get; set; }

    /// <summary>Map id -> LiveRoom, as the live server lists them: a plain object.</summary>
    public object Rooms { get; set; } = Js.Nothing();

    /// <summary>The room the live server lists for that map, or null.</summary>
    public LiveRoom? RoomOf(string mapId) => Js.Field<LiveRoom>(Rooms, mapId);

    /// <summary>
    /// Who the player is. The scene as built has a guest: a member takes their
    /// own id, name and picture there, at any time. Whether they are one.
    /// </summary>
    public bool Become(Identity who)
    {
        Account = who;
        if (who.State != "member" || Me == null)
        {
            return false;
        }

        Me.UserId = who.UserId ?? "";
        Me.Name = who.Name ?? "";
        _scene.LocalMemberId = who.UserId ?? "";
        _near.Member = who;
        NetPage.Loose(TakeFace(Me, who));
        return true;
    }

    private async Task TakeFace(Character me, Identity who)
    {
        string? address = who.Avatar == null ? null : await who.Avatar;
        if (Js.Truthy(address) && Member == who)
        {
            me.AvatarUrl = Js.Sure(address);
            Faced?.Invoke();
        }
    }

    /// <summary>The village is no longer walked alone. `listen`: what is heard of the server beside what is told here and to Neighbours.</summary>
    public void Join(Session session, string address, Action<LiveHandlers> listen)
    {
        Session = session;
        State = LiveStates.Connecting;
        // One that was left still says that nobody is there, a moment later
        object turn = _turn = new object();
        LiveHandlers on = new LiveHandlers();
        _near.Listen(on);
        listen(on);
        on.Welcome = info =>
        {
            IsManager = false;
            Rooms = info.Rooms;
            _near.Welcome(info);
            Welcomed?.Invoke(info);
        };
        on.People = (list, indoors) =>
        {
            if (_turn == turn)
            {
                _near.Meet(list);
                People = list.Count;
                Met?.Invoke(list, indoors);
            }
        };
        on.State = name =>
        {
            if (_turn == turn)
            {
                State = name;
                IsManager = IsManager && IsLive;
                Connected?.Invoke();
            }
        };
        _near.Live = new Live(session, address, _near.Where(), on);
    }

    /// <summary>On another map: who is there is not known yet.</summary>
    public void Forget() => People = 0;

    /// <summary>The game ends: the server is told, and does not wait for them.</summary>
    public void Leave()
    {
        _turn = null;
        Live?.Stop();
    }

    /// <summary>Nobody but a guest is here any more.</summary>
    public void Part()
    {
        Leave();
        _near.Live = null;
        _near.Member = null;
        Account = null;
        Session = null;
        State = null;
        IsManager = false;
        if (Me != null)
        {
            Me.UserId = _guestId;
            Me.Name = _guestName;
            Me.AvatarUrl = "";
        }

        _scene.LocalMemberId = _guestId;
        _near.Meet(new Rows<LivePerson>());
        People = 0;
    }
}
