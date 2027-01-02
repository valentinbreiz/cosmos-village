using System;

namespace Village;

/// <summary>What the buttons of a gamepad are called, for a version that is met with a stick in place of a pointer.</summary>
public sealed class Stick
{
    /// <summary>The one that says yes, the one that goes back, and the one for what is beside one, held for a rectangle in build mode.</summary>
    public string Yes = "A", No = "B", Area = "Y";
    /// <summary>And the one at the top, that opens the panels.</summary>
    public string Panels = "X";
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
        Tab? last = Last();
        if (last == null)
        {
            return false;
        }

        last.Open();
        return true;
    }

    /// <summary>The name of the panel that Open opens, or null.</summary>
    public string? Opens => Last()?.Name;

    private Tab? Last()
    {
        Rows<Tab> offered = Offered();
        return offered.Count == 0 ? null : offered.Find(tab => tab.Name == _last) ?? offered[0];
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
