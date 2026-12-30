using Transpose;

namespace Village;

/// <summary>What the panel says.</summary>
public sealed partial class Palette
{
    /// <summary>The engine's names of the tools, and what is said of each.</summary>
    private static readonly Table<string, string> s_hints = Words(Rows.Of(
        "Pan", "Choose a piece, then click where it goes. Drag the map to look around.",
        "Furnish", "Click where it goes. Hold Space and drag to look around.",
        "Move", "Click a piece, then where it goes. Escape lets go of it.",
        "Erase", "Click a piece or a wall to remove it.",
        "Paint", "Click or drag to paint. Hold Shift and drag for a rectangle.",
        "Walls", "Click or drag to build. Hold Shift and drag for four walls."));

    /// <summary>With a finger there is no Space, no Escape and no pointer to follow.</summary>
    private static readonly Table<string, string> s_touched = Words(Rows.Of(
        "Pan", "Choose a piece, then tap where it goes. Drag the map to look around.",
        "Furnish", "Tap where it goes.",
        "Move", "Tap a piece, then where it goes.",
        "Erase", "Tap a piece or a wall to remove it.",
        "Paint", "Tap or drag to paint. Press Look to move the map.",
        "Walls", "Tap or drag to build. Press Look to move the map."));

    /// <summary>The tools that paint: what the server calls it.</summary>
    private static readonly Table<string, string> s_paints = Words(Rows.Of("Paint", "ground", "Walls", "walls"));

    /// <summary>And how the list is named.</summary>
    private static readonly Table<string, string> s_lists = Words(Rows.Of("Paint", "Grounds", "Walls", "Walls"));

    /// <summary>Why a piece was not placed, moved or removed (live.py): NOT_DONE. See WhyNot.</summary>
    public static readonly Table<string, string> NotDone = Words(Rows.Of(
        "refused", "You may not furnish this village.",
        "unknown", "That piece is no longer there.",
        "fixed", "Only furniture and walls can be removed.",
        "outside", "It does not fit on the map.",
        "taken", "There is something there already.",
        "people", "Somebody stands there.",
        "way", "That would block the way in.",
        "desk", "That goes on a desk or a table.",
        "loaded", "Something stands on it: take that away first.",
        "seated", "Somebody sits on it.",
        "full", "This place holds no more furniture.",
        "parcel", "Somebody has that parcel: only they furnish it.",
        "rooted", "That belongs to this place: it stays there.",
        "closed", "Nobody furnishes this place: it stays as it is.",
        "home", "Only whoever lives here furnishes this house.",
        "empty", "Nobody lives here: claim the parcel to furnish its house.",
        "free", "Nobody has that parcel yet: claim it to furnish it.",
        "lost", "The village lost sight of you: close this and take a step.",
        "slow down", "Too fast: wait a moment.",
        "not kept", "The village could not keep that: nothing changed.",
        "unreachable", "No answer: try again in a moment."));

    /// <summary>Why a house was not built (live.py). For the rest, NotDone has the words.</summary>
    private static readonly Table<string, string> s_notBuilt = Words(Rows.Of(
        "refused", "You may not build in this village.",
        "parcel", "A house goes on your own parcel.",
        "house", "A house stands there already: take it down first.",
        "unknown", "There is no such house.",
        "standing", "Press Done, then click on the house to take it down.",
        "outside", "It does not fit there.",
        "way", "Something stands before its door: take that away, or put it elsewhere."));

    /// <summary>Why nothing was painted (live.py). For the rest, NotDone has the words.</summary>
    private static readonly Table<string, string> s_notPainted = Words(Rows.Of(
        "refused", "You may not paint this village.",
        "unknown", "That is no longer there.",
        "long", "That is too much at once: paint it in parts.",
        "outer", "The walls around a room stay. You may change their style.",
        "people", "Somebody stands there, or could not get out.",
        "parcel", "Somebody has that parcel: only they paint it.",
        "home", "Only whoever lives here paints this house.",
        "closed", "Nobody paints this place: it stays as it is.",
        "empty", "Nobody lives here: claim the parcel to paint its house.",
        "free", "Nobody has that parcel yet: claim it to paint it.",
        "manager", "You paint your own parcel, and the house on it."));

    /// <summary>Why a piece was not placed, moved or removed, in words. An error there is no word of is an answer that did not come.</summary>
    public static string WhyNot(string? error) => Said(NotDone, error) ?? Word(NotDone, "unreachable");

    /// <summary>Why a house was not built.</summary>
    private static string WhyNotBuilt(string? error) => Said(s_notBuilt, error) ?? WhyNot(error);

    /// <summary>Why a stroke, or the removal of a wall, was refused.</summary>
    private static string Why(string? error) => Said(s_notPainted, error) ?? WhyNot(error);

    private static string? Said(Table<string, string> words, string? name) => name == null ? null : words.Get(name);

    /// <summary>One there is for sure.</summary>
    [Template("{words}.get({name})")] private static extern string Word(Table<string, string> words, string name);

    private static Table<string, string> Words(Rows<string> pairs)
    {
        Table<string, string> words = new Table<string, string>();
        for (int i = 0; i < pairs.Count; i += 2)
        {
            words.Set(pairs[i], pairs[i + 1]);
        }

        return words;
    }
}
