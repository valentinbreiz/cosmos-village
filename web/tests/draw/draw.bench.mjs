// How long one picture takes, JavaScript and C#, on a canvas that does nothing:
// what is left is the engine's own work. REAL=1 on a bundle with all the parts,
// or the C# pays for what the test translates between the two.
import { clock } from "../village.mjs";
import { S, laid, twins } from "./twins.mjs";

const nothing = new Proxy({ getTransform: () => ({ a: 1 }), measureText: (text) => ({ width: text.length * 6 }) }, { get: (own, name) => own[name] ?? (() => {}), set: () => true });
const canvas = { ...nothing };
for (const name of ["save", "restore", "beginPath", "closePath", "moveTo", "lineTo", "arc", "arcTo", "ellipse", "rect", "roundRect", "fill", "stroke", "clip", "fillRect", "strokeRect", "clearRect",
    "drawImage", "fillText", "strokeText", "setLineDash", "translate", "rotate", "scale", "drawWet", "drawClubFloor", "drawClubLights", "drawHall", "drawSky", "drawMist", "drawMoonlight", "drawRisen",
    "drawGhosts", "drawPanes", "drawCurtain", "drawCanopy", "drawDoor", "drawWorn", "layThings", "layAnimals", "thing", "animal"]) canvas[name] = () => {};
canvas.measureText = (text) => ({ width: text.length * 6 });
canvas.getTransform = () => ({ a: 1 });

/**
 * V8 keeps an object that many things were added to as a table, slower to read.
 * One that serves as a prototype is made fast again. The engine is put together
 * by hand here, where its constructor would have given a fast one. FAST=1: the
 * namespace of the C# and its static classes as well, which the page could do.
 */
const fast = (one) => { function As() {} As.prototype = one; for (let n = 0; n < 20; n++) new As(); return one; };
if (process.env.FAST) for (const name of [...Object.keys(globalThis.Village), null]) { const one = name === null ? globalThis.Village : globalThis.Village[name]; if (one && /function|object/.test(typeof one)) fast(one); }

const ROUNDS = 40, PICTURES = 150;
laid.things = laid.animals = [];
for (const [name, to] of Object.entries({
    "the commons": { map: "1", me: { tileX: 27, tileY: 25 }, scale: 1.3, camera: [500, 700] },
    "the commons from afar": { map: "1", me: { tileX: 60, tileY: 25 }, scale: 0.5, camera: [320, 0] },
    "a room": { map: "2", me: { tileX: 11, tileY: 12 }, scale: 1.5, camera: [-112, -60] },
    "the castle": { map: "7", me: { tileX: 24, tileY: 40 }, scale: 1.5, camera: [500, 1500] },
})) {
    const both = twins().set({ zoom: [1, 1], remotes: Array.from({ length: 12 }, (_, n) => ({ userId: "@" + n, name: "Member " + n, avatarUrl: "face.png", tileX: to.me.tileX + n % 4, tileY: to.me.tileY - n % 3 })), ...to });
    both.js.ctx = both.cs._ctx = canvas;
    fast(both.cs);
    const best = { js: Infinity, cs: Infinity };
    for (let round = 0; round < ROUNDS; round++) for (const [side, draw] of [["js", () => S.draw(both.js)], ["cs", () => both.cs.Draw()]]) {
        const from = process.hrtime.bigint();
        for (let n = 0; n < PICTURES; n++) { clock.now += 16; draw(); }
        best[side] = Math.min(best[side], Number(process.hrtime.bigint() - from) / 1e6 / PICTURES);
    }
    console.log(`${name.padEnd(24)} js ${best.js.toFixed(3)} ms   c# ${best.cs.toFixed(3)} ms   x${(best.cs / best.js).toFixed(2)}`);
}
process.exit(0);
