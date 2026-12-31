using System;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>A box over the map, beside what one clicked.</summary>
internal static class FloatingBox
{
    /// <summary>Between it and the window's edge.</summary>
    private const double Edge = 8;

    /// <summary>Around `middle`, with its foot at `foot`, or its top at `under` where there is no room above. All of it on the canvas, in pixels.</summary>
    public static void Place(Dom.HTMLElement box, object canvas, double middle, double foot, double under)
    {
        double width = box.offsetWidth, height = box.offsetHeight, top = foot - height;
        Bounds room = Elements.Room(canvas);
        box.style.left = Js.Text(Js.Round(Math.Max(Edge, Math.Min(middle - (width / 2), room.Width - width - Edge)))) + "px";
        box.style.top = Js.Text(Js.Round(top >= Edge ? top : Math.Min(under, room.Height - height - Edge))) + "px";
    }
}
