using System;

namespace Village;

/// <summary>How large the maps are, and who is drawn on them: nothing here touches the page.</summary>
public sealed partial class Minimap
{
    /// <summary>The artwork's own pixels to a tile: the map is drawn so, then made smaller.</summary>
    private const double Tile = 16;
    /// <summary>A member, in pixels of the page: half of what they take across.</summary>
    public const double Radius = 7;
    /// <summary>Those in one building stand side by side on it, this far apart for members of that size, and so many at most: of more, the last one says how many the others are.</summary>
    private const double Apart = 6, OnABuilding = 3;
    /// <summary>A building is drawn that many tiles high, whatever its ground: the middle is halfway.</summary>
    private const double High = 13;

    /// <summary>
    /// How many pixels a tile takes, for the whole of that map to be seen in a
    /// window that wide. By halves, or some of its pixels would be larger than
    /// others.
    /// </summary>
    public static double ScaleFor(Map map, double wide)
    {
        // The most room it takes, in pixels of the page: in a window that has some
        // to spare, in another, and in one as narrow as a phone. The outdoors, 220
        // tiles by 82, fills each
        double across = wide >= 1600 ? 440 : wide >= 761 ? 330 : 220, down = wide >= 1600 ? 164 : wide >= 761 ? 123 : 82;
        return Math.Max(0.5, Math.Floor(2 * Math.Min(across / map.Width, down / map.Height)) / 2);
    }

    /// <summary>
    /// The same for the large one, in that much room, on a screen that dense.
    /// Each pixel of the artwork is a whole number of the screen's where that
    /// costs a tenth of the size at most. Elsewhere the map takes all there is.
    /// </summary>
    public static double LargeScaleFor(Map map, double across, double down, double dense)
    {
        double most = Math.Min(across / map.Width, down / map.Height) * dense, whole = Math.Floor(most / Tile) * Tile;
        return (whole >= 0.9 * most ? whole : Math.Max(0.5, Math.Floor(2 * most) / 2)) / dense;
    }

    private static double Inside(double at, double size, double edge) => Math.Min(Math.Max(at, edge), size - edge);

    /// <summary>Where a member is drawn, in pixels: in the middle of where they stand, and never cut by the edge.</summary>
    public static Spot SpotOf(double x, double y, Map map, double scale, double radius = Radius)
    {
        return Spot.Of(Inside((x + 0.5) * scale, map.Width * scale, radius), Inside((y + 0.5) * scale, map.Height * scale, radius));
    }

    /// <summary>
    /// Where those in the buildings of that map are drawn, in pixels, the first
    /// under the others: each of them, or the `Many` that are left.
    /// </summary>
    public static Rows<MinimapSpot> OnBuildings(Rows<MinimapPerson> indoors, Map map, double scale, double radius = Radius)
    {
        Rows<MinimapSpot> spots = new Rows<MinimapSpot>();
        double apart = Apart * radius / Radius;
        Rows<Building>? buildings = map.Buildings;
        for (int n = 0; buildings != null && n < buildings.Count; n++)
        {
            Building building = buildings[n];
            string? inside = building.InteriorMapId;
            if (!Js.Truthy(inside))
            {
                continue;
            }

            Rows<MinimapPerson> there = indoors.Where(person => person.Map == inside);
            double drawn = Math.Min(there.Count, OnABuilding), wide = (drawn - 1) * apart / 2;
            double middle = Inside((building.X + (building.Width / 2)) * scale, map.Width * scale, radius + wide);
            double y = Inside((building.Y + building.Height - (High / 2)) * scale, map.Height * scale, radius);
            for (int i = 0; i < drawn; i++)
            {
                double x = middle - wide + (i * apart);
                bool rest = there.Count > drawn && i == drawn - 1;
                spots.Add(new MinimapSpot(rest ? null : there[i], rest ? there.Count - i : 0, x, y));
            }
        }

        return spots;
    }

    /// <summary>The rest of those in a building, as one of them: how many they are.</summary>
    private static void DrawMany(Canvas ctx, MinimapSpot spot, double radius)
    {
        ctx.BeginPath();
        ctx.Arc(spot.X, spot.Y, radius, 0, Math.PI * 2);
        ctx.FillStyle = "#1c1a26";
        ctx.Fill();
        ctx.FillStyle = "#ffffff";
        ctx.Font = "12px \"Fusion Pixel\", sans-serif";
        ctx.TextAlign = "center";
        ctx.TextBaseline = "middle";
        ctx.FillText(Js.Text(Math.Min(spot.Many, 99)), Js.Round(spot.X), Js.Round(spot.Y));
    }

    /// <summary>Draws them there, the first under the others. `faceOf(address)`: their picture, or null while there is none.</summary>
    public static void DrawPeople(Canvas ctx, Rows<MinimapSpot> spots, Func<string?, Picture?> faceOf, double radius = Radius)
    {
        double edge = radius / Radius;
        for (int i = 0; i < spots.Count; i++)
        {
            MinimapSpot spot = spots[i];
            MinimapPerson? person = spot.Person;
            if (person == null)
            {
                DrawMany(ctx, spot, radius);
                continue;
            }

            double x = spot.X, y = spot.Y;
            Picture? face = faceOf(person.AvatarUrl);
            ctx.Save();
            ctx.BeginPath();
            ctx.Arc(x, y, radius, 0, Math.PI * 2);
            ctx.FillStyle = "#1c1a26";
            ctx.Fill();
            ctx.BeginPath();
            ctx.Arc(x, y, radius - edge, 0, Math.PI * 2);
            ctx.FillStyle = Js.Truthy(person.Me) ? "#ffffff" : "#4780d9";
            ctx.Fill();
            ctx.BeginPath();
            ctx.Arc(x, y, radius - (2.5 * edge), 0, Math.PI * 2);
            if (face != null)
            {
                // Not square: cut, as the engine does, not squashed
                double side = Math.Min(face.Width, face.Height);
                ctx.Clip();
                ctx.DrawImage(face, (face.Width - side) / 2, (face.Height - side) / 2, side, side, x - radius, y - radius, 2 * radius, 2 * radius);
            }
            else
            {
                ctx.FillStyle = "#4780d9";
                ctx.Fill();
            }

            ctx.Restore();
        }
    }
}
