using System;
using Transpose;

namespace Village;

public sealed partial class Engine
{
    /// <summary>What this half of the engine asks of JavaScript that Js.cs has no word for. Each is one expression.</summary>
    private static class DrawJs
    {
        /// <summary>The text, or the other one when it is empty or missing: a || b.</summary>
        [Template("({text} || {otherwise})")] public static extern string Or(string? text, string otherwise);
        /// <summary>
        /// What the windows of a piece are lit by: id + x + y, as the JavaScript
        /// adds them. The piece in hand has no id: that makes a number of it.
        /// </summary>
        [Template("({id} + {x} + {y})")] public static extern string PaneId(string id, double x, double y);
        /// <summary>The piece in hand, as a plain object with those keys alone.</summary>
        [Template("({ definitionKey: {key}, x: {x}, y: {y}, width: {width}, height: {height}, zIndex: {zIndex} })")]
        public static extern Piece InHand(string key, double x, double y, double width, double height, double zIndex);
        /// <summary>A canvas off the page, by the way that costs least where there is one.</summary>
        [Template("(typeof OffscreenCanvas !== \"undefined\" ? new OffscreenCanvas({width}, {height}) : document.createElement(\"canvas\"))")]
        public static extern Surface Offscreen(double width, double height);
        /// <summary>What a tileset has for the picture of that key, or null: book?.[key].</summary>
        [Template("{book}?.[{key}]")] public static extern T? For<T>(object? book, string key);
        [Template("{text}.split(/\\s+/)")] public static extern Rows<string> Words(string text);
    }
}
