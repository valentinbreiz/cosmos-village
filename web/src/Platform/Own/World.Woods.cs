using System;
using Transpose;

namespace Village;

public static partial class Woods
{
    [Template("({ id: \"forest\", kind: {key}, definitionKey: {key}, x: {x}, y: {y}, width: {width}, height: {height}, zIndex: 1, rotation: 0, color: \"#2f6f45\", textureUrl: null, blocksMovement: false, ownerMemberId: null, isOwnedByLocalMember: false })")]
    private static extern Piece Rooted(string key, double x, double y, double width, double height);
    /// <summary>One letter of a row of the ground, as text.</summary>
    [Template("{row}[{x}]")] private static extern string Mark(string row, int x);
}
