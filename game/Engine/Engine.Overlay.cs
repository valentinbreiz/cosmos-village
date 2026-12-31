using System;

namespace Village;

/// <summary>What build mode draws over the map: where one may build, the stroke being made, and what one holds, green or red.</summary>
public sealed partial class Engine
{
    private void DrawBuildOverlay(Canvas ctx, Map map, double px)
    {
        BuildState build = _build;
        if (!build.Enabled || build.Tool == "Pan" || build.Pan != null)
        {
            return;
        }

        ctx.Save();
        DrawEditableAreas(ctx, map, px);
        bool walls = build.Tool == "Walls";
        if (build.Stroke != null && build.Stroke.Cells.Count > 0)
        {
            DrawStroke(ctx, map, px, build.Stroke.Cells.Values(), walls ? WallCells(map, build.Stroke) : null);
        }

        if (build.HoverX == null || build.HoverY == null)
        {
            ctx.Restore();
            return;
        }

        double tileX = build.HoverX ?? 0, tileY = build.HoverY ?? 0;
        bool picks = build.Tool == "Erase" || (build.Tool == "Move" && build.MovingObject == null);
        Piece? piece = picks ? FindBuildObjectAt(map, tileX, tileY) : null;
        if (picks && piece == null)
        {
            DrawAim(ctx, px);
            ctx.Restore();
            return;
        }

        Furnishing? definition = build.Definition;
        double width, height;
        bool valid;
        if (piece != null)
        {
            tileX = piece.X;
            tileY = piece.Y;
            width = piece.Width;
            height = piece.Height;
            valid = IsEditableObject(map, piece);
        }
        else
        {
            bool strokes = IsStrokeBuildTool(build.Tool);
            width = AcrossOf(definition, strokes);
            height = DownOf(definition, strokes);
            valid = IsValidBuildPlacement(map, tileX, tileY, width, height);
            // Nothing is picked here, so the tool is not the one that erases
            if (definition != null && ResolveSprite(map, definition.Key) != null)
            {
                ctx.GlobalAlpha = valid ? 0.68 : 0.35;
                DrawDecoration(ctx, new Piece { DefinitionKey = definition.Key, X = tileX, Y = tileY, Width = width, Height = height, ZIndex = definition.PlacementLayer == "Surface" ? 5 : 0 }, map, px);
                ctx.GlobalAlpha = 1;
            }

            if (walls && build.WallSet != null)
            {
                ctx.GlobalAlpha = valid ? 0.72 : 0.36;
                Group<string> positions = WallCells(map, build.Stroke);
                positions.Add(CellKey(tileX, tileY));
                DrawWallTile(ctx, map, px, tileX, tileY, build.WallSet, FrameAmong(positions, tileX, tileY));
                ctx.GlobalAlpha = 1;
            }
        }

        double screenX = (tileX * px) - _renderCameraX;
        double screenY = (tileY * px) - _renderCameraY;
        ctx.FillStyle = valid ? "rgba(83, 226, 157, 0.2)" : "rgba(255, 100, 112, 0.22)";
        ctx.StrokeStyle = valid ? "#83f0b9" : "#ff7b87";
        ctx.LineWidth = 3;
        // A building has no key of its own
        Rows<Box> boxes = Bases.BasesAt((piece == null ? null : piece.DefinitionKey) ?? (definition == null ? null : definition.Key), tileX, tileY, width, height);
        for (int i = 0; i < boxes.Count; i++)
        {
            Box box = boxes[i];
            double left = screenX + ((box.X - tileX) * px), top = screenY + ((box.Y - tileY) * px);
            ctx.FillRect(left, top, box.Width * px, box.Height * px);
            ctx.StrokeRect(left + 1.5, top + 1.5, (box.Width * px) - 3, (box.Height * px) - 3);
        }

        ctx.Restore();
    }

    private void DrawEditableAreas(Canvas ctx, Map map, double px)
    {
        Rows<Box>? areas = Paint.PaintAreas(map, _build.Tool);
        ctx.FillStyle = "rgba(84, 220, 159, 0.075)";
        ctx.StrokeStyle = "rgba(119, 239, 187, 0.8)";
        ctx.LineWidth = 2;
        ctx.SetLineDash(Rows.Of(7.0, 5.0));
        if (areas != null)
        {
            for (int i = 0; i < areas.Count; i++)
            {
                DrawEditableArea(ctx, areas[i], px);
            }
        }
        else if (map.CanEdit)
        {
            DrawEditableArea(ctx, Box.Of(0, 0, map.Width, map.Height), px);
        }
        else
        {
            Rows<Plot>? plots = map.Plots;
            for (int i = 0; plots != null && i < plots.Count; i++)
            {
                if (plots[i].CanEdit)
                {
                    DrawEditableArea(ctx, plots[i], px);
                }
            }
        }

        ctx.SetLineDash(new Rows<double>());
    }

    private void DrawEditableArea(Canvas ctx, Box area, double px)
    {
        double x = (area.X * px) - _renderCameraX;
        double y = (area.Y * px) - _renderCameraY;
        ctx.FillRect(x, y, area.Width * px, area.Height * px);
        ctx.StrokeRect(x + 1, y + 1, (area.Width * px) - 2, (area.Height * px) - 2);
    }

    /// <summary>The tiles of the stroke being made. `positions`: where there are walls, its own too, when it is one of walls.</summary>
    private void DrawStroke(Canvas ctx, Map map, double px, Rows<Spot> cells, Group<string>? positions)
    {
        ctx.FillStyle = "rgba(83, 226, 157, 0.32)";
        ctx.StrokeStyle = "rgba(131, 240, 185, 0.9)";
        ctx.LineWidth = 1.5;
        for (int i = 0; i < cells.Count; i++)
        {
            Spot cell = cells[i];
            if (positions != null)
            {
                ctx.GlobalAlpha = 0.85;
                DrawWallTile(ctx, map, px, cell.X, cell.Y, _build.WallSet, FrameAmong(positions, cell.X, cell.Y));
                ctx.GlobalAlpha = 1;
            }

            double x = (cell.X * px) - _renderCameraX;
            double y = (cell.Y * px) - _renderCameraY;
            ctx.FillRect(x, y, px, px);
            ctx.StrokeRect(x + 0.75, y + 0.75, px - 1.5, px - 1.5);
        }
    }

    /// <summary>Where a map has walls, and where the stroke puts some.</summary>
    private static Group<string> WallCells(Map map, Stroke? stroke)
    {
        Group<string> cells = new Group<string>();
        Rows<Piece>? decorations = map.Decorations;
        for (int i = 0; decorations != null && i < decorations.Count; i++)
        {
            Piece item = decorations[i];
            if (Walls.ParseKey(item.DefinitionKey) != null)
            {
                cells.Add(CellKey(item.X, item.Y));
            }
        }

        if (stroke != null)
        {
            Rows<Spot> own = stroke.Cells.Values();
            for (int i = 0; i < own.Count; i++)
            {
                cells.Add(CellKey(own[i].X, own[i].Y));
            }
        }

        return cells;
    }

    /// <summary>The frame of a wall there, by which others are around it.</summary>
    private static int FrameAmong(Group<string> positions, double x, double y)
    {
        return Walls.ResolveWallFrame(Walls.GetNeighborMask((atX, atY) => positions.Has(CellKey(atX, atY)), x, y));
    }
}
