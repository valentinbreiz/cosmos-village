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

    /// <summary>Whether a card has its name under its picture.</summary>
    public bool HasNames => this != Tight;
}

/// <summary>Parts that stand together, and how.</summary>
public abstract class Block
{
    /// <summary>Between two parts of a row.</summary>
    protected const double Between = 4;
    /// <summary>Which column it goes in, where there are two: 0 over both, or 1, or 2.</summary>
    public int Column;
    /// <summary>It is looked at a part at a time, under what stays; it is there only where there are two columns.</summary>
    internal bool Rolls, IsForTwo;
    /// <summary>It stays under what rolls, over the whole width.</summary>
    internal bool IsFoot;
    /// <summary>How far down is seen without rolling.</summary>
    internal double Floor;
    public readonly Rows<Part> Parts;

    protected Block(Rows<Part> parts) { Parts = parts; }

    /// <summary>Gives its parts their places, from there. How high it is.</summary>
    public abstract double Lay(Canvas pen, double left, double top, double width, SheetSizes sizes);
}

/// <summary>One after the other, and on another row when there is no more room.</summary>
public sealed class FlowBlock : Block
{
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

/// <summary>One at the end of the row, and what is before it at its beginning.</summary>
public sealed class EndsBlock : Block
{
    public EndsBlock(Rows<Part> first, Part last) : base(first)
    {
        Parts.Add(last);
    }

    public override double Lay(Canvas pen, double left, double top, double width, SheetSizes sizes)
    {
        Part last = Parts.Last();
        last.Size(pen, width, sizes);
        double high = last.Height, x = left;
        for (int i = 0; i < Parts.Count - 1; i++)
        {
            Parts[i].Size(pen, width - last.Width - Between, sizes);
            Parts[i].X = x;
            x += Parts[i].Width + Between;
            high = Math.Max(high, Parts[i].Height);
        }

        last.X = left + width - last.Width;
        for (int i = 0; i < Parts.Count; i++)
        {
            Parts[i].Y = top + Math.Floor((high - Parts[i].Height) / 2);
        }

        return high;
    }
}

/// <summary>Rows of which each takes the whole width, its parts as wide as each other.</summary>
public sealed class ShareBlock : Block
{
    private readonly Rows<Rows<Part>> _rows;

    public ShareBlock(Rows<Rows<Part>> rows) : base(new Rows<Part>())
    {
        _rows = rows;
        for (int i = 0; i < rows.Count; i++)
        {
            Parts.AddAll(rows[i]);
        }
    }

    public override double Lay(Canvas pen, double left, double top, double width, SheetSizes sizes)
    {
        double y = top;
        for (int row = 0; row < _rows.Count; row++)
        {
            Rows<Part> parts = _rows[row];
            double each = (width + Between) / parts.Count, high = 0;
            for (int i = 0; i < parts.Count; i++)
            {
                double from = Math.Round(i * each), wide = Math.Round((i + 1) * each) - Between - from;
                parts[i].Size(pen, wide, sizes);
                parts[i].X = left + from;
                parts[i].Y = y;
                parts[i].Width = wide;
                high = Math.Max(high, parts[i].Height);
            }

            y += high + Between;
        }

        return y - Between - top;
    }
}

/// <summary>Cards in rows, as many across as there is room for, a row as high as the highest of it.</summary>
public sealed class CardsBlock : Block
{
    /// <summary>The least a card with a name is wide.</summary>
    private const double Named = 84;

    public CardsBlock(Rows<Part> cards) : base(cards) { }

    private static int AcrossOf(double width, double each, double gap) => Math.Max(1, Js.Int(Math.Floor((width + gap) / (each + gap))));

    public override double Lay(Canvas pen, double left, double top, double width, SheetSizes sizes)
    {
        // Without names they are slots, or twice as large where all of them ask for it, or are seen at once all the same
        double gap = sizes.HasNames ? Between : sizes.SlotGap, twice = (2 * sizes.Slot) + gap;
        double tall = Math.Ceiling(Parts.Count / (double)AcrossOf(width, twice, gap)) * (twice + gap);
        bool large = tall - gap <= Floor - top || Parts.All(part => Js.As<CardPart>(part).IsLarge);
        double least = sizes.HasNames ? Named : large ? twice : sizes.Slot;
        int across = AcrossOf(width, least, gap);
        double each = sizes.HasNames ? (width + gap) / across : least + gap, y = top;
        for (int from = 0; from < Parts.Count; from += across)
        {
            int to = Math.Min(Parts.Count, from + across);
            double high = 0;
            for (int i = from; i < to; i++)
            {
                double x = Math.Round((i - from) * each);
                Parts[i].Size(pen, Math.Round((i - from + 1) * each) - gap - x, sizes);
                Parts[i].X = left + x;
                Parts[i].Y = y;
                high = Math.Max(high, Parts[i].Height);
            }

            for (int i = from; i < to; i++)
            {
                Parts[i].Height = high;
            }

            y += high + gap;
        }

        return Math.Max(0, y - gap - top);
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
/// others. What does not fit in any way is looked at a part at a time: all of it,
/// or what Roll() says, under the rest.
/// </summary>
public sealed class Sheet
{
    /// <summary>The least of what rolls that is to be seen at once: under that, all rolls.</summary>
    private const double LeastSeen = 100;

    private readonly Rows<Block> _blocks = new Rows<Block>();
    private int _column;
    private bool _rolls, _isFoot;
    private Rows<Part> _foot = new Rows<Part>();

    /// <summary>How many slots across the first column is, where there are two.</summary>
    public int Across = 5;
    /// <summary>And how many in a room that is wide and too low for that, or 0 when it is never more.</summary>
    public int Broad;
    /// <summary>How wide it is in one column, or 0 for as wide as any: a box beside what it is of hides less of the map.</summary>
    public double Narrow;
    /// <summary>The key of the part one is on first, with the stick or the keys, or null for the first there is.</summary>
    public string? Start;
    /// <summary>It takes all the height there is; it is in two columns of small things wherever that goes.</summary>
    public bool Fills, IsTight;
    /// <summary>The last of what rolls is what one came for, as in a talk: it is in sight first, and stays so as more comes.</summary>
    public bool IsFromEnd;

    /// <summary>What follows goes in the first column, or in the one beside it.</summary>
    public void Main() => _column = 1;
    public void Aside() => _column = 2;

    /// <summary>What follows is what rolls. The last of its column.</summary>
    public void Roll() => _rolls = true;

    /// <summary>What follows stays at the foot of the panel, whatever rolls over it.</summary>
    public void Foot()
    {
        _isFoot = true;
        _rolls = false;
        _column = 0;
    }

    public void Add(Block block)
    {
        block.Column = _column;
        block.Rolls = _rolls;
        block.IsFoot = _isFoot;
        _blocks.Add(block);
    }

    /// <summary>For the room there is under the first column, where there are two.</summary>
    public void AddBeside(Block block)
    {
        block.IsForTwo = true;
        Add(block);
    }

    // --- as it was laid last ---

    /// <summary>The parts of it that are there, in their order.</summary>
    public Rows<Part> Parts { get; private set; } = new Rows<Part>();
    /// <summary>How high all of it is; where what rolls begins, and how high that is.</summary>
    public double High { get; private set; }
    public double RollTop { get; private set; }
    public double RollHigh { get; private set; }
    /// <summary>What the foot takes under what rolls.</summary>
    public double FootHigh { get; private set; }
    /// <summary>The least height it is good with.</summary>
    public double Least { get; private set; }

    /// <summary>How wide the first of two columns is.</summary>
    public double FirstWide(SheetSizes sizes) => (Across * sizes.Slot) + ((Across - 1) * sizes.SlotGap);

    /// <summary>Gives each part its place in that room, in one column or in two. `stays`: what does not roll stays in sight.</summary>
    public void Lay(Canvas pen, double width, double height, SheetSizes sizes, bool two, bool stays)
    {
        Parts = new Rows<Part>();
        _foot = new Rows<Part>();
        FootHigh = 0;
        double between = 2 * sizes.Gap, first = two ? FirstWide(sizes) : width;
        double low = 0, lowAside = 0, still = 0, rolled = 0;
        double? begins = null;
        for (int i = 0; i < _blocks.Count; i++)
        {
            Block block = _blocks[i];
            if (block.IsForTwo && !two)
            {
                continue;
            }

            if (stays && block.IsFoot)
            {
                // From the top of the foot: Stand puts it where that is
                FootHigh += sizes.Gap;
                FootHigh += block.Lay(pen, 0, FootHigh, width, sizes);
                for (int n = 0; n < block.Parts.Count; n++)
                {
                    block.Parts[n].IsFoot = true;
                }

                _foot.AddAll(block.Parts);
                continue;
            }

            block.Floor = stays ? height : 0;
            bool aside = two && block.Column == 2, rolls = !stays || block.Rolls;
            double top = aside ? lowAside : low;
            double end = top + block.Lay(pen, aside ? first + between : 0, top, aside ? width - first - between : block.Column == 0 ? width : first, sizes);
            if (rolls)
            {
                begins ??= stays ? top : 0;
                rolled = Math.Max(rolled, end);
            }
            else
            {
                still = Math.Max(still, end);
            }

            if (aside)
            {
                lowAside = end + sizes.Gap;
            }
            else
            {
                low = end + sizes.Gap;
            }

            if (block.Column == 0)
            {
                low = lowAside = Math.Max(low, lowAside);
            }

            for (int n = 0; n < block.Parts.Count; n++)
            {
                block.Parts[n].Rolls = rolls;
                Parts.Add(block.Parts[n]);
            }
        }

        RollTop = begins ?? 0;
        RollHigh = Math.Max(0, rolled - RollTop);
        Parts.AddAll(_foot);
        High = Math.Max(still, rolled) + FootHigh;
        Least = stays && _blocks.Any(block => block.Rolls) ? Math.Max(still, RollTop + Math.Min(RollHigh, LeastSeen)) + FootHigh : High;
    }

    /// <summary>The panel is that high inside: the foot goes to the end of it.</summary>
    public void Stand(double high)
    {
        for (int i = 0; i < _foot.Count; i++)
        {
            _foot[i].Y += high - FootHigh;
        }
    }
}
