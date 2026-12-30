using System;
using System.Threading.Tasks;
using Dom = Transpose.Core.dom;

namespace Village;

// The card of the place one clicked on, the parcels and their houses, the paint
public sealed partial class Host
{
    private readonly Dom.HTMLElement _place = Find<Dom.HTMLElement>("village-place"), _placeName = Find<Dom.HTMLElement>("village-place-name"),
        _placeHint = Find<Dom.HTMLElement>("village-place-hint"), _placeRoom = Find<Dom.HTMLElement>("village-place-room"),
        _placeEnter = Find<Dom.HTMLElement>("village-place-enter"), _placeLink = Find<Dom.HTMLElement>("village-place-link"),
        _deedNote = Find<Dom.HTMLElement>("village-place-note");
    private readonly Dom.HTMLButtonElement _claim = Find<Dom.HTMLButtonElement>("village-place-claim"), _raze = Find<Dom.HTMLButtonElement>("village-place-raze"),
        _free = Find<Dom.HTMLButtonElement>("village-place-free"), _keep = Find<Dom.HTMLButtonElement>("village-place-keep");

    // Of the parcel shown
    /// <summary>The question about it waits for its answer.</summary>
    private bool _parcelAsking;
    /// <summary>What the last one came to.</summary>
    private string _parcelNote = "";
    /// <summary>What was asked once: "free" to give it back, "raze" to take its house down.</summary>
    private string? _parcelSure;

    private void DrawPlace()
    {
        Building? building = BuildingOf(_view.Building);
        // A house a member built stands for its parcel, which it covers
        Plot? lot = _houses.PlotOf(building?.Id);
        Plot? plot = lot ?? PlotOf(_view.Plot);
        // While one builds, a click is for the furniture. The bag opens where the card is, and so does what one is
        bool taken = _palette?.Opened == true || _bag?.Opened == true || _body?.Opened == true;
        bool shown = !taken && (building != null || plot != null);
        _place.hidden = !shown;
        if (!shown)
        {
            return;
        }

        _placeName.textContent = lot != null ? Called(lot) : building != null ? building.Name : plot?.Name;
        bool own = building != null && lot == null;
        string said = DrawParcel(own ? null : plot, lot != null);
        _placeHint.textContent = own ? building?.Hint : said;
        _placeHint.hidden = !Js.Truthy(_placeHint.textContent);
        // What a building opens, for a member: the room said inside
        string? inside = Js.Truthy(building?.InteriorMapId) ? building?.InteriorMapId : null;
        string? talk = inside == null ? null : RoomOf(inside)?.Name;
        bool talks = talk != null && talk != "";
        _placeRoom.textContent = talks ? "Inside, one talks in " + talk + "." : "";
        _placeRoom.hidden = !talks;
        _placeEnter.hidden = inside == null || _parcelSure != null;
        // The form is of the building it was opened on, for who may still use it
        if (_linking != null && (_linking != building?.Id || !_view.Manager))
        {
            _linking = null;
        }

        _placeLink.hidden = !(_view.Manager && inside != null) || _linking != null || _parcelSure != null;
        _linkForm.hidden = _linking == null;
    }

    // --- the parcels ---

    /// <summary>What a member's house is called: by who lives there.</summary>
    private string Called(Plot plot)
    {
        string? state = _parcels.State(plot);
        if (state == "mine")
        {
            return "Your house";
        }

        if (state != "theirs")
        {
            return "Empty house";
        }

        return _parcels.Named(plot) ? plot.OwnerName + "'s house" : "Somebody's house";
    }

    /// <summary>The parcel the card is of: the one clicked, or that of the house clicked.</summary>
    private string? ShownParcel() => _houses.PlotOf(_view.Building)?.Id ?? _view.Plot;

    private bool MayFree(string? state) => _view.Live == "live" && (state == "mine" || (state == "theirs" && _view.Manager));

    private bool MayRaze(string? state, bool house) => _view.Live == "live" && house && state != null && (state == "mine" || _view.Manager);

    /// <summary>The buttons of a parcel, for who may press them. What the card says of it: "" for any other plot. `house`: of the house on it.</summary>
    private string DrawParcel(Plot? plot, bool house)
    {
        string? state = _parcels.State(plot);
        bool live = _view.Live == "live", mine = state == "mine";
        Plot? own = _parcels.Mine;
        bool free = MayFree(state), raze = MayRaze(state, house);
        if (!(_parcelSure == "free" ? free : _parcelSure == "raze" && raze))
        {
            _parcelSure = null;
        }

        string? sure = _parcelSure;
        _claim.hidden = !(live && state == "free" && own == null) || sure != null;
        _raze.hidden = !raze || sure == "free";
        _raze.textContent = sure != null ? "Yes, take it down" : "Take it down";
        _free.hidden = !free || sure == "raze";
        _free.textContent = sure != null ? (mine ? "Yes, give it back" : "Yes, free it") : mine ? "Give it back" : "Free this parcel";
        _keep.hidden = sure == null;
        _claim.disabled = _raze.disabled = _free.disabled = _keep.disabled = _parcelAsking;
        _deedNote.textContent = state != null ? _parcelNote : "";
        _deedNote.hidden = !Js.Truthy(_deedNote.textContent);
        return state == null || plot == null ? "" : WordsOfParcel(plot, state, sure, house, own);
    }

    private string WordsOfParcel(Plot plot, string state, string? sure, bool house, Plot? own)
    {
        bool stands = _houses.On(plot.Id), mine = state == "mine";
        string owner = Js.TextOf(plot.OwnerName), loser = mine || state == "free" ? "" : owner + " loses it. ";
        if (sure == "raze")
        {
            return loser + "What is inside is kept for the next house built here.";
        }

        if (sure == "free")
        {
            return loser + (stands ? "Whoever claims it next has the house too, with what is in it." : "Anyone may then claim it, and take away what stands on it.");
        }

        if (mine)
        {
            return stands ? "Yours: only you furnish it, inside and around." : "Yours: only you furnish it. Press Build to put a house on it.";
        }

        if (state == "theirs")
        {
            if (_member == null)
            {
                return house ? "Somebody lives here." : "Somebody has it.";
            }

            return house ? owner + " lives here: only they furnish it." : owner + " has it: only they furnish it.";
        }

        string nobody = stands ? "Nobody lives here." : "Nobody has it.";
        if (_member == null)
        {
            return _view.Account?.State == "guest" ? nobody + " Sign in to the chat to claim it." : nobody;
        }

        if (own != null)
        {
            return nobody + " You have " + own.Name + " already: give that one back to claim another.";
        }

        return nobody + (stands ? " Claim it: the house is yours, with what is in it." : " Claim it, and only you furnish it.");
    }

    /// <summary>What the live server, or the page for a guest, was told of whose they are.</summary>
    private void TellParcels(object? owners)
    {
        string? me = _member?.UserId;
        _parcels.Tell(owners, me);
        if (_member != null)
        {
            _parcels.Name(_member.UserId, _member.Name);
        }

        Rows<string> ids = _parcels.Owners;
        for (int i = 0; i < ids.Count; i++)
        {
            if (ids[i] != me && _live != null)
            {
                NetPage.Loose(NameParcel(ids[i], _live.Called(ids[i])));
            }
        }

        _view.Parcels = owners == null ? null : HostView.ParcelsOf(_parcels.Mine?.Id, Js.Keys(owners).Count);
        // What one may do with a piece there may have changed with it, and
        // whether one may build
        OfferPalette();
        _palette?.Refresh();
        DrawPlace();
        DrawMap();
    }

    private async Task NameParcel(string id, Task<string> asked)
    {
        _parcels.Name(id, await asked);
        DrawPlace();
        DrawMap();
    }

    /// <summary>What the live server, or the page for a guest, was told of the houses that stand.</summary>
    private void TellHouses(object? list)
    {
        Rows<string> changed = _houses.Tell(list);
        for (int i = 0; i < changed.Count; i++)
        {
            Look(changed[i]);
        }

        _view.Houses = _houses.Count;
        // The house one was looking at: its parcel is what is left of it
        if (_view.Building != null && BuildingOf(_view.Building) == null)
        {
            string? plot = ParcelUnder(_view.Building);
            _engine?.SetSelection(null, plot);
            _view.Building = null;
            _view.Plot = plot;
            _parcelSure = null;
        }

        // Those who were in it are out, and those who stood where one was
        // built are before its door. The live server has them there already
        if (!_houses.Open(_view.MapId) && _engine != null)
        {
            NetPage.Loose(_engine.SetMap(Js.As<string>(_houses.Outside(_view.MapId))));
        }

        Spot? aside = _houses.Aside(_view.MapId, _view.X, _view.Y);
        if (aside != null)
        {
            _engine?.Put(aside.X, aside.Y);
        }

        _palette?.Refresh();
        _objects?.Close();
        DrawPlace();
        DrawMap();
    }

    /// <summary>The parcel a house stood on, or null.</summary>
    private string? ParcelUnder(string building)
    {
        for (int i = 0; i < _scene.Maps.Count; i++)
        {
            Plot? plot = _scene.Maps[i].Plots?.Find(item => "house-" + item.Id == building);
            if (plot != null)
            {
                return plot.Id;
            }
        }

        return null;
    }

    private async Task AskParcel(Func<string, Task<LiveAnswer>> question)
    {
        string? plot = ShownParcel();
        if (_live == null || _parcelAsking || plot == null)
        {
            return;
        }

        _parcelAsking = true;
        _parcelNote = "";
        DrawPlace();
        LiveAnswer answer = await question(plot);
        _parcelAsking = false;
        _parcelSure = null;
        // One may have clicked on another meanwhile
        if (ShownParcel() == plot && Js.Truthy(answer.Error))
        {
            _parcelNote = Said(s_notClaimed, answer.Error, "unreachable");
        }

        DrawPlace();
    }

    /// <summary>A button that is pressed twice: the first time it asks whether one is sure.</summary>
    private void AskTwice(string what, Func<string, Task<LiveAnswer>> question)
    {
        if (_parcelSure != null)
        {
            NetPage.Loose(AskParcel(question));
            return;
        }

        _parcelSure = what;
        _parcelNote = "";
        DrawPlace();
    }

    private void ListenPlace()
    {
        PanelDom.Listen(_claim, "click", _ => NetPage.Loose(AskParcel(id => _live != null ? _live.Claim(id) : Unreachable())));
        PanelDom.Listen(_free, "click", _ => AskTwice("free", id => _live != null ? _live.Free(id) : Unreachable()));
        PanelDom.Listen(_raze, "click", _ => AskTwice("raze", id => _live != null ? _live.Raze(id) : Unreachable()));
        PanelDom.Listen(_keep, "click", _ =>
        {
            _parcelSure = null;
            DrawPlace();
        });
    }

    // --- the ground and the walls ---

    /// <summary>Puts what is painted on those maps.</summary>
    private void LayPaint(Rows<string> ids)
    {
        for (int i = 0; i < ids.Count; i++)
        {
            _paint.Lay(ids[i]);
            Look(ids[i]);
        }

        _view.Painted = _paint.Count;
    }

    /// <summary>What the live server, or the page for a guest, was told of all that was painted.</summary>
    private void TellPaint(object? list)
    {
        // A stroke being drawn put its own tiles on the map: those before it come back first
        _engine?.RollbackBuildPreview();
        LayPaint(_paint.All(list));
    }

    /// <summary>Whether the member lives there, of the room of a house.</summary>
    private bool IsHome(Plot plot) => _parcels.State(plot) == "mine";

    /// <summary>Where one may paint beside one's parcel: in one's house, and for a manager wherever nobody lives.</summary>
    private void OfferPaint()
    {
        LiveInfo? info = _live?.Info;
        // A connection that dropped comes back: what was offered stays
        if (_palette?.Opened == true && info == null)
        {
            return;
        }

        bool may = info != null && Js.Truthy(info.Paint);
        Rows<Map> maps = _maps.Values();
        for (int i = 0; i < maps.Count; i++)
        {
            Plot? plot = _houses.PlotOfRoom(maps[i].Id);
            maps[i].Paintable = may && maps[i].Closed != true && (plot != null ? IsHome(plot) : _view.Manager);
        }

        _palette?.Refresh();
    }

    // --- the name of the place ---

    private string PlaceName()
    {
        Plot? plot = _houses.PlotOfRoom(_view.MapId);
        return plot != null ? Called(plot) : _maps.Get(_view.MapId)?.Name ?? "";
    }

    private void DrawMap()
    {
        string name = PlaceName();
        double others = _view.Live == "live" ? _view.People : 0;
        Find<Dom.HTMLElement>("village-map").textContent = others != 0 ? name + " · " + Js.Text(others + 1) + " here" : name;
    }
}
