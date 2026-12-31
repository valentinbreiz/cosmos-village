namespace Village;

/// <summary>A piece the game puts on a map itself, with the very keys those of scene.json have.</summary>
internal static class PieceMaker
{
    public static Piece Make(string id, string? key, double x, double y, double? width, double? height, double zIndex, bool blocks, string color = "#4e7a43")
    {
        return new Piece
        {
            Id = id, Kind = key, DefinitionKey = key, X = x, Y = y, Width = Js.Sure(width), Height = Js.Sure(height), ZIndex = zIndex, Color = color,
            TextureUrl = null, BlocksMovement = blocks, Rotation = 0, OwnerMemberId = null, IsOwnedByLocalMember = false,
        };
    }
}
