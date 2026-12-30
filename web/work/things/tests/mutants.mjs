// Whether the tests can fail: one small thing is changed in a copy of the bundle, and a
// test must go red. Not a list chosen by hand: every number, comparison, sign, word and
// yes or no of the classes of Things that are ours, one at a time.
//
//     BUNDLE=out.js node mutants.mjs [class]        a quarter of an hour on 24 cores; MANY=300: only so many, evenly taken
//     ROWS=65389,65402                              only those lines of the bundle, to look again at what went unseen
import { spawn } from "node:child_process";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const here = path.dirname(fileURLToPath(import.meta.url)), home = path.join(here, ".."), bundle = path.resolve(process.env.BUNDLE ?? path.join(home, "out.js")), text = fs.readFileSync(bundle, "utf8");
/** The classes, and the tests that must see them, the likeliest first. */
const OURS = [[/^(Items(\.\w+)?|Heap|HeapSlide|Deed|Planted|Plain)$/, ["items", "acts", "bag"]], [/^(Acts(\.\w+)?|ActPen|Pose|Rose)$/, ["acts", "items"]], [/^(BagKeeper(\.\w+)?|BagPage|BagPlace)$/, ["bag"]], [/^(Body(Keeper(\.\w+)?|Skills?)?)$/, ["body"]]];
const only = process.argv[2];

const SWAPS = { "<=": "<", "<": "<=", ">=": ">", ">": ">=", "===": "!==", "!==": "===", "==": "!=", "!=": "==", "&&": "||", "||": "&&", " + ": " - ", " - ": " + ", " * ": " / ", " / ": " * ", "Math.max": "Math.min", "Math.min": "Math.max", "Math.sin": "Math.cos", "Math.cos": "Math.sin", "Math.floor": "Math.ceil", "Math.ceil": "Math.floor", "Math.round": "Math.floor", true: "false", false: "true" };
const TOKENS = /"(?:[^"\\]|\\.)*"|=>|\+=|-=|<=|>=|===|!==|==|!=|&&|\|\|| \+ | - | \* | \/ |<|>|Math\.(?:max|min|sin|cos|floor|ceil|round)\b|\b(?:true|false)\b|(?<![\w.$])\d+(?:\.\d+)?\b/g;
/** What Transpose writes around everything, where a change is no change or no longer the code. */
const FRAME = [/\(\(\((\w+)\) \+ 1\) \| 0\)/g, /if \(\w+ === undefined\)/g, /\$nc\d+ == null \? null/g, / \?\? ""\)/g, /\(""\s*\+/g, /"[^"]*"(?=: function|\s*,\s*\{)/g, /\$kind: "[^"]*"/g, /void 0/g, /\$literal: true/g];

const sites = [];
for (const found of text.matchAll(/^ {4}Transpose\.define\("Village\.([\w.]+)", \{/gm)) {
    const [, name] = found, tests = OURS.find(([names]) => names.test(name))?.[1];
    if (!tests || (only && !name.startsWith(only))) continue;
    const start = found.index + found[0].length, end = text.indexOf("\n    });\n", start), code = text.slice(start, end);
    const frame = new Uint8Array(code.length);
    for (const what of FRAME) for (const one of code.matchAll(what)) frame.fill(1, one.index, one.index + one[0].length);
    // The fields of an object, which its constructor sets: those of a class (statics) are constants
    for (const one of code.matchAll(/^ {8}fields: \{[^}]*\}/gm)) frame.fill(1, one.index, one.index + one[0].length);
    for (const { 0: token, index } of code.matchAll(TOKENS)) {
        if (frame[index] || token === "=>" || token === "+=" || token === "-=") continue;
        const is = SWAPS[token] ?? (token[0] === '"' ? (token.length > 2 ? token.slice(0, -1) + "~\"" : "\"~\"") : token.includes(".") ? String(Number(token) * 1.15) : String(Number(token) + 1));
        const line = code.slice(code.lastIndexOf("\n", index) + 1, code.indexOf("\n", index)).trim();
        sites.push({ name, tests, at: start + index, token, is, line, row: text.slice(0, start + index).split("\n").length });
    }
}
if (process.env.ROWS) { const rows = new Set(process.env.ROWS.split(",").map(Number)); sites.splice(0, sites.length, ...sites.filter((site) => rows.has(site.row))); }
const step = process.env.MANY ? Math.max(1, sites.length / Number(process.env.MANY)) : 1, chosen = Array.from({ length: Math.floor(sites.length / step) }, (_, n) => sites[Math.floor(n * step)]);
const folder = path.join(home, "mut");
fs.rmSync(folder, { recursive: true, force: true });
fs.mkdirSync(folder);

const run = (test, file, few) => new Promise((good) => {
    let said = "";
    const env = { ...process.env, BUNDLE: file }; delete env.FEW; if (few) env.FEW = "1";
    const one = spawn(process.execPath, [path.join(here, test + ".test.mjs")], { env }), timer = setTimeout(() => one.kill("SIGKILL"), 60000);
    one.stdout.on("data", (data) => { said = (said + data).slice(-400); });
    one.stderr.resume();
    one.on("close", (code) => { clearTimeout(timer); good(code === 0 ? null : / [1-9]\d* different\s*$/.test(said) ? "red" : "broke"); });
});
const counted = { red: 0, broke: 0 }, alive = [], waiting = chosen[Symbol.iterator]();
await Promise.all(Array.from({ length: Number(process.env.JOBS ?? 24) }, async (_, worker) => {
    const file = path.join(folder, worker + ".js");
    for (const site of waiting) {
        fs.writeFileSync(file, text.slice(0, site.at) + site.is + text.slice(site.at + site.token.length));
        let seen = await run(site.tests[0], file, true);
        for (const test of seen ? [] : site.tests) if (!(seen = await run(test, file, false))) continue; else break;
        if (seen) counted[seen]++; else alive.push(site);
    }
}));
fs.rmSync(folder, { recursive: true, force: true });
for (const { name, row, token, is, line } of alive.sort((a, b) => a.row - b.row)) console.log(`GREEN ${name}:${row}  ${token} -> ${is}   ${line.slice(0, 170)}`);
console.log(`${chosen.length} changes of ${sites.length} there are: ${counted.red} red, ${counted.broke} broke it, ${alive.length} not seen`);
