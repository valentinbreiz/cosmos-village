using System;
using System.Collections.Generic;

namespace Village;

/// <summary>A gamepad and the fingers, told to the engine as the keys and the pointers of a page.</summary>
internal sealed unsafe class Controls
{
    // The buttons by their place: South is B on a Switch and Cross on a Vita
    private const int South = 0, East = 1, West = 2, North = 3, Back = 4, Start = 6, LeftShoulder = 9, RightShoulder = 10, Up = 11, Down = 12, Left = 13, Right = 14;
    /// <summary>The sides of the cross of a 3DS, whose up and down are the right stick: 3ds/sdl.c alone answers for them.</summary>
    private const int CrossLeft = 40, CrossRight = 41;
    private const int AxisX = 0, AxisY = 1, RightAxisY = 3, LeftTrigger = 4, RightTrigger = 5;
    private const double DeadZone = 9000, Pulled = 12000;

    private static readonly string[] s_ways = { "up", "down", "left", "right" };
    private readonly bool[] _held = new bool[4];
    private readonly List<ulong> _fingers = new List<ulong>();
    /// <summary>The fingers that are not for the village, until they go up.</summary>
    private readonly List<ulong> _taken = new List<ulong>();
    private nint _pad;
    /// <summary>The buttons held a frame ago, by their place: whatever they do, one that was held is not pressed again.</summary>
    private int _before;
    private bool _sprints;
    /// <summary>The way the stick is pushed on a panel, and when it counts once more.</summary>
    private int _pushed;
    private double _pushedAgain;
    /// <summary>The stick does not count before it is let go of: for walking, and on the panel that opened meanwhile.</summary>
    private bool _rests, _restsOnPanel;
    private bool _wasPanel;

    /// <summary>What was pressed since the last frame.</summary>
    [Flags]
    public enum Pressed
    {
        None = 0, Sky = 1, Earlier = 2, Later = 4, Use = 8, Closer = 16, Further = 32, Leave = 64, Around = 128, Bag = 524288,
        // On a panel
        Up = 256, Down = 512, Left = 1024, Right = 2048, Yes = 4096, No = 8192, Erase = 16384, Space = 32768, Capitals = 65536, Signs = 131072, Next = 262144,
    }

    /// <summary>On a Switch and a 3DS one says yes with the button at the right, on a Vita with the one at the bottom.</summary>
    public bool SaysYesAtRight = true;
    /// <summary>Who is told of a finger while a panel is open: where, in units of the canvas.</summary>
    public Action<double, double>? Touched;
    /// <summary>Who is asked first about a finger on the village: whether it is theirs, in units of the canvas.</summary>
    public Func<double, double, bool>? Takes;
    /// <summary>The player goes their own way, with the stick or a finger.</summary>
    public Action? Steered;

    /// <summary>The steps of the stick among what was pressed: -1, 0 or 1 across, and down.</summary>
    public static (int Across, int Down) StepOf(Pressed pressed) =>
        (((pressed & Pressed.Right) != 0 ? 1 : 0) - ((pressed & Pressed.Left) != 0 ? 1 : 0), ((pressed & Pressed.Down) != 0 ? 1 : 0) - ((pressed & Pressed.Up) != 0 ? 1 : 0));

    /// <summary>Whether the button is held that says yes on a panel, or the one that erases there.</summary>
    public bool HoldsYes => (_before & (1 << (SaysYesAtRight ? East : South))) != 0;
    public bool HoldsErase => (_before & (1 << West)) != 0;

    /// <summary>
    /// Reads all that happened. Asked once a frame. `isPanel`: the buttons are for a panel, and nobody walks. `isMap`: the
    /// fingers are for the map all the same, as in build mode.
    /// </summary>
    public Pressed Read(bool isPanel, bool isMap = false)
    {
        Pressed pressed = Pressed.None;
        SdlWindow.Event next;
        while (SdlWindow.SDL_PollEvent(&next) != 0)
        {
            switch (next.Type)
            {
                case SdlWindow.Quit: pressed |= Pressed.Leave; break;
                case SdlWindow.GamepadAdded when _pad == 0: _pad = SdlWindow.SDL_OpenGamepad(next.Which); break;
                case SdlWindow.GamepadRemoved when _pad != 0:
                    // Another one, when it is there, is told of as this one was
                    SdlWindow.SDL_CloseGamepad(_pad);
                    _pad = 0;
                    break;
                case SdlWindow.FingerDown when isPanel && !isMap: Touched?.Invoke(next.X * Stage.Box.Width, next.Y * Stage.Box.Height); break;
                case SdlWindow.FingerDown when Takes?.Invoke(next.X * Stage.Box.Width, next.Y * Stage.Box.Height) == true: _taken.Add(next.Finger); break;
                case SdlWindow.FingerDown: Finger("pointerdown", next); break;
                case SdlWindow.FingerMotion when _taken.Contains(next.Finger): break;
                case SdlWindow.FingerUp or SdlWindow.FingerCanceled when _taken.Remove(next.Finger): break;
                case SdlWindow.FingerMotion: Finger("pointermove", next); break;
                case SdlWindow.FingerUp: Finger("pointerup", next); break;
                case SdlWindow.FingerCanceled: Finger("pointercancel", next); break;
            }
        }

        // Opened while one walked: the way one went is not a choice on it
        _restsOnPanel |= isPanel && !_wasPanel;
        _wasPanel = isPanel;
        if (_pad == 0)
        {
            Walk(0, 0, false);
            _before = _pushed = 0;
            return pressed;
        }

        double x = SdlWindow.SDL_GetGamepadAxis(_pad, AxisX), y = SdlWindow.SDL_GetGamepadAxis(_pad, AxisY);
        if (Js.Hypot(x, y) < DeadZone)
        {
            x = (Is(Right) ? 1 : 0) - (Is(Left) ? 1 : 0);
            y = (Is(Down) ? 1 : 0) - (Is(Up) ? 1 : 0);
        }

        int now = 0;
        for (int button = South; button <= RightShoulder; button++)
        {
            now |= Is(button) ? 1 << button : 0;
        }

        now |= (IsPulled(RightTrigger, 1) || IsPulled(RightAxisY, -1) ? Closer : 0) | (IsPulled(LeftTrigger, 1) || IsPulled(RightAxisY, 1) ? Further : 0);
        int fresh = now & ~_before;
        _before = now;
        if (isPanel)
        {
            Walk(0, 0, false);
            return pressed | OnPanel(fresh) | Push(x, y);
        }

        _pushed = 0;
        _rests = _rests && (x != 0 || y != 0);
        Walk(_rests ? 0 : x, _rests ? 0 : y, Is(South));
        return pressed | If(fresh, North, Pressed.Bag) | If(fresh, East, Pressed.Use) | If(fresh, LeftShoulder, Pressed.Earlier) | If(fresh, RightShoulder, Pressed.Later) | If(fresh, Back, Pressed.Sky) | If(fresh, West, Pressed.Around)
            | ((fresh & Closer) != 0 ? Pressed.Closer : 0) | ((fresh & Further) != 0 ? Pressed.Further : 0) | If(fresh, Start, Pressed.Leave);
    }

    /// <summary>Among the buttons held, what the triggers and the right stick stand for: after the last of them.</summary>
    private const int Closer = 1 << 20, Further = 1 << 21;

    private static Pressed If(int buttons, int button, Pressed what) => (buttons & (1 << button)) != 0 ? what : Pressed.None;

    private Pressed OnPanel(int buttons) =>
        If(buttons, SaysYesAtRight ? East : South, Pressed.Yes) | If(buttons, SaysYesAtRight ? South : East, Pressed.No) | If(buttons, West, Pressed.Erase) | If(buttons, North, Pressed.Space)
        | If(buttons, LeftShoulder, Pressed.Capitals) | If(buttons, RightShoulder, Pressed.Signs) | If(buttons, Start, Pressed.Next);

    /// <summary>The stick, or the cross, as steps on a panel: one at once, then others while it is held.</summary>
    private Pressed Push(double x, double y)
    {
        const double FirstMs = 330, OthersMs = 95;
        // The cross of a 3DS
        x = x != 0 ? x : (Is(CrossRight) ? 1 : 0) - (Is(CrossLeft) ? 1 : 0);
        y = y != 0 ? y : (IsPulled(RightAxisY, 1) ? 1 : 0) - (IsPulled(RightAxisY, -1) ? 1 : 0);
        Pressed way = x == 0 && y == 0 ? Pressed.None : Math.Abs(x) > Math.Abs(y) ? (x > 0 ? Pressed.Right : Pressed.Left) : y > 0 ? Pressed.Down : Pressed.Up;
        _restsOnPanel = _restsOnPanel && way != Pressed.None;
        if (_restsOnPanel)
        {
            return Pressed.None;
        }

        double now = Stage.Now();
        if ((int)way == _pushed && (way == Pressed.None || now < _pushedAgain))
        {
            return Pressed.None;
        }

        _pushedAgain = now + ((int)way == _pushed ? OthersMs : FirstMs);
        _pushed = (int)way;
        return way;
    }

    /// <summary>The player is taken somewhere: the way they still hold the stick is not for that. Once they let go of it, it counts again.</summary>
    public void Rest() => _rests = true;

    /// <summary>A door makes the engine let go of all keys. A keyboard repeats the one still held; here it is pressed again.</summary>
    public void PressAgain() => Array.Clear(_held);

    /// <summary>A trigger, or the right stick for a machine that has none: up, one sees closer.</summary>
    private bool IsPulled(int axis, int way) => SdlWindow.SDL_GetGamepadAxis(_pad, axis) * way > Pulled;

    private bool Is(int button) => SdlWindow.SDL_GetGamepadButton(_pad, button) != 0;

    /// <summary>The stick, or the cross, as the keys a player would hold. The nearest of eight ways, as for a finger.</summary>
    private void Walk(double x, double y, bool sprints)
    {
        string way = x == 0 && y == 0 ? "" : Stride.WayOfFinger(x, y);
        if (way != "")
        {
            Steered?.Invoke();
        }

        for (int i = 0; i < s_ways.Length; i++)
        {
            bool held = way.Contains(s_ways[i], StringComparison.Ordinal);
            if (held != _held[i])
            {
                _held[i] = held;
                Stage.Fire(Stage.Window, held ? "keydown" : "keyup", new KeyEvent { Key = s_ways[i], ShiftKey = sprints });
            }
        }

        if (sprints != _sprints)
        {
            _sprints = sprints;
            Stage.Fire(Stage.Window, sprints ? "keydown" : "keyup", new KeyEvent { Key = "Shift", ShiftKey = sprints });
        }
    }

    private void Finger(string type, in SdlWindow.Event next)
    {
        if (type == "pointerdown")
        {
            Steered?.Invoke();
        }

        // The engine counts them from one: SDL's numbers are of any size
        int at = _fingers.IndexOf(next.Finger);
        if (at < 0)
        {
            at = _fingers.IndexOf(0);
            if (at < 0)
            {
                at = _fingers.Count;
                _fingers.Add(0);
            }

            _fingers[at] = next.Finger;
        }

        if (type is "pointerup" or "pointercancel")
        {
            _fingers[at] = 0;
        }

        Stage.Fire(Stage.Screen, type, new PointerEvent { Type = type, PointerId = at + 1, ClientX = next.X * Stage.Box.Width, ClientY = next.Y * Stage.Box.Height });
    }
}
