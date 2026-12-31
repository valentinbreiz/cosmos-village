using System;

namespace Village;

// What one does with a thing
public static partial class Items
{
    // At which distance of a fire or a fountain one is told what to do there, in
    // tiles. The server allows a little more
    private const double AtHand = 2;
    // Of the racks of rods members put anywhere, none is by the pond but the one the forest was made with
    private const string Rack = "forest.fishing";

    /// <summary>What two things one has make: the thing, or null. `part` is the one looked at.</summary>
    public static string? MadeOf(string part, Table<string, double> bag, Outfit? on = null)
    {
        Rows<string> made = Js.Keys(s_makes);
        for (int i = 0; i < made.Count; i++)
        {
            Rows<string> parts = Js.Field<Rows<string>>(s_makes, made[i]);
            if (parts.Has(part) && parts.All(key => bag.Has(key) || (on != null && on.Hand == key)))
            {
                return made[i];
            }
        }

        return null;
    }

    private static Piece? Nearest(Rows<Piece> pieces, Rows<string> starts, double x, double y)
    {
        Piece? best = null;
        double least = 0;
        for (int i = 0; i < pieces.Count; i++)
        {
            Piece piece = pieces[i];
            if (!Meant(piece, starts))
            {
                continue;
            }

            double far = Outside(x, piece.X, piece.Width) + Outside(y, piece.Y, piece.Height);
            if (far <= AtHand && (best == null || far < least))
            {
                least = far;
                best = piece;
            }
        }

        return best;
    }

    private static double Outside(double at, double from, double size) => Math.Max(Math.Max(from - at, at - (from + size - 1)), 0);

    private static bool Meant(Piece piece, Rows<string> starts)
    {
        for (int i = 0; i < starts.Count; i++)
        {
            if (Js.Starts(piece.DefinitionKey, starts[i]))
            {
                return Js.Truthy(piece.Rooted) || !Js.Starts(piece.DefinitionKey, Rack);
            }
        }

        return false;
    }

    /// <summary>The words of the button: a chef grills two.</summary>
    private static string LabelOf(ThingUse use, string key, Table<string, double> bag, Outfit on)
    {
        double many = (bag.Has(key) ? bag.Get(key) : 0) + (on.Hand == key ? 1 : 0);
        return use.Do == "grill" && Js.Field<string>(s_powers, on.Head) == "grill" && many > 1 ? "Grill two fish" : use.Label;
    }

    /// <summary>What the player does with what is in their hand, where they stand, or null. `pieces`: the furniture of the map.</summary>
    public static Deed? DeedInHand(Table<string, double> bag, Outfit on, Rows<Piece> pieces, double x, double y)
    {
        ThingUse? use = KindOf(on.Hand)?.Use;
        if (use == null)
        {
            return null;
        }

        Piece? piece = use.At.Count > 0 ? Nearest(pieces, use.At, x, y) : null;
        return use.At.Count > 0 && piece == null ? null : new Deed { Key = on.Hand, Label = LabelOf(use, on.Hand, bag, on), Piece = piece };
    }

    /// <summary>
    /// What the player does at a piece they click on with what they carry, or
    /// why it is not done, or null when nothing of it is for that piece. What
    /// they hold comes first. A bucket in the bag does not take the place of
    /// what one does at a fountain.
    /// </summary>
    public static Deed? DeedAt(Piece piece, Table<string, double> bag, Outfit on)
    {
        bool rack = Js.Starts(piece.DefinitionKey, Rack);
        Rows<string> keys = bag.Keys();
        for (int i = -1; i < keys.Count; i++)
        {
            string? key = i < 0 ? on.Hand : keys[i];
            ThingUse? use = KindOf(key)?.Use;
            if (use == null || !Meant(piece, use.At) || (use.Do == "fill" && on.Hand != key))
            {
                continue;
            }

            return new Deed { Key = key, Label = LabelOf(use, key, bag, on), Hold = use.Held && on.Hand != key };
        }

        if (!rack)
        {
            return null;
        }

        return new Deed { Label = "Fish", Not = Js.Truthy(piece.Rooted) ? "You need a fishing rod: a stick and a rope make one." : "No fish here: there is a pond in the forest." };
    }
}
