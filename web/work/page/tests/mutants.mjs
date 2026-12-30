// Can the tests fail? One thing is changed in a copy of the bundle, in the page's own classes, and
// the scenario that should see it is played: it has to go red. ONLY=name for one of them.
import fs from "node:fs";
import path from "node:path";
import { spawnSync } from "node:child_process";
import { MINE } from "./pair.mjs";
const bundle = fs.readFileSync(path.join(MINE, "out.js"), "utf8"), from = bundle.indexOf('Transpose.define("Village.Host"');
const MUTANTS = [
    ["a word of a parcel", "Nobody has it.", "Nobody has it!", "land"],
    ["the lines kept", "LogLines: 60", "LogLines: 59", "room"],
    ["the size of a picture", "PictureHigh: 72", "PictureHigh: 71", "room"],
    ["a claim refused", '"Somebody was faster: it is taken."', '"Somebody was faster."', "land"],
    ["the wait for the homeserver", "AccountWaitMs: 1500", "AccountWaitMs: 9000", "who"],
    ["nearer than before", "zoom >= was", "zoom < was", "things"],
    ["the calls kept", "> 200", "> 199", "things"],
    ["the map of the cinema", 'Hall: "6"', 'Hall: "5"', "line"],
    ["a use, over the head", '"* " + ', '"" + ', "things"],
    ["the title of a phone's card", '"Cosmos village"', '"Village"', "phone"],
    ["the room asked for again", '"Join "', '"Enter "', "rest"],
];
let missed = 0;
for (const [name, was, is, scenario] of MUTANTS) {
    if (!name.includes(process.env.ONLY ?? "")) continue;
    const at = bundle.indexOf(was, from);
    if (at < 0) { console.log("NOT FOUND " + name + ": " + was); missed++; continue; }
    const dir = path.join(MINE, "sides/mutant");
    fs.rmSync(dir, { recursive: true, force: true });
    fs.cpSync(path.join(MINE, "dist"), dir, { recursive: true });
    fs.writeFileSync(path.join(dir, "village.js"), bundle.slice(0, at) + is + bundle.slice(at + was.length));
    const { stdout } = spawnSync("node", [path.join(MINE, "tests/member.test.mjs")], { encoding: "utf8", env: { ...process.env, ONLY: scenario, CS: dir, SHOW: "1", COVER: "" } });
    const found = /(\d+) different/.exec(stdout)?.[1];
    if (!(found > 0)) missed++;
    console.log(`${found > 0 ? "seen  " : "MISSED"} ${name} (${scenario}): ${found} different; line ${bundle.slice(0, at).split("\n").length}; ${/DIFFERENT (.*?)…/s.exec(stdout)?.[1].split("\n")[0] ?? ""}`);
}
console.log(missed ? missed + " missed" : "all seen");
process.exitCode = missed ? 1 : 0;
