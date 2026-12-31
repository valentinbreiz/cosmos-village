# The village, from JavaScript to C#

Written when all the C# was in `web/src`, by several hands, each in a `web/work/<name>/` of its own that is gone since: its tests are in
`web/tests/<part>`. The game itself is in `../game`, for the consoles too, and how it is put together in `../README.md`. The rules of
Transpose below hold for both.

The game of `reference/dist` (the page as it is on the site: `*.js`, `engine/*.js`) is written anew in C#, and Transpose
translates that C# to JavaScript. No WebAssembly. The result must do **exactly** what the JavaScript does: same pictures,
same rules, same requests, same words on the page. That was so of the port: a feature of the C# alone comes with a test of its own.

`reference/` is read only.

## What there is

- `Platform/Js.cs`, `Collections.cs`, `Canvas.cs`: the browser as C#. `Rows<T>` is an Array, `Table<K,V>` a Map, `Group<T>`
  a Set, `Notes<K,V>` a WeakMap, `Canvas` a CanvasRenderingContext2D, `Surface` a canvas, `Js.*` single expressions.
- `Model/*.cs`: `scene.json` and the tilesets, as the plain objects JSON.parse gives, with types.
- `People/Stride.cs`, `People/Seats.cs`, `tests/stride-seats.test.mjs`: **read them first**, they are the model.

Something of the browser that is missing: `web/src/Browser` when only a page has it, else `web/src/Platform/Js.cs` and
`consoles/Platform/Js.cs` under one name. With [Template]/[External], once for all.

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
- A nullable number (`double?`) is a plain number or null: free. A tuple with named elements is not to be read through `?.`: its names are
  not those of the JavaScript, and it gives undefined. Nor is a delegate field called behind one (`Find(...)?.Typed(x)`): "$nc0 is not a function".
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

For each module, a `tests/<part>/<name>.test.mjs` that runs the JavaScript of the site and the C# side by side on the same
clock, dice and inputs, and compares what they give and what they draw: `same`, `sameDrawing`, `check`, `done` of
`tests/village.mjs` (read its head). Cover each public function, each branch that draws, real data (`scene()`,
`manifest()`), many instants (`pass(ms)`), both ends of the limits. Aim at thousands of comparisons, cheap ones.
Make sure a test can fail: put a change of one constant in `tests/<part>/changes.mjs`, and `node tests/mutants.mjs <part>` sees it go red.

Whatever cannot run in Node (audio, video, WebSocket): fake it in the test, the same fake for both sides, and compare
the calls made to it.

A difference is a bug of the port until proven otherwise. Never loosen a comparison to get a green line.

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
