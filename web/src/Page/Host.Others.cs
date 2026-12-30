namespace Village;

// The others: what the live server tells
public sealed partial class Host
{
    /// <summary>A member, and the engine running: the village is no longer walked alone.</summary>
    private void Together(Identity who)
    {
        _view.Live = "connecting";
        _stay?.Begin();
        _live = new Live(Js.As<Session>(_session), HostPage.LiveAddress(), LivePlace.Of(_view.MapId, _view.X, _view.Y, _view.Facing), Handlers());
        _server = ServerOf(_live);
        _global.Live = _live;
        DrawChat();
    }

    private LiveHandlers Handlers()
    {
        LiveHandlers on = new LiveHandlers();
        on.Welcome = Welcome;
        on.Furniture = change =>
        {
            BuildResult? result = _furniture.Change(change);
            if (result != null)
            {
                Apply(result);
            }

            _objects?.Changed();
        };
        on.Parcels = TellParcels;
        on.Houses = TellHouses;
        on.Painted = change =>
        {
            _engine?.RollbackBuildPreview();
            string? mapId = _paint.Change(change);
            if (mapId != null)
            {
                LayPaint(Rows.Of(mapId));
            }
        };
        on.Music = said => _music.Tell(said);
        on.Film = said => _film.Tell(said);
        on.Lying = TellLying;
        on.Bag = TellBag;
        on.Body = mine => _body?.Tell(mine);
        on.Level = gain => ShowLevel(Js.As<HostLevel>(gain));
        on.Animals = said => Animals.TellAnimals(said);
        on.Tended = deed => ShowTended(Js.As<Tended>(deed));
        on.Soil = change => Items.Grow(Js.As<LandChange>(change));
        on.Buried = places => Items.ShowBuried(Js.As<Rows<Rows<object>>?>(places));
        on.Thrown = ShowThrown;
        on.Did = deed => ShowDeed(Js.As<HostDeed>(deed));
        on.Done = (userId, got) => Acts.EndAct(userId, got);
        on.Tells = ShowRead;
        on.Stand = () => _objects?.Stood();
        on.Used = ShowUsed;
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
        if (info.Furniture != null)
        {
            Furnish(info.Furniture);
        }

        TellParcels(info.Parcels);
        TellHouses(info.Houses);
        TellPaint(info.Paint);
        _music.Tell(info.Music);
        _film.Tell(info.Film);
        HostThings? things = Js.As<HostThings?>(info.Items);
        if (things != null)
        {
            Items.LieAll(things.Lying);
            Items.GrowAll(things.Soil);
        }

        Animals.TellAnimals(info.Animals);
        Items.ShowBuried(things?.Buried);
        TellBag(info.Items);
        _body?.Tell(info.Body);
        OpenRoom();
        DrawPlace();
    }

    /// <summary>Who else is on the map, and from outdoors who is in the buildings.</summary>
    private void Meet(Rows<LivePerson> list, Rows<LiveIndoors> indoors)
    {
        // Whoever walked onto the map is no longer a ghost on it
        for (int i = 0; i < list.Count; i++)
        {
            Ghosts.Leave(list[i].UserId);
        }

        _engine?.SetPresences(Js.As<Rows<Presence>>(list));
        _minimap?.People(Js.As<Rows<MinimapPerson>>(list), Js.As<Rows<MinimapPerson>>(indoors));
        SeatOthers(list);
        DressOthers(list);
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
