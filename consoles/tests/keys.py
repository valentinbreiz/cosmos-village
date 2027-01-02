#!/usr/bin/env python3
"""keys.py eden|vita3k|azahar NAME PASSWORD: the steps of tools/drive.py that open the panel of the account and sign in with
the pad alone, as Program/Keyboard.cs has its keys. A password of a lab only: it stands in the command.
keys.py eden|vita3k|azahar say WORDS: those that write a line, once the keyboard is there for one."""
import sys

PAGES = [["1234567890", "qwertyuiop", "asdfghjkl@", "zxcvbnm.-_"], ["!\"#$%&'()*", "+,-./:;<=>", "?@[\\]^_`{|", "}~€£§°µ²¨¤"]]
KEYS = {"eden": {"account": "z", "yes": "a", "capitals": "f", "signs": "h", "space": "z", "next": "m"}, "vita3k": {"account": "v", "yes": "x", "capitals": "q", "signs": "e", "space": "v", "next": "Return"},
        "azahar": {"account": "z", "yes": "a", "capitals": "q", "signs": "w", "space": "z", "next": "m"}}[sys.argv[1]]
row, column, steps = 1, 0, []


def nearest(there, here, many):
    way = (there - here) % many
    return way if way <= many / 2 else way - many


def type_all(text):
    global row, column
    for letter in text:
        if letter == " ":
            steps.append("tap:" + KEYS["space"])
            continue
        if letter.isupper():
            steps.append("tap:" + KEYS["capitals"])
        page = 0 if any(letter.lower() in line for line in PAGES[0]) else 1
        steps.extend(["tap:" + KEYS["signs"]] * page)
        to = next(i for i, line in enumerate(PAGES[page]) if letter.lower() in line)
        at = PAGES[page][to].index(letter.lower())
        # Around the last row, whose keys are wide and would lose the column
        for _ in range(abs(to - row)):
            steps.append("tap:" + ("Down" if to > row else "Up"))
        across = nearest(at, column, 10)
        steps.extend(["tap:" + ("Right" if across > 0 else "Left")] * abs(across))
        steps.append("tap:" + KEYS["yes"])
        steps.extend(["tap:" + KEYS["signs"]] * (2 if page else 0))
        row, column = to, at


if sys.argv[2] == "say":
    type_all(sys.argv[3])
    steps += ["shot:written", "tap:" + KEYS["next"]]
else:
    steps += ["tap:" + KEYS["account"], "wait:0.4"]
    type_all(sys.argv[2])
    steps += ["shot:name", "tap:" + KEYS["next"]]
    type_all(sys.argv[3])
    steps += ["shot:password", "tap:" + KEYS["next"]]
print(" ".join(steps))
