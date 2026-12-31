using Dom = Transpose.Core.dom;

namespace Village;

// What is drawn, and noted for a test, when something happens in the game
public sealed partial class Host
{
    private void ListenGame()
    {
        Game game = _game;
        game.Zoomed = percent =>
        {
            _view.Zoom = percent;
            Find<Dom.HTMLElement>("village-zoom-reset").textContent = Js.Text(percent) + "%";
        };
        game.Moved = () =>
        {
            KnowPlace();
            _minimap?.Moved();
        };
        game.Arrived = () =>
        {
            KnowPlace();
            _view.People = 0;
            _minimap?.Moved();
            _chat.OpenRoom();
            _music.Moved();
            _film.Moved();
        };
        game.Renamed = DrawMap;
        game.Used = piece =>
        {
            if (_arcade.Is(piece))
            {
                NetPage.Loose(_arcade.Play(piece));
            }
        };
        game.Voiced = (who, text) => _chat.Voice(who, text);
        game.Place.Selected = () =>
        {
            _view.Building = game.Place.BuildingId;
            _view.Plot = game.Place.PlotId;
        };
        ListenCompany(game);
        ListenParts(game);
    }

    private void ListenCompany(Game game)
    {
        game.Listening = on =>
        {
            on.Music = said => _music.Tell(said);
            on.Film = said => _film.Tell(said);
            on.Said = _ => _chat.Poke();
        };
        game.Welcomed = info =>
        {
            KnowCompany();
            _chat.ReadySpeech(info.Speech);
            if (_chat.Speech != null)
            {
                _global.Speech = _chat.Speech;
            }

            _music.Tell(info.Music);
            _film.Tell(info.Film);
            _chat.OpenRoom();
        };
        game.Managing = () =>
        {
            KnowCompany();
            _film.Draw();
        };
        game.RoomsChanged = () => _chat.OpenRoom();
        game.Met = (list, indoors) =>
        {
            _view.People = list.Count;
            _minimap?.People(Js.As<Rows<MinimapPerson>>(list), Js.As<Rows<MinimapPerson>>(indoors));
        };
        game.Connected = () =>
        {
            KnowCompany();
            // The village moved to another tab, or the server does not know the
            // member: the music ends. A connection that dropped comes back, and
            // the music goes on meanwhile
            if (game.Company.State == LiveStates.Elsewhere || game.Company.State == LiveStates.Refused)
            {
                _music.Leave();
                _film.Leave();
                _chat.Stay?.End();
            }

            _music.Draw();
            _film.Draw();
            _chat.OpenRoom();
        };
        game.Company.Faced = () =>
        {
            _minimap?.Moved();
            if (_view.Account != null)
            {
                _view.Account.Avatar = true;
            }
        };
    }

    private void ListenParts(Game game)
    {
        game.PiecesChanged = () => { _view.Object = game.Handling?.State; };
        game.BuildingChanged = () =>
        {
            Builder? builder = game.Builder;
            _view.Build.Offered = game.IsFurnishing;
            _view.Build.Open = builder?.IsOpen == true;
            _view.Build.Tool = builder?.IsOpen == true ? builder.Tool : null;
            _view.Build.Item = builder?.Item?.Key ?? null;
        };
        game.BagChanged = () =>
        {
            _view.Bag = game.Bag?.State;
            DrawPanels();
        };
        game.BodyChanged = () =>
        {
            _view.Body = game.Body?.State;
            DrawPanels();
        };
        game.Parcelled = owners => { _view.Parcels = owners == null ? null : HostView.ParcelsOf(game.Near.Parcels.Mine?.Id, Js.Keys(owners).Count); };
        game.Near.Redrawn = mapId => _minimap?.Changed(mapId);
        game.Near.Painted = () => { _view.Painted = game.Near.Paint.Count; };
    }

    /// <summary>The bag or what one is: one at a time, where the card of a place is.</summary>
    private void DrawPanels() => Elements.Toggle(_canvas.parentElement, "data-bag", _game.Bag?.IsOpen == true || _game.Body?.IsOpen == true);

    private void KnowPlace()
    {
        LivePlace here = _game.Here;
        _view.MapId = _game.MapId;
        _view.X = here.X;
        _view.Y = here.Y;
        _view.Facing = here.F;
    }

    private void KnowCompany()
    {
        _view.Live = _game.Company.State;
        _view.Manager = _game.Company.IsManager;
    }

    /// <summary>The name of the place, and how many are there.</summary>
    private void DrawMap()
    {
        string name = _game.NameOf(_game.MapId);
        double others = _game.Company.IsLive ? _view.People : 0;
        _view.Houses = _game.Near.Houses.Count;
        Find<Dom.HTMLElement>("village-map").textContent = others != 0 ? name + " · " + Js.Text(others + 1) + " here" : name;
    }
}
