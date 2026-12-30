// Can the tests fail? Changes one thing at a time in the C# side of a copy of
// the bundle, and says which changes no test sees.
//     BUNDLE=out.js node tests/mutate.mjs [class...]
import { execFile } from "node:child_process";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import { fileURLToPath } from "node:url";
const here = path.dirname(fileURLToPath(import.meta.url)), bundle = path.resolve(process.env.BUNDLE), source = fs.readFileSync(bundle, "utf8"), lines = source.split("\n");
const TESTS = { "Village.Tiles": ["tiles"], "Village.Tiles.Around": ["tiles"], "Village.Walls": ["walls"], "Village.Atlas": ["atlas"], "Village.ChatBubbles": ["atlas"], "Village.Bases": ["bases"], "Village.Paint": ["paint"], "Village.PaintKeeper": ["paint"],
    "Village.Houses": ["houses"], "Village.HouseKeeper": ["houses"], "Village.Parcels": ["parcels"], "Village.ParcelKeeper": ["parcels"], "Village.FurnitureKeeper": ["furniture"] };
const CHANGES = [[/(?<![\w.$"#])(\d+(?:\.\d+)?)(?![\w.]|px)/g, (m) => String(Number(m) + 1)], [/ < /g, () => " <= "], [/ > /g, () => " >= "], [/ <= /g, () => " < "], [/ >= /g, () => " > "], [/ === /g, () => " !== "], [/ !== /g, () => " === "],
    [/ && /g, () => " || "], [/ \|\| /g, () => " && "], [/ \+ /g, () => " - "], [/ - /g, () => " + "], [/ \/ /g, () => " * "], [/ % /g, () => " * "], [/\btrue\b/g, () => "false"], [/\bfalse\b/g, () => "true"], [/Math\.max/g, () => "Math.min"], [/Math\.min/g, () => "Math.max"],
    [/Math\.floor/g, () => "Math.ceil"], [/Math\.round/g, () => "Math.floor"], [/"([a-zA-Z#][^"]*)"/g, (m) => m.slice(0, -1) + "_\""], [/if \(!\(/g, () => "if (("], [/if \(!(?=[A-Za-z])/g, () => "if ("], [/\bcontinue;/g, () => ";"], [/ == null/g, () => " != null"], [/ != null/g, () => " == null"], [/ \?\? /g, () => " && "]];
const only = process.argv.slice(2), mutants = [];
for (const name in TESTS) {
    if (only.length && !only.includes(name.slice(8))) continue;
    const from = lines.findIndex((line) => line.includes(`Transpose.define("${name}"`)), to = lines.findIndex((line, i) => i > from && line.startsWith("    });"));
    if (from < 0) throw new Error("no " + name);
    for (let i = from + 1; i < to; i++) {
        if (/onLoaded === undefined|\$kind|^\s*\w+: (null|0|""|false),?\s*$/.test(lines[i])) continue;
        for (const [what, by] of CHANGES) for (const found of lines[i].matchAll(what)) {
            // The step of a loop: nothing to see but a loop that never ends
            if (/\(\((\w+)\) \+ 1\) \| 0/.test(lines[i].slice(Math.max(0, found.index - 14), found.index + 12))) continue;
            mutants.push({ name, line: i, text: lines[i].slice(0, found.index) + by(found[0]) + lines[i].slice(found.index + found[0].length) });
        }
    }
}
const scratch = fs.mkdtempSync(path.join(here, "../mutants-")), left = [];
let next = 0, seen = 0;
async function worker(id) {
    while (next < mutants.length) {
        const one = mutants[next++], file = path.join(scratch, id + ".js"), kept = lines[one.line];
        fs.writeFileSync(file, lines.map((line, i) => (i === one.line ? one.text : line)).join("\n"));
        let red = false;
        for (const test of TESTS[one.name]) red ||= await new Promise((then) => execFile("node", [path.join(here, test + ".test.mjs")], { env: { ...process.env, BUNDLE: file }, timeout: 20000, maxBuffer: 1e8 }, (error) => then(!!error)));
        if (red) seen++;
        else {
            // What is around the change, in a long line
            let at = 0;
            while (kept[at] === one.text[at]) at++;
            left.push(`${one.name}:${one.line + 1}\n    - ${kept.slice(Math.max(0, at - 90), at + 70).trim()}\n    + ${one.text.slice(Math.max(0, at - 90), at + 70).trim()}`);
        }
    }
}
await Promise.all(Array.from({ length: Math.max(2, os.cpus().length - 2) }, (_, id) => worker(id)));
fs.rmSync(scratch, { recursive: true });
console.log(left.join("\n"));
console.log(`${mutants.length} changes: ${seen} seen, ${left.length} not`);
