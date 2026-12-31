import { check, done, port, same, sameDrawing, scene, site } from "../village.mjs";
import { made, numbers, people, sheet, sprites, still } from "./world.mjs";
const V = port(), C = V.Castle, S = await site("castle.js"), any = numbers(17);
const one = scene(), two = scene(), W = 1280, H = 800;
const commons = one.maps.findIndex((map) => (map.buildings ?? []).some((b) => b.spriteKey === "buildings.castle"));
const js = one.maps[commons], cs = two.maps[commons], at = js.buildings.findIndex((b) => b.spriteKey === "buildings.castle"), castle = js.buildings[at];
let now = 5000;

// --- the door: towards it, in front of it, away from it, at any pace ---
const sprite = sprites(V, "buildings.castle"), frames = sheet.frames;
const door = (name, building, who, moves = frames, x = 100.5, y = -40, px = 41.6) => sameDrawing(name,
    (ctx) => S.drawDoor(ctx, js.buildings[building], moves, sprite.js, x, y, px, who?.js, now), (ctx) => C.DrawDoor(ctx, cs.buildings[building], moves, sprite.cs, x, y, px, who?.cs ?? null, now));
const middle = castle.x + castle.width / 2 - 0.5, foot = castle.y + castle.height, person = (x, y) => { const p = people(V, [[x, y]]); return { js: p.js[0], cs: p.cs[0] }; };
let drawn = 0;
const doors = new Set();
for (let n = 0; n < 6000; n++) {
    const far = Math.abs((n * 0.05) % 24 - 12) + (n % 700 < 300 ? 0 : 1), way = any(0, 3.2);
    const lines = door("door " + n, at, person(middle + Math.cos(way) * far, foot + Math.sin(way) * far), frames, any(-300, 900), any(-300, 300), [16, 20.8, 41.6, 128][n % 4]);
    if (lines) drawn++;
    now += n % 900 < 400 ? 16.7 : any(1, 400);
    if (n % 1500 === 1499) still.matches = !still.matches;
}
still.matches = false;
check("the door was drawn each time", drawn === 6000, String(drawn));
for (let n = 0; n < js.buildings.length; n++) if (n !== at) same("no door on another", door("another building " + n, n, person(middle, foot)), 0);
door("nobody", at, null);
door("no frames", at, person(middle, foot), null);
for (const part of ["unlock", "open", "swirl", "shut"]) { const less = { ...frames }; delete less["castle.door." + part]; door("without " + part, at, person(middle, foot), less); }
for (const off of [5.4999, 5.5, 5.5001]) { door("at the edge " + off, at, person(middle + off, foot)); now += 10; }

// --- the mist, from where it is seen and from where it is not ---
const mist = (name, map, px, x, y, building = false, width = W, height = H) => {
    const before = made.length;
    let mine = 0;
    const lines = sameDrawing(name, (ctx) => { S.drawMist(ctx, one.maps[map], px, x, y, width, height, building, now); mine = made.length - before; }, (ctx) => C.DrawMist(ctx, two.maps[map], px, x, y, width, height, building, now));
    same(name + ", as many canvases made", mine, made.length - before - mine);
    return lines;
};
let seen = 0, unseen = 0;
for (let n = 0; n < 5000; n++) {
    const px = [16, 20.8, 32, 41.6, 64, 128][n % 6], x = Math.round((castle.x + any(-45, 65)) * px), y = Math.round((castle.y + any(-40, 50)) * px);
    if (mist(`mist ${n} ${px} ${x} ${y}`, commons, px, x, y, n % 37 === 0, n % 5 ? W : 390, n % 5 ? H : 700)) seen++; else unseen++;
    now += n % 1000 < 800 ? 16.7 : 300;
    if (n % 1700 === 1699) still.matches = !still.matches;
}
still.matches = false;
check("mist was seen, and not from everywhere", seen > 1500 && unseen > 500, seen + " " + unseen);
for (let m = 0; m < one.maps.length; m++) if (m !== commons) same("no mist there", mist("no mist on " + one.maps[m].name, m, 41.6, 0, 0), 0);

// --- the moon ---
let moon = 0;
for (let n = 0; n < 5000; n++) {
    const m = n % 5 ? one.maps.findIndex((map) => (map.decorations ?? []).some((d) => d.definitionKey === "castle.wall")) : n / 5 % one.maps.length;
    const px = [32, 41.6, 48, 96, 192][n % 5], x = Math.round(any(-20, 60) * px), y = Math.round(any(-25, 40) * px);
    if (n % 900 === 899) still.matches = !still.matches;
    if (sameDrawing(`moon ${n} on ${one.maps[m].name}`, (ctx) => S.drawMoonlight(ctx, one.maps[m], px, x, y, W, H, now), (ctx) => C.DrawMoonlight(ctx, two.maps[m], px, x, y, W, H, now))) moon++;
    now += any(1, 9000);
}
still.matches = false;
check("the moon was seen", moon > 1000, String(moon));
sameDrawing("a map with no pieces", (ctx) => S.drawMoonlight(ctx, { mapKind: "Interior" }, 32, 0, 0, W, H, now), (ctx) => C.DrawMoonlight(ctx, { mapKind: "Interior" }, 32, 0, 0, W, H, now));

// --- a machine too slow for the mist: it goes away, and stays away ---
const x = Math.round((castle.x + 5) * 41.6), y = Math.round(castle.y * 41.6);
const shown = [];
for (let n = 0; n < 700; n++) {
    now += n < 60 ? 40 : n < 90 ? 20 : n < 500 ? (n % 9 ? 34.5 : 34) : 16;
    shown.push(mist("slow " + n, commons, 41.6, x, y) > 0);
}
check("the mist went away for good", shown[0] && !shown[699] && shown.indexOf(false) === shown.lastIndexOf(true) + 1, String(shown.indexOf(false)));
done("castle");
