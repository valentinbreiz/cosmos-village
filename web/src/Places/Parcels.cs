using System;
using Transpose;

namespace Village;

/// <summary>
/// The parcels as the engine draws them (parcels.js): the sign before each, a
/// board in the artwork's own pixels with a name on it, and a shade over those
/// one may not furnish. Whose they are is kept by ParcelKeeper.
/// </summary>
public static class Parcels
{
    /// <summary>What a sign says of a parcel nobody has, and of one whose member has no name here: a guest is told that it is taken, not by whom.</summary>
    private const string Free = "Free";
    internal const string Taken = "Taken";
    /// <summary>Pixels of the artwork to a tile, and the sign in those: the board, its feet, how far from the parcel it stands, what is left beside the name.</summary>
    private const double Grid = 16, Board = 8, Feet = 2, Off = 1, Side = 3;
    /// <summary>From which column of its parcel, right of the way that leads to a door.</summary>
    private const double Column = 5.25;
    private const string Edge = "#5b3a22", Plank = "#b98352", Light = "#d3a06b", Ink = "#2e1a0c";
    private const string Shade = "rgba(24, 27, 32, 0.34)";

    /// <summary>The sign of each parcel as last drawn, in tiles, by the id of the parcel.</summary>
    private static readonly Table<string, Box> s_drawn = new Table<string, Box>();

    private static class Own
    {
        [Template("{text}.trimEnd()")] public static extern string TrimEnd(string text);
    }

    internal static bool Overlap(Box a, Box b)
    {
        return a.X < b.X + b.Width && a.X + a.Width > b.X && a.Y < b.Y + b.Height && a.Y + a.Height > b.Y;
    }

    /// <summary>The parcels whose sign is drawn, in that order.</summary>
    internal static Rows<string> Signed() => s_drawn.Keys();

    internal static Box? SignOf(string id) => s_drawn.Get(id);

    /// <summary>
    /// Once the ground is drawn and before what stands on it: the signs, and
    /// while one furnishes a shade over the parcels that are not one's own. `px`
    /// is a tile, in pixels of the page.
    /// </summary>
    public static void DrawParcels(Canvas ctx, Map map, double px, double cameraX, double cameraY, double width, double height, bool furnishing)
    {
        s_drawn.Clear();
        Rows<Plot>? plots = map.Plots;
        for (int i = 0; plots != null && i < plots.Count; i++)
        {
            Plot plot = plots[i];
            if (!plot.Claimable)
            {
                continue;
            }

            double left = (plot.X * px) - cameraX, top = (plot.Y * px) - cameraY;
            double right = left + (plot.Width * px), bottom = top + (plot.Height * px);
            if (right < 0 || left > width || bottom + px < 0 || top > height)
            {
                continue;
            }

            if (furnishing && (plot.Kept == true || plot.ForSale))
            {
                ctx.FillStyle = Shade;
                ctx.FillRect(left, top, right - left, bottom - top);
            }

            string? words = plot.ForSale ? Free : plot.OwnerName;
            if (words != null && words != "")
            {
                s_drawn.Set(plot.Id, Sign(ctx, words, plot, px, cameraX, cameraY));
            }
        }
    }

    private static Box Sign(Canvas ctx, string words, Plot plot, double px, double cameraX, double cameraY)
    {
        double dot = px / Grid;
        // As the engine writes the name of a member
        double size = Math.Max(9, Js.Round(px * 0.26));
        ctx.Save();
        ctx.Font = "600 " + Js.Text(size) + "px system-ui, sans-serif";
        // Never out of its parcel: a name too long for that is cut
        Rows<string> letters = Js.Letters(words);
        double wide = Wide(ctx, words, dot);
        while (wide > plot.Width * Grid && letters.Count > 1)
        {
            letters.Pop();
            words = Own.TrimEnd(letters.Join("")) + "…";
            wide = Wide(ctx, words, dot);
        }

        double from = Math.Max(0, Math.Min(Column * Grid, (plot.Width * Grid) - wide));
        double x = (plot.X * Grid) + Js.Round(from), y = ((plot.Y + plot.Height) * Grid) + Off;
        Fill(ctx, Edge, dot, cameraX, cameraY, x + 2, y + Board, 2, Feet);
        Fill(ctx, Edge, dot, cameraX, cameraY, x + (wide - 4), y + Board, 2, Feet);
        // Its corners are left out
        Fill(ctx, Edge, dot, cameraX, cameraY, x + 1, y, wide - 2, Board);
        Fill(ctx, Edge, dot, cameraX, cameraY, x, y + 1, wide, Board - 2);
        Fill(ctx, Plank, dot, cameraX, cameraY, x + 1, y + 1, wide - 2, Board - 2);
        Fill(ctx, Light, dot, cameraX, cameraY, x + 1, y + 1, wide - 2, 1);
        ctx.FillStyle = Ink;
        ctx.TextAlign = "center";
        ctx.TextBaseline = "middle";
        ctx.FillText(words, ((x + (wide / 2)) * dot) - cameraX, ((y + (Board / 2) + 0.4) * dot) - cameraY);
        ctx.Restore();
        return Box.Of(x / Grid, y / Grid, wide / Grid, (Board + Feet) / Grid);
    }

    /// <summary>How wide the board of those words is: a whole number of the artwork's pixels.</summary>
    private static double Wide(Canvas ctx, string words, double dot) => Math.Ceiling(ctx.MeasureText(words).Width / dot) + (2 * Side);

    /// <summary>Each edge on a whole pixel of the screen: a pixel of the board is then as sharp as those of the artwork, whatever the zoom.</summary>
    private static void Fill(Canvas ctx, string color, double dot, double cameraX, double cameraY, double x, double y, double width, double height)
    {
        double left = Js.Round((x * dot) - cameraX), top = Js.Round((y * dot) - cameraY);
        ctx.FillStyle = color;
        ctx.FillRect(left, top, Js.Round(((x + width) * dot) - cameraX) - left, Js.Round(((y + height) * dot) - cameraY) - top);
    }
}

/// <summary>Whose the parcels are (makeParcels of parcels.js): the live server says it, and here it goes on the plots the engine draws.</summary>
public sealed class ParcelKeeper
{
    /// <summary>One a member may claim, and the map it is on.</summary>
    private sealed class Parcel
    {
        public readonly string Map;
        public readonly Plot Plot;
        public Parcel(string map, Plot plot) { Map = map; Plot = plot; }
    }

    private readonly Table<string, Parcel> _parcels = new Table<string, Parcel>();
    /// <summary>Whether somebody told whose they are.</summary>
    private bool _known;

    public ParcelKeeper(Scene scene)
    {
        for (int i = 0; i < scene.Maps.Count; i++)
        {
            Map map = scene.Maps[i];
            Rows<Plot>? plots = map.Plots;
            for (int n = 0; plots != null && n < plots.Count; n++)
            {
                Plot plot = plots[n];
                if (!plot.Claimable)
                {
                    continue;
                }

                _parcels.Set(plot.Id, new Parcel(map.Id, plot));
                // Nothing is said of them before somebody told whose they are
                plot.ForSale = false;
                plot.Kept = false;
            }
        }
    }

    /// <summary>Whose they are: { id: user id }, "" for somebody without saying who. `me`: the player's own id, or null.</summary>
    public void Tell(object? owners, string? me)
    {
        _known = Js.IsObject(owners);
        Rows<string> ids = _parcels.Keys();
        for (int i = 0; i < ids.Count; i++)
        {
            Parcel? parcel = _parcels.Get(ids[i]);
            if (parcel == null)
            {
                continue;
            }

            Plot plot = parcel.Plot;
            object? said = owners == null || !_known ? null : Js.Field<object>(owners, ids[i]);
            string? owner = Js.IsString(said) ? Js.As<string>(said) : null;
            bool named = owner != null && owner != "";
            bool mine = named && owner == me;
            plot.ForSale = _known && owner == null;
            plot.Kept = owner != null && !mine;
            plot.IsOwnedByLocalMember = mine;
            // The name stays while it is the same member's
            plot.OwnerName = owner == null ? null : named && owner == plot.OwnerMemberId ? plot.OwnerName : Parcels.Taken;
            plot.OwnerMemberId = named ? owner : null;
        }
    }

    /// <summary>The name of a member, for the sign of theirs.</summary>
    public void Name(string? userId, string? name)
    {
        if (name == null || name == "")
        {
            return;
        }

        Rows<Parcel> parcels = _parcels.Values();
        for (int i = 0; i < parcels.Count; i++)
        {
            if (parcels[i].Plot.OwnerMemberId == userId)
            {
                parcels[i].Plot.OwnerName = name;
            }
        }
    }

    /// <summary>Whether its member's name is known here.</summary>
    public bool Named(Plot plot) => plot.OwnerMemberId != null && plot.OwnerMemberId != "" && plot.OwnerName != Parcels.Taken;

    /// <summary>Those who have one, by their id.</summary>
    public Rows<string> Owners
    {
        get
        {
            Group<string> owners = new Group<string>();
            _parcels.Each((parcel, id) =>
            {
                string? owner = parcel.Plot.OwnerMemberId;
                if (owner != null && owner != "")
                {
                    owners.Add(owner);
                }
            });
            return owners.Items();
        }
    }

    /// <summary>The player's own, or null.</summary>
    public Plot? Mine
    {
        get
        {
            Parcel? parcel = _parcels.Values().Find(one => one.Plot.IsOwnedByLocalMember);
            return parcel == null ? null : parcel.Plot;
        }
    }

    /// <summary>"free", "mine", "theirs", or null for a plot nobody claims, or while nothing was told.</summary>
    public string? State(Plot? plot)
    {
        if (!_known || plot == null || !_parcels.Has(plot.Id))
        {
            return null;
        }

        return plot.ForSale ? "free" : plot.IsOwnedByLocalMember ? "mine" : "theirs";
    }

    /// <summary>Whether that piece stands on the parcel of another.</summary>
    public bool Kept(string map, Piece piece)
    {
        Rows<Parcel> parcels = _parcels.Values();
        for (int i = 0; i < parcels.Count; i++)
        {
            Parcel parcel = parcels[i];
            if (parcel.Map == map && parcel.Plot.Kept == true && Bases.BasesOf(piece).Any(box => Parcels.Overlap(box, parcel.Plot)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The parcel whose sign is at that place of a map, in tiles, or null.</summary>
    public string? SignAt(string map, double x, double y)
    {
        Rows<string> signed = Parcels.Signed();
        for (int i = 0; i < signed.Count; i++)
        {
            Parcel? parcel = _parcels.Get(signed[i]);
            Box? sign = Parcels.SignOf(signed[i]);
            if (parcel != null && sign != null && parcel.Map == map && Parcels.Overlap(Box.Of(x, y, 0, 0), sign))
            {
                return signed[i];
            }
        }

        return null;
    }
}
