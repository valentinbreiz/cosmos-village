using System;
using Transpose;

namespace Village;

/// <summary>One of them. X and Y are null until it is first drawn.</summary>
public sealed class Ghost
{
    public readonly string Id, Map;
    public string Name = "", Picture = "";
    /// <summary>When it came, when it said its last line, and when it starts to fade (ms).</summary>
    public double Born, Last, Until;
    /// <summary>When it was last moved, or null.</summary>
    public double? Seen;
    public double? X, Y;
    public double Vx, Vy, ToX, ToY;
    /// <summary>Until when it stays where it arrived, or 0.</summary>
    public double Rest;
    /// <summary>Its own turn of mind, so that two do not fly as one.</summary>
    public readonly double Bend, Beat;

    public Ghost(string id, string map, double now, double bend, double beat)
    {
        Id = id;
        Map = map;
        Born = now;
        Last = now;
        Until = now;
        Bend = bend;
        Beat = beat;
    }
}

/// <summary>
/// Whoever speaks in the room of a map without standing on it (ghosts.js). The
/// one who wrote from the chat comes as a ghost: it appears where the member is
/// looking, flies about at random, says its line in a bubble as anyone on the
/// map would, and fades a while after its last one. Each page flies its own:
/// nothing is sent. And a member who has no heart left is a ghost until they
/// eat, in the place of their token. How one is drawn is in Ghosts.Sprite.cs.
/// </summary>
public static partial class Ghosts
{
    /// <summary>How long a ghost stays after its last line (ms).</summary>
    public const double StayMs = 20000;
    /// <summary>How long it takes to appear, and to fade (ms).</summary>
    public const double FadeMs = 1200;
    /// <summary>Ghosts at once. One more, and the one silent the longest leaves.</summary>
    public const int Most = 8;
    /// <summary>After a line it turns to whoever reads it, and hardly moves (ms).</summary>
    public const double FacingMs = 3000;
    /// <summary>The ways it faces, in the order of its frames.</summary>
    public const int Right = 0, Up = 1, Left = 2, Down = 3;

    /// <summary>Tiles a second, on its way somewhere.</summary>
    private const double Speed = 2.2;
    /// <summary>How long it stays where it arrived: at least, at most.</summary>
    private const double HoverLeast = 600, HoverMost = 2200;
    /// <summary>The world shows through it, not through its name.</summary>
    private const double SeenThrough = 0.65;
    /// <summary>As the engine draws a member: the middle of the token in its tile, in tiles.</summary>
    private const double MiddleX = 0.5, MiddleY = 0.35;
    /// <summary>Pixels of the artwork in a tile.</summary>
    private const double Grid = 16;

    /// <summary>User id -> ghost.</summary>
    private static readonly Table<string, Ghost> s_ghosts = new Table<string, Ghost>();
    /// <summary>User id -> the members who are one, or were until `Since`.</summary>
    private static readonly Table<string, Heartless> s_heartless = new Table<string, Heartless>();
    private static readonly Func<double> s_random = () => Js.Random();

    /// <summary>A member who has no heart left, or has one again since `Since`.</summary>
    private sealed class Heartless
    {
        public bool Is;
        public double Since, At, Vx;
        public double? X;
        public readonly double Beat;
        public Heartless(double at, double beat) { At = at; Beat = beat; }
    }

    /// <summary>Where a ghost may fly, in tiles.</summary>
    public sealed class Area
    {
        public readonly double Left, Right, Top, Bottom;
        public Area(double left, double right, double top, double bottom) { Left = left; Right = right; Top = top; Bottom = bottom; }
    }

    /// <summary>What List says of a ghost: a plain object.</summary>
    [ObjectLiteral]
    public sealed class Note
    {
        [Name("id")] public string Id = "";
        [Name("name")] public string Name = "";
        [Name("picture")] public string Picture = "";
        [Name("map")] public string Map = "";
        [Name("x")] public double? X;
        [Name("y")] public double? Y;
        [Name("shown")] public double Shown;
        [Name("way")] public int Way;
    }

    /// <summary>A number from 0 to 1 that is always the same for the same words.</summary>
    private static double Always(string words)
    {
        double sum = 7;
        Rows<string> letters = Js.Letters(words);
        for (int i = 0; i < letters.Count; i++)
        {
            sum = Js.Unsigned(Js.Int((sum * 31) + Js.Code(letters[i])));
        }

        return sum / 4294967296.0;
    }

    /// <summary>How much of a ghost is there: 0 when gone, 1 once it has come.</summary>
    private static double Shown(Ghost ghost, double now)
    {
        return Math.Max(0, Math.Min(Math.Min(1, (now - ghost.Born) / FadeMs), 1 - ((now - ghost.Until) / FadeMs)));
    }

    private static void Forget(double now)
    {
        s_ghosts.Each((ghost, id) =>
        {
            if (now >= ghost.Until + FadeMs)
            {
                s_ghosts.Drop(id);
            }
        });
    }

    /// <summary>
    /// Someone who does not stand on the map said something in its room: their
    /// ghost comes, or stays longer if it was there.
    /// </summary>
    public static Ghost Haunt(string id, string? name, string map, double? now = null)
    {
        double at = now ?? Js.Now();
        Forget(at);
        string key = Js.TextOf(id), here = Js.TextOf(map);
        Ghost? ghost = s_ghosts.Get(key);
        if (ghost == null || ghost.Map != here)
        {
            Rows<Ghost> staying = s_ghosts.Values().Where(other => other.Id != key && other.Until > at);
            if (staying.Count >= Most)
            {
                staying.Sort((a, b) => a.Last - b.Last)[0].Until = at;
            }

            ghost = new Ghost(key, here, at, Always(key) * Math.PI * 2, Math.Floor(Always(key + "\n") * 64));
            s_ghosts.Set(key, ghost);
        }
        else if (at > ghost.Until)
        {
            // It was fading: it comes back from as much as was left of it
            ghost.Born = at - (Shown(ghost, at) * FadeMs);
        }

        if (Js.Truthy(name))
        {
            ghost.Name = Js.TextOf(name);
        }

        ghost.Last = at;
        ghost.Until = at + StayMs;
        return ghost;
    }

    /// <summary>The address of the picture of the one a ghost is of, once it is known.</summary>
    public static void Dress(string id, string? address)
    {
        Ghost? ghost = s_ghosts.Get(Js.TextOf(id));
        if (ghost != null && Js.Truthy(address))
        {
            ghost.Picture = Js.TextOf(address);
        }
    }

    /// <summary>The one a ghost is of walked onto the map: the ghost goes.</summary>
    public static void Leave(string id, double? now = null)
    {
        double at = now ?? Js.Now();
        Ghost? ghost = s_ghosts.Get(Js.TextOf(id));
        if (ghost != null && ghost.Until > at)
        {
            ghost.Until = at;
        }
    }

    /// <summary>Another room, or none: no ghost is left.</summary>
    public static void Clear()
    {
        s_ghosts.Clear();
    }

    /// <summary>The ghosts there are, for a test or for the page: where, how much, facing which way.</summary>
    public static Rows<Note> List(double? now = null)
    {
        double at = now ?? Js.Now();
        return s_ghosts.Values().Where(ghost => at < ghost.Until + FadeMs).Map(ghost => new Note
        {
            Id = ghost.Id, Name = ghost.Name, Picture = ghost.Picture, Map = ghost.Map, X = ghost.X, Y = ghost.Y,
            Shown = Shown(ghost, at), Way = Facing(ghost, at),
        });
    }

    /// <summary>
    /// Where a ghost may fly: what the member sees of the map, less the top of
    /// the page (its bar, and room for a bubble of three lines above a head) and
    /// `taken`, what the room and the hint take at the bottom. A ghost and its
    /// name reach a tile and a half down from the top of its tile.
    /// </summary>
    public static Area Sight(Map map, double px, double cameraX, double cameraY, double width, double height, double taken = 0)
    {
        double seenLeft = Math.Max(0, cameraX / px), seenRight = Math.Min(map.Width, (cameraX + width) / px);
        double seenUp = Math.Max(0, cameraY / px), seenDown = Math.Min(map.Height, (cameraY + height - taken) / px);
        double left = seenLeft + 1, right = seenRight - 2;
        double top = Math.Max(seenUp, (cameraY + 150) / px), bottom = seenDown - 1.6;
        // A window too small for all that: the middle of what is seen
        if (right < left)
        {
            left = right = (seenLeft + seenRight - 1) / 2;
        }

        if (bottom < top)
        {
            top = bottom = Math.Max(seenUp, ((seenUp + seenDown) / 2) - 1);
        }

        return new Area(left, right, top, bottom);
    }

    /// <summary>Which way a ghost faces: where it goes, or the reader when it speaks or hovers.</summary>
    public static int Facing(Ghost ghost, double now)
    {
        if (now < ghost.Last + FacingMs || Js.Hypot(ghost.Vx, ghost.Vy) < 0.35)
        {
            return Down;
        }

        if (Math.Abs(ghost.Vx) >= Math.Abs(ghost.Vy))
        {
            return ghost.Vx > 0 ? Right : Left;
        }

        return ghost.Vy > 0 ? Down : Up;
    }

    /// <summary>
    /// Moves a ghost by `seconds`, inside `area`. It appears somewhere in sight,
    /// picks a place in sight at random, flies there on a bent path, hovers a
    /// moment, and picks another. A place that is no longer in sight (the member
    /// walked on) is given up for one that is, and a ghost left far behind hurries.
    /// </summary>
    public static void Fly(Ghost ghost, Area area, double seconds, double now, Func<double>? random = null)
    {
        Func<double> dice = random ?? s_random;
        if (ghost.X == null)
        {
            ghost.X = Between(area.Left, area.Right, dice);
            ghost.Y = Between(area.Top, area.Bottom, dice);
            Aim(ghost, area, dice);
        }

        if (!InSight(area, ghost.ToX, ghost.ToY))
        {
            Aim(ghost, area, dice);
            ghost.Rest = 0;
        }

        double x = Sure(ghost.X), y = Sure(ghost.Y);
        double dx = ghost.ToX - x, dy = ghost.ToY - y;
        double far = Js.Hypot(dx, dy);
        if (far < 0.3)
        {
            if (ghost.Rest == 0)
            {
                ghost.Rest = now + HoverLeast + (dice() * (HoverMost - HoverLeast));
            }
            else if (now >= ghost.Rest)
            {
                Aim(ghost, area, dice);
                ghost.Rest = 0;
            }
        }

        // Slower as it arrives, and hardly moving while what it just said is
        // being read. Out of sight, it hurries back: the further, the faster
        double behind = Math.Max(Math.Max(Math.Max(Math.Max(0, area.Left - x), x - area.Right), area.Top - y), y - area.Bottom);
        double pace = Speed * Math.Min(1, far / 1.2);
        if (behind > 0)
        {
            pace *= 1 + (behind / 3);
        }
        else if (now < ghost.Last + FacingMs)
        {
            pace *= 0.15;
        }

        // Not straight there: it leans to one side, then the other
        double bent = far > 2.5 ? Math.Sin((now / 1100) + ghost.Bend) * 0.7 : 0;
        double wantX = far > 0.01 ? ((dx * Math.Cos(bent)) - (dy * Math.Sin(bent))) / far * pace : 0;
        double wantY = far > 0.01 ? ((dx * Math.Sin(bent)) + (dy * Math.Cos(bent))) / far * pace : 0;
        double turn = Math.Min(1, seconds * 3);
        ghost.Vx += (wantX - ghost.Vx) * turn;
        ghost.Vy += (wantY - ghost.Vy) * turn;
        x += ghost.Vx * seconds;
        y += ghost.Vy * seconds;
        if (behind == 0)
        {
            // The bend of its path does not take it out of sight
            x = Math.Max(area.Left, Math.Min(area.Right, x));
            y = Math.Max(area.Top, Math.Min(area.Bottom, y));
        }

        ghost.X = x;
        ghost.Y = y;
    }

    private static double Between(double least, double most, Func<double> dice) => least + (dice() * (most - least));

    private static void Aim(Ghost ghost, Area area, Func<double> dice)
    {
        ghost.ToX = Between(area.Left, area.Right, dice);
        ghost.ToY = Between(area.Top, area.Bottom, dice);
    }

    private static bool InSight(Area area, double x, double y)
    {
        return x >= area.Left - 0.01 && x <= area.Right + 0.01 && y >= area.Top - 0.01 && y <= area.Bottom + 0.01;
    }

    /// <summary>A number known to be there: `.Value` would cost a call.</summary>
    [Template("{x}")] private static extern double Sure(double? x);

    /// <summary>
    /// Where the ghost of someone is on a map, for the bubble the engine puts
    /// above a head: the tile its head is in, as for anyone. Null when they have
    /// no ghost there.
    /// </summary>
    public static Spot? GhostAt(string id, string map, double? now = null)
    {
        Ghost? ghost = s_ghosts.Get(Js.TextOf(id));
        if (ghost == null || ghost.Map != Js.TextOf(map) || ghost.X == null || (now ?? Js.Now()) >= ghost.Until + FadeMs)
        {
            return null;
        }

        return Spot.Of(Sure(ghost.X), Sure(ghost.Y));
    }

    /// <summary>That member has no heart left, or has one again, in `wait` ms: once they have eaten.</summary>
    public static void Become(string? id, bool @is, double wait = 0, double? now = null)
    {
        double at = now ?? Js.Now();
        string key = Js.TextOf(id);
        Heartless? one = s_heartless.Get(key);
        if (@is == (one != null && one.Is))
        {
            return;
        }

        if (one == null)
        {
            one = new Heartless(at, Math.Floor(Always(key) * 64));
            s_heartless.Set(key, one);
        }

        one.Is = @is;
        one.Since = at + wait;
    }

    /// <summary>Whether that member is seen as a ghost.</summary>
    public static bool IsGhost(string? id, double? now = null)
    {
        return HauntedNow(Js.TextOf(id), now ?? Js.Now()) != null;
    }

    private static Heartless? HauntedNow(string key, double now)
    {
        Heartless? one = s_heartless.Get(key);
        if (one == null)
        {
            return null;
        }

        if (now < one.Since)
        {
            return one.Is ? null : one;
        }

        if (!one.Is)
        {
            s_heartless.Drop(key);
            return null;
        }

        return one;
    }

    /// <summary>Forgets everyone but those: they left the map.</summary>
    public static void OnlyHaunted(Rows<string> userIds)
    {
        Group<string> kept = new Group<string>(userIds.Map(id => Js.TextOf(id)));
        Rows<string> ids = s_heartless.Keys();
        for (int i = 0; i < ids.Count; i++)
        {
            if (!kept.Has(ids[i]))
            {
                s_heartless.Drop(ids[i]);
            }
        }
    }

    /// <summary>
    /// The engine: draws a member who is a ghost in the place of their token, and
    /// says whether it did. (centerX, centerY): the middle of the token on the
    /// canvas, `x` where they are on the map, in tiles, `px` a tile, `texture` the
    /// engine's record of their picture, or null.
    /// </summary>
    public static bool DrawHaunted(Canvas ctx, string id, Texture? texture, double x, double centerX, double centerY, double px, double? now = null)
    {
        double at = now ?? Js.Now();
        Heartless? one = HauntedNow(Js.TextOf(id), at);
        if (one == null)
        {
            return false;
        }

        double seconds = (at - one.At) / 1000;
        if (one.X != null && seconds > 0)
        {
            // How fast they go, for the hem to float after them. A door is no speed
            double gone = x - Sure(one.X);
            double pace = seconds < 0.25 && Math.Abs(gone) < 1 ? gone / seconds : 0;
            one.Vx += (pace - one.Vx) * Math.Min(1, seconds * 8);
        }

        one.X = x;
        one.At = at;
        ctx.Save();
        ctx.GlobalAlpha = SeenThrough;
        DrawGhost(ctx, centerX, centerY, px / Grid, ctx.Ratio(),
            PictureOf(texture), Math.Abs(one.Vx) < 0.35 ? Down : one.Vx > 0 ? Right : Left,
            Math.Max(-1.0, Math.Min(1, one.Vx / Speed)), false, one.Beat, at);
        ctx.Restore();
        return true;
    }

    private static Picture? PictureOf(Texture? texture) => texture != null && texture.Loaded ? texture.Image : null;

    /// <summary>
    /// Draws the ghosts of a map and moves them on. `load` gives the engine's
    /// record of a picture for its address: until it is loaded, a ghost has eyes.
    /// `px` is a tile on the screen, the camera and the window are in the canvas's
    /// own units, and `taken()` says how much of the window's bottom the page's own
    /// boxes cover: asked only when there is a ghost.
    /// </summary>
    public static void DrawGhosts(Canvas ctx, Func<string, Texture?> load, Map map, double px, double cameraX, double cameraY, double width, double height, Func<double>? taken, double? now = null, Func<double>? random = null)
    {
        if (s_ghosts.Count == 0)
        {
            return;
        }

        double at = now ?? Js.Now();
        Forget(at);
        string here = Js.TextOf(map.Id);
        Area area = Sight(map, px, cameraX, cameraY, width, height, taken != null ? taken() : 0);
        Rows<Ghost> all = s_ghosts.Values(), flying = new Rows<Ghost>();
        for (int i = 0; i < all.Count; i++)
        {
            Ghost ghost = all[i];
            if (ghost.Map != here)
            {
                continue;
            }

            // No leap after a while without a picture (the page was hidden)
            double seconds = ghost.Seen == null ? 0 : Math.Min(0.05, Math.Max(0, (at - Sure(ghost.Seen)) / 1000));
            ghost.Seen = at;
            Fly(ghost, area, seconds, at, random);
            flying.Add(ghost);
        }

        // The one further down is nearer: drawn last
        flying.Sort((a, b) => Sure(a.Y) - Sure(b.Y));
        double unit = px / Grid, ratio = ctx.Ratio();
        for (int i = 0; i < flying.Count; i++)
        {
            Ghost ghost = flying[i];
            double x = ((Sure(ghost.X) + MiddleX) * px) - cameraX, y = ((Sure(ghost.Y) + MiddleY) * px) - cameraY;
            Texture? texture = ghost.Picture != "" ? load(ghost.Picture) : null;
            double shown = Shown(ghost, at);
            ctx.Save();
            ctx.GlobalAlpha = shown * SeenThrough;
            DrawGhost(ctx, x, y, unit, ratio, PictureOf(texture), Facing(ghost, at),
                Math.Max(-1.0, Math.Min(1, ghost.Vx / Speed)), at < ghost.Last + FacingMs, ghost.Beat, at);
            ctx.GlobalAlpha = shown;
            DrawName(ctx, ghost.Name, x, y + ((High - HeadY) * unit), px);
            ctx.Restore();
        }
    }
}
