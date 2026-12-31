using Transpose;

namespace Village;

// What one asks of the live server, as live.py takes it: only the keys that are set are sent, in the order they are set.

/// <summary>About a piece of furniture: { map, do, ... }.</summary>
[ObjectLiteral]
public sealed class FurnishQuestion
{
    [Name("map")] public string Map = "";
    /// <summary>"place", "move" or "erase".</summary>
    [Name("do")] public string Do = "";
    [Name("id")] public string? Id;
    [Name("key")] public string? Key;
    [Name("x")] public double? X;
    [Name("y")] public double? Y;

    /// <summary>A new piece. Without a key nothing is sent of it.</summary>
    public static FurnishQuestion Place(string map, double x, double y, string? key)
    {
        FurnishQuestion place = new FurnishQuestion { Map = map, Do = "place", X = x, Y = y };
        if (key != null)
        {
            place.Key = key;
        }

        return place;
    }

    /// <summary>"move" or "erase", while one builds: the tile, then the piece.</summary>
    public static FurnishQuestion There(string map, string what, double x, double y, string id) => new FurnishQuestion { Map = map, Do = what, X = x, Y = y, Id = id };

    /// <summary>The piece in hand goes there.</summary>
    public static FurnishQuestion Move(string map, string id, double x, double y) => new FurnishQuestion { Map = map, Do = "move", Id = id, X = x, Y = y };

    public static FurnishQuestion Erase(string map, string id) => new FurnishQuestion { Map = map, Do = "erase", Id = id };
}

/// <summary>A house one asks for on one's own parcel: { look, x, y, clear }.</summary>
[ObjectLiteral]
public sealed class HouseQuestion
{
    [Name("look")] public string Look = "";
    [Name("x")] public double X;
    [Name("y")] public double Y;
    /// <summary>What stands there may go.</summary>
    [Name("clear")] public bool? Clear;

    public static HouseQuestion Cleared(HouseQuestion house) => new HouseQuestion { Look = house.Look, X = house.X, Y = house.Y, Clear = true };
}

/// <summary>A stroke of the ground or of walls: { map, do, key, at }. `At`: its tiles as Paint.RowsOf gives them.</summary>
[ObjectLiteral]
public sealed class PaintQuestion
{
    [Name("map")] public string Map = "";
    /// <summary>"ground" or "walls".</summary>
    [Name("do")] public string Do = "";
    /// <summary>With what, or null: as it was built, or no wall.</summary>
    [Name("key")] public string? Key;
    [Name("at")] public Rows<double> At = new Rows<double>();
}

/// <summary>About what one carries: { map, do, ... }.</summary>
[ObjectLiteral]
public sealed class BagQuestion
{
    [Name("map")] public string? Map;
    /// <summary>"take", "wear", "bare", "lay", "make" or "use".</summary>
    [Name("do")] public string Do = "";
    [Name("slot")] public string? Slot;
    [Name("key")] public string? Key;
    [Name("many")] public double? Many;
    /// <summary>Of a heap, or of a piece of furniture.</summary>
    [Name("id")] public string? Id;

    public static BagQuestion Take(string? map, string id) => new BagQuestion { Map = map, Do = "take", Id = id };
    public static BagQuestion Wear(string? map, string? key) => new BagQuestion { Map = map, Do = "wear", Key = key };
    /// <summary>What they have on there goes back into the bag.</summary>
    public static BagQuestion Bare(string? map, string slot) => new BagQuestion { Map = map, Do = "bare", Slot = slot };
    public static BagQuestion LayWorn(string? map, string slot) => new BagQuestion { Map = map, Do = "lay", Slot = slot };
    public static BagQuestion Lay(string? map, string key, double many) => new BagQuestion { Map = map, Do = "lay", Key = key, Many = many };
    public static BagQuestion Make(string? map, string key) => new BagQuestion { Map = map, Do = "make", Key = key };
    public static BagQuestion Use(string? map, string? key) => new BagQuestion { Map = map, Do = "use", Key = key };
    /// <summary>At that piece of furniture.</summary>
    public static BagQuestion UseAt(string? map, string? key, string piece) => new BagQuestion { Map = map, Do = "use", Key = key, Id = piece };
}

/// <summary>Something one does with an animal: { map, id, do }.</summary>
[ObjectLiteral]
public sealed class AnimalQuestion
{
    [Name("map")] public string? Map;
    [Name("id")] public string Id = "";
    [Name("do")] public string Do = "";
}
