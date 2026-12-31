using System;

namespace Village;

/// <summary>What the live server says. What it says of the world is handed on to the page; what it says of the others is kept here.</summary>
public sealed partial class Live
{
    /// <summary>A number of milliseconds, of what the server counts in seconds. 0 for what is not above it.</summary>
    private static double Until(object? seconds)
    {
        double many = Js.As<double>(seconds);
        return many > 0 ? Js.Now() + (many * 1000) : 0;
    }

    private static object? ObjectOr(object? said)
    {
        return Js.IsObject(said) ? said : null;
    }

    private void Put(LiveHeard? player)
    {
        if (!Js.Truthy(player) || player == null || !Js.IsString(player.Id) || NetPage.Same(player.Id, _info?.You))
        {
            return;
        }

        if (!Bases.IsPlace(player.X) || !Bases.IsPlace(player.Y))
        {
            return;
        }

        string id = Js.As<string>(player.Id);
        Met met = Meet(id);
        Rows<object>? seat = Js.IsArray(player.S) ? Js.As<Rows<object>>(player.S) : null;
        bool sits = seat != null && Js.IsString(seat[0]) && Js.IsInteger(seat[1]);
        // Said when they come, and when it changes: not at each step
        LivePerson? was = player.T == "move" ? _people.Get(id) : null;
        bool moves = player.T == "move";
        _people.Set(id, new LivePerson
        {
            UserId = id,
            Name = met.Name,
            AvatarUrl = met.AvatarUrl,
            X = Js.As<double>(player.X),
            Y = Js.As<double>(player.Y),
            Facing = Js.IsInteger(player.F) ? Js.As<double>(player.F) : 0,
            BuildingId = null,
            Seat = sits && seat != null ? Rows.Of(seat[0], seat[1]) : null,
            Worn = moves ? was?.Worn ?? Js.Nothing<Outfit>() : Items.OnOf(player.W),
            Small = moves ? was?.Small ?? 0 : Until(player.Z),
            Ghost = moves ? was?.Ghost ?? false : NetPage.Same(player.G, true),
        });
        Changed();
    }

    private void Hear(LiveHeard message)
    {
        switch (message.T)
        {
            case "welcome":
                Welcome(message);
                break;
            case "here":
                Here(message);
                break;
            case "join":
            case "move":
                Put(message);
                break;
            case "leave":
                if (_people.Drop(Js.As<string>(message.Id)))
                {
                    Changed();
                }

                break;
            case "indoors":
                Indoors(message.Indoors);
                break;
            case "small":
                Small(message);
                break;
            case "ghost":
                Ghost(message);
                break;
            case "wears":
                Wears(message);
                break;
            case "spoken":
                // The line will not be said, and why
                if (Js.IsInteger(message.N))
                {
                    Sound(Js.As<double>(message.N), null);
                }

                break;
            case "item":
            case "animal":
            case "claim":
            case "free":
            case "build":
            case "raze":
            case "choices":
            case "link":
            case "furnish":
            case "paint":
            case "sit":
            case "video":
                if (Js.IsInteger(message.N))
                {
                    Answered(Js.As<double>(message.N), Js.As<LiveAnswer>(message));
                }

                break;
            case "music":
            case "film":
                Plays(message);
                break;
            case "lost":
                Lost(message);
                break;
            case "bye":
                if (NetPage.Same(message.Why, "replaced") || NetPage.Same(message.Why, "refused"))
                {
                    _over = true;
                    Tell(NetPage.Same(message.Why, "replaced") ? "elsewhere" : "refused");
                }

                break;
            default:
                HandOn(message);
                break;
        }
    }

    private void Welcome(LiveHeard message)
    {
        _tries = 0;
        LiveInfo info = new LiveInfo
        {
            You = message.You,
            Rooms = message.Rooms ?? Js.Nothing(),
            Speech = Js.Truthy(message.Speech),
            Furniture = ObjectOr(message.Furniture),
            Parcels = ObjectOr(message.Parcels),
            Houses = ObjectOr(message.Houses),
            Paint = ObjectOr(message.Paint),
            Music = ObjectOr(message.Music),
            Film = ObjectOr(message.Film),
            Items = ObjectOr(message.Items),
            Body = ObjectOr(message.Body),
            Animals = ObjectOr(message.Animals),
        };
        _info = info;
        _on.Welcome?.Invoke(info);
    }

    private void Here(LiveHeard message)
    {
        if (!NetPage.Same(message.N, _asks))
        {
            return;     // the answer to an older question
        }

        _people.Clear();
        _indoors.Clear();   // said again after this when there is somebody
        if (Js.IsArray(message.Players))
        {
            Rows<LiveHeard?> players = Js.As<Rows<LiveHeard?>>(message.Players);
            for (int i = 0; i < players.Count; i++)
            {
                Put(players[i]);
            }
        }

        _placed = There;
        _serverMap = message.Map;
        Forget();
        Changed();
        Tell("live");
        _on.Here?.Invoke(Js.As<string>(_serverMap));
        // The player walked on while the answer came: the steps they made,
        // unless it was through a door or too far, said again then
        if (_trail == null)
        {
            SayWhere();
            return;
        }

        Rows<LiveStep> made = _trail.Cut(0, _trail.Count);
        for (int i = 0; i < made.Count; i++)
        {
            Send(LiveSent.Move(made[i].X, made[i].Y, made[i].F));
        }
    }

    private void Indoors(object? said)
    {
        if (_info == null || said == null || !Js.IsObject(said))
        {
            return;
        }

        _indoors.Clear();
        Rows<string> maps = Js.Keys(said);
        for (int i = 0; i < maps.Count; i++)
        {
            object? inside = Js.Field<object>(said, maps[i]);
            if (!Js.IsArray(inside))
            {
                continue;
            }

            Rows<object?> ids = Js.As<Rows<object?>>(inside);
            for (int k = 0; k < ids.Count; k++)
            {
                if (Js.IsString(ids[k]) && !NetPage.Same(ids[k], _info.You))
                {
                    _indoors.Set(Js.As<string>(ids[k]), maps[i]);
                }
            }
        }

        Changed();
    }

    private void Small(LiveHeard message)
    {
        LivePerson? person = _people.Get(Js.As<string>(message.Id));
        double until = Until(message.For);
        if (person == null || until == 0)
        {
            return;
        }

        person.Small = until;
        Changed();
    }

    private void Ghost(LiveHeard message)
    {
        LivePerson? person = _people.Get(Js.As<string>(message.Id));
        if (person == null || !(NetPage.Same(message.Is, true) || NetPage.Same(message.Is, false)))
        {
            return;
        }

        person.Ghost = Js.As<bool>(message.Is);
        Changed();
    }

    private void Wears(LiveHeard message)
    {
        LivePerson? person = _people.Get(Js.As<string>(message.Id));
        if (person == null)
        {
            return;
        }

        person.Worn = Items.OnOf(message.On);
        Changed();
    }

    /// <summary>What plays in the club or in the cinema: the answer to a change asked for, or what everyone is told.</summary>
    private void Plays(LiveHeard message)
    {
        bool club = message.T == "music";
        object? told = club ? message.Music : message.Film;
        if (Js.IsInteger(message.N))
        {
            Answered(Js.As<double>(message.N), Js.As<LiveAnswer>(message));
            return;
        }

        Action<object>? on = club ? _on.Music : _on.Film;
        if (_info == null || on == null || told == null || !Js.IsObject(told))
        {
            return;
        }

        if (club)
        {
            _info.Music = told;
        }
        else
        {
            _info.Film = told;
        }

        on(told);
    }

    /// <summary>
    /// A step that was not taken, or the place just said: the next step says where
    /// the player is. Not at once: a tile the server will not take would be said
    /// again without end.
    /// </summary>
    private void Lost(LiveHeard message)
    {
        bool answers = NetPage.Same(message.N, _asks);
        if (NetPage.Missing(message.N) ? _placed == There : answers)
        {
            _placed = Nowhere;
        }

        // But for a map they left while the answer came: the house they were in
        // was taken down
        if (answers && _last.Map != _asked?.Map)
        {
            SayWhere();
        }
    }

    /// <summary>What is the page's to show.</summary>
    private void HandOn(LiveHeard message)
    {
        bool named = Js.IsString(message.Id);
        string id = Js.As<string>(message.Id);
        switch (message.T)
        {
            case "said":
                if (named)
                {
                    _on.Said?.Invoke(id);
                }

                break;
            case "stand":
                _on.Stand?.Invoke();
                break;
            case "used":
                if (named && Js.IsString(message.Piece))
                {
                    _on.Used?.Invoke(id, Js.As<string>(message.Piece));
                }

                break;
            case "says":
                if (Js.IsString(message.Map) && Js.IsString(message.Piece) && Js.IsString(message.Text))
                {
                    _on.Says?.Invoke(Js.As<string>(message.Map), Js.As<string>(message.Piece), Js.As<string>(message.Text),
                        Js.IsString(message.Who) ? Js.As<string>(message.Who) : null);
                }

                break;
            case "manager":
                _on.Manager?.Invoke();
                break;
            case "rooms":
                if (_info != null && message.Rooms != null && Js.IsObject(message.Rooms))
                {
                    _info.Rooms = message.Rooms;
                    _on.Rooms?.Invoke(_info.Rooms);
                }

                break;
            case "furniture":
                _on.Furniture?.Invoke(message);
                break;
            case "parcels":
                if (_info != null && message.Parcels != null && Js.IsObject(message.Parcels))
                {
                    _info.Parcels = message.Parcels;
                    _on.Parcels?.Invoke(message.Parcels);
                }

                break;
            case "houses":
                if (_info != null && message.Houses != null && Js.IsObject(message.Houses))
                {
                    _info.Houses = message.Houses;
                    _on.Houses?.Invoke(message.Houses);
                }

                break;
            case "painted":
                _on.Painted?.Invoke(message);
                break;
            case "lying":
                _on.Lying?.Invoke(message);
                break;
            case "bag":
                _on.Bag?.Invoke(message);
                break;
            case "body":
                _on.Body?.Invoke(message);
                break;
            case "level":
                if (named && Js.IsString(message.Skill) && Js.IsInteger(message.Level))
                {
                    _on.Level?.Invoke(message);
                }

                break;
            case "animals":
                if (Js.IsString(message.Map))
                {
                    _on.Animals?.Invoke(message);
                }

                break;
            case "tended":
                if (named && Js.IsString(message.Animal))
                {
                    _on.Tended?.Invoke(message);
                }

                break;
            case "soil":
                _on.Soil?.Invoke(message);
                break;
            case "buried":
                _on.Buried?.Invoke(message.At);
                break;
            case "thrown":
                _on.Thrown?.Invoke(message);
                break;
            case "did":
                if (named && Js.IsString(message.Do))
                {
                    _on.Did?.Invoke(message);
                }

                break;
            case "done":
                if (named)
                {
                    _on.Done?.Invoke(id, message.Got ?? null);
                }

                break;
            case "tells":
                if (named && Js.IsString(message.Text))
                {
                    _on.Tells?.Invoke(id, Js.As<string>(message.Text));
                }

                break;
        }
    }
}
