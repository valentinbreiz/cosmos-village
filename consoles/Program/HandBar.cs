using System;

namespace Village;

/// <summary>
/// Over the village, at the foot of the screen: what one reaches without opening anything. The pockets, between the two buttons
/// that go from one to the next, and what the button of the panels opens. Over them the hearts and the food, and between these
/// what the hand does here with its button, what another does with what is beside one, and what one feels. A guest has the second
/// of these alone. It is drawn on a sheet of its own, again when something in it changed alone: it is many pictures for a 3DS.
/// </summary>
internal sealed class HandBar : IHandView, IBodyView
{
    private const string Parting = "   ", Before = "L", After = "R", Triangle = "Triangle", Around = "#fbf6ea";
    /// <summary>In units of the letters: a place, what is between two, what is around all of them and under them.</summary>
    private const double Tile = 28, Gap = 2, Edge = 4, Foot = 2;
    /// <summary>The name of a button: how high, and how wide with the letter of it. What is between it and a place, and what parts the pockets from the panels.</summary>
    private const double Cap = 13, CapWide = 11, Beside = 4, Apart = 8;
    /// <summary>A picture of the pack in its own units, two for one of its pixels: as on the page, half as large as the letters here.</summary>
    private const double Small = 0.5, Picture = 32;
    private const double First = Edge + CapWide + Beside, Last = First + (Pockets.Many * (Tile + Gap)) - Gap + Beside, Panels = Last + CapWide + Apart;
    private const double Wide = Panels + Tile + Edge, High = Edge + Tile + Edge;
    /// <summary>What the hearts and the food take over the bar, what is between them for words, and how far over them a finger is still on them.</summary>
    private const double RowHigh = BodyArt.High + 2, Between = Wide - (2 * (Edge + BodyArt.Across)) - (2 * Gap), Reach = 8;

    private readonly Caption _caption = new Caption();
    private readonly Surface _sheet = new Surface(1, 1);
    private readonly Photo _bagPicture = new Photo(), _buildPicture = new Photo();
    private readonly string _panelsKey;
    private BagKeeper? _bag;
    private BodyKeeper? _body;
    private bool _isOld = true;
    /// <summary>What is on the sheet, in words.</summary>
    private string _shown = "";

    /// <summary>Whose pictures and panels these are. To be set before it is drawn.</summary>
    public Game? Game;

    /// <summary>`use`: the button that picks up and uses. `panels`: the one that opens them.</summary>
    public HandBar(string use, string panels)
    {
        TakeKey = UseKey = use;
        _panelsKey = panels;
        Know(_bagPicture, "bag");
        Know(_buildPicture, "chair");
    }

    private void Know(Photo picture, string name)
    {
        picture.WhenLoaded(() =>
        {
            _shown = "";
            _isOld = true;
        });
        picture.Load(EnginePage.AddressOf("gui/" + name + ".png"));
    }

    public string TakeKey { get; }
    public string UseKey { get; }

    public void Serve(BagKeeper bag) => _bag = bag;
    public void Serve(BodyKeeper body) => _body = body;

    /// <summary>Something of it may have changed: it is looked at before the next picture.</summary>
    public void Draw() => _isOld = true;

    private bool IsThere => _bag != null && _bag.IsOffered;
    private double Over => _body?.Shown == null ? 0 : RowHigh;

    /// <summary>What it takes of the foot of the screen, in units of the letters.</summary>
    public double Room => IsThere ? Over + High + Foot : 0;

    private static double Left => Math.Floor(((Stage.Box.Width / Caption.Scale) - Wide) / 2);
    private static double Top => Math.Floor(Stage.Box.Height / Caption.Scale) - High - Foot;
    private static double PlaceOf(int pocket) => First + (pocket * (Tile + Gap));

    /// <summary>A finger there, in units of the canvas. Whether it is on the bar, and not for the village.</summary>
    public bool Touch(double x, double y)
    {
        x = (x / Caption.Scale) - Left;
        y = (y / Caption.Scale) - Top;
        if (!IsThere || x < 0 || x >= Wide || y < (Over == 0 ? 0 : -Over - Reach))
        {
            return false;
        }

        if (y < 0)
        {
            // Between the two it is the village, or the words over it
            bool isOn = Math.Min(x, Wide - x) < Edge + BodyArt.Across + Gap;
            if (isOn)
            {
                _body!.Open();
            }

            return isOn;
        }

        if (x >= Panels - Beside)
        {
            Game!.Tabs.Open();
            return true;
        }

        for (int i = 0; i < Pockets.Many; i++)
        {
            if (x >= PlaceOf(i) && x < PlaceOf(i) + Tile + Gap)
            {
                _bag!.TakeFrom(i);
            }
        }

        return true;
    }

    public void Draw(Canvas pen)
    {
        string around = Game!.Around?.Label ?? "";
        if (!IsThere)
        {
            _caption.Draw(pen, around, false);
            return;
        }

        double scale = Caption.Scale, high = Over + High;
        if (_isOld)
        {
            _isOld = false;
            string shown = Words();
            if (shown != _shown)
            {
                _shown = shown;
                _sheet.Width = Wide * scale;
                _sheet.Height = high * scale;
                _sheet.Pen().Scale(scale, scale);
                Paint(_sheet.Pen());
            }
        }

        pen.DrawImage(_sheet, 0, 0, Wide * scale, high * scale, Left * scale, (Top - Over) * scale, Wide * scale, high * scale);
        BagKeeper bag = _bag!;
        string words = bag.DeedLabel ?? "";
        words += (words != "" && around != "" ? Parting : "") + around;
        words += (words != "" && bag.Feelings != "" ? Parting : "") + bag.Feelings;
        _caption.Draw(pen, words, false, High + Foot, Over == 0 ? double.PositiveInfinity : Between, Over);
    }

    /// <summary>All that is seen on the sheet.</summary>
    private string Words()
    {
        string words = Game!.Tabs.Opens + "|" + _bag!.Held;
        if (_body?.Shown is { } now)
        {
            words += "|" + Js.Text(Body.RowOf(now.Hearts, Body.Rules.Hearts)) + " " + Js.Text(Body.RowOf(now.Food, Body.Rules.Full));
        }

        for (int i = 0; i < Pockets.Many; i++)
        {
            string? key = _bag.Pockets.At(i);
            words += "|" + key + (key == null ? "" : " " + Js.Text(_bag.CountOf(key)));
        }

        return words;
    }

    private void Paint(Canvas pen)
    {
        pen.Font = Skin.Font;
        pen.TextAlign = "left";
        pen.TextBaseline = "alphabetic";
        pen.ImageSmoothingEnabled = false;
        if (_body?.Shown is { } now)
        {
            BodyArt.DrawHearts(pen, now.Hearts, Edge, 0);
            BodyArt.DrawFood(pen, now.Food, Wide - Edge - BodyArt.Across, 0);
            pen.Translate(0, RowHigh);
        }

        double middle = Edge + ((Tile - Cap) / 2);
        Key(pen, Before, Edge, middle);
        for (int i = 0; i < Pockets.Many; i++)
        {
            Pocket(pen, PlaceOf(i), _bag!.Pockets.At(i));
        }

        Key(pen, After, Last, middle);
        PanelsTile(pen);
    }

    /// <summary>A frame of the pack, as large as on the page.</summary>
    private void Frame(Canvas pen, string name, double x)
    {
        pen.Save();
        pen.Scale(Small, Small);
        Game!.Skin.Frame(pen, name, x / Small, Edge / Small, Tile / Small, Tile / Small);
        pen.Restore();
    }

    /// <summary>A place with what it has, how many, and whether that is in the hand.</summary>
    private void Pocket(Canvas pen, double x, string? key)
    {
        bool isHeld = key != null && key == _bag!.Held;
        if (isHeld)
        {
            pen.FillStyle = Around;
            pen.FillRect(x - 1, Edge - 1, Tile + 2, Tile + 2);
        }

        Frame(pen, isHeld ? "card" : "slot", x);
        if (key == null)
        {
            return;
        }

        if (isHeld)
        {
            pen.FillStyle = Skin.Chosen;
            pen.FillRect(x + 2, Edge + 2, Tile - 4, Tile - 4);
        }

        double inside = (Tile - (Picture * Small)) / 2;
        pen.Save();
        pen.Scale(Small, Small);
        Items.DrawThing(pen, key, (x + inside) / Small, (Edge + Tile - inside) / Small, Picture);
        pen.Restore();
        double many = _bag!.CountOf(key);
        if (many > 1)
        {
            string words = Js.Text(many);
            double wide = Math.Ceiling(pen.MeasureText(words).Width) + 2;
            Plate(pen, words, x + Tile + 1 - wide, Edge + Tile + 2 - Cap, wide);
        }
    }

    /// <summary>What the button of the panels opens: the bag, build mode, how one is, or the chat, of which there is no picture.</summary>
    private void PanelsTile(Canvas pen)
    {
        Frame(pen, "button", Panels);
        string? opens = Game!.Tabs.Opens;
        if (opens == "chat")
        {
            Bubble(pen, Panels + 6, Edge + 6);
        }
        else if (opens == "you")
        {
            pen.Save();
            pen.Translate(Panels + 5, Edge + 5);
            pen.Scale(2, 2);
            BodyArt.DrawHeart(pen, 0, 0);
            pen.Restore();
        }
        else
        {
            Photo picture = opens == "build" ? _buildPicture : _bagPicture;
            double wide = picture.Width * Small, high = picture.Height * Small;
            pen.DrawTo(picture, Panels + Math.Floor((Tile - wide) / 2), Edge - 2 + Math.Floor((Tile - high) / 2), wide, high);
        }

        Key(pen, _panelsKey, Panels - 4, Edge - 4);
    }

    /// <summary>What somebody says, with nothing in it yet: 16 across.</summary>
    private static void Bubble(Canvas pen, double x, double y)
    {
        pen.FillStyle = Skin.Ink;
        pen.FillRect(x + 1, y, 14, 12);
        pen.FillRect(x, y + 1, 16, 10);
        pen.FillRect(x + 3, y + 12, 4, 2);
        pen.FillStyle = Skin.Light;
        pen.FillRect(x + 1, y + 1, 14, 10);
        pen.FillRect(x + 4, y + 11, 2, 2);
        pen.FillStyle = Skin.Ink;
        for (int i = 0; i < 3; i++)
        {
            pen.FillRect(x + 4 + (i * 3), y + 5, 2, 2);
        }
    }

    /// <summary>The name of a button.</summary>
    private static void Key(Canvas pen, string name, double x, double y)
    {
        if (name != Triangle)
        {
            Plate(pen, name, x, y, CapWide);
            return;
        }

        // Its sign, which the letters have not
        Plate(pen, "", x, y, CapWide);
        pen.StrokeStyle = Skin.Light;
        pen.LineWidth = 1;
        pen.BeginPath();
        pen.MoveTo(x + (CapWide / 2), y + 3);
        pen.LineTo(x + CapWide - 2, y + Cap - 3.5);
        pen.LineTo(x + 2, y + Cap - 3.5);
        pen.ClosePath();
        pen.Stroke();
    }

    /// <summary>A few letters on something dark.</summary>
    private static void Plate(Canvas pen, string words, double x, double y, double wide)
    {
        pen.FillStyle = Skin.Ink;
        pen.FillRect(x, y, wide, Cap);
        Skin.Write(pen, words, x + Math.Round((wide - pen.MeasureText(words).Width) / 2), y - 2, Skin.Light);
    }
}
