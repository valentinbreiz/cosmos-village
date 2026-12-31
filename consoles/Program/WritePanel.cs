using System.Text;

namespace Village;

/// <summary>What the player writes a line with on a console: the line, and a keyboard under it.</summary>
internal sealed class WritePanel : Overlay, IWriting
{
    private const string Font = "12px sans-serif";
    private const double Left = 10, Top = 26, Tall = 62, Inside = 7, RowHigh = 15;
    private const int Rows = 4;

    private readonly StringBuilder _text = new StringBuilder();
    private readonly Keyboard _keys;
    private Writing _line = new Writing();

    public WritePanel() { _keys = new Keyboard(() => End(true)); }

    public void Ask(Writing line)
    {
        _line = line;
        _text.Clear().Append(line.Words);
        _keys.Begin();
        _keys.WriteIn(_text, line.Most, line.Done);
        IsOpen = true;
    }

    private void End(bool isDone)
    {
        Hide();
        _line.Then(_text.ToString(), isDone);
    }

    public override void Do(Controls.Pressed pressed)
    {
        if ((pressed & Controls.Pressed.No) != 0)
        {
            End(false);
        }
        else
        {
            _keys.Do(pressed);
        }
    }

    protected override void Touched(double x, double y) => _keys.Touch(x, y);

    protected override string Now => _keys.State + Blinks + _text;

    protected override void Sheet(Canvas pen)
    {
        Write(pen, _line.Title, Wide / 2, 13, "600 14px sans-serif", Light, "center");
        Field(pen, Left, Top, Wide - (2 * Left), Tall, true);
        pen.Font = Font;
        Rows<string> rows = Skin.Wrap(pen, _text.ToString(), Wide - (2 * (Left + Inside)));
        // Its end is what one looks at
        rows = rows.From(-Rows);
        for (int i = 0; i < rows.Count; i++)
        {
            Write(pen, rows[i], Left + Inside, Top + 9 + (i * RowHigh), Font, Light, "left");
        }

        double end = rows.Count == 0 ? 0 : pen.MeasureText(rows[rows.Count - 1]).Width;
        Cursor(pen, Left + Inside + 1 + end, Top + 3 + (System.Math.Max(0, rows.Count - 1) * RowHigh));
        _keys.Draw(pen, false);
    }
}
