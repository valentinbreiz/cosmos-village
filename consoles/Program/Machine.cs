using System;

namespace Village;

/// <summary>What one console has that another has not.</summary>
public sealed class Machine
{
    /// <summary>Where the files of the game are: scene.json, media/, tilesets/, fonts/.</summary>
    public string Root = "";
    /// <summary>A file that says where a trial starts (see Play.ReadTrial), or "".</summary>
    public string TrialPath = "";
    public int Width = 1280, Height = 720;
    public ulong WindowFlags;
    /// <summary>What the buttons do, for whoever starts.</summary>
    public string Hints = "";
    /// <summary>What the button at the right is called: it picks up, and uses what is in the hand.</summary>
    public string UseButton = "A";
    /// <summary>And the one at the top, that opens the panels.</summary>
    public string PanelsButton = "X";
    /// <summary>And those of the panels, and of what one builds.</summary>
    public Stick Stick = new Stick();
    /// <summary>And on the panel one signs in from.</summary>
    public string PanelHints = "";
    /// <summary>Where the account signed in to is kept, or "": the token in it is the whole account, as in the storage of a browser.</summary>
    public string KeepPath = "";
    /// <summary>One says yes with the button at the right, or with the one at the bottom.</summary>
    public bool SaysYesAtRight = true;
    /// <summary>How close one sees, on a screen where another way than the page's looks better; or 0.</summary>
    public double Zoom;
    /// <summary>A second screen, that shows where one is and what the buttons do: takes its pixels, red, green, blue and alpha.</summary>
    public Action<byte[]>? ShowPanel;
    public int PanelWidth, PanelHeight;
    /// <summary>All the memory is looked through as a place opens: on a slow machine it would show anywhere else.</summary>
    public bool CollectsAtDoors;
    public Action<string> Log = _ => { };
    /// <summary>For Cost: called when a frame begins, when the game has drawn it, when SDL has it all.</summary>
    public Action? Mark;
}
