using System;
using Transpose;

namespace Village;

public sealed class WallKey
{
    public string WallSetKey = "";
    public int Frame;
}

/// <summary>
/// The walls (engine/VillageWallRendering.js). Which of its eight neighbours are
/// walls too is a mask, of which 47 look different: the frames. A wall is a piece
/// whose key is "wall:its style:its frame".
/// </summary>
public static class Walls
{
    public const string DefinitionPrefix = "wall:";
    public const int FrameCount = 47;

    public const int North = 1, NorthEast = 2, East = 4, SouthEast = 8, South = 16, SouthWest = 32, West = 64, NorthWest = 128;

    /// <summary>A wall seen from above, and how far down its front goes, in pixels of the artwork.</summary>
    public const double RoomWallSize = 16, RoomWallRise = 26;
    private const string Outline = "#38374d";

    /// <summary>The mask of each frame.</summary>
    private static readonly Rows<int> s_masks = Rows.Of(
        255, 127, 253, 125, 247, 119, 245, 117, 223, 95, 221, 93, 215, 87, 213, 85,
        31, 29, 23, 21, 124, 116, 92, 84, 241, 209, 113, 81, 199, 71, 197, 69,
        17, 68, 28, 20, 112, 80, 193, 65, 7, 5, 16, 4, 1, 64, 0);
    private static readonly Table<int, int?> s_frames = Frames();

    /// <summary>The neighbours, in the order of their bits.</summary>
    private static readonly Rows<double> s_dx = Rows.Of(0.0, 1.0, 1.0, 1.0, 0.0, -1.0, -1.0, -1.0);
    private static readonly Rows<double> s_dy = Rows.Of(-1.0, -1.0, 0.0, 1.0, 1.0, 1.0, 0.0, -1.0);

    private static class Own
    {
        [Template("/^[A-Za-z0-9._-]+$/.test({text})")] public static extern bool IsPlainWord(string text);
        [Template("/^\\d+$/.test({text})")] public static extern bool IsDigits(string text);
        /// <summary>As slice of JavaScript: nothing where `from` is past `to`.</summary>
        [Template("{text}.slice({from}, {to})")] public static extern string Slice(string text, int from, int to);
        [Template("{text}.slice({at} + 1)")] public static extern string After(string text, int at);
        [Template("{text}.lastIndexOf(\":\")")] public static extern int LastColon(string text);
    }

    private static Table<int, int?> Frames()
    {
        Table<int, int?> frames = new Table<int, int?>();
        for (int frame = 0; frame < s_masks.Count; frame++)
        {
            frames.Set(s_masks[frame], frame);
        }

        return frames;
    }

    /// <summary>A wall across a corner shows only when both beside it are walls.</summary>
    public static int NormalizeWallMask(int rawMask)
    {
        int mask = rawMask & 0xff;
        if ((mask & (North | East)) != (North | East))
        {
            mask &= ~NorthEast;
        }

        if ((mask & (East | South)) != (East | South))
        {
            mask &= ~SouthEast;
        }

        if ((mask & (South | West)) != (South | West))
        {
            mask &= ~SouthWest;
        }

        if ((mask & (West | North)) != (West | North))
        {
            mask &= ~NorthWest;
        }

        return mask;
    }

    public static int ResolveWallFrame(int rawMask) => s_frames.Get(NormalizeWallMask(rawMask)) ?? FrameCount - 1;

    /// <summary>makeWallDefinitionKey.</summary>
    public static string? MakeKey(string? wallSetKey, int frame)
    {
        if (!IsValidWallSetKey(wallSetKey) || !Js.IsInteger(frame) || frame < 0 || frame >= FrameCount)
        {
            return null;
        }

        return DefinitionPrefix + wallSetKey + ":" + Js.Text(frame);
    }

    /// <summary>parseWallDefinitionKey. Null for what is no wall.</summary>
    public static WallKey? ParseKey(string? value)
    {
        if (value == null || !Js.IsString(value) || !Js.Starts(value, DefinitionPrefix))
        {
            return null;
        }

        int separator = Own.LastColon(value);
        string wallSetKey = Own.Slice(value, DefinitionPrefix.Length, separator);
        string rawFrame = Own.After(value, separator);
        if (!IsValidWallSetKey(wallSetKey) || !Own.IsDigits(rawFrame))
        {
            return null;
        }

        double frame = Js.Number(rawFrame);
        if (frame >= FrameCount)
        {
            return null;
        }

        WallKey key = new WallKey();
        key.WallSetKey = wallSetKey;
        key.Frame = Js.Int(frame);
        return key;
    }

    public static bool IsValidWallSetKey(string? value)
    {
        return value != null && Js.IsString(value) && value.Length > 0 && value.Length <= 64 && Own.IsPlainWord(value);
    }

    /// <summary>getWallNeighborMask.</summary>
    public static int GetNeighborMask(Func<double, double, bool> hasWall, double x, double y)
    {
        int mask = 0;
        for (int bit = 0; bit < s_dx.Count; bit++)
        {
            if (hasWall(x + s_dx[bit], y + s_dy[bit]))
            {
                mask |= 1 << bit;
            }
        }

        return NormalizeWallMask(mask);
    }

    /// <summary>wallMaskForFrame. 0 for a frame there is not.</summary>
    public static int MaskForFrame(int frame) => frame >= 0 && frame < FrameCount ? s_masks[frame] : 0;

    /// <summary>The tiles of a rectangle, whichever corners are given, row by row. `outline`: its edge alone.</summary>
    public static Rows<Spot> BuildRectangleCells(Spot start, Spot end, bool outline)
    {
        Rows<Spot> cells = new Rows<Spot>();
        double left = Math.Min(start.X, end.X), right = Math.Max(start.X, end.X);
        double top = Math.Min(start.Y, end.Y), bottom = Math.Max(start.Y, end.Y);
        for (double y = top; y <= bottom; y++)
        {
            for (double x = left; x <= right; x++)
            {
                if (!outline || x == left || x == right || y == top || y == bottom)
                {
                    cells.Add(Spot.Of(x, y));
                }
            }
        }

        return cells;
    }

    /// <summary>Whether that pixel of a tile is wall: the middle is, and each side and corner when there is a wall that way.</summary>
    public static bool RoomWallContains(int rawMask, int x, int y) => Contains(NormalizeWallMask(rawMask), x, y);

    private static bool Contains(int mask, int x, int y)
    {
        bool west = x < 5, east = x >= 11, north = y < 5, south = y >= 11;
        if (!west && !east && !north && !south)
        {
            return true;
        }

        if (north)
        {
            return (mask & (west ? NorthWest : east ? NorthEast : North)) != 0;
        }

        if (south)
        {
            return (mask & (west ? SouthWest : east ? SouthEast : South)) != 0;
        }

        return (mask & (west ? West : East)) != 0;
    }

    /// <summary>A wall of a room, on a picture of its own: its fronts, cut from the artwork, then its top.</summary>
    public static void RenderRoomWall(Canvas ctx, Picture image, double originX, double originY, int mask, string topColor)
    {
        // Once, and not for each pixel. The sides stay as they are given
        mask = NormalizeWallMask(mask);
        ctx.ImageSmoothingEnabled = false;
        // Below each edge that looks south hangs a front, at the size of the
        // artwork. Two walls side by side share theirs: no end between them
        for (int y = 0; y < RoomWallSize; y++)
        {
            int x = 0;
            while (x < RoomWallSize)
            {
                if (!IsSouthEdge(mask, x, y))
                {
                    x++;
                    continue;
                }

                int start = x;
                x++;
                while (x < RoomWallSize && IsSouthEdge(mask, x, y))
                {
                    x++;
                }

                int width = x - start, top = y + 1;
                ctx.DrawImage(image, originX + 64 + start, originY + 38, width, RoomWallRise, start, top, width, RoomWallRise);
                ctx.FillStyle = Outline;
                if (start > 0 || (mask & West) == 0)
                {
                    ctx.FillRect(start, top, 1, RoomWallRise);
                }

                if (x < RoomWallSize || (mask & East) == 0)
                {
                    ctx.FillRect(x - 1, top, 1, RoomWallRise);
                }
            }
        }

        for (int y = 0; y < RoomWallSize; y++)
        {
            for (int x = 0; x < RoomWallSize; x++)
            {
                if (!Contains(mask, x, y))
                {
                    continue;
                }

                bool border = !Contains(mask, x - 1, y) || !Contains(mask, x + 1, y) || !Contains(mask, x, y - 1) || !Contains(mask, x, y + 1);
                ctx.FillStyle = border ? Outline : topColor;
                ctx.FillRect(x, y, 1, 1);
            }
        }
    }

    private static bool IsSouthEdge(int mask, int x, int y) => Contains(mask, x, y) && !Contains(mask, x, y + 1);
}
