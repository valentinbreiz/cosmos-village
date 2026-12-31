using System;
using System.Text;
using System.Threading.Tasks;

namespace Village;

/// <summary>
/// Signing in on a console, and out: a panel over the village, with a keyboard. What is typed as a password is drawn as dots,
/// goes to Entry, and is forgotten.
/// </summary>
internal sealed class AccountPanel : Overlay
{
    private const int LongestName = 80, LongestPassword = 256;

    private readonly Together _together;
    private readonly StringBuilder _name = new StringBuilder(), _password = new StringBuilder();
    private readonly Keyboard _keys;
    private bool _isPassword, _isBusy;
    private string _note = "";
    private bool _isWrong;
    /// <summary>Of a member's panel: the button chosen.</summary>
    private int _choice;

    public AccountPanel(Together together)
    {
        _together = together;
        _keys = new Keyboard(Next);
    }

    private bool IsMember => _together.UserId != "";

    public void Open()
    {
        IsOpen = true;
        _isWrong = _together.State == LiveStates.Refused;
        _note = _isWrong ? Words(LiveStates.Refused) : "";
        _choice = 0;
        _keys.Begin();
        Turn(false);
    }

    private void Close()
    {
        Hide();
        for (int i = 0; i < _password.Length; i++)
        {
            _password[i] = ' ';
        }

        _password.Clear();
        Turn(false);
    }

    // --- what is pressed ---

    public override void Do(Controls.Pressed pressed)
    {
        if (_isBusy)
        {
            return;     // the answer is on its way
        }

        if ((pressed & Controls.Pressed.No) != 0)
        {
            Close();
        }
        else if (IsMember)
        {
            Choose(pressed);
        }
        else
        {
            _keys.Do(pressed);
        }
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
        _keys.WriteIn(toPassword ? _password : _name, toPassword ? LongestPassword : LongestName, toPassword ? "Sign in" : "Next");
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
        (int across, int down) = Controls.StepOf(pressed);
        _choice = (Math.Min(_choice, choices.Length - 1) + Math.Sign(across + down) + choices.Length) % choices.Length;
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

    protected override void Touched(double x, double y)
    {
        if (_isBusy)
        {
            return;
        }

        if (!IsMember)
        {
            if (y is >= 36 and < 78 && x >= 10)
            {
                Turn(y >= 57);
            }
            else
            {
                _keys.Touch(x, y);
            }

            return;
        }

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
    }

    // --- what is seen ---

    protected override string Now => (IsMember
        ? "member " + _together.Name + _together.UserId + _together.State + _together.People + _choice
        : "form " + _keys.State + _isPassword + _name + " " + _password.Length + _keys.IsFresh + Blinks) + _note + _isBusy + _isWrong;

    protected override void Sheet(Canvas pen)
    {
        if (IsMember)
        {
            DrawMember(pen);
        }
        else
        {
            DrawForm(pen);
        }
    }

    private void DrawForm(Canvas pen)
    {
        Write(pen, "Sign in to the village", Wide / 2, 13, "600 14px sans-serif", Light, "center");
        Write(pen, "With your account of the chat of " + Account.Server, Wide / 2, 27, "9px sans-serif", Dim, "center");
        DrawField(pen, "Username", _name.ToString(), 36, !_isPassword);
        string dots = new string('•', _password.Length);
        if (_password.Length > 0 && _isPassword && _keys.IsFresh)
        {
            dots = dots.Substring(1) + _password[^1];
        }

        DrawField(pen, "Password", dots, 57, _isPassword);
        Write(pen, _note, Wide / 2, 88, "600 10px sans-serif", _isWrong ? "#ff9d8a" : Gold, "center");
        _keys.Draw(pen, _isBusy);
    }

    private void DrawField(Canvas pen, string label, string text, double y, bool isOn)
    {
        const double Left = 90, Room = 300;
        Write(pen, label, 12, y + 9, "600 10px sans-serif", isOn ? Gold : Dim, "left");
        Field(pen, Left, y, Room, 18, isOn);
        pen.Font = "11px sans-serif";
        // Its end is what one looks at
        while (text.Length > 1 && pen.MeasureText(text).Width > Room - 16)
        {
            text = text.Substring(1);
        }

        Write(pen, text, Left + 6, y + 9.5, "11px sans-serif", Light, "left");
        if (isOn && !_isBusy)
        {
            Cursor(pen, Left + 7 + (text == "" ? 0 : pen.MeasureText(text).Width), y + 4);
        }
    }

    private static (double Left, double Top, double Wide, double High) ChoiceAt(int index, int many)
    {
        const double Each = 104, Gap = 8;
        return (((Wide - ((many * Each) + ((many - 1) * Gap))) / 2) + (index * (Each + Gap)), 142, Each, 26);
    }

    private void DrawMember(Canvas pen)
    {
        Write(pen, _together.Name == "" ? "Your account" : _together.Name, Wide / 2, 62, "600 16px sans-serif", Light, "center");
        Write(pen, _together.UserId, Wide / 2, 80, "10px sans-serif", Dim, "center");
        string words = Words(_together.State);
        Write(pen, _note != "" ? _note : words == "" ? "In the village, " + (_together.People == 0 ? "with nobody else here" : "with " + Js.Text(_together.People) + (_together.People == 1 ? " other" : " others")) : words, Wide / 2, 112, "11px sans-serif", _isWrong ? "#ff9d8a" : Gold, "center");
        string[] choices = Choices();
        for (int i = 0; i < choices.Length; i++)
        {
            (double left, double top, double wide, double high) = ChoiceAt(i, choices.Length);
            Key(pen, choices[i], left, top, wide, high, "600 11px sans-serif", i == Math.Min(_choice, choices.Length - 1) && !_isBusy);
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
