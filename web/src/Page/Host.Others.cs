namespace Village;

// The others: what the live server tells
public sealed partial class Host
{
    /// <summary>A member, and the engine running: the village is no longer walked alone.</summary>
    private void Together(Identity who)
    {
        _view.Live = "connecting";
        _stay?.Begin();
        _live = _near.Live = new Live(Js.As<Session>(_session), HostPage.LiveAddress(), LivePlace.Of(_view.MapId, _view.X, _view.Y, _view.Facing), Handlers());
        _server = ServerOf(_live);
        _global.Live = _live;
        DrawChat();
    }

    private LiveHandlers Handlers()
    {
        LiveHandlers on = new LiveHandlers();
        on.Welcome = Welcome;
        _near.Listen(on);
        on.Music = said => _music.Tell(said);
        on.Film = said => _film.Tell(said);
        on.Bag = TellBag;
        on.Body = mine => _body?.Tell(mine);
        on.Level = gain => ShowLevel(Js.As<ToldLevel>(gain));
        on.Stand = () => _objects?.Stood();
        on.Says = ShowSaid;
        on.Manager = () =>
        {
            _view.Manager = true;
            _film.Draw();
            OfferPaint();
            DrawPlace();
        };
        on.Rooms = list =>
        {
            // Those who stand in that house change room with it
            _rooms = list;
            OpenRoom();
            DrawPlace();
        };
        on.People = Meet;
        on.Here = _ => _objects?.Again();
        on.Said = _ => _room?.Watch.Poke();
        on.State = Connected;
        return on;
    }

    /// <summary>The live server knows the member: all of the village as it is now.</summary>
    private void Welcome(LiveInfo info)
    {
        // Whether they manage is said again after each welcome
        _view.Manager = false;
        _rooms = info.Rooms;
        ReadySpeech(info.Speech);
        _near.Welcome(info);
        _music.Tell(info.Music);
        _film.Tell(info.Film);
        TellBag(info.Items);
        _body?.Tell(info.Body);
        OpenRoom();
        DrawPlace();
    }

    /// <summary>Who else is on the map, and from outdoors who is in the buildings.</summary>
    private void Meet(Rows<LivePerson> list, Rows<LiveIndoors> indoors)
    {
        _near.Meet(list);
        _minimap?.People(Js.As<Rows<MinimapPerson>>(list), Js.As<Rows<MinimapPerson>>(indoors));
        _view.People = list.Count;
        DrawMap();
    }

    /// <summary>What became of the connection.</summary>
    private void Connected(string name)
    {
        _view.Live = name;
        // The village moved to another tab, or the server does not know the
        // member: the music ends. A connection that dropped comes back, and the
        // music goes on meanwhile
        if (name == "elsewhere" || name == "refused")
        {
            _music.Leave();
            _film.Leave();
            _stay?.End();
        }

        if (name != "live")
        {
            _view.Manager = false;
        }

        // A parcel is claimed from its card, while there is somebody to ask
        DrawPlace();
        OfferPalette();
        _music.Draw();
        _film.Draw();
        OpenRoom();
        DrawMap();
    }
}
