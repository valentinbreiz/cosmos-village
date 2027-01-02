namespace Village;

/// <summary>
/// What one takes in the hand without opening the bag: a few places, each with a
/// thing. A thing keeps its place whatever comes and goes, for the fingers to
/// know it, and this machine remembers which. What a place had and is no longer
/// carried leaves it to the next that comes.
/// </summary>
public sealed class Pockets
{
    public const int Many = 5;
    private const string ChoiceKey = "village.pockets";

    /// <summary>By their places, "" where there is none.</summary>
    private readonly Rows<string> _things = new Rows<string>();

    public Pockets()
    {
        Rows<string> kept = Js.Split(KeptChoice.Read(ChoiceKey) ?? "", ",");
        for (int i = 0; i < Many; i++)
        {
            string key = i < kept.Count ? kept[i] : "";
            _things.Add(IsHeld(key) && !_things.Has(key) ? key : "");
        }
    }

    /// <summary>What has that place, or null.</summary>
    public string? At(int place) => place < 0 || place >= Many || _things[place] == "" ? null : _things[place];

    /// <summary>What the next place that has something has, after the one of `from`, or before it with -1: round from the last to the first. Null when there is nothing else.</summary>
    public string? Next(string? from, int way)
    {
        int at = from == null ? -1 : _things.IndexOf(from);
        // From nowhere, forward begins with the first and back with the last
        at = at < 0 && way < 0 ? 0 : at;
        for (int i = 1; i <= Many; i++)
        {
            string key = _things[(at + (way * i) + (2 * Many)) % Many];
            if (key != "" && key != from)
            {
                return key;
            }
        }

        return null;
    }

    private static bool IsHeld(string key) => Items.KindOf(key)?.Slot == "hand";

    /// <summary>`bag`: the things in it. `hand`: the one in the hand, or null, which always has a place.</summary>
    public void Settle(Rows<string> bag, string? hand)
    {
        string before = _things.Join(",");
        for (int i = 0; i < Many; i++)
        {
            if (_things[i] != hand && !bag.Has(_things[i]))
            {
                _things[i] = "";
            }
        }

        if (hand != null && IsHeld(hand))
        {
            Put(hand, true);
        }

        // What is of some use first: one seldom holds a worm
        for (int i = 0; i < bag.Count; i++)
        {
            if (Items.KindOf(bag[i])?.Use != null)
            {
                Put(bag[i], false);
            }
        }

        for (int i = 0; i < bag.Count; i++)
        {
            Put(bag[i], false);
        }

        string after = _things.Join(",");
        if (after != before)
        {
            KeptChoice.Write(ChoiceKey, after);
        }
    }

    /// <summary>In the first place that is free, or `always`: then in the last one, when none is.</summary>
    private void Put(string key, bool always)
    {
        if (!IsHeld(key) || _things.Has(key))
        {
            return;
        }

        int free = _things.IndexOf("");
        if (free >= 0)
        {
            _things[free] = key;
        }
        else if (always)
        {
            _things[Many - 1] = key;
        }
    }
}
