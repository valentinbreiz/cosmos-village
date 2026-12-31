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
    private static void NameArtists(Scene scene)
    {
        Rows<Credit> credits = scene.ArtCredits ?? new Rows<Credit>();
        for (int i = 0; i < credits.Count; i++)
        {
            Credit credit = credits[i];
            if (!Js.Truthy(credit.Author))
            {
                continue;
            }

            Dom.HTMLAnchorElement link = Elements.Make<Dom.HTMLAnchorElement>("a");
            link.textContent = "Art by " + credit.Author;
            link.title = credit.Name;
            if (NetPage.IsSafe(credit.Url))
            {
                link.href = credit.Url;
                link.target = "_blank";
                link.rel = "noopener noreferrer";
            }

            Dom.HTMLElement art = Find<Dom.HTMLElement>("village-art");
            Elements.Append(art, link);
            art.hidden = false;
        }
    }

    /// <summary>The picture of all things and animals, once it is there. Without it each is a disc.</summary>
    private async Task ShowAtlas(string? address)
    {
        Photo? image = Js.Truthy(address) ? await Media.Fetch(Js.Sure(address)) : null;
        if (image != null)
        {
            _game.ShowAtlas(image);
        }
    }

    // --- the club and the cinema ---

    /// <summary>What a panel of videos asks of the page. `film`: that of the cinema, and not the music of the club.</summary>
    private PanelPage PanelOf(bool film, Action change)
    {
        Company company = _game.Company;
        return new PanelPage(
            where: () => _game.MapId,
            me: () => company.Member?.UserId,
            may: () => company.IsLive,
            ask: what => (film ? company.Live?.Film(what) : company.Live?.Music(what)) ?? LiveAnswer.None(),
            lasts: (k, seconds) =>
            {
                if (film)
                {
                    company.Live?.FilmLasts(Js.Any(k), seconds);
                }
                else
                {
                    company.Live?.Lasts(Js.Any(k), seconds);
                }
            },
            look: () => LookAt(film ? "live?film" : "live?music"),
            called: id => Js.As<Task<string?>?>(company.Live?.Called(id)),
            back: GiveKeysBack,
            change: change);
    }

    private PanelPage MusicPage() => PanelOf(false, () => { _view.Music = _music?.State; });

    private Film MakeFilm()
    {
        return new Film(PanelOf(true, () => { _view.Film = _film?.State; }), Hall, () => _game.Company.IsManager,
            zoom: () => _game.Engine == null ? 1 : _game.Engine.TargetZoom(),
            zoomTo: to => _game.Engine?.ZoomTo(to),
            scale: () => (_game.Maps.Get(Hall)?.TileSize ?? 0) * Tiles.GetVillageRenderScale(Elements.Room(_canvas).Width, "Interior"));
    }
}
