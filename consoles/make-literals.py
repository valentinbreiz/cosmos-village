#!/usr/bin/env python3
"""make-literals.py: writes Platform/Literals.g.cs, how each [ObjectLiteral] of the common code is read from JSON.

NativeAOT has no reflection to lean on, and the 3DS no room for it: each field is written out."""
import re
from pathlib import Path

HERE = Path(__file__).resolve().parent
GAME = HERE.parent / "game"
FIELD = re.compile(r'^\s*\[Name\("([^"]+)"\)\]\s*public\s+([\w<>?\[\], .]+?)\s+(\w+)\s*(?:=|;|\{ get)')
CLASS = re.compile(r'^(\s*)((?:public|internal|private|sealed|static|abstract|partial)\s+)*class\s+(\w+)(?:\s*:\s*(\w+))?')


def files():
    return sorted(GAME.rglob("*.cs"))


def main():
    shapes, rows, texts = {}, set(), []
    for path in files():
        text = path.read_text()
        texts.append(text)
        outer, literal, now = [], False, None
        for line in text.split("\n"):
            if "[ObjectLiteral]" in line:
                literal = True
                continue
            found = CLASS.match(line)
            if found:
                deep = len(found.group(1))
                while outer and outer[-1][0] >= deep:
                    outer.pop()
                name = ".".join([one[1] for one in outer] + [found.group(3)])
                hidden = " private " in " " + line or any(one[2] for one in outer)
                outer.append((deep, found.group(3), hidden))
                now = None
                if literal and not hidden:
                    now = shapes.setdefault(name, {"base": found.group(4), "fields": []})
                literal, end = False, found.group(1) + "}"
                continue
            if now is not None and line == end:
                now = None      # what follows is of the class around it
            field = FIELD.match(line)
            if field and now is not None:
                now["fields"].append((field.group(1), field.group(2), field.group(3)))
    simple = {"double", "int", "string", "bool", "object", "double?", "string?", "object?"} | set(shapes)
    for text in texts:
        for start in re.finditer(r'\bRows<', text):
            deep, at = 1, start.end()
            while deep:
                deep += {"<": 1, ">": -1}.get(text[at], 0)
                at += 1
            inside = text[start.end():at - 1]
            parts = re.split(r'[<>]', inside.replace("Rows<", "<").replace(">", ""))
            if parts[-1].strip("?") in {one.strip("?") for one in simple}:
                rows.add(re.sub(r'(?<=[a-z>A-Z])\?', '', inside) if parts[-1] != "double?" else inside)
    out = ["// Written by make-literals.py from the [ObjectLiteral] classes of ../game. Do not edit.", "#nullable enable", "using System;", "", "namespace Village;", "",
           "internal static partial class Plains", "{", "    static partial void Ready()", "    {"]
    every = set()
    for one in rows:
        while True:
            every.add(one)
            if not one.startswith("Rows<"):
                break
            one = one[5:-1]
    for name in sorted(shapes):
        out.append(f"        Know<{name}>(new {name.replace('.', '_')}Shape());")
    for one in sorted(every):
        out.append(f"        KnowRows<{one}>();")
    out += ["    }", ""]
    for name, shape in sorted(shapes.items()):
        fields, base = [], shape["base"]
        while base in shapes:
            fields = shapes[base]["fields"] + fields
            base = shapes[base]["base"]
        fields = fields + shape["fields"]
        out += [f"    private sealed class {name.replace('.', '_')}Shape : Shape", "    {",
                "        private static readonly string[] s_names = { " + ", ".join(f'"{key}"' for key, _, _ in fields) + " };",
                "        public override string[] Names => s_names;", f"        public override object New() => new {name}();", "",
                "        public override object? Get(object item, string key)", "        {", f"            {name} one = ({name})item;", "            switch (key)", "            {"]
        for key, _, own in fields:
            out.append(f'                case "{key}": return one.{own};')
        out += ["                default: return null;", "            }", "        }", "",
                "        public override bool Set(object item, string key, object? value)", "        {", f"            {name} one = ({name})item;", "            switch (key)", "            {"]
        for key, kind, own in fields:
            out.append(f'                case "{key}": one.{own} = Js.As<{kind.rstrip("?") if kind.rstrip("?") not in ("double", "bool", "int") else kind}>(value); return true;')
        out += ["                default: return false;", "            }", "        }", "",
                "        public override object Copy(object item)", "        {", f"            {name} one = ({name})item;",
                f"            return new {name} {{ " + ", ".join(f"{own} = one.{own}" for _, _, own in fields) + " };", "        }", "    }", ""]
    out[-1] = "}"
    (HERE / "Platform/Literals.g.cs").write_text("\n".join(out) + "\n")
    print(len(shapes), "shapes,", len(every), "kinds of rows")


main()
