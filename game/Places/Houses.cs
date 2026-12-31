using System;

namespace Village;

/// <summary>
/// The houses members build on their parcels (houses.js): where one may go. Which
/// stand, and the room inside each, is kept by HouseKeeper.
/// </summary>
public static class Houses
{
    internal static Rows<Spot> Cells(double x, double y, Rows<Rows<double>> list)
    {
        Rows<Spot> cells = new Rows<Spot>();
        for (int i = 0; i < list.Count; i++)
        {
            cells.Add(Spot.Of(x + list[i][0], y + list[i][1]));
        }

        return cells;
    }

    /// <summary>Whether whoever stands at that place has a foot on that tile.</summary>
    internal static bool Treads(Spot cell, double x, double y)
    {
        Box feet = Bases.FeetAt(x, y);
        return feet.X < cell.X + 1 && feet.X + feet.Width > cell.X && feet.Y < cell.Y + 1 && feet.Y + feet.Height > cell.Y;
    }

    private static bool Within(Plot plot, double x, double y)
    {
        return x >= plot.X && y >= plot.Y && x < plot.X + plot.Width && y < plot.Y + plot.Height;
    }

    /// <summary>The player's own parcel on that map, or null.</summary>
    private static Plot? OwnOn(Map? map)
    {
        Rows<Plot>? plots = map == null ? null : map.Plots;
        for (int i = 0; plots != null && i < plots.Count; i++)
        {
            if (plots[i].Claimable && plots[i].IsOwnedByLocalMember)
            {
                return plots[i];
            }
        }

        return null;
    }

    /// <summary>`least` wins where the two cross.</summary>
    private static double Clamp(double value, double least, double most) => Math.Max(least, Math.Min(value, most));

    /// <summary>The rows the first one of a house may be, on that parcel: houses.py, `rows`.</summary>
    private static double Highest(Plot plot, HousePlan kind) => Math.Max(plot.Y, Js.As<double>(plot.HouseTop) + kind.Tall - kind.H);

    private static double Lowest(Plot plot, HousePlan kind) => plot.Y + plot.Height - kind.H;

    /// <summary>
    /// The pointer is on that tile with that in hand. Where it goes: the first
    /// tile of the ground of a house held by its middle, which stays on one's own
    /// parcel while the pointer is there. Anything else goes on the tile.
    /// </summary>
    public static Spot HousePlace(Map map, Furnishing? definition, double x, double y)
    {
        HousePlan? kind = definition == null ? null : definition.House;
        if (kind == null)
        {
            return Spot.Of(x, y);
        }

        Plot? plot = OwnOn(map);
        double left = x - Math.Floor(kind.W / 2), top = y - Math.Floor(kind.H / 2);
        if (plot == null || !Within(plot, x, y))
        {
            return Spot.Of(left, top);
        }

        return Spot.Of(Clamp(left, plot.X, plot.X + plot.Width - kind.W), Clamp(top, Highest(plot, kind), Lowest(plot, kind)));
    }

    /// <summary>Whether it may go there, as far as the page knows. Null for what is no house. `people`: the others on the map.</summary>
    public static bool? HouseFits(Map map, Furnishing? definition, double x, double y, Rows<Person> people)
    {
        HousePlan? kind = definition == null ? null : definition.House;
        if (kind == null)
        {
            return null;
        }

        Plot? plot = OwnOn(map);
        if (plot == null)
        {
            return false;
        }

        Rows<Building> buildings = map.Buildings ?? new Rows<Building>();
        for (int i = 0; i < buildings.Count; i++)
        {
            if (buildings[i].PlotId == plot.Id)
            {
                return false;
            }
        }

        if (x < plot.X || x > plot.X + plot.Width - kind.W || y < Highest(plot, kind) || y > Lowest(plot, kind))
        {
            return false;
        }

        Rows<Spot> cells = Cells(x, y, kind.Solid);
        for (int i = 0; i < cells.Count; i++)
        {
            for (int n = 0; n < people.Count; n++)
            {
                if (Treads(cells[i], people[n].TileX, people[n].TileY))
                {
                    return false;
                }
            }
        }

        return true;
    }
}

/// <summary>
/// The houses that stand (makeHouses of houses.js). The scene says which there
/// are to build and what the room is like. The live server says which stand and
/// where. Here that becomes the buildings the engine draws and walks into, and a
/// room for each parcel: the same map for all, furnished by whoever lives there.
///
/// The rooms are there from the start, whatever stands: what was furnished in
/// them outlives the house. One without a house has no door that leads to it.
/// </summary>
public sealed class HouseKeeper
{
    /// <summary>The room of a parcel, and the map that parcel is on.</summary>
    private sealed class Room
    {
        public readonly Plot Plot;
        public readonly Map Map, Inside;
        public Room(Plot plot, Map map, Map inside) { Plot = plot; Map = map; Inside = inside; }
    }

    /// <summary>A house that stands.</summary>
    private sealed class Stood
    {
        public readonly string Room;
        public readonly Furnishing Look;
        public readonly HousePlan Plan;
        public readonly double X, Y;
        public Stood(string room, Furnishing look, HousePlan plan, double x, double y) { Room = room; Look = look; Plan = plan; X = x; Y = y; }
    }

    private readonly Table<string, Furnishing> _looks = new Table<string, Furnishing>();
    /// <summary>By the id of the room.</summary>
    private readonly Table<string, Room> _rooms = new Table<string, Room>();
    /// <summary>By the id of the building.</summary>
    private readonly Table<string, Stood> _built = new Table<string, Stood>();

    /// <summary>What one may build, as pieces for the panel.</summary>
    public Rows<Furnishing> Looks { get; }

    /// <summary>To be made before anything reads the maps of the scene: it adds the rooms.</summary>
    public HouseKeeper(Scene scene)
    {
        HouseBook? given = scene.Houses;
        Looks = given == null ? new Rows<Furnishing>() : given.Looks;
        for (int i = 0; i < Looks.Count; i++)
        {
            _looks.Set(Looks[i].Key, Looks[i]);
        }

        if (given == null)
        {
            return;
        }

        Rows<Map> maps = scene.Maps.Copy();
        for (int i = 0; i < maps.Count; i++)
        {
            Rows<Plot> plots = maps[i].Plots ?? new Rows<Plot>();
            for (int n = 0; n < plots.Count; n++)
            {
                Plot plot = plots[n];
                HouseParcel? parcel = Js.Field<HouseParcel>(given.Parcels, plot.Id);
                Map? inside = given.Inside;
                if (parcel == null || inside == null)
                {
                    continue;
                }

                plot.HouseTop = parcel.Top;
                Map room = Js.Clone(inside);
                room.Id = parcel.Inside;
                room.ParentBuildingId = "house-" + plot.Id;
                room.Portals = new Rows<Portal>();
                scene.Maps.Add(room);
                _rooms.Set(room.Id, new Room(plot, maps[i], room));
            }
        }
    }

    private Room? Of(string? buildingId)
    {
        Stood? house = buildingId == null ? null : _built.Get(buildingId);
        return house == null ? null : _rooms.Get(house.Room);
    }

    /// <summary>What the engine draws and walks around, as scene.py makes the buildings of the world.</summary>
    private static Building Raise(string id, Stood house, Room place)
    {
        HousePlan kind = house.Plan;
        double x = house.X, y = house.Y;
        return new Building
        {
            Id = id,
            Name = house.Look.Name,
            X = x,
            Y = y,
            Width = kind.W,
            Height = kind.H,
            FrontY = y + kind.Front,
            Color = "#d7c29d",
            RoofColor = "#8d6049",
            Hint = "",
            SpriteKey = house.Look.Key,
            InteriorMapId = place.Inside.Id,
            PlotId = place.Plot.Id,
            EntranceTile = CellOf(house, kind.Door),
            EntranceTiles = Houses.Cells(x, y, kind.Doors),
            CollisionRects = Houses.Cells(x, y, kind.Solid).Map(cell => Box.Of(cell.X, cell.Y, 1, 1)),
        };
    }

    private static Spot CellOf(Stood house, Rows<double> cell) => Spot.Of(house.X + cell[0], house.Y + cell[1]);

    /// <summary>
    /// Which stand: { the id of a parcel: [look, x, y] }. The ids of the maps they
    /// stand on that changed: the engine is to look at them again.
    /// </summary>
    public Rows<string> Tell(object? houses)
    {
        Group<string> changed = new Group<string>();
        Rows<Room> rooms = _rooms.Values();
        for (int i = 0; i < rooms.Count; i++)
        {
            Room place = rooms[i];
            Map map = place.Map, room = place.Inside;
            string id = "house-" + place.Plot.Id;
            Stood? now = Said(houses, place), was = _built.Get(id);
            if (now == null ? was == null : was != null && was.Look == now.Look && was.X == now.X && was.Y == now.Y)
            {
                continue;
            }

            changed.Add(map.Id);
            Rows<Building> buildings = (map.Buildings ?? new Rows<Building>()).Where(item => item.Id != id);
            map.Buildings = buildings;
            if (now == null)
            {
                // The way out stays: whoever is inside leaves by it
                _built.Drop(id);
                continue;
            }

            _built.Set(id, now);
            buildings.Add(Raise(id, now, place));
            Spot outside = CellOf(now, now.Plan.Back), spawn = room.SpawnTile ?? new Spot();
            room.Portals = Rows.Of(new Portal
            {
                Kind = "Exit",
                X = spawn.X,
                Y = spawn.Y,
                TargetMapId = map.Id,
                TargetX = outside.X,
                TargetY = outside.Y,
                BuildingId = id,
                Color = "#c9f0ff",
            });
        }

        return changed.Items();
    }

    /// <summary>What is told of the house of that parcel, or null: none, or one that makes no sense here.</summary>
    private Stood? Said(object? houses, Room place)
    {
        object? told = houses == null ? null : Js.Field<object>(houses, place.Plot.Id);
        if (!Js.IsArray(told))
        {
            return null;
        }

        Rows<object> entry = Js.As<Rows<object>>(told);
        Furnishing? look = _looks.Get(Js.As<string>(entry[0]));
        HousePlan? plan = look == null ? null : look.House;
        if (look == null || plan == null || !Js.IsInteger(entry[1]) || !Js.IsInteger(entry[2]))
        {
            return null;
        }

        return new Stood(place.Inside.Id, look, plan, Js.As<double>(entry[1]), Js.As<double>(entry[2]));
    }

    /// <summary>The parcel a building stands on, or null for one of the world's own.</summary>
    public Plot? PlotOf(string? buildingId)
    {
        Room? room = Of(buildingId);
        return room == null ? null : room.Plot;
    }

    /// <summary>The parcel whose room that map is, or null.</summary>
    public Plot? PlotOfRoom(string mapId)
    {
        Room? room = _rooms.Get(mapId);
        return room == null ? null : room.Plot;
    }

    /// <summary>Whether one may be on that map: any but the room of a house that does not stand.</summary>
    public bool Open(string mapId)
    {
        Room? room = _rooms.Get(mapId);
        return room == null || _built.Has("house-" + room.Plot.Id);
    }

    /// <summary>The map the house of that room stood on, or null.</summary>
    public string? Outside(string mapId)
    {
        Room? room = _rooms.Get(mapId);
        return room == null ? null : room.Map.Id;
    }

    /// <summary>Whether a house stands on that parcel.</summary>
    public bool On(string plotId) => _built.Has("house-" + plotId);

    /// <summary>Where somebody goes who stands where a house does: before its door. Null for anyone else.</summary>
    public Spot? Aside(string mapId, double x, double y)
    {
        Rows<string> ids = _built.Keys();
        for (int i = 0; i < ids.Count; i++)
        {
            Stood? house = _built.Get(ids[i]);
            Room? room = Of(ids[i]);
            if (house == null || room == null || room.Map.Id != mapId)
            {
                continue;
            }

            if (Houses.Cells(house.X, house.Y, house.Plan.Solid).Any(cell => Houses.Treads(cell, x, y)))
            {
                return CellOf(house, house.Plan.Back);
            }
        }

        return null;
    }

    /// <summary>How many stand.</summary>
    public int Count => _built.Count;
}
