using Transpose;

namespace Village;

/// <summary>scene.json, as the build writes it. Every type here is the plain object JSON.parse gives: nothing is converted.</summary>
[ObjectLiteral]
public sealed class Scene
{
    [Name("localMemberId")] public string LocalMemberId = "";
    [Name("startingMapId")] public string StartingMapId = "";
    [Name("maps")] public Rows<Map> Maps = new Rows<Map>();
    [Name("characters")] public Rows<Character> Characters = new Rows<Character>();
    [Name("buildCatalogImageUrl")] public string? BuildCatalogImageUrl;
    [Name("buildCatalogTileSize")] public double BuildCatalogTileSize;
    [Name("buildCatalog")] public Rows<Furnishing>? BuildCatalog;
    [Name("buildWallSets")] public Rows<WallSet>? BuildWallSets;
    [Name("paint")] public PaintBox? Paint;
    [Name("artCredits")] public Rows<Credit>? ArtCredits;
    [Name("houses")] public HouseBook? Houses;
    [Name("items")] public ThingBook? Items;
    [Name("body")] public BodyBook? Body;
    [Name("animals")] public AnimalBook? Animals;
}

[ObjectLiteral]
public sealed class Character
{
    [Name("userId")] public string UserId = "";
    [Name("name")] public string Name = "";
    [Name("mapId")] public string MapId = "";
    [Name("x")] public double X;
    [Name("y")] public double Y;
    [Name("isLocalPlayer")] public bool IsLocalPlayer;
    [Name("avatarUrl")] public string AvatarUrl = "";
    [Name("accentColor")] public string AccentColor = "";
}

[ObjectLiteral]
public sealed class Credit
{
    [Name("name")] public string Name = "";
    [Name("author")] public string Author = "";
    [Name("url")] public string Url = "";
}

/// <summary>One map of the village: the commons, the inside of a building, the castle.</summary>
[ObjectLiteral]
public sealed class Map
{
    [Name("id")] public string Id = "";
    [Name("name")] public string Name = "";
    /// <summary>"Outdoor" or "Interior".</summary>
    [Name("mapKind")] public string MapKind = "";
    [Name("width")] public double Width;
    [Name("height")] public double Height;
    [Name("tileSize")] public double TileSize;
    [Name("backgroundColor")] public string BackgroundColor = "";
    [Name("baseTileTextureUrl")] public string? BaseTileTextureUrl;
    [Name("baseTileDefinitionKey")] public string BaseTileDefinitionKey = "";
    [Name("tilesetKey")] public string TilesetKey = "";
    [Name("canEdit")] public bool CanEdit;
    [Name("parentBuildingId")] public string? ParentBuildingId;
    [Name("spawnTile")] public Spot? SpawnTile;
    [Name("plots")] public Rows<Plot>? Plots;
    [Name("groundTiles")] public Rows<Piece>? GroundTiles;
    [Name("decorations")] public Rows<Piece>? Decorations;
    [Name("buildings")] public Rows<Building>? Buildings;
    [Name("blockedTiles")] public Rows<Box>? BlockedTiles;
    [Name("portals")] public Rows<Portal>? Portals;
    [Name("forest")] public Forest? Forest;
    /// <summary>Whether nobody furnishes it: the castle.</summary>
    [Name("closed")] public bool? Closed;
    /// <summary>The light of a room that has one of its own, [r, g, b].</summary>
    [Name("light")] public Rows<double>? Light;
    /// <summary>Whether the player may paint it (host.js, offerPaint).</summary>
    [Name("paintable")] public bool? Paintable;
}

[ObjectLiteral]
public sealed class Portal : Spot
{
    [Name("kind")] public string? Kind;
    [Name("targetMapId")] public string TargetMapId = "";
    [Name("targetX")] public double TargetX;
    [Name("targetY")] public double TargetY;
    [Name("buildingId")] public string? BuildingId;
    [Name("color")] public string? Color;
}

[ObjectLiteral]
public sealed class Plot : Box
{
    [Name("id")] public string Id = "";
    [Name("name")] public string Name = "";
    [Name("ownerMemberId")] public string? OwnerMemberId;
    [Name("ownerName")] public string? OwnerName;
    [Name("isOwnedByLocalMember")] public bool IsOwnedByLocalMember;
    [Name("canEdit")] public bool CanEdit;
    [Name("forSale")] public bool ForSale;
    [Name("claimable")] public bool Claimable;
    [Name("borderColor")] public string BorderColor = "";
    [Name("fillColor")] public string FillColor = "";
    /// <summary>Whether it is another's (parcels.js).</summary>
    [Name("kept")] public bool? Kept;
    /// <summary>The first row a house may have there (houses.js).</summary>
    [Name("houseTop")] public double? HouseTop;
}

/// <summary>A piece of furniture, a wall, a tile of the ground: what lies or stands on a map.</summary>
[ObjectLiteral]
public sealed class Piece : Box
{
    [Name("id")] public string Id = "";
    [Name("kind")] public string Kind = "";
    [Name("definitionKey")] public string DefinitionKey = "";
    /// <summary>-100 a painted ground, -10 a rug, 0 what stands, 5 what is on a table.</summary>
    [Name("zIndex")] public double ZIndex;
    [Name("color")] public string Color = "";
    [Name("textureUrl")] public string? TextureUrl;
    [Name("blocksMovement")] public bool BlocksMovement;
    [Name("rotation")] public double Rotation;
    [Name("ownerMemberId")] public string? OwnerMemberId;
    [Name("isOwnedByLocalMember")] public bool IsOwnedByLocalMember;
    [Name("rooted")] public bool? Rooted;
}

[ObjectLiteral]
public sealed class Building : Box
{
    [Name("id")] public string Id = "";
    [Name("name")] public string Name = "";
    [Name("frontY")] public double? FrontY;
    [Name("color")] public string Color = "";
    [Name("roofColor")] public string RoofColor = "";
    [Name("hint")] public string Hint = "";
    [Name("spriteKey")] public string SpriteKey = "";
    [Name("interiorMapId")] public string? InteriorMapId;
    [Name("entranceTile")] public Spot? EntranceTile;
    [Name("entranceTiles")] public Rows<Spot>? EntranceTiles;
    [Name("collisionRects")] public Rows<Box>? CollisionRects;
    /// <summary>The parcel a member's house stands on (houses.js).</summary>
    [Name("plotId")] public string? PlotId;
}

/// <summary>The forest around the commons (forest.py). Lists of mixed values are read by place: see Places/Forests.cs.</summary>
[ObjectLiteral]
public sealed class Forest
{
    /// <summary>[x, y, how many]: rows of tiles nobody walks on.</summary>
    [Name("shut")] public Rows<Rows<double>> Shut = new Rows<Rows<double>>();
    [Name("floor")] public ForestFloor Floor = null;
    /// <summary>[key, x, y] each.</summary>
    [Name("standing")] public Rows<Rows<object>> Standing = new Rows<Rows<object>>();
    [Name("beyond")] public ForestBeyond Beyond = null;
    /// <summary>key -> [width, height]: a plain object, read with Js.Field.</summary>
    [Name("sizes")] public object Sizes = null;
}

[ObjectLiteral]
public sealed class ForestFloor
{
    /// <summary>A mark of the layers -> the key of its picture: a plain object.</summary>
    [Name("keys")] public object Keys = null;
    [Name("layers")] public Rows<Rows<string>> Layers = new Rows<Rows<string>>();
}

[ObjectLiteral]
public sealed class ForestBeyond
{
    [Name("from")] public Rows<double> From = new Rows<double>();
    [Name("size")] public Rows<double> Size = new Rows<double>();
    [Name("trees")] public Rows<Rows<object>> Trees = new Rows<Rows<object>>();
}

/// <summary>What one may furnish with: an entry of the catalog, or a house.</summary>
[ObjectLiteral]
public sealed class Furnishing
{
    [Name("kind")] public string Kind = "";
    [Name("name")] public string Name = "";
    [Name("key")] public string Key = "";
    [Name("category")] public string Category = "";
    [Name("x")] public double X;
    [Name("y")] public double Y;
    [Name("width")] public double Width;
    [Name("height")] public double Height;
    /// <summary>"Floor", "Furniture" or "Surface".</summary>
    [Name("placementLayer")] public string PlacementLayer = "";
    [Name("supportsItems")] public bool SupportsItems;
    [Name("footprintWidth")] public double? FootprintWidth;
    [Name("footprintHeight")] public double? FootprintHeight;
    [Name("blocksMovement")] public bool BlocksMovement;
    /// <summary>What it stands on, in quarters of a tile: [left, top, across, down] each, or null for its whole ground.</summary>
    [Name("base")] public Rows<Rows<double>>? Base;
    [Name("seat")] public SeatPlan? Seat;
    [Name("act")] public PieceAct? Act;
    [Name("house")] public HousePlan? House;
}

[ObjectLiteral]
public sealed class SeatPlan
{
    [Name("lift")] public double Lift;
    [Name("behind")] public bool Behind;
    [Name("places")] public Rows<double> Places = new Rows<double>();
}

[ObjectLiteral]
public sealed class PieceAct
{
    [Name("label")] public string Label = "";
    [Name("said")] public object? Said;
}

[ObjectLiteral]
public sealed class HousePlan
{
    [Name("w")] public double W;
    [Name("h")] public double H;
    [Name("tall")] public double Tall;
    [Name("solid")] public Rows<Rows<double>> Solid = new Rows<Rows<double>>();
    [Name("doors")] public Rows<Rows<double>> Doors = new Rows<Rows<double>>();
    [Name("door")] public Rows<double> Door = new Rows<double>();
    [Name("back")] public Rows<double> Back = new Rows<double>();
    [Name("front")] public double Front;
}

[ObjectLiteral]
public sealed class HouseBook
{
    [Name("looks")] public Rows<Furnishing> Looks = new Rows<Furnishing>();
    [Name("inside")] public Map? Inside;
    /// <summary>The id of a parcel -> { inside, top }: a plain object.</summary>
    [Name("parcels")] public object Parcels = null;
}

[ObjectLiteral]
public sealed class HouseParcel
{
    [Name("inside")] public string Inside = "";
    [Name("top")] public double Top;
}

[ObjectLiteral]
public sealed class WallSet
{
    [Name("layout")] public string Layout = "";
    [Name("key")] public string Key = "";
    [Name("name")] public string Name = "";
    [Name("imageUrl")] public string? ImageUrl;
    [Name("tileSize")] public double TileSize;
    [Name("originX")] public double OriginX;
    [Name("originY")] public double OriginY;
    [Name("columns")] public double Columns;
    [Name("rows")] public double Rows;
    [Name("frameCount")] public double FrameCount;
    [Name("previewFrame")] public double PreviewFrame;
    [Name("topColor")] public string TopColor = "";
    [Name("faceColor")] public string FaceColor = "";
}

[ObjectLiteral]
public sealed class PaintBox
{
    [Name("grounds")] public Rows<PaintGround> Grounds = new Rows<PaintGround>();
    [Name("terrains")] public Rows<Terrain> Terrains = new Rows<Terrain>();
    [Name("tiles")] public Rows<PaintTile> Tiles = new Rows<PaintTile>();
}

[ObjectLiteral]
public sealed class PaintGround
{
    [Name("key")] public string Key = "";
    [Name("name")] public string Name = "";
    [Name("tile")] public string Tile = "";
    [Name("x")] public double X;
    [Name("y")] public double Y;
}

[ObjectLiteral]
public sealed class PaintTile
{
    [Name("key")] public string Key = "";
    [Name("x")] public double X;
    [Name("y")] public double Y;
    [Name("terrainKey")] public string TerrainKey = "";
    [Name("terrainRole")] public string TerrainRole = "";
    [Name("terrainDirection")] public string TerrainDirection = "";
    [Name("terrainAgainst")] public string TerrainAgainst = "";
    [Name("terrainWeight")] public double TerrainWeight;
}

/// <summary>`items` of the scene (items.py).</summary>
[ObjectLiteral]
public sealed class ThingBook
{
    [Name("tile")] public double? Tile;
    [Name("stack")] public double Stack;
    [Name("room")] public double Room;
    [Name("hand")] public Rows<double>? Hand;
    /// <summary>A thing -> the two it is made of: a plain object.</summary>
    [Name("makes")] public object? Makes;
    /// <summary>A hat -> what it lets one do: a plain object.</summary>
    [Name("powers")] public object? Powers;
    [Name("far")] public string? Far;
    /// <summary>"mark.hole" and the like -> [column, row] on the atlas: a plain object.</summary>
    [Name("marks")] public object? Marks;
    [Name("kinds")] public Rows<Thing>? Kinds;
}

/// <summary>What one carries: an apple, a hat, a rod.</summary>
[ObjectLiteral]
public sealed class Thing
{
    [Name("key")] public string Key = "";
    [Name("name")] public string Name = "";
    [Name("slot")] public string Slot = "";
    [Name("right")] public double Right;
    [Name("low")] public double Low;
    [Name("hint")] public string Hint = "";
    [Name("use")] public ThingUse? Use;
    /// <summary>[column, row] on the atlas, when there is artwork.</summary>
    [Name("at")] public Rows<double>? At;
}

[ObjectLiteral]
public sealed class ThingUse
{
    [Name("do")] public string Do = "";
    [Name("label")] public string Label = "";
    [Name("at")] public Rows<string> At = new Rows<string>();
    [Name("held")] public bool Held;
}

/// <summary>`body` of the scene (body.py).</summary>
[ObjectLiteral]
public sealed class BodyBook
{
    [Name("full")] public double Full;
    [Name("hearts")] public double Hearts;
    [Name("mends")] public double Mends;
    [Name("steps")] public Rows<double> Steps = new Rows<double>();
    [Name("skills")] public Rows<Skill> Skills = new Rows<Skill>();
}

[ObjectLiteral]
public sealed class Skill
{
    [Name("key")] public string Key = "";
    [Name("name")] public string Name = "";
    [Name("thing")] public string Thing = "";
    [Name("least")] public double Least;
    [Name("more")] public double More;
    [Name("says")] public string Says = "";
}

/// <summary>`animals` of the scene (animals.py). `Kinds` and `Poses` are plain objects by key; their types are in Things/Animals.cs.</summary>
[ObjectLiteral]
public sealed class AnimalBook
{
    [Name("tile")] public double Tile;
    [Name("kinds")] public object Kinds = null;
    [Name("poses")] public object Poses = null;
    [Name("animals")] public Rows<object> Animals = new Rows<object>();
}
