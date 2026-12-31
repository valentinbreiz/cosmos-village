namespace Village;

/// <summary>A canvas off the page with what one draws on it with, kept from one picture to the next.</summary>
internal sealed class WorldSheet
{
    public readonly Surface Canvas;
    public readonly Canvas Ctx;

    public WorldSheet(double width, double height)
    {
        Canvas = WorldPage.Offscreen(width, height);
        Ctx = Canvas.Pen();
    }
}
