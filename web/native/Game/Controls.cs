using System;
using System.Collections.Generic;

namespace Village;

/// <summary>A gamepad and the fingers, told to the engine as the keys and the pointers of a page.</summary>
internal sealed unsafe class Controls
{
    // The buttons by their place: South is B on a Switch and Cross on a Vita
    private const int South = 0, West = 2, North = 3, Back = 4, Start = 6, LeftShoulder = 9, RightShoulder = 10, Up = 11, Down = 12, Left = 13, Right = 14;
    private const int AxisX = 0, AxisY = 1, RightAxisY = 3, LeftTrigger = 4, RightTrigger = 5;
    private const double DeadZone = 9000, Pulled = 12000;

    private static readonly string[] s_ways = { "up", "down", "left", "right" };
    private readonly bool[] _held = new bool[4];
    private readonly List<ulong> _fingers = new List<ulong>();
    private nint _pad;
    private int _before;
    private bool _sprints;

    /// <summary>What was pressed since the last frame.</summary>
    [Flags]
    public enum Pressed
    {
        None = 0, Weather = 1, Earlier = 2, Later = 4, RealSky = 8, Closer = 16, Further = 32, Leave = 64,
    }

    /// <summary>Reads all that happened. Asked once a frame.</summary>
    public Pressed Read()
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
                case SdlWindow.FingerDown: Finger("pointerdown", next); break;
                case SdlWindow.FingerMotion: Finger("pointermove", next); break;
                case SdlWindow.FingerUp: Finger("pointerup", next); break;
                case SdlWindow.FingerCanceled: Finger("pointercancel", next); break;
            }
        }

        if (_pad == 0)
        {
            Walk(0, 0, false);
            _before = 0;
            return pressed;
        }

        double x = SdlWindow.SDL_GetGamepadAxis(_pad, AxisX), y = SdlWindow.SDL_GetGamepadAxis(_pad, AxisY);
        if (Js.Hypot(x, y) < DeadZone)
        {
            x = (Is(Right) ? 1 : 0) - (Is(Left) ? 1 : 0);
            y = (Is(Down) ? 1 : 0) - (Is(Up) ? 1 : 0);
        }

        Walk(x, y, Is(South));
        int now = (Is(North) ? 1 : 0) | (Is(LeftShoulder) ? 2 : 0) | (Is(RightShoulder) ? 4 : 0) | (Is(Back) ? 8 : 0)
            | (IsPulled(RightTrigger, 1) || IsPulled(RightAxisY, -1) ? 16 : 0) | (IsPulled(LeftTrigger, 1) || IsPulled(RightAxisY, 1) ? 32 : 0) | (Is(Start) ? 64 : 0);
        pressed |= (Pressed)(now & ~_before);
        _before = now;
        return pressed;
    }

    /// <summary>A door makes the engine let go of all keys. A keyboard repeats the one still held; here it is pressed again.</summary>
    public void PressAgain() => Array.Clear(_held);

    /// <summary>A trigger, or the right stick for a machine that has none: up, one sees closer.</summary>
    private bool IsPulled(int axis, int way) => SdlWindow.SDL_GetGamepadAxis(_pad, axis) * way > Pulled;

    private bool Is(int button) => SdlWindow.SDL_GetGamepadButton(_pad, button) != 0;

    /// <summary>The stick, or the cross, as the keys a player would hold. The nearest of eight ways, as for a finger.</summary>
    private void Walk(double x, double y, bool sprints)
    {
        string way = x == 0 && y == 0 ? "" : Stride.WayOfFinger(x, y);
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
