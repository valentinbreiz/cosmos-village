using System;

namespace Village;

/// <summary>Over the village, at the foot of the screen: what the hand can do here, with its button, and what one feels.</summary>
internal sealed class HandLine : IHandView
{
    private const string Ground = "rgba(45, 43, 60, 0.8)";
    private BagKeeper? _bag;

    /// <summary>`button`: the one that picks up and uses.</summary>
    public HandLine(string button) { TakeKey = UseKey = button; }

    public string TakeKey { get; }
    public string UseKey { get; }

    public void Serve(BagKeeper bag) => _bag = bag;

    /// <summary>It is drawn at each frame, with the village under it.</summary>
    public void Draw() { }

    public void Draw(Canvas pen)
    {
        string words = _bag == null || !_bag.IsOffered ? "" : (_bag.DeedLabel ?? "") + (_bag.DeedLabel != null && _bag.Feelings != "" ? "   " : "") + _bag.Feelings;
        if (words == "")
        {
            return;
        }

        double scale = Math.Max(1, Math.Floor(Stage.Box.Height / 270));
        pen.Save();
        pen.Scale(scale, scale);
        pen.Font = Skin.Font;
        pen.TextAlign = "left";
        pen.TextBaseline = "alphabetic";
        double wide = Math.Ceiling(pen.MeasureText(words).Width) + 16, left = Math.Floor(((Stage.Box.Width / scale) - wide) / 2), top = Math.Floor(Stage.Box.Height / scale) - 32;
        pen.FillStyle = Ground;
        pen.FillRect(left, top, wide, 24);
        Skin.Write(pen, words, left + 8, top + 4, Skin.Light);
        pen.Restore();
    }
}
