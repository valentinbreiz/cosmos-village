using System;
using System.Threading.Tasks;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>Build mode, on the page: the panel with the tools, what there is to choose from, and the search.</summary>
public sealed class BuildPanel : IBuildView
{
    /// <summary>The largest a piece is shown in the panel, in pixels.</summary>
    private const double Preview = 56;
    /// <summary>A house is shown at half its size, whatever that is: they compare.</summary>
    private const double HouseScale = 0.5;

    /// <summary>How the list is named, by the tool.</summary>
    private static readonly Phrases s_lists = new Phrases(Rows.Of(Builder.Look, "Furniture", Builder.Ground, "Grounds", Builder.Fence, "Walls"), Builder.Look);

    /// <summary>The canvas of the village, which gets the keys back.</summary>
    private readonly Dom.HTMLCanvasElement _canvas;
    private readonly Scene _scene;
    private readonly Dom.HTMLElement _open = Elements.ById<Dom.HTMLElement>("village-build-open"), _panel = Elements.ById<Dom.HTMLElement>("village-build"),
        _close = Elements.ById<Dom.HTMLElement>("village-build-close"), _note = Elements.ById<Dom.HTMLElement>("village-build-note"),
        _items = Elements.ById<Dom.HTMLElement>("village-build-items"), _sure = Elements.ById<Dom.HTMLElement>("village-build-sure"),
        _find = Elements.ById<Dom.HTMLElement>("village-build-find");
    private readonly Dom.HTMLSelectElement _kind = Elements.ById<Dom.HTMLSelectElement>("village-build-kind");
    private readonly Dom.HTMLInputElement _search = Elements.ById<Dom.HTMLInputElement>("village-build-search");
    private readonly Rows<Dom.HTMLElement> _tools = Elements.All<Dom.HTMLElement>("#village-build [data-tool]");
    /// <summary>An address -> the picture pieces are cut from, or null, once it came.</summary>
    private readonly Table<string, Task<Photo?>> _atlases = new Table<string, Task<Photo?>>();
    private Builder _builder = null;

    public BuildPanel(Dom.HTMLCanvasElement canvas, Scene scene)
    {
        _canvas = canvas;
        _scene = scene;
    }

    public void Serve(Builder builder)
    {
        _builder = builder;
        Events.Listen(_sure, "click", _ => builder.Confirm());
        Events.Listen(_kind, "change", _ => ForgetSearch());
        Events.Listen(_search, "input", _ => List());
        Events.Listen(_open, "click", _ => builder.Open());
        Events.Listen(_close, "click", _ => builder.Close());
        for (int i = 0; i < _tools.Count; i++)
        {
            string tool = ToolOf(_tools[i]);
            Events.Listen(_tools[i], "click", _ => builder.Take(tool));
        }

        Events.ListenAll("keydown", e => Pressed(Js.As<Dom.KeyboardEvent>(e)));
    }

    private static string ToolOf(Dom.HTMLElement button) => Elements.Data(button, "tool");

    private void ForgetSearch()
    {
        _search.value = "";
        List();
    }

    /// <summary>Escape lets go of what one holds, then leaves. In the line of the room's box it is that box's own.</summary>
    private void Pressed(Dom.KeyboardEvent e)
    {
        object? target = e.target;
        if (!_builder.IsOpen || e.key != "Escape" || (Elements.IsIn(target, "form, dialog, input") && target != _search))
        {
            return;
        }

        if (target == _search && Js.Truthy(_search.value))
        {
            ForgetSearch();
            return;
        }

        _builder.Back();
        Elements.Focus(_canvas);
    }

    // --- open and closed ---

    public void DrawOffer()
    {
        _open.hidden = !_builder.IsOffered;
        Elements.Mark(_open, "aria-expanded", _builder.IsOpen);
    }

    public void Open(string kind)
    {
        DrawKinds(kind);
        _search.value = "";
        _panel.hidden = false;
        Elements.Toggle(_panel.parentElement, "data-building", true);
        List();
        DrawOffer();
    }

    public void Close()
    {
        _panel.hidden = true;
        _panel.parentElement.removeAttribute("data-building");
        DrawOffer();
        Elements.Empty(_items);
    }

    public void Say(string words, bool wrong)
    {
        _note.textContent = words;
        Elements.Toggle(_note, "data-wrong", wrong);
    }

    public void Ask(bool waits) => _sure.hidden = !waits;

    // --- the tools ---

    public void OfferPaint(bool may)
    {
        for (int i = 0; i < _tools.Count; i++)
        {
            if (_builder.IsPaint(ToolOf(_tools[i])))
            {
                _tools[i].hidden = !may;
            }
        }
    }

    public void DrawTools()
    {
        for (int i = 0; i < _tools.Count; i++)
        {
            Elements.Mark(_tools[i], "aria-pressed", ToolOf(_tools[i]) == _builder.Tool);
        }

        string? key = _builder.Item?.Key;
        Rows<Dom.HTMLElement> buttons = Elements.Children(_items);
        for (int i = 0; i < buttons.Count; i++)
        {
            Elements.Mark(buttons[i], "aria-pressed", key != null && Elements.Data(buttons[i], "key") == key);
        }
    }

    // --- what there is to choose from ---

    public void DrawKinds() => DrawKinds(_kind.value);

    /// <summary>The kinds to choose from, that one chosen where it is among them.</summary>
    private void DrawKinds(string kind)
    {
        Rows<string> kinds = _builder.Kinds();
        Elements.Fill(_kind, kinds.Map(name =>
        {
            Dom.HTMLOptionElement option = Elements.Make<Dom.HTMLOptionElement>("option");
            option.textContent = option.value = name;
            return option;
        }));
        _kind.value = kinds.Has(kind) ? kind : kinds.Has("Nature") ? "Nature" : Builder.Everything;
    }

    public void List()
    {
        Rows<BuildChoice> choices = _builder.Choices(_search.value, _kind.value);
        Elements.Fill(_items, choices.Map(ButtonOf));
        _find.hidden = _builder.IsPainting;
        _items.setAttribute("aria-label", s_lists.Of(_builder.Tool));
        if (choices.Count == 0)
        {
            _items.textContent = "Nothing by that name.";
        }

        _items.scrollTop = 0;
    }

    private Dom.HTMLElement ButtonOf(BuildChoice choice)
    {
        Dom.HTMLButtonElement button = Elements.Make<Dom.HTMLButtonElement>("button");
        Dom.HTMLElement cut = Elements.Make<Dom.HTMLElement>("canvas"), name = Elements.Make<Dom.HTMLElement>("span");
        button.type = "button";
        button.className = "village-build-item";
        button.title = name.textContent = choice.Name;
        Elements.SetData(button, "key", choice.Key);
        Elements.Mark(button, "aria-pressed", choice == _builder.Item);
        cut.setAttribute("aria-hidden", "true");
        Elements.AppendBoth(button, cut, name);
        NetPage.Loose(Draw(cut, choice));
        Events.Listen(button, "click", e =>
        {
            _builder.Choose(choice);
            // Clicked, the keys go back to the map; pressed with a key, they stay
            if (Js.Truthy(Js.As<Dom.UIEvent>(e).detail))
            {
                Elements.Focus(_canvas);
            }
        });
        return button;
    }

    // --- their pictures ---

    /// <summary>The picture at that address, "" for none: asked for once.</summary>
    private async Task<Photo?> Picture(string address)
    {
        if (address == "")
        {
            return null;
        }

        Task<Photo?>? known = _atlases.Get(address);
        if (known == null)
        {
            known = Media.Fetch(address);
            _atlases.Set(address, known);
        }

        return await known;
    }

    private async Task Draw(Dom.HTMLElement canvas, BuildChoice choice)
    {
        Surface cut = Js.As<Surface>(canvas);
        if (choice.Key == "")
        {
            cut.Width = cut.Height = 46;
            Elements.SetData(canvas, "none", "");
            return;
        }

        Photo? image = await Picture((choice.Wall != null ? choice.Wall.ImageUrl : _scene.BuildCatalogImageUrl) ?? "");
        if (image == null)
        {
            canvas.remove();
        }
        else if (choice.Wall != null)
        {
            DrawWall(cut, image, choice.Wall);
        }
        else
        {
            DrawPiece(canvas, cut, image, choice);
        }
    }

    private void DrawPiece(Dom.HTMLElement canvas, Surface cut, Photo image, BuildChoice choice)
    {
        double tile = _scene.BuildCatalogTileSize, width = choice.Width * tile, height = choice.Height * tile;
        if (choice.IsHouse)
        {
            Elements.SetData(canvas, "house", "");
        }

        // Whole times its size, or its pixels would not all be as large
        double scale = Math.Max(1, Math.Floor(Preview / Math.Max(width, height)));
        double fits = choice.IsHouse ? HouseScale : Math.Min(1, Preview / Math.Max(width, height));
        cut.Width = width;
        cut.Height = height;
        canvas.style.width = Js.Text(Js.Round(width * scale * fits)) + "px";
        canvas.style.height = Js.Text(Js.Round(height * scale * fits)) + "px";
        cut.Pen().DrawImage(image, choice.X * tile, choice.Y * tile, width, height, 0, 0, width, height);
    }

    /// <summary>Three tiles of a wall, from one end to the other.</summary>
    private static void DrawWall(Surface cut, Picture image, WallSet set)
    {
        double height = Walls.RoomWallSize + Walls.RoomWallRise;
        Surface tile = Elements.Make<Surface>("canvas");
        cut.Width = 3 * Walls.RoomWallSize;
        cut.Height = height;
        Rows<int> masks = Rows.Of(Walls.East, Walls.East | Walls.West, Walls.West);
        for (int i = 0; i < masks.Count; i++)
        {
            // Each on a canvas of its own: the engine clears the one it draws on
            tile.Width = Walls.RoomWallSize;
            tile.Height = height;
            Walls.RenderRoomWall(tile.Pen(), image, set.OriginX, set.OriginY, masks[i], Js.Truthy(set.TopColor) ? set.TopColor : "#f5f5f3");
            cut.Pen().DrawAt(tile, i * Walls.RoomWallSize, 0);
        }
    }
}
