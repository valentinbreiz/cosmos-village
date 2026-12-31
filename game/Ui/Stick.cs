using System;

namespace Village;

/// <summary>What the buttons of a gamepad are called, for a version that is met with a stick in place of a pointer.</summary>
public sealed class Stick
{
    /// <summary>The one that says yes, the one that goes back, and the one held for a rectangle.</summary>
    public string Yes = "A", No = "B", Area = "Y";
}

/// <summary>
/// The panels one goes between, by the buttons at the shoulders or by the first
/// row of each, where a stick is all there is. A page has a button of its own
/// for each, beside the map.
/// </summary>
public sealed class Tabs
{
    private sealed class Tab
    {
        public readonly string Name, Words;
        public readonly Func<bool> May;
        public readonly Action Open;
        public Tab(string name, string words, Func<bool> may, Action open) { Name = name; Words = words; May = may; Open = open; }
    }

    private readonly Rows<Tab> _tabs = new Rows<Tab>();
    /// <summary>The panel one had last.</summary>
    private string _last = "";

    /// <summary>`name`: the panel's own. `may`: whether it can be opened now.</summary>
    public void Add(string name, string words, Func<bool> may, Action open) => _tabs.Add(new Tab(name, words, may, open));

    /// <summary>Opens the panel one had last, or the first there is. False when there is none.</summary>
    public bool Open()
    {
        Rows<Tab> offered = Offered();
        if (offered.Count == 0)
        {
            return false;
        }

        (offered.Find(tab => tab.Name == _last) ?? offered[0]).Open();
        return true;
    }

    /// <summary>From that panel to the next one, or to the one before with -1.</summary>
    public void Turn(string from, int way)
    {
        Rows<Tab> offered = Offered();
        for (int i = 0; i < offered.Count; i++)
        {
            if (offered[i].Name == from && offered.Count > 1)
            {
                offered[(i + way + offered.Count) % offered.Count].Open();
                return;
            }
        }
    }

    /// <summary>A button for each, the one of that panel down.</summary>
    internal Rows<Part> PartsOf(string name)
    {
        _last = name;
        return Offered().Map<Part>(tab => new ButtonPart("tab:" + tab.Name, tab.Words, tab.Open) { IsOn = tab.Name == name });
    }

    private Rows<Tab> Offered() => _tabs.Where(tab => tab.May());
}
