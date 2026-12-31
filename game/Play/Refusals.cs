namespace Village;

/// <summary>Why something was not done, by the name the live server (live.py) gives it. An error there is no word of is an answer that did not come.</summary>
public static class Refusals
{
    private const string Unreachable = "unreachable";
    private const string NoAnswer = "No answer: try again in a moment.", TooFast = "Too fast: wait a moment.",
        NotKept = "The village could not keep that: nothing changed.", LostSight = "The village lost sight of you: take a step, then try again.",
        BagFull = "Your bag is full: lay something down first.", StackFull = "Your bag holds no more of those.";

    /// <summary>A piece was not placed, moved or removed.</summary>
    public static readonly Phrases Furnish = new Phrases(Rows.Of(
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
        "slow down", TooFast,
        "not kept", NotKept,
        Unreachable, NoAnswer), Unreachable);

    /// <summary>A house was not built. For the rest, Furnish has the words: see WhyNotBuilt.</summary>
    public static readonly Phrases Build = new Phrases(Rows.Of(
        "refused", "You may not build in this village.",
        "parcel", "A house goes on your own parcel.",
        "house", "A house stands there already: take it down first.",
        "unknown", "There is no such house.",
        "standing", "Press Done, then click on the house to take it down.",
        "outside", "It does not fit there.",
        "way", "Something stands before its door: take that away, or put it elsewhere."));

    /// <summary>Nothing was painted. For the rest, Furnish has the words: see WhyNotPainted.</summary>
    private static readonly Phrases s_paint = new Phrases(Rows.Of(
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

    /// <summary>One did not sit.</summary>
    public static readonly Phrases Sit = new Phrases(Rows.Of(
        "taken", "Somebody was faster: that seat is taken.",
        "far", "You cannot get to it from here.",
        "unknown", "That piece is no longer there.",
        "lost", LostSight,
        "slow down", TooFast,
        Unreachable, NoAnswer), Unreachable);

    /// <summary>Something was not picked up, laid down, used or put on.</summary>
    public static readonly Phrases Carry = new Phrases(Rows.Of(
        "gone", "Somebody was faster: it is gone.",
        "far", "You cannot get to it from here.",
        "full", BagFull,
        "stack", StackFull,
        "laid", "Too much of yours lies about already: pick some up first.",
        "crowded", "Too much lies about here already.",
        "unknown", "You no longer have that.",
        "refused", "You may not carry anything in this village.",
        "lost", LostSight,
        "hand", "Take it in your hand first.",
        "place", "Not here.",
        "hard", "The ground is too hard here: try grass or earth.",
        "theirs", "This land is not yours.",
        "taken", "No room here: take a step.",
        "tired", "Enough holes for now: yours fill up in a few minutes.",
        "dry", "No flower here waits for water: plant one first.",
        "weak", "A ghost cannot do that: eat something first.",
        "slow down", TooFast,
        "not kept", NotKept,
        Unreachable, NoAnswer), Unreachable);

    /// <summary>Nothing came of what one did with an animal.</summary>
    public static readonly Phrases Tend = new Phrases(Rows.Of(
        "far", "It is too far away.",
        "away", "It is gone.",
        "scared", "It is scared: leave it alone for a moment.",
        "asleep", "It is not to be disturbed now.",
        "fed", "It is not hungry.",
        "later", "Not again so soon.",
        "wary", "It does not know you yet: feed it first.",
        "nothing", "You have nothing it likes.",
        "full", BagFull,
        "stack", StackFull,
        "refused", "You may not do that in this village.",
        "lost", LostSight,
        "slow down", TooFast,
        "not kept", NotKept,
        Unreachable, NoAnswer), Unreachable);

    /// <summary>A parcel was not claimed, or not given back, or its house not taken down.</summary>
    public static readonly Phrases Claim = new Phrases(Rows.Of(
        "taken", "Somebody was faster: it is taken.",
        "one", "You have a parcel already.",
        "refused", "You may not do that in this village.",
        "unknown", "Nobody has it any more.",
        "not kept", NotKept,
        "slow down", TooFast,
        Unreachable, NoAnswer), Unreachable);

    /// <summary>A room was not linked to a building.</summary>
    public static readonly Phrases Link = new Phrases(Rows.Of(
        "refused", "You may no longer change rooms here.",
        "unknown", "That room is no longer one of the community's.",
        "not kept", NotKept,
        "slow down", TooFast,
        Unreachable, "No answer from the chat's server: try again."), Unreachable);

    public static string WhyNotBuilt(string? error) => Build.Find(error) ?? Furnish.Of(error);
    public static string WhyNotPainted(string? error) => s_paint.Find(error) ?? Furnish.Of(error);
}
