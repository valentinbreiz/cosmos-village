using System;

namespace Village;

/// <summary>The pictures of what one builds with, cut out of the atlas of the pieces, as they are shown to choose from.</summary>
public sealed class BuildArt
{
    /// <summary>A house is shown at half its size, whatever that is: they compare.</summary>
    private const double HouseScale = 0.5;
    /// <summary>The square that stands for the ground as it was built.</summary>
    private const double Nothing = 50;
    /// <summary>Under that, every other pixel left out would break what one sees: they are blended.</summary>
    private const double Blended = 0.75;
    /// <summary>Three tiles of a wall, from one end to the other.</summary>
    private const double WallWide = 3 * Walls.RoomWallSize, WallHigh = Walls.RoomWallSize + Walls.RoomWallRise;

    private readonly Scene _scene;
    /// <summary>An address -> the picture pieces are cut from, once it came.</summary>
    private readonly Table<string, Photo> _atlases = new Table<string, Photo>();
    /// <summary>The walls that were drawn, by their key.</summary>
    private readonly Table<string, Surface> _walls = new Table<string, Surface>();
    private readonly Action _changed;

    /// <summary>`ask`: (address, then) gives a picture of the village once it is there. `changed`: one came.</summary>
    public BuildArt(Scene scene, Action<string, Action<Photo>> ask, Action changed)
    {
        _scene = scene;
        _changed = changed;
        Group<string> asked = new Group<string>();
        Rows<string?> addresses = (scene.BuildWallSets ?? new Rows<WallSet>()).Map(set => set.ImageUrl);
        addresses.Add(scene.BuildCatalogImageUrl);
        for (int i = 0; i < addresses.Count; i++)
        {
            string address = addresses[i] ?? "";
            if (address != "" && !asked.Has(address))
            {
                asked.Add(address);
                ask(address, image => Take(address, image));
            }
        }
    }

    private void Take(string address, Photo image)
    {
        _atlases.Set(address, image);
        _changed();
    }

    /// <summary>Nothing is chosen for now: what was drawn for it goes.</summary>
    public void Forget()
    {
        Rows<Surface> walls = _walls.Values();
        for (int i = 0; i < walls.Count; i++)
        {
            walls[i].Width = 0;
        }

        _walls.Clear();
    }

    /// <summary>How many times its size a picture is shown in a square of that size.</summary>
    private double ScaleOf(BuildChoice choice, double box)
    {
        if (choice.Key == "")
        {
            return Math.Min(1, box / Nothing);
        }

        if (choice.Wall != null)
        {
            return Math.Min(1, box / WallWide);
        }

        double most = Math.Max(choice.Width, choice.Height) * _scene.BuildCatalogTileSize;
        // Whole times its size, or its pixels would not all be as large
        return choice.IsHouse ? Math.Min(HouseScale, box / most) : most > box ? box / most : Math.Floor(box / most);
    }

    public Spot SizeOf(BuildChoice choice, double box)
    {
        double scale = ScaleOf(choice, box), tile = _scene.BuildCatalogTileSize;
        return choice.Key == "" ? Spot.Of(Math.Round(Nothing * scale), Math.Round(Nothing * scale))
            : choice.Wall != null ? Spot.Of(Math.Round(WallWide * scale), Math.Round(WallHigh * scale))
            : Spot.Of(Js.Round(choice.Width * tile * scale), Js.Round(choice.Height * tile * scale));
    }

    /// <summary>Draws it from there, as large as SizeOf said. Nothing while its picture is not there.</summary>
    public void Draw(Canvas pen, BuildChoice choice, double x, double y, double box)
    {
        Spot size = SizeOf(choice, box);
        if (choice.Key == "")
        {
            // No ground of its own: the one that was there
            pen.StrokeStyle = Skin.Dim;
            pen.LineWidth = 2;
            pen.SetLineDash(Rows.Of(4.0, 4.0));
            pen.StrokeRect(x + 1, y + 1, size.X - 2, size.Y - 2);
            pen.SetLineDash(new Rows<double>());
            return;
        }

        Photo? image = _atlases.Get((choice.Wall != null ? choice.Wall.ImageUrl : _scene.BuildCatalogImageUrl) ?? "") ?? null;
        if (image == null)
        {
            return;
        }

        pen.ImageSmoothingEnabled = ScaleOf(choice, box) < Blended;
        if (choice.Wall != null)
        {
            pen.DrawImage(WallOf(choice.Wall, image), 0, 0, WallWide, WallHigh, x, y, size.X, size.Y);
        }
        else
        {
            double tile = _scene.BuildCatalogTileSize;
            pen.DrawImage(image, choice.X * tile, choice.Y * tile, choice.Width * tile, choice.Height * tile, x, y, size.X, size.Y);
        }

        pen.ImageSmoothingEnabled = false;
    }

    private Surface WallOf(WallSet set, Photo image)
    {
        Surface? known = _walls.Get(set.Key) ?? null;
        if (known != null)
        {
            return known;
        }

        Surface wall = Surface.Offscreen(WallWide, WallHigh), tile = Surface.Offscreen(Walls.RoomWallSize, WallHigh);
        Rows<int> masks = Rows.Of(Walls.East, Walls.East | Walls.West, Walls.West);
        for (int i = 0; i < masks.Count; i++)
        {
            // Each on a canvas of its own: the engine clears the one it draws on
            tile.Width = Walls.RoomWallSize;
            Walls.RenderRoomWall(tile.Pen(), image, set.OriginX, set.OriginY, masks[i], Js.Truthy(set.TopColor) ? set.TopColor : "#f5f5f3");
            wall.Pen().DrawAt(tile, i * Walls.RoomWallSize, 0);
        }

        tile.Width = 0;
        _walls.Set(set.Key, wall);
        return wall;
    }
}
