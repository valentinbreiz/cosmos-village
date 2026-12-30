namespace Village;

// What the page says, by what happened
public sealed partial class Host
{
    /// <summary>What a guest reads beside the zoom, and why they are one: [words, why]. The token on the map already says "Guest".</summary>
    private static readonly Table<string, Rows<string>> s_guest = Guest();
    /// <summary>What stands in the place of the room for whoever is not there as a member.</summary>
    private static readonly Table<string, string> s_alone = Alone();
    /// <summary>What the page says of its connection to the live server, when it is not live.</summary>
    private static readonly Table<string, string> s_live = Waiting();
    /// <summary>Why the room of a map shows nothing.</summary>
    private static readonly Table<string, string> s_room = Shut();
    private static readonly Table<string, string> s_notSent = NotSent();
    /// <summary>What a paste came to, when it is not one picture ready to be sent.</summary>
    private static readonly Table<string, string> s_notHeld = NotHeld();
    /// <summary>Why a room was not linked.</summary>
    private static readonly Table<string, string> s_notLinked = NotLinked();
    /// <summary>Why a parcel was not claimed, or not given back, or its house not taken down.</summary>
    private static readonly Table<string, string> s_notClaimed = NotClaimed();

    private static Table<string, Rows<string>> Guest()
    {
        Table<string, Rows<string>> words = new Table<string, Rows<string>>();
        words.Set("guest", Rows.Of("Sign in", "Signed in to the chat, you walk here under your own name."));
        words.Set("refused", Rows.Of("Sign in again", "The chat no longer accepts the session kept in this browser."));
        words.Set("unreachable", Rows.Of("chat unreachable", "The chat's server did not answer. Reload the page to ask again."));
        return words;
    }

    private static Table<string, string> Alone()
    {
        Table<string, string> words = new Table<string, string>();
        words.Set("guest", "Sign in to the chat to meet the others here and talk with them.");
        words.Set("refused", "Sign in to the chat again to meet the others here.");
        words.Set("unreachable", "The chat's server did not answer: you walk alone for now.");
        return words;
    }

    private static Table<string, string> Waiting()
    {
        Table<string, string> words = new Table<string, string>();
        words.Set("connecting", "Looking for the others…");
        words.Set("offline", "Connection lost. Trying again…");
        words.Set("elsewhere", "The village is open in another tab or window.");
        words.Set("refused", "The village could not check who you are.");
        return words;
    }

    private static Table<string, string> Shut()
    {
        Table<string, string> words = new Table<string, string>();
        words.Set("loading", "…");
        words.Set("closed", "This room cannot be read from here.");
        words.Set("unreachable", "The chat's server does not answer.");
        return words;
    }

    private static Table<string, string> NotSent()
    {
        Table<string, string> words = new Table<string, string>();
        words.Set("forbidden", "You may not write in this room.");
        words.Set("slow", "Too fast: wait a moment.");
        words.Set("unreachable", "Not sent: the chat's server does not answer.");
        words.Set("refused", "Not sent.");
        words.Set("large", "Not sent: the picture is too large.");
        return words;
    }

    private static Table<string, string> NotHeld()
    {
        Table<string, string> words = new Table<string, string>();
        words.Set("kind", "Only pictures can be pasted here: PNG, JPEG, GIF or WebP.");
        words.Set("unread", "That picture cannot be read.");
        words.Set("others", "One picture at a time: this is the first.");
        words.Set("busy", "A picture is still being sent.");
        return words;
    }

    private static Table<string, string> NotLinked()
    {
        Table<string, string> words = new Table<string, string>();
        words.Set("refused", "You may no longer change rooms here.");
        words.Set("unknown", "That room is no longer one of the community's.");
        words.Set("not kept", "The village could not keep that: nothing changed.");
        words.Set("slow down", "Too fast: wait a moment.");
        words.Set("unreachable", "No answer from the chat's server: try again.");
        return words;
    }

    private static Table<string, string> NotClaimed()
    {
        Table<string, string> words = new Table<string, string>();
        words.Set("taken", "Somebody was faster: it is taken.");
        words.Set("one", "You have a parcel already.");
        words.Set("refused", "You may not do that in this village.");
        words.Set("unknown", "Nobody has it any more.");
        words.Set("not kept", "The village could not keep that: nothing changed.");
        words.Set("slow down", "Too fast: wait a moment.");
        words.Set("unreachable", "No answer: try again in a moment.");
        return words;
    }

    /// <summary>The words for that, "" for none.</summary>
    private static string Said(Table<string, string> words, string? of) => words.Get(of ?? "") ?? "";

    /// <summary>The words for that, or those for something else that went wrong.</summary>
    private static string Said(Table<string, string> words, string? of, string otherwise) => words.Get(of ?? "") ?? words.Get(otherwise) ?? "";
}
