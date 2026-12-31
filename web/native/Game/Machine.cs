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
    public Action<string> Log = _ => { };
    /// <summary>For Cost: called when a frame begins, when the game has drawn it, when SDL has it all.</summary>
    public Action? Mark;
}
