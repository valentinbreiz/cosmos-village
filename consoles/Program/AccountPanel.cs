using System;
using System.Text;
using System.Threading.Tasks;

namespace Village;

/// <summary>
/// Signing in on a console, and out: a panel over the village, with a keyboard one points at with the stick or a finger.
/// The same on the three, on a drawing of 400 by 240 made as large as the screen takes. What is typed as a password is
/// drawn as dots, goes to Entry, and is forgotten.
/// </summary>
internal sealed class AccountPanel
{
    private const double Wide = 400, High = 240, KeysTop = 100, KeyWide = 38, KeyHigh = 22, KeysLeft = 10;
    private const int Columns = 10, LongestName = 80, LongestPassword = 256;
    private const double SeenMs = 900;

    private static readonly string[] s_small = { "1234567890", "qwertyuiop", "asdfghjkl@", "zxcvbnm.-_" };
    private static readonly string[] s_large = { "1234567890", "QWERTYUIOP", "ASDFGHJKL@", "ZXCVBNM.-_" };
    private static readonly string[] s_signs = { "!\"#$%&'()*", "+,-./:;<=>", "?@[\\]^_`{|", "}~€£§°µ²¨¤" };
    private static readonly string[] s_accents = { "àâäçéèêëîï", "ôöùûüÿñœæß", "áãåíìóòõúø", "ýšžčřłđ¿¡·" };
    private static readonly string[] s_largeAccents = { "ÀÂÄÇÉÈÊËÎÏ", "ÔÖÙÛÜŸÑŒÆẞ", "ÁÃÅÍÌÓÒÕÚØ", "ÝŠŽČŘŁĐ¿¡·" };

    /// <summary>The keys of the last row: where each begins, and how wide it is, in columns.</summary>
    private static readonly (string Name, int From, int Many)[] s_below = { ("shift", 0, 2), ("signs", 2, 2), ("space", 4, 2), ("erase", 6, 2), ("next", 8, 2) };

    private readonly Together _together;
    private readonly StringBuilder _name = new StringBuilder(), _password = new StringBuilder();
    private bool _isPassword, _isLarge, _isBusy;
    /// <summary>0: letters, 1: signs, 2: accents.</summary>
    private int _page;
    private int _row = 1, _column;
    private string _note = "";
    private bool _isWrong;
    /// <summary>Until when the last letter of the password is seen.</summary>
    private double _seenUntil;
    /// <summary>Of a member's panel: the button chosen.</summary>
    private int _choice;

    public bool IsOpen { get; private set; }
    /// <summary>What the buttons do, in the words of this console.</summary>
    public string Hints = "";

    public AccountPanel(Together together) { _together = together; }

    private bool IsMember => _together.UserId != "";

    public void Open()
    {
        IsOpen = true;
        _isWrong = _together.State == LiveStates.Refused;
        _note = _isWrong ? Words(LiveStates.Refused) : "";
        _choice = 0;
        (_row, _column, _page, _isLarge) = (1, 0, 0, false);
    }

    public void Close()
    {
        IsOpen = false;
        _isPassword = false;
        Wipe();
        if (_sheet != null)
        {
            _sheet.Width = 0;
            _sheet = null;
        }

    }

    private void Wipe()
    {
        for (int i = 0; i < _password.Length; i++)
        {
            _password[i] = ' ';
        }

        _password.Clear();
        _seenUntil = 0;
    }

    // --- what is pressed ---

    public void Do(Controls.Pressed pressed)
    {
        if (_isBusy)
        {
            return;     // the answer is on its way
        }

        if ((pressed & Controls.Pressed.No) != 0)
        {
            Close();
            return;
        }

        if (IsMember)
        {
            Choose(pressed);
            return;
        }

        Move(((pressed & Controls.Pressed.Right) != 0 ? 1 : 0) - ((pressed & Controls.Pressed.Left) != 0 ? 1 : 0), ((pressed & Controls.Pressed.Down) != 0 ? 1 : 0) - ((pressed & Controls.Pressed.Up) != 0 ? 1 : 0));
        if ((pressed & Controls.Pressed.Capitals) != 0)
        {
            Press("shift");
        }

        if ((pressed & Controls.Pressed.Signs) != 0)
        {
            Press("signs");
        }

        if ((pressed & Controls.Pressed.Erase) != 0)
        {
            Press("erase");
        }

        if ((pressed & Controls.Pressed.Space) != 0)
        {
            Press("space");
        }

        if ((pressed & Controls.Pressed.Next) != 0)
        {
            Press("next");
        }

        if ((pressed & Controls.Pressed.Yes) != 0)
        {
            Press(_row == 4 ? s_below[Below(_column)].Name : Rows()[_row].Substring(_column, 1));
        }
    }

    private void Move(int x, int y)
    {
        if (y != 0)
        {
            _row = (_row + y + 5) % 5;
        }

        if (x == 0)
        {
            return;
        }

        if (_row == 4)
        {
            _column = s_below[(Below(_column) + x + s_below.Length) % s_below.Length].From;
            return;
        }

        _column = (_column + x + Columns) % Columns;
    }

    private static int Below(int column) => Array.FindIndex(s_below, key => column >= key.From && column < key.From + key.Many);

    private string[] Rows() => _page == 1 ? s_signs : _page == 2 ? (_isLarge ? s_largeAccents : s_accents) : _isLarge ? s_large : s_small;

    private void Press(string key)
    {
        StringBuilder typed = _isPassword ? _password : _name;
        switch (key)
        {
            case "shift": _isLarge = !_isLarge; return;
            case "signs": _page = (_page + 1) % 3; return;
            case "erase":
                typed.Length = Math.Max(0, typed.Length - 1);
                _seenUntil = 0;
                return;
            case "next": Next(); return;
        }

        string letter = key == "space" ? " " : key;
        if (typed.Length + letter.Length > (_isPassword ? LongestPassword : LongestName))
        {
            return;
        }

        typed.Append(letter);
        _seenUntil = Stage.Now() + SeenMs;
        // One capital at a time, as on a phone
        _isLarge = false;
    }

    private void Next()
    {
        if (!_isPassword && _name.Length > 0)
        {
            Turn(true);
        }
        else if (_password.Length == 0)
        {
            Turn(_name.Length > 0);
        }
        else if (_name.Length == 0)
        {
            Turn(false);
        }
        else
        {
            NetPage.Loose(Wait("Signing in...", _together.SignIn(_name.ToString(), _password.ToString())));
        }
    }

    private void Turn(bool toPassword)
    {
        _isPassword = toPassword;
        _seenUntil = 0;
        (_page, _isLarge) = (0, false);
    }

    /// <summary>Says so while that lasts, then why it did not work, or closes.</summary>
    private async Task Wait(string words, Task<string> asked)
    {
        _isBusy = true;
        _isWrong = false;
        _note = words;
        string wrong;
        try
        {
            wrong = await asked;
        }
        catch (Exception)
        {
            wrong = Entry.Unreachable;
        }

        _isBusy = false;
        _isWrong = wrong != "";
        _note = wrong;
        if (!_isWrong)
        {
            Close();
        }
    }

    // --- of a member ---

    private string[] Choices() => _together.State is LiveStates.Elsewhere or Together.Unreachable ? new[] { "Stay", "Try again", "Sign out" } : new[] { "Stay", "Sign out" };

    private void Choose(Controls.Pressed pressed)
    {
        string[] choices = Choices();
        int step = ((pressed & (Controls.Pressed.Right | Controls.Pressed.Down)) != 0 ? 1 : 0) - ((pressed & (Controls.Pressed.Left | Controls.Pressed.Up)) != 0 ? 1 : 0);
        _choice = (Math.Min(_choice, choices.Length - 1) + step + choices.Length) % choices.Length;
        if ((pressed & Controls.Pressed.Yes) != 0)
        {
            Take(choices[_choice]);
        }
    }

    private void Take(string choice)
    {
        switch (choice)
        {
            case "Sign out": NetPage.Loose(Wait("Signing out...", _together.SignOut())); break;
            case "Try again":
                _together.Again();
                Close();
                break;
            default: Close(); break;
        }
    }

    // --- a finger ---

    private static double Size() => Math.Min(Stage.Box.Width / Wide, Stage.Box.Height / High);

    public void Touch(double x, double y)
    {
        if (_isBusy)
        {
            return;
        }

        double size = Size();
        x = (x - ((Stage.Box.Width - (Wide * size)) / 2)) / size;
        y = (y - ((Stage.Box.Height - (High * size)) / 2)) / size;
        if (IsMember)
        {
            string[] choices = Choices();
            for (int i = 0; i < choices.Length; i++)
            {
                (double left, double top, double wide, double high) = ChoiceAt(i, choices.Length);
                if (x >= left && x < left + wide && y >= top && y < top + high)
                {
                    _choice = i;
                    Take(choices[i]);
                    return;
                }
            }

            return;
        }

        if (y is >= 36 and < 78 && x >= 10)
        {
            Turn(y >= 57);
            return;
        }

        int row = (int)Math.Floor((y - KeysTop) / KeyHigh), column = (int)Math.Floor((x - KeysLeft) / KeyWide);
        if (row is >= 0 and < 5 && column is >= 0 and < Columns)
        {
            (_row, _column) = (row, column);
            Press(row == 4 ? s_below[Below(column)].Name : Rows()[row].Substring(column, 1));
        }
    }

    // --- what is seen ---

    /// <summary>The panel as it was drawn last, and what of: a keyboard takes a 3DS half a frame, and changes when one touches it.</summary>
    private Surface? _sheet;
    private string _drawn = "";

    public void Draw(Canvas screen)
    {
        string now = IsMember
            ? "member " + _together.Name + _together.UserId + _together.State + _together.People + _choice
            : "form " + _row + " " + _column + " " + _page + _isLarge + _isPassword + _name + " " + _password.Length + (Stage.Now() < _seenUntil) + (Stage.Now() % 1000 < 600);
        now += _note + _isBusy + _isWrong;
        if (_sheet == null || now != _drawn || _sheet.Width != Stage.Box.Width || _sheet.Height != Stage.Box.Height)
        {
            _sheet ??= new Surface(Stage.Box.Width, Stage.Box.Height);
            _sheet.Width = Stage.Box.Width;
            _sheet.Height = Stage.Box.Height;
            _drawn = now;
            Sheet(_sheet.Pen());
        }

        screen.DrawImage(_sheet, 0, 0, _sheet.Width, _sheet.Height, 0, 0, _sheet.Width, _sheet.Height);
    }

    private void Sheet(Canvas pen)
    {
        double size = Size();
        pen.Save();
        pen.FillStyle = "rgba(16, 18, 30, 0.86)";
        pen.FillRect(0, 0, Stage.Box.Width, Stage.Box.Height);
        pen.Translate((Stage.Box.Width - (Wide * size)) / 2, (Stage.Box.Height - (High * size)) / 2);
        pen.Scale(size, size);
        pen.TextBaseline = "middle";
        if (IsMember)
        {
            DrawMember(pen);
        }
        else
        {
            DrawForm(pen);
        }

        Write(pen, Hints, Wide / 2, 230, "9px sans-serif", "#aab2d0", "center");
        pen.Restore();
    }

    private static void Write(Canvas pen, string text, double x, double y, string font, string colour, string align)
    {
        pen.Font = font;
        pen.FillStyle = colour;
        pen.TextAlign = align;
        pen.FillText(text, x, y);
    }

    private static void Plate(Canvas pen, double x, double y, double wide, double high, string colour, string? rim = null)
    {
        pen.BeginPath();
        pen.RoundRect(x, y, wide, high, 3);
        pen.FillStyle = colour;
        pen.Fill();
        if (rim != null)
        {
            pen.StrokeStyle = rim;
            pen.LineWidth = 1.5;
            pen.Stroke();
        }
    }

    private void DrawForm(Canvas pen)
    {
        Write(pen, "Sign in to the village", Wide / 2, 13, "600 14px sans-serif", "#ffffff", "center");
        Write(pen, "With your account of the chat of " + Account.Server, Wide / 2, 27, "9px sans-serif", "#aab2d0", "center");
        DrawField(pen, "Username", _name.ToString(), 36, !_isPassword);
        string dots = new string('•', _password.Length);
        if (_password.Length > 0 && Stage.Now() < _seenUntil && _isPassword)
        {
            dots = dots.Substring(1) + _password[^1];
        }

        DrawField(pen, "Password", dots, 57, _isPassword);
        Write(pen, _note, Wide / 2, 88, "600 10px sans-serif", _isWrong ? "#ff9d8a" : "#ffd58a", "center");
        string[] rows = Rows();
        for (int row = 0; row < 4; row++)
        {
            for (int column = 0; column < Columns; column++)
            {
                DrawKey(pen, rows[row].Substring(column, 1), row, column, 1, _row == row && _column == column, false);
            }
        }

        for (int i = 0; i < s_below.Length; i++)
        {
            (string name, int from, int many) = s_below[i];
            string words = name switch { "shift" => _isLarge ? "abc" : "ABC", "signs" => _page == 0 ? "#+=" : _page == 1 ? "éàç" : "abc", "next" => _isPassword ? "Sign in" : "Next", _ => name };
            DrawKey(pen, words, 4, from, many, _row == 4 && Below(_column) == i, name == "next");
        }
    }

    private void DrawField(Canvas pen, string label, string text, double y, bool isOn)
    {
        const double Left = 90, Room = 300;
        Write(pen, label, 12, y + 9, "600 10px sans-serif", isOn ? "#ffd58a" : "#aab2d0", "left");
        Plate(pen, Left, y, Room, 18, "#262a3d", isOn ? "#ffd58a" : "#4a5070");
        pen.Font = "11px sans-serif";
        // Its end is what one looks at
        while (text.Length > 1 && pen.MeasureText(text).Width > Room - 16)
        {
            text = text.Substring(1);
        }

        Write(pen, text, Left + 6, y + 9.5, "11px sans-serif", "#ffffff", "left");
        if (isOn && !_isBusy && Stage.Now() % 1000 < 600)
        {
            pen.FillStyle = "#ffd58a";
            pen.FillRect(Left + 7 + (text == "" ? 0 : pen.MeasureText(text).Width), y + 4, 1, 10);
        }
    }

    private void DrawKey(Canvas pen, string words, int row, int column, int many, bool isOn, bool isMain)
    {
        double x = KeysLeft + (column * KeyWide) + 1, y = KeysTop + (row * KeyHigh) + 1;
        Plate(pen, x, y, (many * KeyWide) - 2, KeyHigh - 2, isOn && !_isBusy ? "#ffd58a" : isMain ? "#3f5f8f" : "#343a55");
        Write(pen, words, x + (((many * KeyWide) - 2) / 2), y + (KeyHigh / 2) - 0.5, many > 1 ? "600 10px sans-serif" : "12px sans-serif", isOn && !_isBusy ? "#1b1e2b" : "#ffffff", "center");
    }

    private static (double Left, double Top, double Wide, double High) ChoiceAt(int index, int many)
    {
        const double Each = 104, Gap = 8;
        return (((Wide - ((many * Each) + ((many - 1) * Gap))) / 2) + (index * (Each + Gap)), 142, Each, 26);
    }

    private void DrawMember(Canvas pen)
    {
        Write(pen, _together.Name == "" ? "Your account" : _together.Name, Wide / 2, 62, "600 16px sans-serif", "#ffffff", "center");
        Write(pen, _together.UserId, Wide / 2, 80, "10px sans-serif", "#aab2d0", "center");
        string words = Words(_together.State);
        Write(pen, _note != "" ? _note : words == "" ? "In the village, " + (_together.People == 0 ? "with nobody else here" : "with " + Js.Text(_together.People) + (_together.People == 1 ? " other" : " others")) : words, Wide / 2, 112, "11px sans-serif", _isWrong ? "#ff9d8a" : "#ffd58a", "center");
        string[] choices = Choices();
        for (int i = 0; i < choices.Length; i++)
        {
            (double left, double top, double wide, double high) = ChoiceAt(i, choices.Length);
            bool isOn = i == Math.Min(_choice, choices.Length - 1) && !_isBusy;
            Plate(pen, left, top, wide, high, isOn ? "#ffd58a" : "#343a55");
            Write(pen, choices[i], left + (wide / 2), top + (high / 2), "600 11px sans-serif", isOn ? "#1b1e2b" : "#ffffff", "center");
        }
    }

    /// <summary>What to say of the connection: "" when there is nothing wrong with it.</summary>
    public static string Words(string state) => state switch
    {
        Together.Asking or LiveStates.Connecting => "Joining the others...",
        LiveStates.Offline => "The connection was lost: trying again...",
        LiveStates.Elsewhere => "The village is open somewhere else.",
        LiveStates.Refused => "Your session is over: sign in again.",
        Together.Unreachable => "The chat's server does not answer.",
        _ => "",
    };
}
