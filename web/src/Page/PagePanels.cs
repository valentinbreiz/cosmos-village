using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>
/// Where the page shows the panels the game draws itself: each on a canvas in the
/// box the page has for it, of which the style sheet says where it is and how
/// large it may be. A mouse and a finger are told to it, and the keys once Tab
/// has led there.
/// </summary>
public sealed class PagePanels : IPanelStage
{
    private readonly Dom.HTMLCanvasElement _village;
    private readonly Table<string, PageSheet> _sheets = new Table<string, PageSheet>();

    /// <summary>`village`: the canvas of the village, which gets the keys back.</summary>
    public PagePanels(Dom.HTMLCanvasElement village) { _village = village; }

    public void Show(Panel panel)
    {
        PageSheet? sheet = _sheets.Get(panel.Name);
        if (sheet == null)
        {
            sheet = new PageSheet(panel, _village);
            _sheets.Set(panel.Name, sheet);
        }

        sheet.Show();
    }

    public void Hide(Panel panel) => _sheets.Get(panel.Name)?.Hide();
}

/// <summary>One of them.</summary>
internal sealed class PageSheet
{
    private readonly Panel _panel;
    private readonly Dom.HTMLCanvasElement _village;
    private readonly Dom.HTMLElement _box, _canvas, _heard;
    /// <summary>The room the style sheet gives it, in pixels of the page.</summary>
    private double _wide, _high;

    public PageSheet(Panel panel, Dom.HTMLCanvasElement village)
    {
        _panel = panel;
        _village = village;
        _box = Elements.ById<Dom.HTMLElement>("village-" + panel.Name);
        _canvas = Elements.Make<Dom.HTMLElement>("canvas");
        _canvas.id = "village-" + panel.Name + "-sheet";
        _canvas.tabIndex = 0;
        // A finger moves what is on it, not the page
        _canvas.style.touchAction = "none";
        // What a canvas shows is not read aloud: the part one is on is said there
        _heard = Elements.Make<Dom.HTMLElement>("p");
        _heard.className = "village-sr-only";
        _heard.setAttribute("role", "status");
        // The frame is of the panel's own drawing
        _box.style.border = _box.style.padding = "0";
        _box.style.background = "none";
        _box.style.overflow = "hidden";
        // What a test reads and presses
        Js.SetField(_canvas, "panel", panel);
        Elements.Empty(_box);
        Elements.AppendBoth(_box, _canvas, _heard);
        Listen();
    }

    private void Listen()
    {
        Events.Listen(_canvas, "pointermove", e =>
        {
            Dom.PointerEvent at = Js.As<Dom.PointerEvent>(e);
            _panel.Hover(at.offsetX, at.offsetY);
        });
        Events.Listen(_canvas, "pointerleave", e =>
        {
            // A finger that is lifted leaves too, and its click is still to come
            if (Js.As<Dom.PointerEvent>(e).pointerType != "touch")
            {
                _panel.Leave();
            }
        });
        Events.Listen(_canvas, "pointercancel", _ => _panel.Leave());
        Events.Listen(_canvas, "pointerdown", e =>
        {
            Dom.PointerEvent at = Js.As<Dom.PointerEvent>(e);
            if (at.button == 0)
            {
                _panel.Down(at.offsetX, at.offsetY);
            }
        });
        Events.Listen(_canvas, "pointerup", e =>
        {
            Dom.PointerEvent at = Js.As<Dom.PointerEvent>(e);
            _panel.Drop(at.offsetX, at.offsetY);
        });
        // Not as the finger goes up: a panel that closed by then would leave the
        // click to the village under it. The keys go back to the map
        Events.Listen(_canvas, "click", e =>
        {
            Dom.MouseEvent at = Js.As<Dom.MouseEvent>(e);
            _panel.Up(at.offsetX, at.offsetY);
            Elements.Focus(_village);
        });
        Events.Listen(_canvas, "wheel", e =>
        {
            e.preventDefault();
            _panel.Scroll(Js.As<Dom.WheelEvent>(e).deltaY);
        });
        Events.Listen(_canvas, "keydown", e => Pressed(Js.As<Dom.KeyboardEvent>(e)));
        Events.ListenAll("resize", _ =>
        {
            if (!_box.hidden)
            {
                Measure();
                Show();
            }
        });
    }

    /// <summary>A key while the panel has them: those that walk go about it instead.</summary>
    private void Pressed(Dom.KeyboardEvent e)
    {
        switch (e.key)
        {
            case "ArrowLeft":
                _panel.Move(-1, 0);
                break;
            case "ArrowRight":
                _panel.Move(1, 0);
                break;
            case "ArrowUp":
                _panel.Move(0, -1);
                break;
            case "ArrowDown":
                _panel.Move(0, 1);
                break;
            case "Enter":
            case " ":
                _panel.Yes();
                break;
            default:
                return;
        }

        e.preventDefault();
        e.stopPropagation();
        _heard.textContent = _panel.WordsOn;
    }

    /// <summary>As high as the style sheet lets it be.</summary>
    private void Measure()
    {
        _canvas.style.height = "9999px";
        _wide = _box.clientWidth;
        _high = _box.clientHeight;
    }

    public void Show()
    {
        if (_box.hidden)
        {
            _box.hidden = false;
            _heard.textContent = "";
            Measure();
        }

        Surface surface = Js.As<Surface>(_canvas);
        double ratio = Screen.PixelRatio();
        _panel.Fit(surface.Pen(), _wide, _high, true);
        surface.Width = Js.Round(_panel.Width * ratio);
        surface.Height = Js.Round(_panel.Height * ratio);
        _canvas.style.width = Js.Text(_panel.Width) + "px";
        _canvas.style.height = Js.Text(_panel.Height) + "px";
        surface.Pen().Scale(ratio, ratio);
        _panel.DrawOn(surface.Pen());
    }

    public void Hide() => _box.hidden = true;
}
