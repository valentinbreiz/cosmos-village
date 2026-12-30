using System;

namespace Village;

/// <summary>
/// What the pictures of a pigeon do not show (fauna-pigeon.js): that it eats.
///
/// Crumbs lie before its feet and go one after another. Its own picture nods
/// enough for that. Its hops are the system's (Animals.Look, `Hop`), and what
/// is read when one pets it is said by fauna/pigeon.py: nothing is drawn for
/// it.
/// </summary>
internal sealed class Pigeon : AnimalScript
{
    /// <summary>How long the food takes from a hand to the ground, when the first crumb goes, and each after it (ms).</summary>
    private const double Lands = 260, First = 1100, Each = 620;

    private static readonly Rows<string> s_bread = Rows.Of("#e8b36a", "#c98a45"), s_donut = Rows.Of("#f0a6c0", "#c98a45");
    /// <summary>Where each falls, in pixels of the artwork, in the order they are eaten.</summary>
    private static readonly Rows<double> s_lieX = Rows.Of(-1.0, 4.0, -5.0, 2.0, -3.0), s_lieY = Rows.Of(2.0, 1.0, 1.0, 3.0, 3.0);

    internal Pigeon() : base(true, 3800)
    {
    }

    public override void Tend(AnimalPen pen, AnimalSeen state, Animal one, Tended deed, double since)
    {
        if (deed.Do != "feed" || since < Lands)
        {
            return;
        }

        Rows<string> colours = deed.Key == "donut" ? s_donut : s_bread;
        double eaten = Math.Floor((since - First) / Each) + 1;
        for (int n = 0; n < s_lieX.Count; n++)
        {
            if (n >= eaten)
            {
                pen.Dot(s_lieX[n], s_lieY[n], 1, 1, colours[n % 2]);
            }
        }
    }
}
