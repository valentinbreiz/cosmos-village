// Whether the tests can fail: one thing changed in a copy of the bundle, and the test that ought to see it.
// BUNDLE=out.js node tests/mutants.mjs   (a minute or two: each runs a whole test, and must end in red)
import { spawn } from "node:child_process";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const here = path.dirname(fileURLToPath(import.meta.url)), bundle = path.resolve(process.env.BUNDLE ?? path.join(here, "../out.js")), text = fs.readFileSync(bundle, "utf8");
const at = text.indexOf('Transpose.define("Village.');
const MUTANTS = [
    ["club", "BeatMs: 500", "BeatMs: 501"],
    ["club", "RigY: -0.7", "RigY: -0.6"],
    ["club", "[11.6, 23]", "[11.6, 22]"],
    ["club", "much * 0.94", "much * 0.95"],
    ["cinema", "MoodMs: 3800", "MoodMs: 3801"],
    ["cinema", "CurtainMs: 1800", "CurtainMs: 1799"],
    ["cinema", "0.55 * dx / half", "0.56 * dx / half"],
    ["cinema", "\"NOW SHOWING\"", "\"NOW PLAYING\""],
    ["video", "[A-Za-z0-9_-]{11}", "[A-Za-z0-9_-]{10,11}"],
    ["video", "id === \"videoseries\"", "id === \"videoserie\""],
    ["video", "Apart: 1.5", "Apart: 1.6"],
    // What keeps strangers out: who may speak to the page, and what a frame may do
    ["panels", "said.origin !== Village.Music.Site || ", ""],
    ["panels", " || !(said.source === this._frame.contentWindow)", ""],
    ["panels", "allow-scripts allow-same-origin allow-popups allow-popups-to-escape-sandbox allow-presentation", "allow-scripts allow-same-origin allow-popups allow-popups-to-escape-sandbox allow-presentation allow-top-navigation"],
    ["panels", "args: args }), Village.Music.Site)", "args: args }), \"*\")"],
    ["panels", "Tries: 3", "Tries: 4"],
    ["panels", "StartMs: 9000", "StartMs: 9001"],
    ["panels", "GuestMs: 5000", "GuestMs: 4999"],
    ["panels", "\"Only from inside the cinema.\"", "\"Only from inside the Studio.\""],
    ["arcade", "\"allow-scripts allow-same-origin\")", "\"allow-scripts allow-same-origin allow-popups\")"],
    ["arcade", "NothingMs: 1500", "NothingMs: 1499"],
    ["arcade", "Upright: 0.6666666666666666", "Upright: 0.7"],
    ["arcade", "\"#8b8bab\"", "\"#8b8bac\""],
];
const run = (test, file) => new Promise((good) => {
    let said = "";
    const one = spawn(process.execPath, [path.join(here, test + ".test.mjs")], { env: { ...process.env, BUNDLE: file } });
    one.stdout.on("data", (data) => { said += data; });
    one.stderr.on("data", (data) => { said += data; });
    one.on("close", (code) => good({ code, last: said.trim().split("\n").at(-1) }));
});
let alive = 0;
const waiting = MUTANTS.entries();
await Promise.all([1, 2, 3, 4].map(async (worker) => {
    for (const [n, [test, from, to]] of waiting) {
        if (text.indexOf(from, at) < 0) { alive++; console.log(`NOT FOUND ${from}`); continue; }
        const file = path.join(here, `../mutant-${worker}.js`);
        fs.writeFileSync(file, text.slice(0, at) + text.slice(at).replace(from, () => to));
        const { code, last } = await run(test, file);
        // Red by its own count of differences, not because it broke on the way
        const red = code === 1 && / [1-9]\d* different$/.test(last);
        if (!red) alive++;
        console.log(`${red ? "red  " : "GREEN"} ${n} ${test}: ${from.slice(0, 60)} -> ${to.slice(-40)}   (${last})`);
        fs.rmSync(file);
    }
}));
console.log(alive ? `${alive} of ${MUTANTS.length} went unseen` : `all ${MUTANTS.length} seen`);
process.exit(alive ? 1 : 0);
