// Whether the tests can fail: one thing is changed in a copy of the bundle, and
// they must go red. `BUNDLE=out.js node mutants.mjs`
import { spawnSync } from "node:child_process";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const here = path.dirname(fileURLToPath(import.meta.url)), bundle = path.resolve(process.env.BUNDLE), text = fs.readFileSync(bundle, "utf8"), copy = path.join(here, "..", "mutant.js");
/** [the test that must see it, the class it is in, what is there, what is put in its place] */
const MUTANTS = [
    ["animals", "Animals", "Stands: 2", "Stands: 2.01"],
    ["animals", "Animals", "slot * 0.8", "slot * 0.8000001"],
    ["animals", "Animals", "return Math.sqrt(((b[0] - a[0]) * (b[0] - a[0])) + ((b[1] - a[1]) * (b[1] - a[1])) + ((b[2] - a[2]) * (b[2] - a[2])));", "return Math.hypot(b[0] - a[0], b[1] - a[1], b[2] - a[2]);"],
    ["animals", "Animals", "last < 8", "last < 7"],
    ["animals", "Animals", "Math.max(0.5, away / kind.speed)", "Math.max(0.6, away / kind.speed)"],
    ["animals", "Animals", "hour < last : hour >= first", "hour <= last : hour > first + 0.01"],
    ["animals", "Animals", "Math.max(0.35, ", "Math.max(0.3, "],
    ["animals", "Animals", "Depth: 0.92", "Depth: 0.921"],
    ["animals", "Animals", "px * 0.07", "px * 0.071"],
    // The last heart is gone after 1340 ms: 1400 would change nothing
    ["animals", "Animals", "HeartsMs: 1500", "HeartsMs: 1300"],
    ["animals", "AnimalPen", "Math.min(1, alpha)", "alpha"],
    ["animals", "Butterfly", "Shift: 0.02", "Shift: 0.021"],
    ["animals", "Butterfly", "Together: 1.5", "Together: 1"],
    ["animals", "Cat", "StepsBack: 250", "StepsBack: 260"],
    ["animals", "Cat", "Breath: 4800", "Breath: 4801"],
    ["animals", "Crow", "HopTakes: 0.17", "HopTakes: 0.171"],
    ["animals", "Crow", "MendsMs: 700", "MendsMs: 690"],
    ["animals", "Fish", "CalledMs: 1300", "CalledMs: 1310"],
    ["animals", "Fish", "BiteMs: 380", "BiteMs: 381"],
    ["animals", "Frog", "PierRight: 73", "PierRight: 72"],
    ["animals", "Frog", "Dusk: 20", "Dusk: 20.1"],
    ["animals", "Gull", "GulpMs: 400", "GulpMs: 380"],
    ["animals", "Pigeon", "Each: 620", "Each: 600"],
    ["animals", "Spider", "Slips: 6", "Slips: 5"],
    ["animals", "Worm", "GoneAt: 22", "GoneAt: 21"],
    ["animals", "Worm", "Closes: 0.3", "Closes: 0.31"],
    ["meet", "Meeting", "Decides: 1200", "Decides: 1300"],
    ["meet", "Meeting", "Gap: 10", "Gap: 11"],
    ["meet", "Meeting", "kind.reach - 0.25", "kind.reach"],
    ["meet", "Meeting", "\"Not again so soon.\"", "\"Not so soon.\""],
];
let missed = 0;
for (const [test, type, was, is] of MUTANTS) {
    const start = text.indexOf(`Transpose.define("Village.${type}"`), at = text.indexOf(was, start), end = text.indexOf("\n    Transpose.define(", start);
    if (start < 0 || at < 0 || at > end) { console.log(`NOT THERE  ${type}: ${was}`); missed++; continue; }
    fs.writeFileSync(copy, text.slice(0, at) + is + text.slice(at + was.length));
    const { status, stdout } = spawnSync(process.execPath, [path.join(here, test + ".test.mjs")], { env: { ...process.env, BUNDLE: copy, FEW: "1" }, encoding: "utf8" });
    const red = status === 1 && / [1-9]\d* different/.test(stdout);
    if (!red) missed++;
    console.log(`${red ? "red " : "NOT SEEN"}  ${type}: ${was.slice(0, 60)} -> ${is.slice(0, 60)}  (${stdout.trim().split("\n").at(-1)})`);
}
fs.rmSync(copy, { force: true });
console.log(`${MUTANTS.length - missed} of ${MUTANTS.length} changes were seen`);
process.exit(missed ? 1 : 0);
