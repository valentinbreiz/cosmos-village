using System;
using Transpose;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>A ground and its tiles: the plain ones, and those where it meets another.</summary>
public sealed class TerrainEntry
{
    public Terrain Terrain = new Terrain();
    public Rows<TileDefinition> BaseTiles = new Rows<TileDefinition>();
    public Table<string, TerrainSet> Transitions = new Table<string, TerrainSet>();
}

public sealed class TerrainSet
{
    public Table<string, Rows<TileDefinition>> Edges = new Table<string, Rows<TileDefinition>>();
    public Table<string, Rows<TileDefinition>> Corners = new Table<string, Rows<TileDefinition>>();
    public Table<string, Rows<TileDefinition>> Inners = new Table<string, Rows<TileDefinition>>();
}

/// <summary>
/// The rules of the tiles (engine/VillageTileRendering.js): how a tileset is
/// read, where a picture lies on the map, which of its cells block. The grounds
/// and where they meet are in Tiles.Terrain.cs.
/// </summary>
public static partial class Tiles
{
    private const string StateEmpty = "empty", StateSolid = "solid", StateDoor = "door";
    private const string TilesetFormat = "valour.tileset";
    private const double TilesetFormatVersion = 1;

    /// <summary>Who waits for a picture that is on its way: `pending` of a texture.</summary>
    private static readonly Notes<Texture, Rows<Action>> s_pending = new Notes<Texture, Rows<Action>>();

    /// <summary>What only the browser has, one expression each.</summary>
    private static class Own
    {
        [Template("({value} === true || {value} === 1)")] public static extern bool IsYes(object? value);
        [Template("({value} === false || {value} === 0)")] public static extern bool IsNo(object? value);
        /// <summary>What toString gives, or null for what has none.</summary>
        [Template("{value}?.toString?.()")] public static extern string? Said(object? value);
        [Template("{text}.trim().toLowerCase()")] public static extern string Lower(string text);
        /// <summary>Read by a number that is not cut to 32 bits: nothing is there between two places.</summary>
        [Template("{rows}[{at}]")] public static extern T? At<T>(Rows<T> rows, double at);
        [Template("({element} instanceof HTMLElement)")] public static extern bool IsElement(object? element);
        [Template("queueMicrotask({then})")] public static extern void Soon(Action then);
        [Template("({image}.referrerPolicy = \"no-referrer\")")] public static extern void NoReferrer(Photo image);
        [Template("({image}.onload = {then})")] public static extern void OnLoad(Photo image, Action then);
        [Template("({image}.onerror = {then})")] public static extern void OnError(Photo image, Action then);
        [Template("({image}.src = {source})")] public static extern void Load(Photo image, string source);
        /// <summary>`a` comes before `b`, letter by letter, as `<` of JavaScript.</summary>
        [Template("({a} < {b})")] public static extern bool Before(string a, string b);
    }

    public static double Clamp(double value, double least, double most) => Math.Max(least, Math.Min(most, value));

    /// <summary>Whether one writes in that: the keys are then not for the game.</summary>
    public static bool IsTextInput(object? element)
    {
        if (!Own.IsElement(element))
        {
            return false;
        }

        Dom.HTMLElement there = Js.As<Dom.HTMLElement>(element);
        string tag = there.tagName.ToLower();
        return tag == "input" || tag == "textarea" || tag == "select" || there.isContentEditable;
    }

    // --- the pictures ---

    /// <summary>That picture, asked for once. `onLoaded` is called once it is there, or once it is known not to come.</summary>
    public static Texture? LoadTexture(Table<string, Texture> cache, string? url, Action? onLoaded = null)
    {
        if (url == null || url == "")
        {
            return null;
        }

        Texture? existing = cache.Get(url);
        if (existing != null)
        {
            // Of one that is there already whoever asks is told too
            if (onLoaded != null)
            {
                if (existing.Loaded || existing.Failed)
                {
                    Own.Soon(onLoaded);
                }
                else
                {
                    PendingOf(existing).Add(onLoaded);
                }
            }

            return existing;
        }

        Photo image = new Photo();
        Texture texture = new Texture();
        texture.Image = image;
        if (onLoaded != null)
        {
            PendingOf(texture).Add(onLoaded);
        }

        Own.NoReferrer(image);
        Own.OnLoad(image, () =>
        {
            texture.Loaded = true;
            Settle(texture);
        });
        Own.OnError(image, () => Fail(texture));
        cache.Set(url, texture);
        Fetch(url, texture, image);
        return texture;
    }

    private static async void Fetch(string url, Texture texture, Photo image)
    {
        try
        {
            string source = await Atlas.ResolveImageUrl(url);
            Own.Load(image, source);
        }
        catch (Exception)
        {
            Fail(texture);
        }
    }

    private static void Fail(Texture texture)
    {
        texture.Failed = true;
        Settle(texture);
    }

    private static Rows<Action> PendingOf(Texture texture)
    {
        Rows<Action>? pending = s_pending.Get(texture);
        if (pending == null)
        {
            pending = new Rows<Action>();
            s_pending.Set(texture, pending);
        }

        return pending;
    }

    private static void Settle(Texture texture)
    {
        Rows<Action> callbacks = PendingOf(texture);
        s_pending.Set(texture, new Rows<Action>());
        for (int i = 0; i < callbacks.Count; i++)
        {
            Action callback = callbacks[i];
            callback();
        }
    }

    // --- a tileset, as its file has it ---

    /// <summary>isCanonicalTilesetManifest of engine/VillageTilesetPacking.js: whether the engine can read that file.</summary>
    public static bool IsCanonicalManifest(object? manifest)
    {
        return manifest != null && Js.Field<string>(manifest, "format") == TilesetFormat && Js.Field<double?>(manifest, "version") == TilesetFormatVersion;
    }

    /// <summary>What a cell of a picture is: "empty", "solid", "door", or a word of its own, which blocks.</summary>
    public static string NormalizeCollisionState(object? value)
    {
        if (Own.IsYes(value))
        {
            return StateSolid;
        }

        if (value == null || Own.IsNo(value))
        {
            return StateEmpty;
        }

        string normalized = Own.Lower(Js.TextOf(value));
        if (normalized == "" || normalized == "false" || normalized == "0" || normalized == "none")
        {
            return StateEmpty;
        }

        return normalized == "true" || normalized == "1" || normalized == "blocked" ? StateSolid : normalized;
    }

    public static bool CollisionStateBlocksMovement(object? value)
    {
        string state = NormalizeCollisionState(value);
        return state != StateEmpty && state != StateDoor;
    }

    public static Rows<TileDefinition> NormalizeTileDefinitions(object? definitions)
    {
        Rows<TileDefinition> read = new Rows<TileDefinition>();
        if (!Js.IsArray(definitions))
        {
            return read;
        }

        Rows<object?> given = Js.As<Rows<object?>>(definitions);
        for (int i = 0; i < given.Count; i++)
        {
            TileDefinition? definition = NormalizeTileDefinition(given[i]);
            if (definition != null)
            {
                read.Add(definition);
            }
        }

        return read;
    }

    /// <summary>A picture of the file, whose words start with a capital or not. Null for one without a key.</summary>
    public static TileDefinition? NormalizeTileDefinition(object? definition)
    {
        if (!Js.IsObject(definition))
        {
            return null;
        }

        object source = Js.As<object>(definition);
        string key = StringValue(Either(source, "key", "Key"));
        if (key == "")
        {
            return null;
        }

        double width = Math.Max(1, NumberValue(Either(source, "width", "Width"), 1));
        double height = Math.Max(1, NumberValue(Either(source, "height", "Height"), 1));
        double cells = width * height;
        Rows<object?> rawCollision = Js.IsArray(Js.Field<object>(source, "collision"))
            ? Js.As<Rows<object?>>(Js.Field<object>(source, "collision"))
            : Js.IsArray(Js.Field<object>(source, "Collision"))
                ? Js.As<Rows<object?>>(Js.Field<object>(source, "Collision"))
                : new Rows<object?>();
        Rows<string> collisionStates = new Rows<string>();
        // As slice(0, cells): of a part of a cell nothing is taken
        for (int i = 0; i < rawCollision.Count && i + 1 <= cells; i++)
        {
            collisionStates.Add(NormalizeCollisionState(rawCollision[i]));
        }

        while (collisionStates.Count < cells)
        {
            collisionStates.Add(StateEmpty);
        }

        Rows<bool> collision = new Rows<bool>();
        for (int i = 0; i < collisionStates.Count; i++)
        {
            collision.Add(CollisionStateBlocksMovement(collisionStates[i]));
        }

        return new TileDefinition
        {
            Kind = Or(StringValue(Either(source, "kind", "Kind")), "Tile"),
            Name = Or(StringValue(Either(source, "name", "Name")), key),
            Key = key,
            X = NumberValue(Either(source, "x", "X"), 0),
            Y = NumberValue(Either(source, "y", "Y"), 0),
            Width = width,
            Height = height,
            CollisionStates = collisionStates,
            Collision = collision,
            TerrainKey = StringValue(Either(source, "terrainKey", "TerrainKey")),
            TerrainRole = NormalizeTerrainRole(StringValue(Either(source, "terrainRole", "TerrainRole"))),
            TerrainDirection = NormalizeTerrainDirection(StringValue(Either(source, "terrainDirection", "TerrainDirection"))),
            TerrainAgainst = StringValue(Either(source, "terrainAgainst", "TerrainAgainst")),
            TerrainWeight = Math.Max(1, NumberValue(Either(source, "terrainWeight", "TerrainWeight"), 1)),
        };
    }

    public static Table<string, TileDefinition> CreateDefinitionMap(Rows<TileDefinition> definitions)
    {
        Table<string, TileDefinition> map = new Table<string, TileDefinition>();
        for (int i = 0; i < definitions.Count; i++)
        {
            map.Set(definitions[i].Key, definitions[i]);
        }

        return map;
    }

    private static object? Either(object source, string lower, string upper) => Js.Field<object>(source, lower) ?? Js.Field<object>(source, upper);

    private static string Or(string text, string otherwise) => text != "" ? text : otherwise;

    private static string StringValue(object? value) => Js.IsString(value) ? Js.As<string>(value) : Own.Said(value) ?? "";

    private static double NumberValue(object? value, double fallback)
    {
        double number = Js.Number(value);
        return Js.IsFinite(number) ? number : fallback;
    }

    // --- the view ---

    public static double GetVillageRenderScale(double viewportWidth, string? mapKind)
    {
        bool mobile = viewportWidth < 760;
        if (mapKind == "Interior")
        {
            return mobile ? 2 : 3;
        }

        return mobile ? 1 : 2;
    }

    public static double AdjustVillageZoom(double currentZoom, double stepDelta)
    {
        double current = Js.IsFinite(currentZoom) ? currentZoom : 1;
        double stepped = Js.Round((current + (stepDelta * 0.25)) * 4) / 4;
        return Clamp(stepped, 0.5, 2);
    }

    /// <summary>The camera that has the player, as drawn, right in the middle of the window.</summary>
    public static Spot GetPlayerCenteredCamera(double playerX, double playerY, double px, double viewportWidth, double viewportHeight)
    {
        return Spot.Of(((playerX + 0.5) * px) - (viewportWidth / 2), ((playerY + 0.35) * px) - (viewportHeight / 2));
    }

    // --- where a picture lies ---

    /// <summary>
    /// The place of a picture taller than its ground. What stands on a map has
    /// the first tile of its ground for its place, and rises above it: drawing,
    /// looking for what shows and blocking all ask here.
    /// </summary>
    public static Box GetBottomAnchoredSpriteBounds(double x, double y, double footprintHeight, double tilesWide, double tilesHigh)
    {
        return Box.Of(x, y + Math.Max(1, footprintHeight) - Math.Max(1, tilesHigh), Math.Max(1, tilesWide), Math.Max(1, tilesHigh));
    }

    /// <summary>The cells of a picture that block, on the map.</summary>
    public static Rows<Spot> GetBottomAnchoredCollisionCells(double x, double y, double footprintHeight, TileDefinition definition)
    {
        Box bounds = GetBottomAnchoredSpriteBounds(x, y, footprintHeight, definition.Width, definition.Height);
        Rows<Spot> cells = new Rows<Spot>();
        Rows<bool>? collision = definition.Collision;
        if (collision == null)
        {
            return cells;
        }

        double width = definition.Width, many = width * definition.Height;
        for (int index = 0; index < many; index++)
        {
            if (collision[index])
            {
                cells.Add(Spot.Of(bounds.X + (index % width), bounds.Y + Math.Floor(index / width)));
            }
        }

        return cells;
    }
}
