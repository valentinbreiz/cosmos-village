// Can the tests fail? One change at a time in a copy of the bundle: each must
// turn one of them red. node tests/mutants.mjs (BUNDLE as for the tests).
import fs from "node:fs";
import path from "node:path";
import { spawnSync } from "node:child_process";
import { fileURLToPath } from "node:url";
const here = path.dirname(fileURLToPath(import.meta.url)), bundle = path.resolve(process.env.BUNDLE ?? path.join(here, "../out.js")), text = fs.readFileSync(bundle, "utf8"), copy = path.join(here, "../mutant.js");
const from = text.indexOf('Transpose.define("Village.Engine"');
const CHANGES = [
    ["the rows of keys overlap", "RowOfKeys: 67108864", "RowOfKeys: 64", "maps"], ["the drag that steers", "TouchDeadzone: 18", "TouchDeadzone: 19", "walk"], ["the pace of the zoom", "-deltaMs / 90", "-deltaMs / 91", "walk"],
    ["when the zoom stops", "< 0.002", "< 0.003", "walk"], ["how often it is told", "> 100)", "> 110)", "walk"], ["the wheel", "* 0.0012", "* 0.0013", "walk"], ["lines of the wheel", "e.deltaY * 33", "e.deltaY * 32", "walk"],
    ["the size of the joystick", "<= 58", "<= 57", "walk"], ["the longest frame", "Math.min(40, timestamp", "Math.min(41, timestamp", "walk"], ["the first frame", "=== 0 ? 16 :", "=== 0 ? 17 :", "walk"],
    ["how far one snaps", "Math.abs(dx) > 3", "Math.abs(dx) > 4", "walk"], ["the pace of the others", "rate / 3.5", "rate / 3.6", "walk"], ["the foot of a room", "+ 80)", "+ 81)", "walk"], ["a room that fits", "/ 2) - 20", "/ 2) - 21", "walk"],
    ["the zoom of a room", "? 0.5 : 0.65", "? 0.5 : 0.66", "maps"], ["the time left of a step", "Math.min(left, player.StepMs)", "0", "walk"], ["the way one looks", 'directionKey === "left" ? 1', 'directionKey === "left" ? 2', "walk"],
    ["a click done already", "< 500", "< 700", "walk"], ["a finger at the foot", "* 0.4)", "* 0.5)", "walk"], ["a refused door", "this._currentMapId = previousMapId;", "", "maps"], ["what is forgotten of the ground", "this._collisionByMap.clear();", "", "maps"],
    ["nobody waits for the move", "(await Transpose.toPromise(this._moveReport));", "", "maps"], ["a tile of a door", "n < 16", "n < 15", "maps"], ["a listener that stays", 'window.removeEventListener("blur", this._onBlur);', "", "walk"],
    ["a selection that is not told", 'OnPlotSelected(this._selectedPlotId', 'OnPlotSelected(null', "walk"], ["the state after a whole map", "this._renderCameraX = renderCameraX;", "", "maps"],
];
const only = process.env.ONLY ? new RegExp(process.env.ONLY) : /./;
let alive = 0;
for (const [name, was, is, test] of CHANGES.filter(([name]) => only.test(name))) {
    const at = text.indexOf(was, from);
    if (at < 0) { console.log("NOT FOUND ", name); alive++; continue; }
    fs.writeFileSync(copy, text.slice(0, at) + is + text.slice(at + was.length));
    const ran = spawnSync(process.execPath, [path.join(here, `engine-${test}.test.mjs`)], { env: { ...process.env, BUNDLE: copy }, encoding: "utf8" });
    const red = ran.status !== 0, last = (ran.stdout.trim().split("\n").at(-1) ?? "").slice(0, 90);
    if (!red) alive++;
    console.log(red ? "red   " : "GREEN ", name, "|", last || ran.stderr.split("\n").find((line) => line.includes("Error"))?.slice(0, 120));
}
fs.rmSync(copy, { force: true });
console.log(`${CHANGES.length} changes, ${alive} that no test sees`);
process.exit(alive ? 1 : 0);
