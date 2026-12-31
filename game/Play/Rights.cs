namespace Village;

/// <summary>What the player may change of the village, and where. The live server has the last word (live.py): this is what is offered.</summary>
public sealed class Rights
{
    private readonly Neighbours _near;
    private readonly Company _company;
    private readonly Table<string, Map> _maps;

    public Rights(Neighbours near, Company company, Table<string, Map> maps)
    {
        _near = near;
        _company = company;
        _maps = maps;
    }

    /// <summary>Whether they may furnish at all: anyone the live server knows, where it can keep what they do.</summary>
    public bool MayFurnish => _company.IsLive && Js.Truthy(_company.Info?.Furniture);

    /// <summary>Whether they may carry things.</summary>
    public bool MayCarry => _company.IsLive && Js.Truthy(_company.Info?.Items);

    /// <summary>Whether they may do something with the animals.</summary>
    public bool MayTend => _company.IsLive && Js.Truthy(_company.Info?.Animals);

    /// <summary>Whether they live there, of the room of a house.</summary>
    private bool IsHome(Plot plot) => _near.Parcels.State(plot) == "mine";

    /// <summary>Whether that map is theirs to furnish: in a house, whoever lives there; in the dungeon of the castle, nobody.</summary>
    public bool IsTheirs(string mapId)
    {
        Plot? plot = _near.Houses.PlotOfRoom(mapId);
        return _maps.Get(mapId)?.Closed != true && (plot == null || IsHome(plot));
    }

    /// <summary>Whether they may paint somewhere on that map.</summary>
    public bool MayPaint(string mapId)
    {
        Map? map = _maps.Get(mapId);
        return Js.Truthy(_company.Info?.Paint) && map != null && (Paint.PaintAreas(map, "Paint") ?? new Rows<Box>()).Count > 0;
    }

    /// <summary>Why a piece is not theirs to move (Refusals.Furnish), or null.</summary>
    public string? WhyKept(string mapId, Piece piece)
    {
        if (piece.Rooted == true)
        {
            return "rooted";
        }

        if (_maps.Get(mapId)?.Closed == true)
        {
            return "closed";
        }

        Plot? plot = _near.Houses.PlotOfRoom(mapId);
        if (plot != null)
        {
            string? state = _near.Parcels.State(plot);
            return state == "theirs" ? "home" : state == "free" ? "empty" : null;
        }

        return _near.Parcels.Kept(mapId, piece) ? "parcel" : null;
    }

    /// <summary>Marks the maps the engine lets a piece be put on: anywhere on those.</summary>
    public void MarkEditable(bool may)
    {
        Rows<Map> maps = _maps.Values();
        for (int i = 0; i < maps.Count; i++)
        {
            maps[i].CanEdit = may && IsTheirs(maps[i].Id);
        }
    }

    /// <summary>Marks those one may paint beside one's parcel: one's house, and for a manager wherever nobody lives.</summary>
    public void MarkPaintable()
    {
        bool may = Js.Truthy(_company.Info?.Paint);
        Rows<Map> maps = _maps.Values();
        for (int i = 0; i < maps.Count; i++)
        {
            Plot? plot = _near.Houses.PlotOfRoom(maps[i].Id);
            maps[i].Paintable = may && maps[i].Closed != true && (plot != null ? IsHome(plot) : _company.IsManager);
        }
    }
}
