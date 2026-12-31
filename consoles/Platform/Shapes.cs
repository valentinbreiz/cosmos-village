namespace Village;

// The small shapes that are made thousands of times a second: each version makes them the way that costs it least.

public partial class Spot
{
    public static Spot Of(double x, double y) => new Spot { X = x, Y = y };
}

public partial class Box
{
    public static Box Of(double x, double y, double width, double height) => new Box { X = x, Y = y, Width = width, Height = height };
}

public static partial class Weather
{
    private sealed partial class Lit
    {
        public static Lit On(Piece piece) => Of(piece.DefinitionKey, piece.X, piece.Y, piece.Width, piece.Height);
        public static Lit Of(string key, double x, double y, double width, double height) => new Lit { DefinitionKey = key, X = x, Y = y, Width = width, Height = height };
    }
}
