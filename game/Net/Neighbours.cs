using System;
using System.Threading.Tasks;

namespace Village;

/// <summary>
/// The village as its members make it: what the live server tells is put here on
/// the maps of the scene and on the engine. The furniture, the parcels and their
/// houses, the paint, and those who are on the map.
///
/// Whoever shows the village (Host of the page, Play of a console) makes one, and
/// is told of what it has more to draw for.
/// </summary>
public sealed partial class Neighbours
{
    private readonly Scene _scene;
    private readonly Table<string, Furnishing> _kinds = new Table<string, Furnishing>();
    public readonly HouseKeeper Houses;
    public readonly FurnitureKeeper Furniture;
    public readonly ParcelKeeper Parcels;
    public readonly PaintKeeper Paint;

    /// <summary>Once it runs.</summary>
    public Engine? Engine;
    /// <summary>The connection to the live server: none for a guest.</summary>
    public Live? Live;
    /// <summary>Who the player is, once the homeserver said a member.</summary>
    public Identity? Member;
    /// <summary>Where the player stands.</summary>
    public Func<LivePlace> Where = null;
    /// <summary>The player as they are drawn: their id, a guest's too.</summary>
    public Func<string?> Me = null;

    // What whoever shows it may do more, each once the thing is done
    /// <summary>That map is not what it was.</summary>
    public Action<string>? Redrawn;
    /// <summary>Some piece of furniture is not where it was.</summary>
    public Action? Furnished;
    /// <summary>Whose the parcels are: as it was told.</summary>
    public Action<object?>? Parcelled;
    /// <summary>The name of a member who has one came.</summary>
    public Action? Named;
    /// <summary>The houses stand, and nobody was put out of theirs yet.</summary>
    public Action? Built;
    /// <summary>And now they are out.</summary>
    public Action? Housed;
    public Action? Painted;

    /// <summary>To be made before the engine: the rooms of the houses are maps like the others from here on.</summary>
    public Neighbours(Scene scene)
    {
        _scene = scene;
        Houses = new HouseKeeper(scene);
        Bases.Know(scene.BuildCatalog);
        Items.Know(scene.Items);
        Acts.KnowWater(scene.Maps);
        Animals.KnowAnimals(scene.Animals);
        Animals.LoadFauna();
        Furniture = new FurnitureKeeper(scene);
        Parcels = new ParcelKeeper(scene);
        Paint = new PaintKeeper(scene);
        Rows<Furnishing> catalog = scene.BuildCatalog ?? new Rows<Furnishing>();
        for (int i = 0; i < catalog.Count; i++)
        {
            _kinds.Set(catalog[i].Key, catalog[i]);
        }
    }

    public Furnishing? KindOf(Piece? piece) => piece == null ? null : _kinds.Get(piece.DefinitionKey);

    /// <summary>What the live server tells of the village and of what is done there. The rest of it is for whoever shows the village.</summary>
    public void Listen(LiveHandlers on)
    {
        on.Furniture = change =>
        {
            BuildResult? result = Furniture.Change(change);
            if (result != null)
            {
                Apply(result);
            }

            Furnished?.Invoke();
        };
        on.Parcels = TellParcels;
        on.Houses = TellHouses;
        on.Painted = change =>
        {
            Engine?.RollbackBuildPreview();
            string? mapId = Paint.Change(change);
            if (mapId != null)
            {
                LayPaint(Rows.Of(mapId));
            }
        };
        on.Lying = TellLying;
        on.Animals = said => Animals.TellAnimals(said);
        on.Tended = deed => ShowTended(Js.As<Tended>(deed));
        on.Soil = change => Items.Grow(Js.As<LandChange>(change));
        on.Buried = places => Items.ShowBuried(Js.As<Rows<Rows<object>>?>(places));
        on.Thrown = ShowThrown;
        on.Did = deed => ShowDeed(Js.As<ToldDeed>(deed));
        on.Done = (userId, got) => Acts.EndAct(userId, got);
        on.Tells = ShowRead;
        on.Used = ShowUsed;
    }

    /// <summary>The live server knows the member: all of the village as it is now.</summary>
    public void Welcome(LiveInfo info)
    {
        if (info.Furniture != null)
        {
            Furnish(info.Furniture);
        }

        TellParcels(info.Parcels);
        TellHouses(info.Houses);
        TellPaint(info.Paint);
        ToldThings? things = Js.As<ToldThings?>(info.Items);
        if (things != null)
        {
            Items.LieAll(things.Lying);
            Items.GrowAll(things.Soil);
        }

        Animals.TellAnimals(info.Animals);
        Items.ShowBuried(things?.Buried);
        Dress(info.Items);
    }

    // --- what a guest is told ---

    /// <summary>What members changed since the world was built, for whoever has no connection. Null without an answer.</summary>
    internal static async Task<ToldChanges?> AskChanged()
    {
        try
        {
            HttpAnswer answer = await NetPage.Fetch(NetPage.Beside("live?furniture"), new HttpOptions { Cache = "no-store" });
            // The hour of the village and its weather go by the server's clock (Sky)
            Sky.SetClock(NetPage.DateOf(answer.Header("date")));
            return answer.Ok ? Js.As<ToldChanges?>(await answer.Json()) : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Puts that on the maps. Not over what the live server told since, which is newer.</summary>
    internal async Task TakeChanged(Task<ToldChanges?> asked)
    {
        ToldChanges? said = await asked;
        if (Live?.Info != null)
        {
            return;
        }

        if (said != null && Js.Truthy(said.Maps))
        {
            Furnish(said.Maps);
        }

        if (said != null && Js.IsArray(said.Taken))
        {
            TellParcels(Unnamed(Js.As<Rows<string>>(said.Taken)));
        }

        if (said != null && Js.Truthy(said.Houses))
        {
            TellHouses(said.Houses);
        }

        if (said != null && Js.Truthy(said.Paint))
        {
            TellPaint(said.Paint);
        }

        if (said != null && Js.Truthy(said.Lying))
        {
            Items.LieAll(said.Lying);
        }

        if (said != null && Js.Truthy(said.Soil))
        {
            Items.GrowAll(said.Soil);
        }

        Animals.TellAnimals(said?.Animals);
    }

    /// <summary>Those parcels are somebody's, without a name.</summary>
    private static object Unnamed(Rows<string> ids)
    {
        object owners = NetPage.Nothing<object>();
        for (int i = 0; i < ids.Count; i++)
        {
            Js.SetField(owners, ids[i], "");
        }

        return owners;
    }

    // --- the furniture ---

    /// <summary>Puts what changed on a map.</summary>
    private void Apply(BuildResult result)
    {
        Engine?.ApplyBuildResult(result);
        Redrawn?.Invoke(result.MapId ?? "");
    }

    /// <summary>No furniture changed on that map: the engine forgets where one could stand, and draws.</summary>
    private void Look(string mapId)
    {
        BuildResult nothing = new BuildResult();
        nothing.MapId = mapId;
        Apply(nothing);
    }

    /// <summary>Everything that was changed since the world was built, over whatever is shown.</summary>
    public void Furnish(object? maps)
    {
        Rows<BuildResult> results = Furniture.All(maps);
        for (int i = 0; i < results.Count; i++)
        {
            Apply(results[i]);
        }

        Furnished?.Invoke();
    }

    // --- the parcels ---

    /// <summary>What a member's house is called: by who lives there.</summary>
    public string Called(Plot plot)
    {
        string? state = Parcels.State(plot);
        if (state == "mine")
        {
            return "Your house";
        }

        if (state != "theirs")
        {
            return "Empty house";
        }

        return Parcels.Named(plot) ? plot.OwnerName + "'s house" : "Somebody's house";
    }

    /// <summary>What was told of whose they are.</summary>
    public void TellParcels(object? owners)
    {
        string? me = Member?.UserId;
        Parcels.Tell(owners, me);
        if (Member != null)
        {
            Parcels.Name(Member.UserId, Member.Name);
        }

        Rows<string> ids = Parcels.Owners;
        for (int i = 0; i < ids.Count; i++)
        {
            if (ids[i] != me && Live != null)
            {
                NetPage.Loose(NameParcel(ids[i], Live.Called(ids[i])));
            }
        }

        Parcelled?.Invoke(owners);
    }

    private async Task NameParcel(string id, Task<string> asked)
    {
        Parcels.Name(id, await asked);
        Named?.Invoke();
    }

    /// <summary>What was told of the houses that stand.</summary>
    public void TellHouses(object? list)
    {
        Rows<string> changed = Houses.Tell(list);
        for (int i = 0; i < changed.Count; i++)
        {
            Look(changed[i]);
        }

        Built?.Invoke();
        // Those who were in it are out, and those who stood where one was
        // built are before its door. The live server has them there already
        string? inside = Where().Map;
        if (inside != null && !Houses.Open(inside) && Engine != null)
        {
            NetPage.Loose(Engine.SetMap(Js.As<string>(Houses.Outside(inside))));
        }

        LivePlace at = Where();
        Spot? aside = at.Map == null ? null : Houses.Aside(at.Map, at.X, at.Y);
        if (aside != null)
        {
            Engine?.Put(aside.X, aside.Y);
        }

        Housed?.Invoke();
    }

    // --- the ground and the walls ---

    /// <summary>Puts what is painted on those maps.</summary>
    private void LayPaint(Rows<string> ids)
    {
        for (int i = 0; i < ids.Count; i++)
        {
            Paint.Lay(ids[i]);
            Look(ids[i]);
        }

        Painted?.Invoke();
    }

    /// <summary>What was told of all that was painted.</summary>
    public void TellPaint(object? list)
    {
        // A stroke being drawn put its own tiles on the map: those before it come back first
        Engine?.RollbackBuildPreview();
        LayPaint(Paint.All(list));
    }
}
