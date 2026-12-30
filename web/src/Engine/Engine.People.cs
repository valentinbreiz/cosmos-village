using System;

namespace Village;

/// <summary>Whoever is on a map, their name, what they say above their head, and the joystick under a finger.</summary>
public sealed partial class Engine
{
    /// <summary>The ring of whoever has no colour of their own.</summary>
    private const string PlainAccent = "#4780d9";
    /// <summary>The joystick, in pixels: how far its knob goes, which is how large it is.</summary>
    private const double StickRadius = 46;

    // --- a member ---

    private void DrawCharacter(Canvas ctx, double px, double x, double y, string userId, string? name, string? avatarUrl, string? accentColor, bool isLocalPlayer)
    {
        double centerX = ((x + 0.5) * px) - _renderCameraX;
        double size = Items.SizeOf(userId);
        double centerY = ((y + 0.35 + (0.36 * (1 - size))) * px) - _renderCameraY;
        double radius = 0.36 * px * size;
        string accent = DrawJs.Or(accentColor, PlainAccent), ring = isLocalPlayer ? "#ffffff" : accent;
        Texture? texture = Js.Truthy(avatarUrl) ? LoadTexture(avatarUrl) : null;
        if (Ghosts.DrawHaunted(ctx, userId, texture, x, centerX, centerY, px * size))
        {
            Items.DrawWorn(ctx, userId, px * size, centerX, centerY, ring);
            DrawCharacterName(ctx, px, centerX, centerY + radius, name);
            return;
        }

        ctx.Save();
        ctx.BeginPath();
        ctx.Ellipse(centerX, centerY + (radius * 0.95), radius * 0.8, radius * 0.32, 0, 0, Math.PI * 2);
        ctx.FillStyle = "rgba(0, 0, 0, 0.28)";
        ctx.Fill();
        ctx.Restore();

        ctx.Save();
        ctx.BeginPath();
        ctx.Arc(centerX, centerY, radius, 0, Math.PI * 2);
        ctx.ClosePath();

        if (texture != null && texture.Loaded)
        {
            ctx.Clip();
            // Cover-fit so non-square avatars are cropped rather than squashed.
            Photo image = Js.As<Photo>(texture.Image);
            double wide = image.Width, high = image.Height, source = Math.Min(wide, high);
            ctx.DrawImage(image, (wide - source) / 2, (high - source) / 2, source, source, centerX - radius, centerY - radius, radius * 2, radius * 2);
        }
        else
        {
            ctx.FillStyle = accent;
            ctx.Fill();
        }

        ctx.Restore();

        ctx.BeginPath();
        ctx.Arc(centerX, centerY, radius, 0, Math.PI * 2);
        ctx.StrokeStyle = ring;
        ctx.LineWidth = Math.Max(2, px * (isLocalPlayer ? 0.07 : 0.05));
        ctx.Stroke();

        Items.DrawWorn(ctx, userId, px * size, centerX, centerY, ring);

        DrawCharacterName(ctx, px, centerX, centerY + radius, name);
    }

    private static void DrawCharacterName(Canvas ctx, double px, double centerX, double bottomY, string? name)
    {
        if (!Js.Truthy(name))
        {
            return;
        }

        double fontSize = Math.Max(9, Js.Round(px * 0.26));
        ctx.Font = "600 " + Js.Text(fontSize) + "px var(--font-family, sans-serif)";
        ctx.TextAlign = "center";
        ctx.TextBaseline = "top";

        double y = bottomY + (fontSize * 0.35);
        ctx.LineWidth = Math.Max(2, fontSize * 0.3);
        ctx.StrokeStyle = "rgba(0, 0, 0, 0.72)";
        ctx.LineJoin = "round";
        ctx.StrokeText(Js.As<string>(name), centerX, y);
        ctx.FillStyle = "#ffffff";
        ctx.FillText(Js.As<string>(name), centerX, y);

        ctx.TextAlign = "start";
        ctx.TextBaseline = "alphabetic";
    }

    // --- what they say ---

    /// <summary>
    /// Chat bubbles above whoever said them. Drawn after every character so a bubble
    /// is never hidden behind someone standing in front of the speaker.
    /// </summary>
    private void DrawBubbles(Canvas ctx, double px)
    {
        double now = Js.Now();

        Rows<string> speakers = _bubbles.Keys();
        for (int i = 0; i < speakers.Count; i++)
        {
            string userId = speakers[i];
            Rows<ChatBubble> visible = Js.As<Rows<ChatBubble>>(_bubbles.Get(userId)).Where(bubble => now - bubble.BornAt <= ChatBubbles.HoldMs + ChatBubbles.FadeMs);
            if (visible.Count == 0)
            {
                _bubbles.Drop(userId);
                continue;
            }

            _bubbles.Set(userId, visible);

            Spot? position = ResolveBubbleAnchor(userId);
            if (position == null)
            {
                continue;
            }

            // Newest stays closest to the speaker; older messages climb upward.
            double center = ((position.X + 0.5) * px) - _renderCameraX;
            double foot = ((position.Y + 0.35) * px) - _renderCameraY - (px * 0.42);
            double verticalOffset = 0;
            int newest = Js.Int(visible.Count - 1);
            for (int index = newest; index >= 0; index--)
            {
                ChatBubble bubble = visible[index];
                bool last = index == newest;
                double alpha = ChatBubbles.Alpha(now - bubble.BornAt), bottom = foot - verticalOffset;
                // With its picture, or read aloud by a piece, or in words
                double? boxHeight = Bubbles.DrawPictured(ctx, bubble.MessageId, px, center, bottom, alpha, last, WrapBubbleText);
                if (boxHeight == null)
                {
                    boxHeight = Voices.DrawSaid(ctx, userId, bubble.Text, px, center, bottom, _viewportWidth, alpha, last);
                }

                verticalOffset += (boxHeight ?? DrawBubble(ctx, px, center, bottom, bubble.Text, alpha, last)) + Math.Max(4, px * 0.12);
            }
        }
    }

    /// <summary>
    /// Bubbles follow the eased render position so they travel with the speaker
    /// rather than snapping between tiles.
    /// </summary>
    private Spot? ResolveBubbleAnchor(string userId)
    {
        string mapId = Js.As<string>(_currentMapId), localId = _localAppearance.UserId;
        if (userId == localId)
        {
            Person? player = EnsureLocalPlayerPosition(mapId);
            return player == null ? null : Seats.SeatedAt(localId, mapId, player.RenderX, player.RenderY);
        }

        Person? remote = _remotes.Get(userId);
        if (remote != null)
        {
            return Seats.SeatedAt(remote.UserId, mapId, remote.RenderX, remote.RenderY);
        }

        return Ghosts.GhostAt(userId, mapId, Js.Now()) ?? Voices.VoiceAt(userId, mapId);
    }

    /// <summary>A bubble of words, its middle at `centerX` and its foot at `bottomY`: how high it is.</summary>
    private static double DrawBubble(Canvas ctx, double px, double centerX, double bottomY, string text, double alpha, bool showTail)
    {
        double fontSize = Math.Max(10, Js.Round(px * 0.24));
        ctx.Font = "500 " + Js.Text(fontSize) + "px var(--font-family, sans-serif)";

        double paddingX = fontSize * 0.6;
        double paddingY = fontSize * 0.42;
        double maxWidth = px * 6;
        Rows<string> lines = WrapBubbleText(ctx, text, maxWidth);
        double lineHeight = fontSize * 1.25;

        double width = 0;
        for (int i = 0; i < lines.Count; i++)
        {
            width = Math.Max(width, ctx.MeasureText(lines[i]).Width);
        }

        double boxWidth = width + (paddingX * 2);
        double boxHeight = (lines.Count * lineHeight) + (paddingY * 2);

        double boxX = centerX - (boxWidth / 2);
        double boxY = bottomY - boxHeight;

        ctx.Save();
        ctx.GlobalAlpha = Math.Max(0, Math.Min(1, alpha));

        ctx.FillStyle = "rgba(16, 18, 26, 0.88)";
        ctx.StrokeStyle = "rgba(255, 255, 255, 0.18)";
        ctx.LineWidth = 1;
        RoundRect(ctx, boxX, boxY, boxWidth, boxHeight, fontSize * 0.5, true, true);

        if (showTail)
        {
            // Only the bubble nearest the avatar needs a tail; repeating tails in
            // the stack makes the older cards look like speech from empty space.
            ctx.BeginPath();
            ctx.MoveTo(centerX - (fontSize * 0.32), boxY + boxHeight);
            ctx.LineTo(centerX, boxY + boxHeight + (fontSize * 0.45));
            ctx.LineTo(centerX + (fontSize * 0.32), boxY + boxHeight);
            ctx.ClosePath();
            ctx.Fill();
        }

        ctx.FillStyle = "#f2f4f8";
        ctx.TextAlign = "center";
        ctx.TextBaseline = "top";
        for (int i = 0; i < lines.Count; i++)
        {
            ctx.FillText(lines[i], centerX, boxY + paddingY + (i * lineHeight));
        }

        ctx.TextAlign = "start";
        ctx.TextBaseline = "alphabetic";
        ctx.Restore();
        return boxHeight;
    }

    private static Rows<string> WrapBubbleText(Canvas ctx, string text, double maxWidth)
    {
        Rows<string> words = DrawJs.Words(text);
        Rows<string> lines = new Rows<string>();
        string current = "";

        for (int i = 0; i < words.Count; i++)
        {
            string word = words[i], candidate = current != "" ? current + " " + word : word;
            if (current != "" && ctx.MeasureText(candidate).Width > maxWidth)
            {
                lines.Add(current);
                current = word;
            }
            else
            {
                current = candidate;
            }
        }

        if (current != "")
        {
            lines.Add(current);
        }

        // Three lines is plenty for a glance; the channel holds the rest.
        return lines.Slice(0, 3);
    }

    // --- the joystick ---

    /// <summary>
    /// The resting affordance for touch players. The floating stick has always
    /// worked from any touch, but nothing on screen said so; this ghost is the
    /// "there is a joystick" signal, and touching it anchors the stick in place.
    /// </summary>
    private void DrawTouchStickGhost(Canvas ctx)
    {
        Spot anchor = GetTouchStickAnchor();
        double x = anchor.X, y = anchor.Y;

        ctx.Save();
        ctx.GlobalAlpha = 0.3;

        ctx.BeginPath();
        ctx.Arc(x, y, StickRadius, 0, Math.PI * 2);
        ctx.FillStyle = "rgba(10, 12, 18, 0.55)";
        ctx.Fill();
        ctx.LineWidth = 2;
        ctx.StrokeStyle = "rgba(255, 255, 255, 0.55)";
        ctx.Stroke();

        ctx.BeginPath();
        ctx.Arc(x, y, StickRadius * 0.4, 0, Math.PI * 2);
        ctx.FillStyle = "rgba(255, 255, 255, 0.6)";
        ctx.Fill();

        // Four direction ticks so it reads as a movement control at a glance.
        ctx.FillStyle = "rgba(255, 255, 255, 0.65)";
        const double Out = StickRadius - 11;
        DrawStickTick(ctx, x, y - Out, 0);
        DrawStickTick(ctx, x + Out, y, Math.PI / 2);
        DrawStickTick(ctx, x, y + Out, Math.PI);
        DrawStickTick(ctx, x - Out, y, -Math.PI / 2);

        ctx.Restore();
    }

    private static void DrawStickTick(Canvas ctx, double x, double y, double turned)
    {
        ctx.Save();
        ctx.Translate(x, y);
        ctx.Rotate(turned);
        ctx.BeginPath();
        ctx.MoveTo(0, -5.0);
        ctx.LineTo(5, 3);
        ctx.LineTo(-5.0, 3);
        ctx.ClosePath();
        ctx.Fill();
        ctx.Restore();
    }

    /// <summary>
    /// The on-screen stick, drawn only while a finger is down. Positions are in
    /// viewport space rather than world space so it does not scroll with the camera.
    /// </summary>
    private void DrawTouchStick(Canvas ctx)
    {
        if (_build.Enabled)
        {
            return;
        }

        TouchState touch = _touch;
        if (!touch.Active || !touch.Moved)
        {
            if (_showTouchControls && !touch.Active && !_pinch.Active)
            {
                DrawTouchStickGhost(ctx);
            }

            return;
        }

        Transpose.Core.dom.DOMRect rect = Js.As<Transpose.Core.dom.DOMRect>(_element.getBoundingClientRect());
        double originX = touch.OriginX - rect.left;
        double originY = touch.OriginY - rect.top;

        double distance = Math.Min(StickRadius, Js.Hypot(touch.Dx, touch.Dy));
        double angle = Math.Atan2(touch.Dy, touch.Dx);
        double knobX = originX + (Math.Cos(angle) * distance);
        double knobY = originY + (Math.Sin(angle) * distance);

        ctx.Save();
        ctx.GlobalAlpha = 0.5;

        ctx.BeginPath();
        ctx.Arc(originX, originY, StickRadius, 0, Math.PI * 2);
        ctx.FillStyle = "rgba(10, 12, 18, 0.5)";
        ctx.Fill();
        ctx.LineWidth = 2;
        ctx.StrokeStyle = "rgba(255, 255, 255, 0.5)";
        ctx.Stroke();

        ctx.BeginPath();
        ctx.Arc(knobX, knobY, StickRadius * 0.42, 0, Math.PI * 2);
        ctx.FillStyle = "rgba(255, 255, 255, 0.85)";
        ctx.Fill();

        ctx.Restore();
    }
}
