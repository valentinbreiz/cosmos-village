using System;

namespace Village;

// What of it is drawn, at each picture of the screen: no more is made there than has to be
public static partial class Items
{
    // As the engine draws a member (DrawCharacter): the middle of the token in its tile
    private const double MiddleX = 0.5, MiddleY = 0.35;
    // A member's hand: how large, and the outline around it, in pixels of the artwork
    private const double HandSize = 1.75, HandEdge = 0.45;
    private const string HandLine = "#3a3a50";
    // How long what one just picked up is said over their head (ms)
    private const double GainedMs = 1400;
    // What turns over as it flies, and how high its middle is over its foot, in tiles
    private const string Spins = "basketball";
    private const double SpinsAt = 0.34;

    private sealed class Gain
    {
        public readonly string Words;
        /// <summary>Over the thing itself, which is then held up there.</summary>
        public readonly bool Over;
        public readonly double Since;
        public Gain(string words, bool over, double since) { Words = words; Over = over; Since = since; }
    }

    private sealed class Better
    {
        public readonly Canvas Ctx;
        public readonly Rose Rose;
        public readonly double Px, Pixel, CenterX, CenterY;

        public Better(Canvas ctx, Rose rose, double px, double pixel, double centerX, double centerY)
        {
            Ctx = ctx; Rose = rose; Px = px; Pixel = pixel; CenterX = centerX; CenterY = centerY;
        }
    }

    /// <summary>A colour that is always the same for the same thing.</summary>
    private static string Colour(string key)
    {
        double sum = 7;
        Rows<string> letters = Js.Letters(key);
        for (int i = 0; i < letters.Count; i++)
        {
            sum = ((sum * 31) + Js.Code(letters[i])) % 360;
        }

        return "hsl(" + Js.Text(sum) + " 60% 55%)";
    }

    /// <summary>A thing in a square of `size` pixels, whose left and bottom these are.</summary>
    public static void DrawThing(Canvas ctx, string key, double left, double bottom, double size)
    {
        Thing? kind = s_kinds.Get(key);
        Rows<double>? at = kind == null ? null : kind.At;
        Picture? picture = s_picture;
        if (picture != null && at != null)
        {
            double grid = s_grid;
            ctx.DrawImage(picture, at[0] * grid, at[1] * grid, grid, grid, Js.Round(left), Js.Round(bottom - size), size, size);
            return;
        }

        ctx.BeginPath();
        ctx.Arc(left + (size / 2), bottom - (size * 0.3), size * 0.25, 0, Math.PI * 2);
        ctx.FillStyle = Colour(key);
        ctx.Fill();
    }

    /// <summary>A mark on the ground (items.py, MARKS), as a thing is drawn. `tall`: how high it stands on its foot, of its height.</summary>
    private static void DrawMark(Canvas ctx, string name, double left, double bottom, double size, double tall = 1)
    {
        Rows<double>? at = Js.Field<Rows<double>>(s_marks, "mark." + name);
        Picture? picture = s_picture;
        if (picture != null && at != null)
        {
            double grid = s_grid;
            ctx.DrawImage(picture, at[0] * grid, at[1] * grid, grid, grid, Js.Round(left), Js.Round(bottom - (size * tall)), size, size * tall);
            return;
        }

        ctx.BeginPath();
        ctx.Arc(left + (size / 2), bottom - (size * 0.25), size * 0.2, 0, Math.PI * 2);
        ctx.FillStyle = name == "hole" ? "#432d2b" : name == "sprout" ? "#9ad86a" : name == "wet" ? "#3a7d44" : "#e2453c";
        ctx.Fill();
    }

    /// <summary>Which way the nearest thing buried is, on a ring around the player, and how many tiles away.</summary>
    private static void DrawWay(Canvas ctx, Buried next, double px, double centerX, double centerY, Person player, double words)
    {
        double across = next.X - player.RenderX, down = next.Y - player.RenderY, angle = Math.Atan2(down, across), ring = px * 1.3;
        ctx.Save();
        ctx.Translate(centerX + (Math.Cos(angle) * ring), centerY + (Math.Sin(angle) * ring));
        ctx.Rotate(angle);
        ctx.BeginPath();
        ctx.MoveTo(px * 0.2, 0);
        ctx.LineTo(-px * 0.12, -px * 0.16);
        ctx.LineTo(-px * 0.12, px * 0.16);
        ctx.FillStyle = "#e2453c";
        ctx.StrokeStyle = HandLine;
        ctx.LineWidth = Math.Max(1.5, px * 0.05);
        ctx.LineJoin = "round";
        ctx.ClosePath();
        ctx.Stroke();
        ctx.Fill();
        ctx.Restore();
        Write(ctx, Js.Text(Js.Round(Js.Hypot(across, down))), centerX + (Math.Cos(angle) * (ring + (px * 0.55))), centerY + (Math.Sin(angle) * (ring + (px * 0.55))), words);
    }

    /// <summary>The hand of a member, on what it holds.</summary>
    private static void DrawHand(Canvas ctx, double x, double y, double pixel, string colour)
    {
        DrawDisc(ctx, x, y, (HandSize + HandEdge) * pixel, HandLine);
        DrawDisc(ctx, x, y, HandSize * pixel, colour);
    }

    private static void DrawDisc(Canvas ctx, double x, double y, double radius, string filled)
    {
        ctx.BeginPath();
        ctx.Arc(x, y, radius, 0, Math.PI * 2);
        ctx.FillStyle = filled;
        ctx.Fill();
    }

    /// <summary>
    /// The engine, for each member it draws: what they have on, over their
    /// token, whose middle this is and whose ring is of that colour. Where each
    /// thing is on them is said by items.py.
    /// </summary>
    public static void DrawWorn(Canvas ctx, string userId, double px, double centerX, double centerY, string ring)
    {
        string id = Js.TextOf(userId);
        Outfit? on = s_worn.Get(id);
        double pixel = px / s_grid;
        Rose? rose = Acts.RoseOf(id);
        if (rose != null)
        {
            s_better.Add(new Better(ctx, rose, px, pixel, centerX, centerY));
        }

        string? hand = null;
        if (on != null)
        {
            hand = on.Hand;
            Wear(ctx, on.Face, px, pixel, centerX, centerY);
            Wear(ctx, on.Head, px, pixel, centerX, centerY);
        }

        if (Acts.DrawOnMember(ctx, id, pixel, centerX, centerY, hand, s_hand, ring))
        {
            return;
        }

        if (hand != null)
        {
            Wear(ctx, hand, px, pixel, centerX, centerY);
            DrawHand(ctx, centerX + (s_hand[0] * pixel), centerY + (s_hand[1] * pixel), pixel, ring);
        }
    }

    private static void Wear(Canvas ctx, string? key, double px, double pixel, double centerX, double centerY)
    {
        if (key == null)
        {
            return;
        }

        Thing kind = s_kinds.Get(key);
        DrawThing(ctx, key, centerX + (kind.Right * pixel) - (px / 2), centerY + (kind.Low * pixel), px);
    }

    /// <summary>
    /// While they do something their hand moves, and what it holds with it,
    /// about where they hold it. For Acts, in the middle of what it draws.
    /// </summary>
    internal static void Hold(ActPen pen, Canvas ctx, Pose pose, double pixel, double centerX, double centerY, string ring)
    {
        Thing? kind = pose.Key == null ? null : s_kinds.Get(pose.Key);
        if (kind != null)
        {
            Spot about = pose.About ?? Spot.Of(s_hand[0] - kind.Right + (s_grid / 2), kind.Low - s_hand[1]);
            pen.Thing(pose.Key, pose.HandX, pose.HandY, pose.Turn, about, 1, pose.Eaten);
        }

        DrawHand(ctx, centerX + (pose.HandX * pixel), centerY + (pose.HandY * pixel), pixel, ring);
        if (pose.Both)
        {
            DrawHand(ctx, centerX + (pose.OtherX * pixel), centerY + (pose.OtherY * pixel), pixel, ring);
        }
    }

    /// <summary>
    /// The engine, once the night is over the map: what those it has just drawn
    /// got better at, over their head and the hat on it. Under the night these
    /// words would be as dark as it is.
    /// </summary>
    public static void DrawRisen(Canvas ctx)
    {
        if (s_better.Count == 0)
        {
            return;
        }

        Rows<Better> all = s_better;
        s_better = new Rows<Better>();
        for (int i = 0; i < all.Count; i++)
        {
            Better one = all[i];
            if (one.Ctx != ctx)
            {
                continue;
            }

            Acts.DrawRise(ctx, one.Pixel, one.CenterX, one.CenterY, one.Rose.T);
            ctx.Save();
            ctx.GlobalAlpha = one.Rose.Alpha;
            Write(ctx, one.Rose.Words, one.CenterX, one.CenterY - (one.Px * (0.8 + (0.35 * one.Rose.Up))), Math.Max(9, Js.Round(one.Px * 0.26)), "#ffd84a");
            ctx.Restore();
        }
    }

    /// <summary>Words as the engine writes the names of the members.</summary>
    private static void Write(Canvas ctx, string words, double x, double y, double size, string colour = "#ffffff")
    {
        ctx.Font = "600 " + Js.Text(size) + "px sans-serif";
        ctx.TextAlign = "center";
        ctx.TextBaseline = "middle";
        ctx.LineWidth = Math.Max(2, size * 0.3);
        ctx.LineJoin = "round";
        ctx.StrokeStyle = "rgba(0, 0, 0, 0.72)";
        ctx.StrokeText(words, x, y);
        ctx.FillStyle = colour;
        ctx.FillText(words, x, y);
    }

    /// <summary>The key that picks it up, as the page draws its own.</summary>
    private static void WriteKey(Canvas ctx, string key, double x, double y, double size)
    {
        double side = Js.Round(size * 1.5);
        ctx.FillStyle = "#4f3a3e";
        ctx.FillRect(Js.Round(x - (side / 2)), Js.Round(y - (side / 2)) + 2, side, side);
        ctx.FillStyle = "#d0be9c";
        ctx.FillRect(Js.Round(x - (side / 2)), Js.Round(y - (side / 2)), side, side);
        ctx.FillStyle = "#3a3a50";
        ctx.Font = "600 " + Js.Text(size) + "px sans-serif";
        ctx.TextAlign = "center";
        ctx.TextBaseline = "middle";
        ctx.FillText(key, x, y + 1);
    }

    /// <summary>Whether the player is told what is at hand, and by which key they pick it up: "" where there are no keys, null for not at all.</summary>
    public static void OfferThings(string? key)
    {
        s_hint = key;
    }

    /// <summary>Who hears that something else is at hand, or nothing any more: as it is drawn. One for the whole game.</summary>
    public static void WhenNear(Action<Heap?> then)
    {
        s_near = null;
        s_whenNear = then;
    }

    /// <summary>Said over the player's head for a moment, in so many ms. `over`: over the thing itself, which is then held up there.</summary>
    public static void SayGained(string words, double wait = 0, bool over = false)
    {
        s_gained = new Gain(words, over, Js.Now() + wait);
    }

    /// <summary>What one got, a plain { thing: how many }, in words: "+2 Rope, +1 Stick", or "" for nothing.</summary>
    public static string WordsOfGot(object got)
    {
        Rows<string> words = new Rows<string>(), keys = Js.Keys(got);
        for (int i = 0; i < keys.Count; i++)
        {
            Thing? kind = KindOf(keys[i]);
            if (kind != null)
            {
                words.Add("+" + Js.TextOf(Js.Field<object>(got, keys[i])) + " " + kind.Name);
            }
        }

        return words.Join(", ");
    }

    /// <summary>The picture of a thing by itself, that many pixels wide and high.</summary>
    public static Surface PictureOf(string key, double size)
    {
        Surface picture = Surface.Make(size, size);
        Canvas ctx = picture.Pen();
        ctx.ImageSmoothingEnabled = false;
        DrawThing(ctx, key, 0, size, size);
        return picture;
    }

    /// <summary>Where the map is on the canvas while it is drawn: one for each drawing.</summary>
    private sealed class View
    {
        public readonly Rows<Drawable> Drawables;
        public readonly Canvas Ctx;
        public readonly double Px, CameraX, CameraY, Width, Height;

        public View(Rows<Drawable> drawables, Canvas ctx, double px, double cameraX, double cameraY, double width, double height)
        {
            Drawables = drawables; Ctx = ctx; Px = px; CameraX = cameraX; CameraY = cameraY; Width = width; Height = height;
        }

        public bool Sees(double left, double bottom) => !(left > Width || left + Px < 0 || bottom < 0 || bottom - Px > Height);
    }

    /// <summary>
    /// The engine, at each drawing of what stands on a map: what lies there is
    /// added to it, in its order, then what the player is told of it. `player`
    /// is the engine's own. `outside`: whether the wind reaches them.
    /// </summary>
    public static void LayThings(Rows<Drawable> drawables, Canvas ctx, string map, double px, double cameraX, double cameraY, double width, double height, Person? player, bool outside = false)
    {
        double words = Math.Max(9, Js.Round(px * 0.26)), now = Js.Now();
        View view = new View(drawables, ctx, px, cameraX, cameraY, width, height);
        Table<string, Planted>? soil = s_ground.Get(map);
        if (soil != null)
        {
            Rows<Planted> all = soil.Values();
            for (int i = 0; i < all.Count; i++)
            {
                LayPlanted(view, all[i], now);
            }
        }

        Rows<Buried> here = new Rows<Buried>();
        bool inSight = false;
        for (int i = 0; i < s_buried.Count; i++)
        {
            Buried entry = s_buried[i];
            if (entry.Map == map)
            {
                here.Add(entry);
                inSight = LayFlat(view, "buried", entry.X, entry.Y, 1) || inSight;
            }
        }

        for (int i = 0; i < s_flights.Count; i++)
        {
            Flight flight = s_flights[i];
            if (flight.Map == map && now < flight.Since + flight.Ms)
            {
                LayFlight(view, flight, now);
            }
        }

        Acts.DrawOnMap(drawables, ctx, map, px, cameraX, cameraY, now);
        Rows<Heap> heaps = HeapsOf(map, now);
        for (int i = 0; i < heaps.Count; i++)
        {
            LayHeap(view, heaps[i], now, words, outside);
        }

        if (player == null)
        {
            return;
        }

        if (here.Count > 0 && !inSight)
        {
            Buried next = here[0];
            double least = Js.Hypot(next.X - player.RenderX, next.Y - player.RenderY);
            for (int i = 1; i < here.Count; i++)
            {
                double away = Js.Hypot(here[i].X - player.RenderX, here[i].Y - player.RenderY);
                if (away < least)
                {
                    least = away;
                    next = here[i];
                }
            }

            drawables.Add(new Drawable(double.MaxValue, () => DrawWay(ctx, next, px, ((player.RenderX + MiddleX) * px) - cameraX, ((player.RenderY + MiddleY) * px) - cameraY, player, words)));
        }

        Heap? near = s_hint != null && !player.Moving ? HeapNear(map, player.RenderX, player.RenderY) : null;
        string? nearId = near == null ? null : near.Id;
        if (nearId != s_near)
        {
            s_near = nearId;
            if (s_whenNear != null)
            {
                s_whenNear(near);
            }
        }

        double since = s_gained != null ? now - s_gained.Since : double.PositiveInfinity;
        if (since >= GainedMs)
        {
            s_gained = null;
        }

        if (near == null && !(since >= 0 && s_gained != null))
        {
            return;
        }

        // Over all that stands
        drawables.Add(new Drawable(double.MaxValue, () => DrawTold(view, near, since, player, words)));
    }

    /// <summary>Flat on the ground, under all that stands. Whether it is seen.</summary>
    private static bool LayFlat(View view, string name, double x, double y, double much)
    {
        double px = view.Px, left = (x * px) - view.CameraX, bottom = ((y + 1) * px) - view.CameraY, less = px * (1 - much);
        bool seen = view.Sees(left, bottom);
        if (much != 0 && seen)
        {
            view.Drawables.Add(new Drawable(-1.0, () => DrawMark(view.Ctx, name, left + (less / 2), bottom - (less / 4), px * much)));
        }

        return seen;
    }

    private static void LayPlanted(View view, Planted one, double now)
    {
        if (one.Key == null)
        {
            LayFlat(view, "hole", one.X, one.Y, Acts.Dug(now - one.Since));
            return;
        }

        double left = (one.X * view.Px) - view.CameraX, bottom = ((one.Y + Bottom) * view.Px) - view.CameraY;
        bool drunk = one.Wet && Acts.IsSoaked(now - one.Soaked);
        double tall = Acts.Risen(now - one.Since) * (drunk ? 1 + (0.25 * Acts.Bounce(now - one.Soaked - 520)) : 1);
        if (tall != 0 && view.Sees(left, bottom))
        {
            view.Drawables.Add(new Drawable(one.Y + Depth, () => DrawMark(view.Ctx, drunk ? "wet" : "sprout", left, bottom, view.Px, tall)));
        }
    }

    private static void LayFlight(View view, Flight flight, double now)
    {
        double part = Math.Max(0, now - flight.Since) / flight.Ms, px = view.Px;
        double x = flight.FromX + ((flight.ToX - flight.FromX) * part), y = flight.FromY + ((flight.ToY - flight.FromY) * part);
        double high = (Math.Sin(part * Math.PI) * Js.Hypot(flight.ToX - flight.FromX, flight.ToY - flight.FromY) * Arc) + (0.3 * (1 - part));
        double left = (x * px) - view.CameraX, bottom = ((y + Bottom) * px) - view.CameraY;
        view.Drawables.Add(new Drawable(y + 1.05, () => DrawFlight(view.Ctx, flight, part, left, bottom, high, px)));
    }

    private static void DrawFlight(Canvas ctx, Flight flight, double part, double left, double bottom, double high, double px)
    {
        ctx.Save();
        ctx.BeginPath();
        ctx.Ellipse(left + (px / 2), bottom - (px * 0.02), px * 0.2, px * 0.06, 0, 0, Math.PI * 2);
        ctx.FillStyle = "rgba(0, 0, 0, 0.24)";
        ctx.Fill();
        if (flight.Key == Spins)
        {
            // By quarters: turned less, its pixels would no longer be those of the artwork
            ctx.Translate(Js.Round(left + (px / 2)), Js.Round(bottom - ((high + SpinsAt) * px)));
            ctx.Rotate(Math.Floor(part * 8) * Math.PI / 2 * (flight.ToX < flight.FromX ? -1.0 : 1.0));
            DrawThing(ctx, flight.Key, -px / 2, SpinsAt * px, px);
        }
        else
        {
            DrawThing(ctx, flight.Key, left, bottom - (high * px), px);
        }

        ctx.Restore();
    }

    private static void LayHeap(View view, Heap heap, double now, double words, bool outside)
    {
        double px = view.Px;
        double left = (heap.X * px) - view.CameraX + (outside ? Wind.Shoved(now, heap.X, heap.Y) * px / s_grid : 0), bottom = ((heap.Y + Bottom) * px) - view.CameraY;
        double up = 0;
        Rows<Flight> flights = s_flights;
        for (int i = 0; i < flights.Count; i++)
        {
            Flight landed = flights[i];
            if (landed.Id == heap.Id)
            {
                up = landed.High * Acts.Bounce(now - landed.Since - landed.Ms) * px;
                break;
            }
        }

        if (view.Sees(left, bottom))
        {
            view.Drawables.Add(new Drawable(heap.Y + Depth, () => DrawHeap(view.Ctx, heap, left, bottom, up, px, words)));
        }
    }

    private static void DrawHeap(Canvas ctx, Heap heap, double left, double bottom, double up, double px, double words)
    {
        ctx.Save();
        ctx.BeginPath();
        ctx.Ellipse(left + (px / 2), bottom - (px * 0.02), px * 0.26, px * 0.08, 0, 0, Math.PI * 2);
        ctx.FillStyle = "rgba(0, 0, 0, 0.24)";
        ctx.Fill();
        DrawThing(ctx, heap.Key, left, bottom - up, px);
        if (heap.Many > 1)
        {
            Write(ctx, "×" + Js.Text(heap.Many), left + (px * 0.86), bottom - (px * 0.06), words);
        }

        ctx.Restore();
    }

    /// <summary>What the player is told: the thing at hand, and what they just got.</summary>
    private static void DrawTold(View view, Heap? near, double since, Person player, double words)
    {
        Canvas ctx = view.Ctx;
        double px = view.Px;
        ctx.Save();
        if (near != null)
        {
            // On the side of it the player is not
            bool under = near.Y > player.RenderY;
            double x = ((near.X + 0.5) * px) - view.CameraX;
            double y = ((near.Y + Bottom + (under ? 0.0 : -1.0)) * px) - view.CameraY + ((under ? 1.0 : -1.0) * words);
            string name = s_kinds.Get(near.Key).Name + (near.Many > 1 ? " ×" + Js.Text(near.Many) : "");
            Write(ctx, name, x, y, words);
            if (Js.Truthy(s_hint))
            {
                WriteKey(ctx, s_hint, x - (ctx.MeasureText(name).Width / 2) - (words * 1.4), y, words);
            }
        }

        if (s_gained != null && since >= 0)
        {
            ctx.GlobalAlpha = Math.Min(1, (GainedMs - since) / 400);
            Write(ctx, s_gained.Words, ((player.RenderX + MiddleX) * px) - view.CameraX, ((player.RenderY + MiddleY) * px) - view.CameraY - (px * (s_gained.Over ? 1.9 : 0.75)) - (px * 0.5 * since / GainedMs), words);
        }

        ctx.Restore();
    }
}
