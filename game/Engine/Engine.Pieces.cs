using System;

namespace Village;

/// <summary>What stands on a map, one at a time: a piece of furniture, a wall, a building.</summary>
public sealed partial class Engine
{
    // --- where a piece is drawn, and at which depth ---

    /// <summary>
    /// Draws a sprite anchored by its BOTTOM edge on the given tile. Authored art is
    /// taller than its footprint - a tree's canopy overhangs the tile it stands on -
    /// so anchoring at the top would sink it into the ground.
    /// </summary>
    private void DrawSpriteAtBase(Canvas ctx, double px, Sprite sprite, double tileX, double tileY, double footprintHeight, double lift = 0)
    {
        double width = sprite.TilesWide * px;
        double height = sprite.TilesHigh * px;
        double x = (tileX * px) - _renderCameraX;
        double baseY = ((tileY + footprintHeight - lift) * px) - _renderCameraY;

        ctx.DrawImage(sprite.Image, sprite.Sx, sprite.Sy, sprite.Sw, sprite.Sh, x, baseY - height, width, height);
    }

    private static Box GetDecorationSpriteBounds(Piece item, Sprite sprite, Map? map = null)
    {
        double x = item.X + ((item.Width - sprite.TilesWide) / 2);
        if (item.ZIndex != 5)
        {
            return Tiles.GetBottomAnchoredSpriteBounds(x, item.Y, item.Height, sprite.TilesWide, sprite.TilesHigh);
        }

        // On a table: within its top, and half a tile up
        Piece? support = map == null ? null : SupportOf(item, map);
        if (support != null)
        {
            double left = support.X + 0.25, right = support.X + support.Width - sprite.TilesWide - 0.25;
            x = right >= left ? Tiles.Clamp(x, left, right) : support.X + ((support.Width - sprite.TilesWide) / 2);
        }

        return Tiles.GetBottomAnchoredSpriteBounds(x, item.Y - 0.5, item.Height, sprite.TilesWide, sprite.TilesHigh);
    }

    /// <summary>The first piece that stands under the whole of that one, or null.</summary>
    private static Piece? SupportOf(Piece item, Map map)
    {
        Rows<Piece>? decorations = map.Decorations;
        for (int i = 0; decorations != null && i < decorations.Count; i++)
        {
            Piece other = decorations[i];
            if (other.ZIndex == 0 && item.X >= other.X && item.Y >= other.Y
                && item.X + item.Width <= other.X + other.Width && item.Y + item.Height <= other.Y + other.Height)
            {
                return other;
            }
        }

        return null;
    }

    private static double GetDecorationDepth(Piece item, Map map)
    {
        if (item.ZIndex != 5)
        {
            return Bases.DepthOf(item);
        }

        double depth = item.Y + item.Height;
        Rows<Piece> holders = Bases.HoldersOf(map, item);
        for (int i = 0; i < holders.Count; i++)
        {
            depth = Math.Max(depth, Bases.DepthOf(holders[i]));
        }

        return depth + 0.01;
    }

    /// <summary>
    /// How far a picture of that map may go past the ground of its piece, in tiles. Endless
    /// as long as its artwork is not there: whoever looks for a picture then asks for it.
    /// </summary>
    private double LargestSpriteOf(Map map)
    {
        Tileset? tileset = _tilesets.Get(map.TilesetKey);
        if (tileset == null || !Js.Truthy(tileset.ImageUrl))
        {
            return 1e6;
        }

        Texture? texture = LoadTexture(tileset.ImageUrl);
        if (texture == null || !texture.Loaded)
        {
            return 1e6;
        }

        if (tileset.Largest == 0)
        {
            // A wall is drawn two tiles above its own
            double largest = 3;
            Rows<TileDefinition> all = tileset.Definitions.Values();
            for (int i = 0; i < all.Count; i++)
            {
                largest = Math.Max(largest, Math.Max(all[i].Width, all[i].Height));
            }

            tileset.Largest = largest;
        }

        return tileset.Largest;
    }

    private bool IsDecorationVisible(Map map, Piece item, double px)
    {
        if (Walls.ParseKey(item.DefinitionKey) != null)
        {
            return IsVisible(px, item.X, item.Y - 2, item.Width, item.Height + 2);
        }

        Sprite? sprite = ResolveSprite(map, item.DefinitionKey);
        if (sprite == null)
        {
            return IsVisible(px, item.X, item.Y, item.Width, item.Height);
        }

        Box bounds = GetDecorationSpriteBounds(item, sprite, map);
        return IsVisible(px, bounds.X, bounds.Y, bounds.Width, bounds.Height);
    }

    // --- a piece ---

    /// <summary>
    /// Prefers the authored sprite for this object; falls back to the old primitive
    /// when the tileset has no such key, so a half-authored world stays readable.
    /// </summary>
    private void DrawDecoration(Canvas ctx, Piece item, Map map, double px)
    {
        string key = item.DefinitionKey;
        WallKey? wall = Walls.ParseKey(key);
        if (wall != null)
        {
            DrawWallTile(ctx, map, px, item.X, item.Y, _wallSets.Get(wall.WallSetKey), wall.Frame);
            return;
        }

        Sprite? sprite = ResolveSprite(map, key);
        if (sprite == null)
        {
            DrawPlainDecoration(ctx, item, px);
            return;
        }

        double cameraX = _renderCameraX, cameraY = _renderCameraY;
        Box bounds = GetDecorationSpriteBounds(item, sprite, map);
        double x = (bounds.X * px) - cameraX, y = (bounds.Y * px) - cameraY, width = bounds.Width * px, height = bounds.Height * px;
        bool here = _currentMapId == map.Id;
        // There is one, since it gave the sprite
        Tileset tileset = Js.As<Tileset>(_tilesets.Get(map.TilesetKey));

        Frames? frames = Js.FieldOf<Frames>(tileset.Frames, key);
        if (frames != null)
        {
            double tile = sprite.Sw / sprite.TilesWide;
            sprite.Sx = (frames.X + (Math.Floor(Js.Now() / frames.Ms) % frames.Count * frames.Step)) * tile;
            sprite.Sy = frames.Y * tile;
        }

        Sway? sway = Js.FieldOf<Sway>(tileset.Sway, key);
        if (sway != null && Wind.DrawSwaying(ctx, sprite, x, y, width, height, sway,
            here && map.MapKind != "Interior" ? Wind.Blow(Js.Now(), item.X, item.Y) : 0))
        {
            return;
        }

        ctx.DrawImage(sprite.Image, sprite.Sx, sprite.Sy, sprite.Sw, sprite.Sh, x, y, width, height);
        if (!here)
        {
            return;
        }

        Rows<Rows<Rows<object>>>? panes = Js.FieldOf<Rows<Rows<Rows<object>>>>(tileset.Panes, key);
        if (panes != null)
        {
            Weather.DrawPanes(ctx, panes, PaneIdOf(item), sprite, x, y, px, cameraX, cameraY);
        }

        Cinema.DrawCurtain(ctx, key, x, y, px, Js.Now());
    }

    /// <summary>What says which panes of a house are lit. One in hand has no id yet: all of those are lit alike.</summary>
    private static string PaneIdOf(Piece item) => item.Id == null ? "NaN" : item.Id + Js.Text(item.X) + Js.Text(item.Y);

    /// <summary>A piece without a picture in the tileset: its own texture, a round tree, or a box of its colour.</summary>
    private void DrawPlainDecoration(Canvas ctx, Piece item, double px)
    {
        double cameraX = _renderCameraX, cameraY = _renderCameraY;
        double x = (item.X * px) - cameraX;
        double y = (item.Y * px) - cameraY;

        Texture? texture = Js.Truthy(item.TextureUrl) ? LoadTexture(item.TextureUrl) : null;
        if (texture != null && texture.Loaded)
        {
            Photo image = Js.As<Photo>(texture.Image);
            for (double tileY = 0; tileY < item.Height; tileY++)
            {
                for (double tileX = 0; tileX < item.Width; tileX++)
                {
                    ctx.DrawTo(image, ((item.X + tileX) * px) - cameraX, ((item.Y + tileY) * px) - cameraY, px, px);
                }
            }

            return;
        }

        if (item.Kind == "Tree")
        {
            ctx.FillStyle = "#6f4f2f";
            ctx.FillRect(x + (0.38 * px), y + (0.5 * px), 0.24 * px, 0.5 * px);
            ctx.BeginPath();
            ctx.FillStyle = item.Color;
            ctx.Arc(x + (0.5 * px), y + (0.45 * px), 0.42 * px, 0, Math.PI * 2);
            ctx.Fill();
            return;
        }

        ctx.FillStyle = item.Color;
        RoundRect(ctx, x, y, item.Width * px, item.Height * px, px * 0.16, true, false);
    }

    // --- a wall ---

    /// <summary>One tile of a wall, whichever way it can: it is always drawn, so nothing is said back.</summary>
    private void DrawWallTile(Canvas ctx, Map map, double px, double tileX, double tileY, WallSet? wallSet, int frame)
    {
        if (wallSet == null || wallSet.Layout != "RoomBuilder")
        {
            Sprite? sprite = wallSet == null ? null : ResolveSprite(map, Walls.MakeKey(wallSet.Key, frame));
            if (sprite != null)
            {
                DrawSpriteAtBase(ctx, px, sprite, tileX, tileY, 1);
            }
            else
            {
                DrawWallFallback(ctx, px, tileX, tileY, wallSet, frame);
            }

            return;
        }

        Texture? texture = LoadTexture(wallSet.ImageUrl);
        if (texture == null || !texture.Loaded)
        {
            DrawWallFallback(ctx, px, tileX, tileY, wallSet, frame);
            return;
        }

        Table<int, Surface>? rendered = _wallFrames.Get(wallSet.Key);
        if (rendered == null)
        {
            rendered = new Table<int, Surface>();
            _wallFrames.Set(wallSet.Key, rendered);
        }

        Surface? image = rendered.Get(frame);
        if (image == null)
        {
            image = Surface.Offscreen(Walls.RoomWallSize, Walls.RoomWallSize + Walls.RoomWallRise);
            Walls.RenderRoomWall(image.Pen(), Js.As<Photo>(texture.Image), wallSet.OriginX, wallSet.OriginY,
                Walls.MaskForFrame(frame), Js.Or(wallSet.TopColor, "#f5f5f3"));
            rendered.Set(frame, image);
        }

        ctx.DrawTo(image, (tileX * px) - _renderCameraX, ((tileY - (Walls.RoomWallRise / Walls.RoomWallSize)) * px) - _renderCameraY,
            px, image.Height / Walls.RoomWallSize * px);
    }

    private void DrawWallFallback(Canvas ctx, double px, double tileX, double tileY, WallSet? wallSet, int frame = 46)
    {
        double x = (tileX * px) - _renderCameraX;
        double y = (tileY * px) - _renderCameraY;
        int mask = Walls.MaskForFrame(frame);
        double left = (mask & 64) != 0 ? 0 : 0.14;
        double right = (mask & 4) != 0 ? 1 : 0.86;
        double top = (mask & 1) != 0 ? 0 : 0.14;
        double bottom = (mask & 16) != 0 ? 1 : 0.72;
        ctx.Save();
        ctx.FillStyle = "rgba(6, 14, 16, 0.24)";
        ctx.FillRect(x + (left * px), y + (0.3 * px), (right - left) * px, 0.7 * px);
        ctx.FillStyle = wallSet == null ? "#758782" : Js.Or(wallSet.FaceColor, "#758782");
        ctx.FillRect(x + (left * px), y + (top * px), (right - left) * px, (bottom - top + 0.25) * px);
        ctx.FillStyle = wallSet == null ? "#c9d5cf" : Js.Or(wallSet.TopColor, "#c9d5cf");
        ctx.FillRect(x + (left * px), y + ((top - 0.18) * px), (right - left) * px, (bottom - top) * px);
        if ((mask & 16) == 0)
        {
            ctx.FillStyle = "rgba(19, 31, 34, 0.35)";
            ctx.FillRect(x + (left * px), y + ((bottom + 0.18) * px), (right - left) * px, 0.06 * px);
        }

        ctx.Restore();
    }

    // --- a building ---

    /// <summary>
    /// Prefers the authored building sprite; falls back to the blocky roof-and-wall
    /// primitive otherwise. The selection outline is drawn either way.
    /// </summary>
    private void DrawBuilding(Canvas ctx, Building building, Map map, double px, bool isSelected)
    {
        double cameraX = _renderCameraX, cameraY = _renderCameraY;
        double x = (building.X * px) - cameraX;
        double y = (building.Y * px) - cameraY;

        Sprite? sprite = ResolveSprite(map, building.SpriteKey);
        if (sprite != null)
        {
            string key = building.SpriteKey;
            Tileset tileset = Js.As<Tileset>(_tilesets.Get(map.TilesetKey));
            Frames? frames = Js.FieldOf<Frames>(tileset.Frames, key);
            if (frames != null)
            {
                sprite.Sx = (frames.X + (Math.Floor(Js.Now() / frames.Ms) % frames.Count * frames.Step)) * sprite.Sw / sprite.TilesWide;
            }

            DrawSpriteAtBase(ctx, px, sprite, building.X, building.Y, building.Height);
            y = ((building.Y + building.Height - sprite.TilesHigh) * px) - cameraY;
            if (_currentMapId == map.Id)
            {
                Rows<Rows<Rows<object>>>? panes = Js.FieldOf<Rows<Rows<Rows<object>>>>(tileset.Panes, key);
                if (panes != null)
                {
                    Weather.DrawPanes(ctx, panes, building.Id, sprite, x, y, px, cameraX, cameraY);
                }

                Cinema.DrawCanopy(ctx, key, x, y, px, Js.Now());
                Castle.DrawDoor(ctx, building, tileset.Frames, sprite, x, y, px, EnsureLocalPlayerPosition(_currentMapId), Js.Now());
            }
        }
        else
        {
            DrawPlainBuilding(ctx, building, px, x, y);
        }

        if (isSelected)
        {
            double wide = (sprite != null ? sprite.TilesWide : building.Width) * px;
            double high = (sprite != null ? sprite.TilesHigh : building.Height) * px;
            ctx.StrokeStyle = "#ffe07f";
            ctx.LineWidth = 3;
            ctx.StrokeRect(x - 2, y - 2, wide + 4, high + 4);
        }
    }

    /// <summary>A roof, a wall, a door and two windows, for a building the tileset has no picture of.</summary>
    private void DrawPlainBuilding(Canvas ctx, Building building, double px, double x, double y)
    {
        double width = building.Width * px;
        double height = building.Height * px;

        ctx.FillStyle = building.RoofColor;
        ctx.BeginPath();
        ctx.MoveTo(x - (0.2 * px), y + (0.55 * px));
        ctx.LineTo(x + (width / 2), y - (0.45 * px));
        ctx.LineTo(x + width + (0.2 * px), y + (0.55 * px));
        ctx.ClosePath();
        ctx.Fill();

        ctx.FillStyle = building.Color;
        RoundRect(ctx, x, y + (0.45 * px), width, height - (0.45 * px), px * 0.2, true, false);

        Spot entrance = GetBuildingEntrance(building);
        ctx.FillStyle = "#62462c";
        ctx.FillRect((entrance.X * px) - _renderCameraX + (0.2 * px), (entrance.Y * px) - _renderCameraY + (0.15 * px), 0.6 * px, 0.85 * px);

        ctx.FillStyle = "rgba(255,255,255,0.65)";
        ctx.FillRect(x + (width * 0.18), y + (height * 0.72), width * 0.18, height * 0.16);
        ctx.FillRect(x + (width * 0.64), y + (height * 0.72), width * 0.18, height * 0.16);
    }

    private bool IsBuildingVisible(Map map, Building building, double px)
    {
        Sprite? sprite = ResolveSprite(map, building.SpriteKey);
        double wide = sprite != null ? sprite.TilesWide : building.Width, high = sprite != null ? sprite.TilesHigh : building.Height;
        return IsVisible(px, building.X, building.Y + building.Height - high, wide, high);
    }

    private bool BuildingContainsTile(Map map, Building building, double tileX, double tileY)
    {
        Sprite? sprite = ResolveSprite(map, building.SpriteKey);
        double left = building.X;
        double right = building.X + (sprite != null ? sprite.TilesWide : building.Width);
        double bottom = building.Y + building.Height;
        double top = bottom - (sprite != null ? sprite.TilesHigh : building.Height);

        return tileX >= left && tileX < right && tileY >= top && tileY < bottom;
    }
}
