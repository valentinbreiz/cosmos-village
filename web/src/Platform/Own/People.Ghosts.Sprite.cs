using System;
using Transpose;

namespace Village;

public static partial class Ghosts
{
    /// <summary>A canvas off the page, made where a browser has them.</summary>
    private static class Offscreen
    {
        [Template("(typeof OffscreenCanvas !== \"undefined\")")] public static extern bool Is();
        [Template("new OffscreenCanvas({width}, {height})")] public static extern Surface Make(double width, double height);
    }
}
