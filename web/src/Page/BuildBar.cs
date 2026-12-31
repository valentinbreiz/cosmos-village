using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>Beside the map, on the page: the button that opens build mode, and the key that steps back from it.</summary>
public sealed class BuildBar : IBuildView
{
    /// <summary>What one writes in on the panel.</summary>
    private const string Field = "#village-build-search";

    /// <summary>The canvas of the village, which gets the keys back.</summary>
    private readonly Dom.HTMLCanvasElement _canvas;
    private readonly Dom.HTMLElement _open = Elements.ById<Dom.HTMLElement>("village-build-open");
    private Builder _builder = null;

    public BuildBar(Dom.HTMLCanvasElement canvas) { _canvas = canvas; }

    public void Serve(Builder builder)
    {
        _builder = builder;
        Events.Listen(_open, "click", _ => builder.Open());
        Events.ListenAll("keydown", e => Pressed(Js.As<Dom.KeyboardEvent>(e)));
    }

    /// <summary>Escape lets go of what one holds, then leaves. In the line of the room's box it is that box's own.</summary>
    private void Pressed(Dom.KeyboardEvent e)
    {
        bool searches = Elements.IsOne(e.target, Field);
        if (!_builder.IsOpen || e.key != "Escape" || (Elements.IsIn(e.target, "form, dialog, input") && !searches))
        {
            return;
        }

        if (searches && _builder.Typed != "")
        {
            _builder.Search("");
            return;
        }

        _builder.Back();
        Elements.Focus(_canvas);
    }

    public void Draw()
    {
        _open.hidden = !_builder.IsOffered;
        Elements.Mark(_open, "aria-expanded", _builder.IsOpen);
        // The style sheet makes room for the panel
        Elements.Toggle(_canvas.parentElement, "data-building", _builder.IsOpen);
    }
}
