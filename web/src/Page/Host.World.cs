using System;
using System.Threading.Tasks;
using Dom = Transpose.Core.dom;

namespace Village;

// The world: what it is read from
public sealed partial class Host
{
    /// <summary>What a guest reads of the live server beside the page, or null. Never fails.</summary>
    private static async Task<object?> LookAt(string name)
    {
        try
        {
            HttpAnswer answer = await NetPage.Fetch(NetPage.Beside(name), new HttpOptions { Cache = "no-store" });
            return answer.Ok ? await answer.Json() : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static async Task<Scene> ReadScene()
    {
        HttpAnswer response = await NetPage.Fetch(NetPage.Beside("scene.json"), new HttpOptions { Cache = "no-cache" });
        if (!response.Ok)
        {
            throw new Exception("The world did not load (" + Js.Text(response.Status) + ").");
        }

        Scene scene = Js.As<Scene>(await response.Json());
        // The scene names its pictures from this directory. The engine is given
        // full addresses, the same ones it works out for the tileset's picture
        // (build.py, third rule), so the atlas is asked for once
        Rows<WallSet> sets = scene.BuildWallSets ?? new Rows<WallSet>();
        for (int i = 0; i < sets.Count; i++)
        {
            string? address = sets[i].ImageUrl;
            if (address != null && address != "")
            {
                sets[i].ImageUrl = EnginePage.AddressOf(address);
            }
        }

        string? catalog = scene.BuildCatalogImageUrl;
        if (catalog != null && catalog != "")
        {
            scene.BuildCatalogImageUrl = EnginePage.AddressOf(catalog);
        }

        return scene;
    }

    /// <summary>Whose artwork it is, when there is artwork.</summary>
    private void NameArtists()
    {
        Rows<Credit> credits = _scene.ArtCredits ?? new Rows<Credit>();
        for (int i = 0; i < credits.Count; i++)
        {
            Credit credit = credits[i];
            if (!Js.Truthy(credit.Author))
            {
                continue;
            }

            Dom.HTMLAnchorElement link = PanelDom.Make<Dom.HTMLAnchorElement>("a");
            link.textContent = "Art by " + credit.Author;
            link.title = credit.Name;
            if (HostPage.IsSafe(credit.Url))
            {
                link.href = credit.Url;
                link.target = "_blank";
                link.rel = "noopener noreferrer";
            }

            Dom.HTMLElement art = Find<Dom.HTMLElement>("village-art");
            HostPage.Append(art, link);
            art.hidden = false;
        }
    }

    private Building? BuildingOf(string? id)
    {
        Rows<Building>? buildings = _maps.Get(_view.MapId)?.Buildings;
        return id == null || buildings == null ? null : buildings.Find(item => item.Id == id);
    }

    private Plot? PlotOf(string? id)
    {
        Rows<Plot>? plots = _maps.Get(_view.MapId)?.Plots;
        return id == null || plots == null ? null : plots.Find(item => item.Id == id);
    }

    private bool IsOutdoors() => _maps.Get(_view.MapId)?.MapKind == "Outdoor";

    // --- the club and the cinema ---

    /// <summary>What nobody is there to answer.</summary>
    private static Task<LiveAnswer> Unreachable() => Task.FromResult(new LiveAnswer { Error = "unreachable" });

    private PanelPage MusicPage()
    {
        return new PanelPage(
            where: () => _view.MapId,
            me: () => _member?.UserId,
            may: () => _view.Live == "live",
            ask: change => Js.As<Task<MusicAnswer>>(_live != null ? _live.Music(change) : Unreachable()),
            lasts: (k, seconds) => _live?.Lasts(HostPage.Raw(k), seconds),
            look: () => LookAt("live?music"),
            called: id => Js.As<Task<string?>?>(_live?.Called(id)),
            back: GiveKeysBack,
            change: () => { _view.Music = _music?.State; });
    }

    private Film MakeFilm()
    {
        PanelPage page = new PanelPage(
            where: () => _view.MapId,
            me: () => _member?.UserId,
            may: () => _view.Live == "live",
            ask: change => Js.As<Task<MusicAnswer>>(_live != null ? _live.Film(change) : Unreachable()),
            lasts: (k, seconds) => _live?.FilmLasts(HostPage.Raw(k), seconds),
            look: () => LookAt("live?film"),
            called: id => Js.As<Task<string?>?>(_live?.Called(id)),
            back: GiveKeysBack,
            change: () => { _view.Film = _film?.State; });
        return new Film(page, Hall, () => _view.Manager,
            zoom: () => _engine == null ? 1 : _engine.TargetZoom(),
            zoomTo: to => _engine?.ZoomTo(to),
            scale: () => (_maps.Get(Hall)?.TileSize ?? 0) * Tiles.GetVillageRenderScale(PanelDom.Room(_canvas).Width, "Interior"));
    }
}
