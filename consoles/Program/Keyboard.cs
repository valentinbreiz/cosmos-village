using System;
using System.Text;

namespace Village;

/// <summary>A keyboard one points at with the stick or a finger, at the foot of an Overlay: it writes in the text it is given.</summary>
internal sealed class Keyboard
{
    private const double Top = 100, KeyWide = 38, KeyHigh = 22, Left = 10;
    private const int Columns = 10, Rows = 5;
    /// <summary>The row of the keys that are no letters.</summary>
    private const int Last = 4;
    private const double SeenMs = 900;

    private static readonly string[] s_small = { "1234567890", "qwertyuiop", "asdfghjkl@", "zxcvbnm.-_" };
    private static readonly string[] s_large = { "1234567890", "QWERTYUIOP", "ASDFGHJKL@", "ZXCVBNM.-_" };
    private static readonly string[] s_signs = { "!\"#$%&'()*", "+,-./:;<=>", "?@[\\]^_`{|", "}~€£§°µ²¨¤" };
    private static readonly string[] s_accents = { "àâäçéèêëîï", "ôöùûüÿñœæß", "áãåíìóòõúø", "ýšžčřłđ¿¡·" };
    private static readonly string[] s_largeAccents = { "ÀÂÄÇÉÈÊËÎÏ", "ÔÖÙÛÜŸÑŒÆẞ", "ÁÃÅÍÌÓÒÕÚØ", "ÝŠŽČŘŁĐ¿¡·" };

    /// <summary>The keys of the last row: where each begins, and how wide it is, in columns.</summary>
    private static readonly (string Name, int From, int Many)[] s_below = { ("shift", 0, 2), ("signs", 2, 2), ("space", 4, 2), ("erase", 6, 2), ("next", 8, 2) };

    private readonly Action _next;
    private StringBuilder _into = new StringBuilder();
    private int _most;
    private string _nextWords = "";
    private bool _isLarge;
    /// <summary>0: letters, 1: signs, 2: accents.</summary>
    private int _page;
    private int _row = 1, _column;
    private double _seenUntil;

    /// <summary>`next`: the key at the end was pressed.</summary>
    public Keyboard(Action next) { _next = next; }

    /// <summary>The last letter was only just typed.</summary>
    public bool IsFresh => Stage.Now() < _seenUntil;

    /// <summary>What it looks like, for Overlay.Now.</summary>
    public string State => _row + " " + _column + " " + _page + _isLarge + _nextWords;

    /// <summary>One points at its first letter.</summary>
    public void Begin() => (_row, _column) = (1, 0);

    /// <summary>It writes in that text from now on, of `most` letters at the most. `next`: what the key at the end says.</summary>
    public void WriteIn(StringBuilder text, int most, string next)
    {
        (_into, _most, _nextWords) = (text, most, next);
        (_page, _isLarge, _seenUntil) = (0, false, 0);
    }

    // --- what is pressed ---

    public void Do(Controls.Pressed pressed)
    {
        (int across, int down) = Controls.StepOf(pressed);
        Move(across, down);
        foreach ((Controls.Pressed button, string key) in s_buttons)
        {
            if ((pressed & button) != 0)
            {
                Press(key);
            }
        }

        if ((pressed & Controls.Pressed.Yes) != 0)
        {
            Press(KeyAt(_row, _column));
        }
    }

    /// <summary>The buttons that are a key wherever one points.</summary>
    private static readonly (Controls.Pressed, string)[] s_buttons =
    {
        (Controls.Pressed.Capitals, "shift"), (Controls.Pressed.Signs, "signs"), (Controls.Pressed.Erase, "erase"), (Controls.Pressed.Space, "space"), (Controls.Pressed.Next, "next"),
    };

    private string KeyAt(int row, int column) => row == Last ? s_below[Below(column)].Name : Letters()[row].Substring(column, 1);

    private void Move(int x, int y)
    {
        _row = (_row + y + Rows) % Rows;
        _column = x == 0 ? _column : _row == Last ? s_below[(Below(_column) + x + s_below.Length) % s_below.Length].From : (_column + x + Columns) % Columns;
    }

    private static int Below(int column) => Array.FindIndex(s_below, key => column >= key.From && column < key.From + key.Many);

    private string[] Letters() => _page == 1 ? s_signs : _page == 2 ? (_isLarge ? s_largeAccents : s_accents) : _isLarge ? s_large : s_small;

    private void Press(string key)
    {
        switch (key)
        {
            case "shift": _isLarge = !_isLarge; return;
            case "signs": _page = (_page + 1) % 3; return;
            case "erase":
                _into.Length = Math.Max(0, _into.Length - 1);
                _seenUntil = 0;
                return;
            case "next": _next(); return;
        }

        if (_into.Length >= _most)
        {
            return;
        }

        _into.Append(key == "space" ? " " : key);
        _seenUntil = Stage.Now() + SeenMs;
        // One capital at a time, as on a phone
        _isLarge = false;
    }

    /// <summary>A finger there, on the drawing it is on.</summary>
    public void Touch(double x, double y)
    {
        int row = (int)Math.Floor((y - Top) / KeyHigh), column = (int)Math.Floor((x - Left) / KeyWide);
        if (row is >= 0 and < Rows && column is >= 0 and < Columns)
        {
            (_row, _column) = (row, column);
            Press(KeyAt(row, column));
        }
    }

    // --- what is seen ---

    /// <summary>`isOff`: nothing is to be typed now.</summary>
    public void Draw(Canvas pen, bool isOff)
    {
        string[] rows = Letters();
        for (int row = 0; row < Last; row++)
        {
            for (int column = 0; column < Columns; column++)
            {
                DrawKey(pen, rows[row].Substring(column, 1), row, column, 1, !isOff && _row == row && _column == column, false);
            }
        }

        for (int i = 0; i < s_below.Length; i++)
        {
            (string name, int from, int many) = s_below[i];
            string words = name switch { "shift" => _isLarge ? "abc" : "ABC", "signs" => _page == 0 ? "#+=" : _page == 1 ? "éàç" : "abc", "next" => _nextWords, _ => name };
            DrawKey(pen, words, Last, from, many, !isOff && _row == Last && Below(_column) == i, name == "next");
        }
    }

    private static void DrawKey(Canvas pen, string words, int row, int column, int many, bool isOn, bool isMain) =>
        Overlay.Key(pen, words, Left + (column * KeyWide) + 1, Top + (row * KeyHigh) + 1, (many * KeyWide) - 2, KeyHigh - 2, many > 1 ? "600 10px sans-serif" : "12px sans-serif", isOn, isMain);
}
