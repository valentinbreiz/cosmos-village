using System;
using Transpose;

namespace Village;

/// <summary>
/// The light: a small picture that multiplies what is drawn, so that a lamp
/// shows the village in its colour instead of being painted over it.
/// </summary>
public static partial class Weather
{
    private static readonly Table<string, Rows<double>> s_lights = Lights();
    /// <summary>The glass of a window that is lit in another colour than a lamp's.</summary>
    private static readonly Table<string, Rows<double>> s_glass = Glass();

    private static Table<string, Rows<double>> Lights()
    {
        Table<string, Rows<double>> all = new Table<string, Rows<double>>();
        all.Set("amber", Rows.Of(255.0, 186.0, 92.0));
        all.Set("warm", Rows.Of(255.0, 206.0, 138.0));
        all.Set("fire", Rows.Of(255.0, 150.0, 66.0));
        all.Set("screen", Rows.Of(130.0, 200.0, 255.0));
        all.Set("pane", Rows.Of(255.0, 196.0, 112.0));
        // Those of the castle: an orb, what haunts it, a spell, and the moon on its walls
        all.Set("orb", Rows.Of(255.0, 62.0, 104.0));
        all.Set("ghost", Rows.Of(96.0, 236.0, 160.0));
        all.Set("spell", Rows.Of(178.0, 112.0, 255.0));
        all.Set("moon", Rows.Of(74.0, 80.0, 104.0));
        return all;
    }

    private static Table<string, Rows<double>> Glass()
    {
        Table<string, Rows<double>> all = new Table<string, Rows<double>>();
        all.Set("ghost", Rows.Of(126.0, 206.0, 160.0));
        return all;
    }

    // What whoever walks in the dark of a room carries: how far, and how bright
    private const string CarriedColour = "warm";
    private const double CarriedReach = 66, CarriedMuch = 0.62;

    // What one sees of the members at night, whatever the dark: the ground about them, their name, their token
    private const double OwnSide = 39, OwnX = 19, OwnY = 8;

    /// <summary>The light of a lamp, in whole pixels: rings brighter towards its middle, so many that none is seen, flat as the ground is.</summary>
    private const int RingCount = 16;

    private static Surface Pool(string colour, double reach)
    {
        string name = colour + Js.Text(reach);
        WorldSheet? kept = s_sheets.Get(name);
        if (kept != null)
        {
            return kept.Canvas;
        }

        WorldSheet made = Keep(name, (reach * 2) + 1, (reach * 2) + 1);
        Canvas ctx = made.Ctx;
        Rows<double> light = WorldPage.There(s_lights.Get(colour));
        ctx.GlobalCompositeOperation = "lighter";
        for (int ring = 0; ring < RingCount; ring++)
        {
            double across = Js.Round(reach * Power(1 - (ring / 16.0), 1.15)), down = Js.Round(across * 0.82);
            ctx.FillStyle = Rgb(light[0] * (1.0 / RingCount), light[1] * (1.0 / RingCount), light[2] * (1.0 / RingCount));
            FillOval(ctx, reach, reach, across, down);
        }

        return made.Canvas;
    }

    /// <summary>An oval of whole pixels around a middle, by rows.</summary>
    private static void FillOval(Canvas ctx, double x, double y, double across, double down)
    {
        for (double row = -down; row <= down; row++)
        {
            double half = Js.Round(across * Math.Sqrt(1 - Power(row / (down + 0.5), 2)));
            ctx.FillRect(x - half, y + row, (half * 2) + 1, 1);
        }
    }

    private static Surface Own()
    {
        WorldSheet? kept = s_sheets.Get("own");
        if (kept != null)
        {
            return kept.Canvas;
        }

        WorldSheet made = Keep("own", OwnSide, OwnSide);
        OwnRing(made.Ctx, 0.5, 19, 14, "rgb(97, 110, 178)");
        OwnRing(made.Ctx, 0.58, 14, 10, "rgb(118, 130, 194)");
        OwnRing(made.Ctx, 0.35, 6, 6, "rgb(240, 240, 255)");
        return made.Canvas;
    }

    private static void OwnRing(Canvas ctx, double lower, double across, double down, string light)
    {
        ctx.FillStyle = light;
        FillOval(ctx, OwnX, Js.Round(lower * Grid) + OwnY, across, down);
    }

    /// <summary>Something that gives light: a piece of furniture as it is, or what one needs to know of a building or a tree.</summary>
    [ObjectLiteral]
    private sealed partial class Lit : Box
    {
        [Name("definitionKey")] public string DefinitionKey = "";
    }

    /// <summary>A forest -> what gives light in it, by the lamps there were when it was first asked.</summary>
    private static readonly Notes<Forest, Rows<Lit>> s_rooted = new Notes<Forest, Rows<Lit>>();

    /// <summary>What gives light on a map, of the furniture, of the buildings and of the forest.</summary>
    private static Rows<Lit> LampsOf(Map map, View window, object lamps)
    {
        Rows<Lit> lit = new Rows<Lit>();
        double far = FarthestOf(lamps);
        Rows<Piece>? pieces = map.Decorations;
        if (pieces != null)
        {
            for (int i = 0; i < pieces.Count; i++)
            {
                // Those too far to light anything here are most of them, and looking for a lamp by its name takes longer
                Piece piece = pieces[i];
                if (IsNear(window, piece.X, piece.Y, piece.Width, piece.Height, far) && Js.Field<Lamp>(lamps, piece.DefinitionKey) != null)
                {
                    lit.Add(Lit.On(piece));
                }
            }
        }

        Rows<Building>? buildings = map.Buildings;
        if (buildings != null)
        {
            for (int i = 0; i < buildings.Count; i++)
            {
                Building one = buildings[i];
                if (Js.Field<Lamp>(lamps, one.SpriteKey) != null)
                {
                    lit.Add(Lit.Of(one.SpriteKey, one.X, one.Y, one.Width, one.Height));
                }
            }
        }

        if (map.Forest != null)
        {
            lit.AddAll(RootedOf(map.Forest, lamps));
        }

        return lit;
    }

    /// <summary>By the lamps of a tileset -> how far from its piece one of them may light, in pixels of the artwork.</summary>
    private static readonly Notes<object, Rows<double>> s_farthest = new Notes<object, Rows<double>>();

    private static double FarthestOf(object lamps)
    {
        Rows<double>? known = s_farthest.Get(lamps);
        if (known != null)
        {
            return known[0];
        }

        double far = 0;
        Rows<string> keys = Js.Keys(lamps);
        for (int i = 0; i < keys.Count; i++)
        {
            Lamp lamp = WorldPage.Field<Lamp>(lamps, keys[i]);
            for (int n = 0; n < lamp.At.Count; n++)
            {
                Rows<object> one = lamp.At[n];
                double aside = Math.Max(Math.Abs(Js.As<double>(one[0])), Math.Abs(Js.As<double>(one[1])));
                // A fire breathes by four pixels at most
                far = Math.Max(far, aside + Js.As<double>(one[2]) + 4 + (Math.Max(lamp.Size[0], lamp.Size[1]) * Grid));
            }
        }

        s_farthest.Set(lamps, Rows.Of(far));
        return far;
    }

    private static bool IsNear(View window, double x, double y, double width, double height, double far)
    {
        double left = (x * Grid) - window.Left, top = (y * Grid) - window.Top;
        return left + (width * Grid) + far >= 0 && top + (height * Grid) + far >= 0 && left - far <= window.Wide && top - far <= window.High;
    }

    private static Rows<Lit> RootedOf(Forest forest, object lamps)
    {
        Rows<Lit>? rooted = s_rooted.Get(forest);
        if (rooted != null)
        {
            return rooted;
        }

        rooted = new Rows<Lit>();
        for (int i = 0; i < forest.Standing.Count; i++)
        {
            Rows<object> one = forest.Standing[i];
            string key = Js.As<string>(one[0]);
            if (Js.Field<Lamp>(lamps, key) != null)
            {
                Rows<double> size = WorldPage.Field<Rows<double>>(forest.Sizes, key);
                double x = Js.As<double>(one[1]), y = Js.As<double>(one[2]), width = size[0], height = size[1];
                rooted.Add(Lit.Of(key, x, y, width, height));
            }
        }

        s_rooted.Set(forest, rooted);
        return rooted;
    }

    /// <summary>Whether somebody has the light on behind a window at that hour: most in the evening, few late at night. A place with one window keeps it lit.</summary>
    private static bool Awake(string building, int window, int many, double hour, double dark)
    {
        if (dark < 0.22)
        {
            return false;
        }

        if (many == 1)
        {
            return true;
        }

        Rows<string> letters = Js.Letters(building);
        double n = 7;
        for (int i = 0; i < letters.Count; i++)
        {
            n = Js.Int((n * 31) + Js.Code(letters[i]));
        }

        n += window * 101.0;
        double until = 22 + (Sky.Chance(n, 30) * 6.5), rises = 5 + (Sky.Chance(n, 31) * 2);
        if (Sky.Chance(n, 32) < 0.15)
        {
            return false;
        }

        return hour > 12 ? hour < until : hour + 24 < until || hour > rises;
    }

    /// <summary>The windows of one house in the last picture: all of them, which are lit, and where the picture they are of is, in pixels of the artwork.</summary>
    private sealed class Lived
    {
        public readonly Rows<Rows<Rows<object>>> Windows;
        public readonly Rows<int> On;
        public readonly double Left, Top;

        public Lived(Rows<Rows<Rows<object>>> windows, Rows<int> on, double left, double top)
        {
            Windows = windows;
            On = on;
            Left = left;
            Top = top;
        }
    }

    private static readonly Table<string, Lived> s_lived = new Table<string, Lived>();

    /// <summary>The colour of a pane, [left, top, wide, high, colour?]: a lamp's when it says none.</summary>
    private static string ColourOf(Rows<object> pane) => Js.As<string?>(pane[4]) ?? "pane";

    /// <summary>
    /// The engine, once it drew a house, or a piece one lives in: its windows
    /// are lit over it. `windows`: what the manifest says of that picture, null
    /// on a map that is not the one shown. The sprite is where the engine drew it.
    /// </summary>
    public static void DrawPanes(Canvas ctx, Rows<Rows<Rows<object>>>? windows, string id, Sprite sprite, double x, double y, double px, double cameraX, double cameraY)
    {
        if (windows == null || !s_open)
        {
            return;
        }

        SkyState sky = Sky.Now();
        double hour = sky.Hour, dark = sky.Dark;
        Rows<int> lit = new Rows<int>();
        for (int n = 0; n < windows.Count; n++)
        {
            // One lit in a colour of its own is nobody's: it goes out at dawn alone
            if (windows[n][0][4] != null ? dark >= 0.22 : Awake(id, n, windows.Count, hour, dark))
            {
                lit.Add(n);
            }
        }

        if (lit.Count == 0)
        {
            return;
        }

        string name = "panes," + Js.Text(sprite.Sx) + "," + Js.Text(sprite.Sy) + "," + lit.Join(",");
        WorldSheet? kept = s_sheets.Get(name);
        if (kept == null)
        {
            kept = Keep(name, sprite.Sw, sprite.Sh);
            PaintPanes(kept.Ctx, windows, lit, sprite);
        }

        ctx.DrawTo(kept.Canvas, x, y, sprite.TilesWide * px, sprite.TilesHigh * px);
        s_lived.Set(id, new Lived(windows, lit, (x + cameraX) / px * Grid, (y + cameraY) / px * Grid));
    }

    private static void PaintPanes(Canvas paint, Rows<Rows<Rows<object>>> windows, Rows<int> lit, Sprite sprite)
    {
        for (int i = 0; i < lit.Count; i++)
        {
            Rows<Rows<object>> panes = windows[lit[i]];
            for (int n = 0; n < panes.Count; n++)
            {
                Rows<object> pane = panes[n];
                double left = Js.As<double>(pane[0]), top = Js.As<double>(pane[1]), wide = Js.As<double>(pane[2]), high = Js.As<double>(pane[3]);
                string colour = ColourOf(pane);
                // The glass as LimeZu drew it, its shine and its flowers kept, in the colour of a lamp
                paint.GlobalCompositeOperation = "source-over";
                paint.DrawImage(sprite.Image, sprite.Sx + left, sprite.Sy + top, wide, high, left, top, wide, high);
                paint.GlobalCompositeOperation = "color";
                paint.FillStyle = RgbOf(s_glass.Get(colour) ?? WorldPage.There(s_lights.Get(colour)));
                paint.FillRect(left, top, wide, high);
                paint.GlobalCompositeOperation = "soft-light";
                paint.FillStyle = "#fff2c8";
                paint.FillRect(left, top, wide, high);
            }
        }
    }

    /// <summary>Adds the light of a lamp to the picture of the light, `x` and `y` in its pixels.</summary>
    private static void Shine(Canvas paint, View window, double lit, string colour, double reach, double x, double y, double much)
    {
        if (x < -reach || y < -reach || x > window.Wide + reach || y > window.High + reach)
        {
            return;
        }

        paint.GlobalAlpha = lit * much;
        paint.DrawAt(Pool(colour, reach), Js.Round(x) - reach, Js.Round(y) - reach);
    }

    /// <summary>The picture of the light: what there is left of noon, what the lamps add to it, and whoever is there.</summary>
    private static void DrawLight(Canvas ctx, Map map, View window, object lamps, Rows<Person> people, Rows<double> light, double dark, double flash, double now)
    {
        double unit = window.Unit, wide = window.Wide, high = window.High;
        WorldSheet shade = SheetOf("light", wide, high);
        Canvas paint = shade.Ctx;
        paint.GlobalCompositeOperation = "source-over";
        paint.GlobalAlpha = 1;
        paint.FillStyle = RgbOf(light);
        paint.FillRect(0, 0, wide, high);
        double lit = Math.Max(0, Math.Min(1, (dark - 0.12) / 0.4));
        if (lit != 0)
        {
            paint.GlobalCompositeOperation = "lighter";
            ShineLamps(paint, map, window, lit, lamps, now);
            Rows<Lived> lived = s_lived.Values();
            ShineWindows(paint, window, lit, lived);
            if (map.Light != null)
            {
                for (int i = 0; i < people.Count; i++)
                {
                    Person one = people[i];
                    Shine(paint, window, lit, CarriedColour, CarriedReach, ((one.RenderX + 0.5) * Grid) - window.Left, ((one.RenderY + 0.5) * Grid) - window.Top, CarriedMuch);
                }
            }

            // The glass itself is as bright as by day
            paint.GlobalCompositeOperation = "lighten";
            paint.GlobalAlpha = lit;
            paint.FillStyle = "#ffffff";
            FillWindows(paint, window, lived);
            for (int i = 0; i < people.Count; i++)
            {
                Person one = people[i];
                double x = Js.Round((one.RenderX + 0.5) * Grid) - window.Left - OwnX, y = Js.Round(one.RenderY * Grid) - window.Top - OwnY;
                if (x < -OwnSide || y < -OwnSide || x > wide || y > high)
                {
                    continue;
                }

                paint.DrawAt(Own(), x, y);
            }
        }

        if (flash != 0)
        {
            paint.GlobalCompositeOperation = "lighten";
            paint.GlobalAlpha = Math.Min(1, flash);
            paint.FillStyle = "#eef2ff";
            paint.FillRect(0, 0, wide, high);
        }

        ctx.Save();
        ctx.GlobalCompositeOperation = "multiply";
        ctx.ImageSmoothingEnabled = false;
        ctx.DrawImage(shade.Canvas, 0, 0, wide, high, window.X, window.Y, wide * unit, high * unit);
        ctx.Restore();
    }

    private static void ShineLamps(Canvas paint, Map map, View window, double lit, object lamps, double now)
    {
        Rows<Lit> all = LampsOf(map, window, lamps);
        for (int i = 0; i < all.Count; i++)
        {
            Lit item = all[i];
            Lamp lamp = WorldPage.Field<Lamp>(lamps, item.DefinitionKey);
            Rows<double> size = lamp.Size;
            double x = (item.X * Grid) + ((item.Width - size[0]) * Grid / 2) - window.Left, y = ((item.Y + item.Height - size[1]) * Grid) - window.Top;
            for (int n = 0; n < lamp.At.Count; n++)
            {
                Rows<object> one = lamp.At[n];
                // A fire breathes, by whole pixels and never as a flash
                double breath = Js.Truthy(one[4]) ? Js.Round((2 * Math.Sin((now / 170) + item.X)) + (1.5 * Math.Sin((now / 73) + item.Y))) : 0;
                Shine(paint, window, lit, Js.As<string>(one[3]), Js.As<double>(one[2]) + breath, x + Js.As<double>(one[0]), y + Js.As<double>(one[1]), 1);
            }
        }
    }

    private static void ShineWindows(Canvas paint, View window, double lit, Rows<Lived> lived)
    {
        for (int i = 0; i < lived.Count; i++)
        {
            Lived house = lived[i];
            for (int n = 0; n < house.On.Count; n++)
            {
                Rows<Rows<object>> panes = house.Windows[house.On[n]];
                for (int p = 0; p < panes.Count; p++)
                {
                    Rows<object> pane = panes[p];
                    Shine(paint, window, lit, ColourOf(pane), 30, house.Left + Js.As<double>(pane[0]) + (Js.As<double>(pane[2]) / 2) - window.Left,
                        house.Top + Js.As<double>(pane[1]) + (Js.As<double>(pane[3]) / 2) + 4 - window.Top, 0.62);
                }
            }
        }
    }

    private static void FillWindows(Canvas paint, View window, Rows<Lived> lived)
    {
        for (int i = 0; i < lived.Count; i++)
        {
            Lived house = lived[i];
            for (int n = 0; n < house.On.Count; n++)
            {
                Rows<Rows<object>> panes = house.Windows[house.On[n]];
                for (int p = 0; p < panes.Count; p++)
                {
                    Rows<object> pane = panes[p];
                    paint.FillRect(Js.Round(house.Left + Js.As<double>(pane[0]) - window.Left), Js.Round(house.Top + Js.As<double>(pane[1]) - window.Top), Js.As<double>(pane[2]), Js.As<double>(pane[3]));
                }
            }
        }
    }
}
