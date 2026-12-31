// Can the tests fail? One thing at a time is changed in a copy of the bundle (changes.mjs of each part), and the test
// named there must go red, by its own count of differences and not because it broke on the way.
//     node tests/mutants.mjs [PART...]        BUNDLE=out.js, a few minutes for all
import { spawn } from "node:child_process";
import fs from "node:fs";
import path from "node:path";
import { BUNDLE, scratch, TESTS } from "./scratch.mjs";

const PARTS = fs.readdirSync(TESTS).filter((part) => fs.existsSync(path.join(TESTS, part, "changes.mjs")));
const text = fs.readFileSync(BUNDLE, "utf8"), ours = text.indexOf('Transpose.define("Village.'), into = scratch("mutants");
const chosen = process.argv.length > 2 ? process.argv.slice(2) : PARTS, changes = [];
for (const part of chosen) for (const [test, type, was, is] of (await import(`./${part}/changes.mjs`)).default) changes.push({ file: path.join(TESTS, part, test + ".test.mjs"), label: `${part}, ${type ?? test}`, type, was, is });

/** Where that is in the bundle, in its class where one is named, or -1. */
function placeOf({ type, was }) {
    const from = type ? text.indexOf(`Transpose.define("Village.${type}"`) : ours, at = from < 0 ? -1 : text.indexOf(was, from);
    return type && at > text.indexOf("\n    });", from) ? -1 : at;
}
const run = (file, bundle) => new Promise((then) => {
    let said = "";
    const one = spawn(process.execPath, [file], { env: { ...process.env, BUNDLE: bundle } });
    one.stdout.on("data", (data) => { said = (said + data).slice(-2000); });
    one.stderr.on("data", (data) => { said = (said + data).slice(-2000); });
    one.on("close", (code) => then({ code, last: said.trim().split("\n").at(-1).slice(0, 160) }));
});
let missed = 0;
const waiting = changes.entries();
await Promise.all(Array.from({ length: Number(process.env.JOBS ?? 8) }, async () => {
    for (const [n, one] of waiting) {
        const at = placeOf(one), what = `${one.label}: ${one.was.slice(0, 60)} -> ${one.is.slice(0, 60)}`;
        if (at < 0) { missed++; console.log("NOT THERE  " + what); continue; }
        const copy = path.join(into, n + ".js");
        fs.writeFileSync(copy, text.slice(0, at) + one.is + text.slice(at + one.was.length));
        const { code, last } = await run(one.file, copy), red = code === 1 && / [1-9]\d* different/.test(last);
        fs.rmSync(copy);
        if (!red) missed++;
        if (!red || process.env.ALL) console.log(`${red ? "red      " : "NOT SEEN "}  ${what}   (${last})`);
    }
}));
console.log(`${changes.length - missed} of ${changes.length} changes were seen`);
process.exit(missed ? 1 : 0);
