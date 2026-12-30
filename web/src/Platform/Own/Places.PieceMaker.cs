using Transpose;

namespace Village;

internal static partial class PieceMaker
{
    [Template("({ id: {id}, kind: {key}, definitionKey: {key}, x: {x}, y: {y}, width: {width}, height: {height}, zIndex: {zIndex}, color: \"#4e7a43\", textureUrl: null, blocksMovement: {blocks}, rotation: 0, ownerMemberId: null, isOwnedByLocalMember: false })")]
    public static extern Piece Make(string id, string? key, double x, double y, double? width, double? height, double zIndex, bool blocks);
}
