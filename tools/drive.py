"""Presses keys of the virtual screen and takes pictures of it, for an emulator.

Usage: drive.py DIRECTORY STEP...
Steps: wait:SECONDS  shot:NAME  hold:KEY[+KEY]:SECONDS  tap:KEY  down:KEY  up:KEY  touch:X,Y
down holds a key until up, for what one does meanwhile. touch is a finger there, in pixels of the
whole picture: the button of the mouse, which Eden and Vita3K take for one.
KEY is an X name (Left, x, Return). Vita3K takes the arrows for the pad, x for
Cross, c for Circle, z for Square, v for Triangle, q and e for L and R, w a s d
for the left stick, Shift_R for Select and Return for Start.
Eden takes the arrows for the left stick, a s z x for A B X Y, f and h for L and
R, 1 2 b for the pad's left, up and right, n for - and m for +.
Azahar takes the arrows for the circle pad, t g f h for the pad, a s z x for
A B X Y, q and w for L and R, n for Select and m for Start.
"""

import ctypes
import subprocess
import sys
import time

x11 = ctypes.CDLL("libX11.so.6")
xtst = ctypes.CDLL("libXtst.so.6")
x11.XOpenDisplay.restype = ctypes.c_void_p
x11.XStringToKeysym.restype = ctypes.c_ulong
x11.XDefaultRootWindow.restype = ctypes.c_ulong
display = ctypes.c_void_p(x11.XOpenDisplay(None))


def focus() -> None:
    """Gives the keys to the largest window: there is no window manager here."""
    root = ctypes.c_ulong(x11.XDefaultRootWindow(display))
    parent, one, children, many = ctypes.c_ulong(), ctypes.c_ulong(), ctypes.POINTER(ctypes.c_ulong)(), ctypes.c_uint()
    x11.XQueryTree(display, root, ctypes.byref(one), ctypes.byref(parent), ctypes.byref(children), ctypes.byref(many))
    best, most = None, 0
    for n in range(many.value):
        window, x, y = ctypes.c_ulong(), ctypes.c_int(), ctypes.c_int()
        wide, high, border, depth = ctypes.c_uint(), ctypes.c_uint(), ctypes.c_uint(), ctypes.c_uint()
        x11.XGetGeometry(display, ctypes.c_ulong(children[n]), ctypes.byref(window), ctypes.byref(x), ctypes.byref(y),
                         ctypes.byref(wide), ctypes.byref(high), ctypes.byref(border), ctypes.byref(depth))
        if wide.value * high.value > most:
            best, most = children[n], wide.value * high.value
    if best:
        x11.XSetInputFocus(display, ctypes.c_ulong(best), 1, 0)
        x11.XSync(display, 0)


def key(name: str, down: bool) -> None:
    code = x11.XKeysymToKeycode(display, ctypes.c_ulong(x11.XStringToKeysym(name.encode())))
    xtst.XTestFakeKeyEvent(display, code, int(down), 0)
    x11.XSync(display, 0)


def touch(x: int, y: int) -> None:
    xtst.XTestFakeMotionEvent(display, -1, x, y, 0)
    x11.XSync(display, 0)
    time.sleep(0.1)
    for down in (1, 0):
        xtst.XTestFakeButtonEvent(display, 1, down, 0)
        x11.XSync(display, 0)
        time.sleep(0.15)


directory, *steps = sys.argv[1:]
for step in steps:
    what, _, rest = step.partition(":")
    if what == "wait":
        time.sleep(float(rest))
    elif what == "shot":
        subprocess.run(["import", "-window", "root", f"{directory}/{rest}.png"], check=False)
    elif what in ("down", "up"):
        focus()
        key(rest, what == "down")
    elif what == "touch":
        focus()
        touch(*map(int, rest.split(",")))
    else:
        focus()
        names, _, seconds = rest.partition(":")
        for name in names.split("+"):
            key(name, True)
        time.sleep(float(seconds or 0.12))
        for name in names.split("+"):
            key(name, False)
        time.sleep(0.1)
