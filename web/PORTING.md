# The village, from JavaScript to C#

Written when all the C# was in `web/src`. Since then `Engine`, `Model`, `World` and most of `People`, `Places` and `Things` are in
`../game`, for the consoles too. The rules hold for both.

The game of `reference/dist` (the page as it is on the site: `*.js`, `engine/*.js`) is written anew in C#, and Transpose
translates that C# to JavaScript. No WebAssembly. The result must do **exactly** what the JavaScript does: same pictures,
same rules, same requests, same words on the page. It is a port, not a redesign: no feature added, none dropped, no bug
"fixed" on the way (write down in your report what looks like one).

`reference/` is read only. So are `src/`, `tests/`, `tool/`, `transpose-src/` at the root of `web/`.

## Where you work

`web/work/<your name>/` is yours: `src/` is a copy of the whole tree, `tests/` the test helpers.
Write only the files you were given there, and new files of your own. Everything else of `src/` belongs to others: read it,
call it, never change it: only your files are taken back. If a signature of the contract is wrong for you, do what works on
your side and say it in your report (file, signature, why).

    web/build.sh web/work/<you>/src web/work/<you>/out.js        # C# -> one .js, a few seconds; ERRORS=200 for more lines
    BUNDLE=web/work/<you>/out.js node web/work/<you>/tests/x.test.mjs

Nothing else is needed: no npm, no network, no browser, no dotnet command by hand. Scratch files go in your folder.

## What there is

- `Platform/Js.cs`, `Collections.cs`, `Canvas.cs`: the browser as C#. `Rows<T>` is an Array, `Table<K,V>` a Map, `Group<T>`
  a Set, `Notes<K,V>` a WeakMap, `Canvas` a CanvasRenderingContext2D, `Surface` a canvas, `Js.*` single expressions.
- `Model/*.cs`: `scene.json` and the tilesets, as the plain objects JSON.parse gives, with types.
- One file per module of the game. A file that starts with "CONTRACT for x.js" is a stub: whoever owns it writes it anew
  and keeps its public signatures, since others call them.
- `People/Stride.cs`, `People/Seats.cs`, `tests/stride-seats.test.mjs`: done. **Read them first**: they are the model.

Something of the browser that is missing: declare it in one of your own files, in a private or internal static class with
[Template]/[External] as in `Js.cs`. Do not name it `Js`.

## Style

C#, latest version, nullable on, file-scoped `namespace Village;`. One static class for a module with state of its own; a
sealed class for what `makeX(...)` returns, with its options in the constructor. Private static fields `s_x`, instance
`_x`, constants PascalCase, braces always, explicit types (no `var`), names of the JavaScript kept in PascalCase so that
one finds them back. Keep the comments that say why, short, in English, as `///` or `//`. No `global using`.
Split a long module into several files or partial classes when it reads better.

## Rules of Transpose, learnt by trying

- Time is `double` ms. Never `long`, `decimal`, `DateTime`. Coordinates and all numbers of the scene are `double`; `int` for
  counters and masks only. `int` arithmetic adds `| 0`; `(int)x` is slow and checked: `Js.Int(x)`. Integer division
  differs from JavaScript's: divide doubles.
- Rounding: `Js.Round`, never `Math.Round`. `%` on doubles is JavaScript's. `Math.Floor/Min/Max/Abs/Sin/...` are fine.
- Number to text: `Js.Text(x)`; anything to text: `Js.TextOf(x)`. An interpolated string `$"..."` is **60 times** slower
  than `"a" + Js.Text(x) + "b"`: none in what runs at each frame.
- **Costs measured against the same JavaScript**: classes, interfaces, Map, Rows by index x1 to x2 at most; C# arrays
  `T[]` x28; tuples x80; `List`/`Dictionary`/LINQ/`foreach` on a Rows slow. So in what runs at each frame: `Rows<T>` by
  index, small sealed classes instead of tuples, no `switch` expression, no `new X { A = 1 }` for an [ObjectLiteral]
  (it makes a function each time): `Spot.Of(x, y)`, `Box.Of(...)`, or a [Template] of your own. Constructors with
  arguments are fast. Once at start or on a click, write whatever reads best (but still no List/Dictionary: use ours).
- `Rows.Of(-1.0, 2.0)`, not `Rows.Of<double>(-1, 2)`: a negative int literal seen as a double costs a call.
- undefined and null are both `null` in C#: `x == null` is loose. An object the JavaScript reads must have the same keys:
  use [ObjectLiteral] with [Name] for whatever goes to JSON, to postMessage, to another script, or comes from there.
- A nullable number (`double?`) is a plain number or null: free.
- Regular expressions: `new es5.RegExp(...)` of `Transpose.Core`, or a [Template] with the literal. Not System.Text.
- Lone surrogates, `toUpperCase`, `localeCompare`, `Intl`: by [Template], to get the browser's own.
- Default parameters: `double? now = null`, then `double at = now ?? Js.Now();`.
- A local function in an async lambda inside another local function gives broken JavaScript: use methods.
- A static field with an initial value is set when the type is first defined, in the order of the text: no use of another
  class's state there unless it is a constant or your own.
- `Js.Field<T>(item, key)`, `Js.Keys(item)` for a plain object used as a dictionary.

The page (DOM): `using Dom = Transpose.Core.dom;` (never `using static`, it hides Console). `Dom.document`,
`Dom.window`, `Dom.HTMLElement`, `addEventListener("click", e => ...)`. When a binding fights you, a [Template] of one line
is right. A promise of the browser: `await promise.ToTask()` (`es5.Promise<T>`, `using Transpose.Core;`). What a C# method
gives to JavaScript as a promise: `task.ToPromise()`. A `catch (Exception e)` also catches errors of JavaScript.
More in `transpose-src/repo/docs/interop.md`, `docs/attributes.md`; the bindings are in
`transpose-src/repo/BCL/Transpose.Core/dom/`.

Text shown to somebody goes in by `textContent`, exactly where the JavaScript does it: whatever comes from the network
(names, messages, addresses) is not to be trusted. No `innerHTML` that the JavaScript does not have. Same checks on
addresses, same limits, same order.

## Tests

For each module, a `tests/<name>.test.mjs` that runs the JavaScript of the site and the C# side by side on the same
clock, dice and inputs, and compares what they give and what they draw: `same`, `sameDrawing`, `check`, `done` of
`tests/village.mjs` (read its head). Cover each public function, each branch that draws, real data (`scene()`,
`manifest()`), many instants (`pass(ms)`), both ends of the limits. Aim at thousands of comparisons, cheap ones.
Make sure a test can fail: change one constant in a copy of the bundle and see it go red (say it in the report).

What you call from another's stub throws: put the site's own function there with `borrow(V.Bases, { IsPlace: ... })`.
Whatever cannot run in Node (audio, video, WebSocket): fake it in the test, the same fake for both sides, and compare
the calls made to it.

A difference is a bug of the port until proven otherwise. Never loosen a comparison to get a green line.

## Report, short

Files written with their number of lines; the public API of each class that is not in the contract (exact signatures: the
page is written from it); tests, how many comparisons, how many different; what is not covered; what of the JavaScript was
left out and why; anything odd in Transpose worth knowing.

## Learnt by the first agents

- `await promise.ToTask()` resumes one turn later than JavaScript and changes the text of an error to "Promise exception:
  [...]". Declare the [Template] as returning `Task<T>`: `await` then takes the promise as it is.
- `x!` handed to a [Template] method is copied as is and breaks the JavaScript. Use a local, or a check.
- `const` fields are not inlined, each use is a property lookup: copy them to a local in a tight loop.
- A static `Rows.Of(-1, 2)` of doubles: write `-1.0`.
- `a?.B` and `action?.Invoke()` make a function at each call: `if (a != null) { a(); }` in what runs at each frame.
- `new X()` on an [ObjectLiteral] gives `{}` without its default values (a counter becomes NaN): set every field.
  The defaults of a class sit on its prototype: `Js.Copy` of an instance loses those still at their default.
- `a == b` on two nullable numbers or two strings becomes `===`: undefined and null differ there.
- A generic method of your own needs [IgnoreGeneric], or it hands types of the browser over at run time.
- `[Name("Content-Type")]`, or a name with a dot, gives broken JavaScript: use a [Template].
- A local named `window` becomes `let window = window` and throws.
- A Task that fails and that nobody awaits says nothing: `Transpose.toPromise(task)` brings back the browser's report.
- Two parts must not declare a type of the same name: prefix the types of a module with its name, and look first.

## Commands

Write and edit files with the file tools (write_file, patch). In the terminal, short commands: `build.sh`, `pack.sh`,
`node ...`, one or two at a time. A long script typed into the terminal has to be approved by a person who is not there.

**If a command is blocked, stop there.** Do not try it again, do not reach the same result by another tool. Go on only
with work that does not depend on it, and put in the report the exact command and what it was for.
