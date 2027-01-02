using System;

namespace Village;

/// <summary>
/// Where a console shows the panels the game draws itself: one at a time, over the village, at the right. Drawn on a sheet of its
/// own, again when something on it changed alone: a panel is many pictures and letters for a 3DS.
/// </summary>
internal sealed class PanelScreen : IPanelStage
{
    /// <summary>The least a panel is made for, in its own units: a larger screen has them twice as large.</summary>
    private const double Least = 270, Margin = 2;

    private Panel? _open;
    private Surface? _sheet;
    private bool _isOld;
    private double _scale = 1, _left, _top;

    public PanelScreen(Stick stick) { Stick = stick; }

    public Stick Stick { get; }

    public bool IsOpen => _open != null;

    public void Show(Panel panel)
    {
        bool isNew = _open != panel;
        _open = panel;
        _isOld = true;
        if (isNew)
        {
            // Its places are known from here on: one begins on the first
            Fit(panel);
            panel.Begin();
        }
    }

    public void Hide(Panel panel)
    {
        if (_open != panel)
        {
            return;
        }

        _open = null;
        if (_sheet != null)
        {
            _sheet.Width = 0;
            _sheet = null;
        }
    }

    // --- what is pressed ---

    public void Do(Controls.Pressed pressed)
    {
        Panel? panel = _open;
        if (panel == null)
        {
            return;
        }

        if ((pressed & (Controls.Pressed.No | Controls.Pressed.Space)) != 0)
        {
            // The button that opened it too
            panel.Close();
            return;
        }

        if ((pressed & (Controls.Pressed.Capitals | Controls.Pressed.Signs)) != 0)
        {
            panel.Turn((pressed & Controls.Pressed.Signs) != 0 ? 1 : -1);
            return;
        }

        (int across, int down) = Controls.StepOf(pressed);
        if (across != 0 || down != 0)
        {
            panel.Move(across, down);
        }

        // The button that opened a box of what is beside one does the first thing on it too
        if ((pressed & (Controls.Pressed.Yes | Controls.Pressed.Erase)) != 0)
        {
            panel.Yes();
        }
    }

    /// <summary>A finger there, in units of the canvas.</summary>
    public void Touch(double x, double y)
    {
        Panel? panel = _open;
        x = (x - _left) / _scale;
        y = (y - _top) / _scale;
        if (panel == null || x < 0 || y < 0 || x >= panel.Width || y >= panel.Height)
        {
            panel?.Beside();
            return;
        }

        panel.Down(x, y);
        panel.Up(x, y);
    }

    // --- what is seen ---

    private void Fit(Panel panel)
    {
        _scale = Math.Max(1, Math.Floor(Stage.Box.Height / Least));
        _sheet ??= new Surface(1, 1);
        panel.Fit(_sheet.Pen(), (Stage.Box.Width / _scale) - (2 * Margin), (Stage.Box.Height / _scale) - (2 * Margin), false);
        _left = Stage.Box.Width - ((panel.Width + Margin) * _scale);
        _top = Math.Floor((Stage.Box.Height - (panel.Height * _scale)) / 2);
    }

    public void Draw(Canvas screen)
    {
        Panel? panel = _open;
        if (panel == null)
        {
            return;
        }

        if (_isOld || _sheet == null)
        {
            _isOld = false;
            Fit(panel);
            // As large as the screen, whatever the panel takes of it: a texture is made once, and not at each change
            _sheet!.Width = Stage.Box.Width;
            _sheet.Height = Stage.Box.Height;
            _sheet.Pen().Scale(_scale, _scale);
            panel.DrawOn(_sheet.Pen());
        }

        double width = panel.Width * _scale, height = panel.Height * _scale;
        screen.DrawImage(_sheet, 0, 0, width, height, _left, _top, width, height);
    }
}
