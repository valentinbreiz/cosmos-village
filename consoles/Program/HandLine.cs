namespace Village;

/// <summary>Over the village, at the foot of the screen: what the hand can do here, with its button, and what one feels.</summary>
internal sealed class HandLine : IHandView
{
    private readonly Caption _caption = new Caption();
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
        _caption.Draw(pen, words, false);
    }
}
