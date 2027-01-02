using System;

namespace Village;

/// <summary>The second screen: where one is, the sky, who one is there, and what the buttons do.</summary>
internal sealed class SidePanel
{
    private readonly Machine _machine;
    private string _shown = "";
    /// <summary>The frames to go before it is looked at: not the one that has new words on the first screen.</summary>
    private int _in;

    public SidePanel(Machine machine) { _machine = machine; }

    /// <summary>Not in the next frames.</summary>
    public void Wait(int frames) => _in = frames;

    /// <summary>Drawn again when something on it changed. `account`: of whoever is signed in, or "".</summary>
    public void Draw(string place, SkyDial dial, string account)
    {
        if (_machine.ShowPanel == null || _in-- > 0)
        {
            return;
        }

        SkyState sky = Sky.Now();
        string weather = sky.Storm > 0.3 ? "Storm" : sky.Rain > 0.3 ? "Rain" : "Fair";
        string line = weather + ", " + Js.Text(Math.Floor(sky.Hour)) + " h" + (dial.IsReal ? "" : "  (not the real sky)") + (account == "" ? "" : "\n" + account);
        if (place + line == _shown)
        {
            return;
        }

        _shown = place + line;
        Surface panel = new Surface(_machine.PanelWidth, _machine.PanelHeight);
        Canvas pen = panel.Pen();
        pen.FillStyle = "#1b1e2b";
        pen.FillRect(0, 0, panel.Width, panel.Height);
        pen.TextBaseline = "middle";
        pen.FillStyle = "#ffffff";
        pen.Font = "600 20px sans-serif";
        pen.FillText(place, 18, 28);
        pen.FillStyle = "#aab2d0";
        pen.Font = "14px sans-serif";
        string[] lines = line.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            pen.FillText(lines[i], 18, 52 + (i * 18));
        }

        string[] hints = (account == "" ? _machine.GuestHints : _machine.Hints).Split('\n');
        for (int i = 0; i < hints.Length; i++)
        {
            string[] halves = hints[i].Split(": ");
            double y = 98 + (i * 16);
            pen.FillStyle = "#ffd58a";
            pen.FillText(halves[0], 18, y);
            pen.FillStyle = "#dfe3f3";
            pen.FillText(halves[^1], 160, y);
        }

        _machine.ShowPanel(pen.GetImageData(0, 0, panel.Width, panel.Height).Data.Data);
        panel.Width = 0;
    }
}
