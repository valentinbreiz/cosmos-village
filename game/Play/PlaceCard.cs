using System;
using System.Threading.Tasks;

namespace Village;

/// <summary>What one may do with the parcel shown.</summary>
public sealed class ParcelOffer
{
    /// <summary>What is said of it, or "" for any other plot.</summary>
    public string Words = "";
    public bool CanClaim, CanRaze, CanFree;
    /// <summary>What the two that are asked twice are called now.</summary>
    public string RazeLabel = "", FreeLabel = "";
    /// <summary>One of them was pressed once: they are asked whether they are sure.</summary>
    public bool IsSure;
    /// <summary>An answer of the server is waited for.</summary>
    public bool IsAsking;
    /// <summary>What the last question came to, or "".</summary>
    public string Note = "";
}

/// <summary>What shows the card of a place.</summary>
public interface IPlaceView
{
    /// <summary>Whose it is, before anything else is asked of it.</summary>
    void Serve(PlaceCard card);
    void Draw();
    void Close();
}

/// <summary>
/// The place one chose: a building, or a parcel and the house on it. What is said
/// of it, and what one does with a parcel: claim it, give it back, take its house down.
/// </summary>
public sealed class PlaceCard
{
    private const string Mine = "mine", Theirs = "theirs", Nobodys = "free", Free = "free", Raze = "raze";

    private readonly Neighbours _near;
    private readonly Company _company;
    private readonly Table<string, Map> _maps;
    private readonly Func<bool> _isCovered;
    private readonly IPlaceView? _view;
    /// <summary>The question about the parcel shown waits for its answer.</summary>
    private bool _asking;
    /// <summary>What the last one came to.</summary>
    private string _note = "";
    /// <summary>What was asked once: Free to give it back, Raze to take its house down.</summary>
    private string? _sure;

    /// <summary>Another place was chosen, or none.</summary>
    public Action? Selected;

    /// <summary>`isCovered`: whether something else stands where the card does.</summary>
    public PlaceCard(Neighbours near, Company company, Table<string, Map> maps, Func<bool> isCovered, IPlaceView? view)
    {
        _near = near;
        _company = company;
        _maps = maps;
        _isCovered = isCovered;
        _view = view;
        view?.Serve(this);
    }

    public Company Company => _company;

    /// <summary>How one puts a house on a parcel of one's own, as it is said there.</summary>
    public string HowToBuild = "Press Build to put a house on it.";

    // --- what is chosen ---

    /// <summary>The id of the building chosen, and of the plot, or null.</summary>
    public string? BuildingId { get; private set; }
    public string? PlotId { get; private set; }
    public bool IsEmpty => BuildingId == null && PlotId == null;

    private Map? Here => _maps.Get(Js.Sure(_near.Where().Map));

    public Building? BuildingOf(string? id) => id == null ? null : Here?.Buildings?.Find(item => item.Id == id);
    private Plot? PlotOf(string? id) => id == null ? null : Here?.Plots?.Find(item => item.Id == id);

    private void Choose(string? building, string? plot)
    {
        // What the last question came to is of the place before
        if (BuildingId != building || PlotId != plot)
        {
            _note = "";
            _sure = null;
        }

        BuildingId = building;
        PlotId = plot;
        Selected?.Invoke();
    }

    public void SelectBuilding(string? id) => Choose(id, PlotId);
    public void SelectPlot(string? id) => Choose(BuildingId, id);

    /// <summary>Nothing is chosen any more, on the engine neither.</summary>
    public void Clear()
    {
        _near.Engine?.SetSelection(null, null);
        BuildingId = PlotId = null;
        Selected?.Invoke();
    }

    /// <summary>The house one was looking at was taken down: its parcel is what is left of it.</summary>
    public void LeaveHouse()
    {
        if (BuildingId == null || BuildingOf(BuildingId) != null)
        {
            return;
        }

        string? plot = ParcelUnder(BuildingId);
        _near.Engine?.SetSelection(null, plot);
        BuildingId = null;
        PlotId = plot;
        _sure = null;
        Selected?.Invoke();
    }

    /// <summary>The parcel a house stood on, or null.</summary>
    private string? ParcelUnder(string building)
    {
        Rows<Map> maps = _maps.Values();
        for (int i = 0; i < maps.Count; i++)
        {
            Plot? plot = maps[i].Plots?.Find(item => "house-" + item.Id == building);
            if (plot != null)
            {
                return plot.Id;
            }
        }

        return null;
    }

    // --- what is shown ---

    /// <summary>The building shown, or null for a parcel without a house.</summary>
    public Building? Building { get; private set; }
    public string Name { get; private set; } = "";
    public string Hint { get; private set; } = "";
    /// <summary>The map one enters it by, or null.</summary>
    public string? Inside { get; private set; }
    /// <summary>The room one talks in there, or "".</summary>
    public string Talk { get; private set; } = "";
    /// <summary>Whether the player may choose that room.</summary>
    public bool CanLink { get; private set; }
    public ParcelOffer Parcel { get; private set; } = new ParcelOffer();

    public void Draw()
    {
        if (_view == null)
        {
            return;
        }

        Building? building = BuildingOf(BuildingId);
        // A house a member built stands for its parcel, which it covers
        Plot? lot = _near.Houses.PlotOf(building?.Id), plot = lot ?? PlotOf(PlotId);
        if (_isCovered() || (building == null && plot == null))
        {
            _view.Close();
            return;
        }

        bool own = building != null && lot == null;
        Building = building;
        Name = (lot != null ? _near.Called(lot) : building != null ? building.Name : plot?.Name) ?? "";
        Parcel = OfferOf(own ? null : plot, lot != null);
        Hint = (own ? building?.Hint : Parcel.Words) ?? "";
        Inside = Js.Truthy(building?.InteriorMapId) ? building?.InteriorMapId : null;
        Talk = Inside == null ? "" : _company.RoomOf(Inside)?.Name ?? "";
        CanLink = _company.IsManager && Inside != null;
        _view.Draw();
    }

    /// <summary>The player walks in.</summary>
    public void Enter()
    {
        string? inside = BuildingOf(BuildingId)?.InteriorMapId;
        if (Js.Truthy(inside) && _near.Engine != null)
        {
            NetPage.Loose(_near.Engine.SetMap(Js.Sure(inside)));
        }
    }

    // --- the parcel ---

    /// <summary>What one may do with that plot, and what is said of it. `house`: of the house on it.</summary>
    private ParcelOffer OfferOf(Plot? plot, bool house)
    {
        string? state = _near.Parcels.State(plot);
        bool live = _company.IsLive, mine = state == Mine;
        Plot? own = _near.Parcels.Mine;
        bool free = live && (mine || (state == Theirs && _company.IsManager)), raze = live && house && state != null && (mine || _company.IsManager);
        if (!(_sure == Free ? free : _sure == Raze && raze))
        {
            _sure = null;
        }

        bool sure = _sure != null;
        return new ParcelOffer
        {
            CanClaim = live && state == Nobodys && own == null && !sure,
            CanRaze = raze && _sure != Free,
            RazeLabel = sure ? "Yes, take it down" : "Take it down",
            CanFree = free && _sure != Raze,
            FreeLabel = sure ? (mine ? "Yes, give it back" : "Yes, free it") : mine ? "Give it back" : "Free this parcel",
            IsSure = sure,
            IsAsking = _asking,
            Note = state != null ? _note : "",
            Words = state == null || plot == null ? "" : WordsOf(plot, state, house, own),
        };
    }

    private string WordsOf(Plot plot, string state, bool house, Plot? own)
    {
        bool stands = _near.Houses.On(plot.Id), mine = state == Mine;
        string owner = Js.TextOf(plot.OwnerName), loser = mine || state == Nobodys ? "" : owner + " loses it. ";
        if (_sure == Raze)
        {
            return loser + "What is inside is kept for the next house built here.";
        }

        if (_sure == Free)
        {
            return loser + (stands ? "Whoever claims it next has the house too, with what is in it." : "Anyone may then claim it, and take away what stands on it.");
        }

        if (mine)
        {
            return stands ? "Yours: only you furnish it, inside and around." : "Yours: only you furnish it. " + HowToBuild;
        }

        if (state == Theirs)
        {
            if (_company.Member == null)
            {
                return house ? "Somebody lives here." : "Somebody has it.";
            }

            return house ? owner + " lives here: only they furnish it." : owner + " has it: only they furnish it.";
        }

        string nobody = stands ? "Nobody lives here." : "Nobody has it.";
        if (_company.Member == null)
        {
            return _company.Account?.State == "guest" ? nobody + " Sign in to the chat to claim it." : nobody;
        }

        if (own != null)
        {
            return nobody + " You have " + own.Name + " already: give that one back to claim another.";
        }

        return nobody + (stands ? " Claim it: the house is yours, with what is in it." : " Claim it, and only you furnish it.");
    }

    /// <summary>The parcel the card is of: the one chosen, or that of the house chosen.</summary>
    private string? Shown() => _near.Houses.PlotOf(BuildingId)?.Id ?? PlotId;

    private async Task Ask(Func<Live, string, Task<LiveAnswer>> question)
    {
        string? plot = Shown();
        Live? live = _company.Live;
        if (live == null || _asking || plot == null)
        {
            return;
        }

        _asking = true;
        _note = "";
        Draw();
        LiveAnswer answer = await question(live, plot);
        _asking = false;
        _sure = null;
        // One may have clicked on another meanwhile
        if (Shown() == plot && Js.Truthy(answer.Error))
        {
            _note = Refusals.Claim.Of(answer.Error);
        }

        Draw();
    }

    /// <summary>What is pressed twice: the first time one is asked whether one is sure.</summary>
    private void AskTwice(string what, Func<Live, string, Task<LiveAnswer>> question)
    {
        if (_sure != null)
        {
            NetPage.Loose(Ask(question));
            return;
        }

        _sure = what;
        _note = "";
        Draw();
    }

    public void ClaimParcel() => NetPage.Loose(Ask((live, id) => live.Claim(id)));
    public void FreeParcel() => AskTwice(Free, (live, id) => live.Free(id));
    public void RazeHouse() => AskTwice(Raze, (live, id) => live.Raze(id));

    /// <summary>They are not sure after all.</summary>
    public void KeepParcel()
    {
        _sure = null;
        Draw();
    }
}
