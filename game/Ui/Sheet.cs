using System;

namespace Village;

/// <summary>How large things are on a panel, in pixels of the artwork's page: two for one of its own.</summary>
public sealed class SheetSizes
{
    public readonly double Slot, Button, Gap, SlotGap;
    /// <summary>What the frame takes from the panel: at each side, over and under.</summary>
    public readonly double Side, Top, Bottom;

    private SheetSizes(double slot, double button, double gap, double slotGap, double side, double top, double bottom)
    {
        Slot = slot;
        Button = button;
        Gap = gap;
        SlotGap = slotGap;
        Side = side;
        Top = top;
        Bottom = bottom;
    }

    public static readonly SheetSizes Roomy = new SheetSizes(48, 32, 8, 4, 16, 14, 16);
    /// <summary>For a screen as low as a handheld's.</summary>
    public static readonly SheetSizes Tight = new SheetSizes(34, 26, 6, 2, 12, 10, 10);
}

/// <summary>Parts that stand together, and how.</summary>
public abstract class Block
{
    /// <summary>Which column it goes in, where there are two: 0 over both, or 1, or 2.</summary>
    public int Column;
    public readonly Rows<Part> Parts;

    protected Block(Rows<Part> parts) { Parts = parts; }

    /// <summary>Gives its parts their places, from there. How high it is.</summary>
    public abstract double Lay(Canvas pen, double left, double top, double width, SheetSizes sizes);
}

/// <summary>One after the other, and on another row when there is no more room.</summary>
public sealed class FlowBlock : Block
{
    private const double Between = 4;
    private readonly bool _isKept;

    /// <summary>`isKept`: its row is kept for it when there is nothing in it, and the panel does not grow for what comes there.</summary>
    public FlowBlock(Rows<Part> parts, bool isKept = false) : base(parts) { _isKept = isKept; }

    public override double Lay(Canvas pen, double left, double top, double width, SheetSizes sizes)
    {
        double x = left, y = top, high = _isKept ? sizes.Button : 0;
        for (int i = 0; i < Parts.Count; i++)
        {
            Part part = Parts[i];
            part.Size(pen, width, sizes);
            if (x > left && x + part.Width > left + width)
            {
                x = left;
                y += high + Between;
                high = 0;
            }

            part.X = x;
            part.Y = y;
            x += part.Width + Between;
            high = Math.Max(high, part.Height);
        }

        return y + high - top;
    }
}

/// <summary>The first at one end of the row, the last at the other.</summary>
public sealed class EndsBlock : Block
{
    public EndsBlock(Part first, Part last) : base(Rows.Of(first, last)) { }

    public override double Lay(Canvas pen, double left, double top, double width, SheetSizes sizes)
    {
        Part first = Parts[0], last = Parts[1];
        last.Size(pen, width, sizes);
        first.Size(pen, width - last.Width, sizes);
        double high = Math.Max(first.Height, last.Height);
        first.X = left;
        last.X = left + width - last.Width;
        first.Y = top + Math.Floor((high - first.Height) / 2);
        last.Y = top + Math.Floor((high - last.Height) / 2);
        return high;
    }
}

/// <summary>Slots in rows, each under the other, as many across as there is room for.</summary>
public sealed class GridBlock : Block
{
    public GridBlock(Rows<Part> parts) : base(parts) { }

    public override double Lay(Canvas pen, double left, double top, double width, SheetSizes sizes)
    {
        int across = Math.Max(1, Js.Int(Math.Floor(width / sizes.Slot)));
        double between = across == 1 ? 0 : (width - (across * sizes.Slot)) / (across - 1);
        for (int i = 0; i < Parts.Count; i++)
        {
            Part part = Parts[i];
            int column = i % across;
            part.Size(pen, sizes.Slot, sizes);
            part.X = left + Math.Round(column * (sizes.Slot + between));
            part.Y = top + ((i - column) / across * (sizes.Slot + sizes.SlotGap));
        }

        int rows = Js.Int(Math.Ceiling(Parts.Count / (double)across));
        return (rows * sizes.Slot) + (Math.Max(0, rows - 1) * sizes.SlotGap);
    }
}

/// <summary>
/// What is on a panel, as the panel describes it: rows of parts, one under the
/// other. Where the screen is too low for that, those of Aside() go beside the
/// others.
/// </summary>
public sealed class Sheet
{
    private readonly Rows<Block> _blocks = new Rows<Block>();
    private int _column;

    /// <summary>How many slots across the first column is, where there are two.</summary>
    public int Across = 5;
    /// <summary>The key of the part one is on first, with the stick or the keys, or null for the first there is.</summary>
    public string? Start;

    /// <summary>What follows goes in the first column, or in the one beside it.</summary>
    public void Main() => _column = 1;
    public void Aside() => _column = 2;

    public void Add(Block block)
    {
        block.Column = _column;
        _blocks.Add(block);
    }

    /// <summary>The parts of all of it, in their order.</summary>
    public Rows<Part> Parts()
    {
        Rows<Part> all = new Rows<Part>();
        for (int i = 0; i < _blocks.Count; i++)
        {
            all.AddAll(_blocks[i].Parts);
        }

        return all;
    }

    /// <summary>How wide the first of two columns is.</summary>
    public double FirstWide(SheetSizes sizes) => (Across * sizes.Slot) + ((Across - 1) * sizes.SlotGap);

    /// <summary>Gives each part its place, in one column or in two. How high it all is.</summary>
    public double Lay(Canvas pen, double width, SheetSizes sizes, bool two)
    {
        double between = 2 * sizes.Gap, first = two ? FirstWide(sizes) : width;
        double low = 0, lowAside = 0;
        for (int i = 0; i < _blocks.Count; i++)
        {
            Block block = _blocks[i];
            if (two && block.Column == 2)
            {
                lowAside += block.Lay(pen, first + between, lowAside, width - first - between, sizes) + sizes.Gap;
                continue;
            }

            double high = block.Lay(pen, 0, low, block.Column == 0 ? width : first, sizes);
            low += high + sizes.Gap;
            if (block.Column == 0)
            {
                low = lowAside = Math.Max(low, lowAside);
            }
        }

        return Math.Max(0, Math.Max(low, lowAside) - sizes.Gap);
    }
}
