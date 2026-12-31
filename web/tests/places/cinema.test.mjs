// cinema.js and Cinema.cs: the hall through whole films, its canopy, and the view of who sits.
import { check, clock, done, pass, people, port, same, sameDrawing, scene, site, VIEWS } from "./lights.mjs";
if (process.env.STILL) globalThis.matchMedia = (query) => ({ matches: query.includes("reduced-motion"), addEventListener() {} });
const V = port(), C = await site("cinema.js"), T = await site("seats.js"), P = V.Cinema;

same("constants", [C.SCREEN, C.STAGE, C.FRONT, C.DARK_MS, C.OPENS_MS, C.CURTAIN_MS], [{ x: P.ScreenX, y: P.ScreenY, width: P.ScreenWidth, height: P.ScreenHeight }, P.Stage, P.Front, P.DarkMs, P.OpensMs, P.CurtainMs]);

const maps = scene().maps, twin = scene().maps, hall = maps.findIndex((map) => map.name === "Cinema"), HALL = maps[hall].id;
const told = [[], []];
C.openHall(HALL, { place: (at) => told[0].push(["place", at]), sits: (row) => told[0].push(["sits", row]) });
P.OpenHall(HALL, (at) => told[1].push(["place", at]), (row) => told[1].push(["sits", row]));
function heard(name) { same(name + ", what the page is told", ...told); check(name + ", as many", told[0].length === told[1].length); const many = told[0].length; told[0].length = told[1].length = 0; return many; }

let drawn = 0;
function both(name, n) {
    const [px, cameraX, cameraY, width, height] = VIEWS[n % VIEWS.length], now = clock.now;
    const [js, cs] = people(V, Array.from({ length: n % 5 }, (_, i) => ["@" + i, 4 + i * 1.37 + n % 7 / 4, 9 + (n + i) % 13 / 4]));
    if (n % 9 === 0) for (let i = 0; i < 3; i++) {
        const at = (n / 9 + i) % 4 === 0 ? null : { map: HALL, x: 6 + i, y: 12.25, front: 13, behind: true };
        T.seat("@" + i, at);
        V.Seats.Seat("@" + i, at && Object.assign(new V.SeatPlace(), { Map: at.map, X: at.x, Y: at.y, Front: at.front, Behind: at.behind }));
    }
    same(name + ", hallAt", C.hallAt(now), P.HallAt(now));
    for (const at of [hall, n % maps.length]) drawn += sameDrawing(`${name}, hall ${maps[at].id}`, (ctx) => C.drawHall(ctx, maps[at], px, cameraX, cameraY, width, height, js, now), (ctx) => P.DrawHall(ctx, twin[at], px, cameraX, cameraY, width, height, cs, now)) > 0;
    for (const key of [C.STAGE, "cinema.seat"]) sameDrawing(`${name}, curtain ${key}`, (ctx) => C.drawCurtain(ctx, key, 11.3 - cameraX, 7 - cameraY, px, now), (ctx) => P.DrawCurtain(ctx, key, 11.3 - cameraX, 7 - cameraY, px, now));
    for (const key of [C.FRONT, "buildings.studio"]) sameDrawing(`${name}, canopy ${key}`, (ctx) => C.drawCanopy(ctx, key, 100.5 - cameraX, 20 - cameraY, px, now), (ctx) => P.DrawCanopy(ctx, key, 100.5 - cameraX, 20 - cameraY, px, now));
    heard(name);
}

// The canopy: titles of every kind, long enough to go by or not
const TITLES = [null, "", "Dune", "DUNE", "Amélie Poulain — le fabuleux destin", "千と千尋の神隠し", "🎬🎬", "2001: A Space Odyssey (1968) | 4K & HDR!", "Rock 'n’ roll + jazz / soul?", "...", "- - a - -", "ß ﬁ ǆ İı",
    "x".repeat(300), "a b ".repeat(90), "\ud83d lone", "tab\tand\nline", 42, "constructor __proto__ toString", "It’s 9,5 – “quoted” #1 @home", " - ", "Ⅷ ½ ﷺ"];
for (const title of TITLES) if (title !== null) same("letters " + title, C.letters(title), P.Letters(title));
for (let i = 32; i < 0x3000; i += 1) same("letter " + i, C.letters("a" + String.fromCodePoint(i) + "b"), P.Letters("a" + String.fromCodePoint(i) + "b"));
for (const title of TITLES) for (const live of [false, true, undefined]) {
    C.announce(title, live); P.Announce(title, live ?? false);
    for (let i = 0; i < 25; i++) {
        const [px] = VIEWS[i % VIEWS.length];
        sameDrawing(`canopy says ${title} ${live} ${i}`, (ctx) => C.drawCanopy(ctx, C.FRONT, 10, 20.5, px, clock.now), (ctx) => P.DrawCanopy(ctx, C.FRONT, 10, 20.5, px, clock.now));
        pass(i % 3 ? 61 : 977);
    }
}

let n = 0;
both("no film", n++);
C.lighten(); P.Lighten(null);
C.dim(clock.now); P.Dim(clock.now, null);
for (let i = 0; i < 120; i++) { both("lights down " + i, n++); pass(i < 60 ? 43 : 311); }
C.dim(clock.now); P.Dim(clock.now, null);
both("one after the other", n++);
C.lighten(); P.Lighten(null);
for (let i = 0; i < 12; i++) { both("lights up " + i, n++); pass(83); if (i === 5) { C.lighten(); P.Lighten(null); } }
C.dim(clock.now - 5000); P.Dim(clock.now - 5000, null);
for (let i = 0; i < 40; i++) { both("down before it was lit " + i, n++); pass(59); }
C.lighten(); P.Lighten(null);
for (let i = 0; i < 16; i++) { pass(100); }
both("nearly lit", n++);
C.dim(clock.now); P.Dim(clock.now, null);
for (let i = 0; i < 40; i++) { both("from nearly lit " + i, n++); pass(59); }
C.lighten(clock.now + 40); P.Lighten(clock.now + 40);
for (let i = 0; i < 40; i++) { both("the end " + i, n++); pass(97); }
// Whoever comes in the middle of a film
C.dim(clock.now - 1e6, clock.now); P.Dim(clock.now - 1e6, clock.now);
for (let i = 0; i < 150; i++) { both("in the middle " + i, n++); pass(i % 2 ? 9 : 733); }
if (!process.env.STILL) check("the hall was dark most of the time", drawn > 300, "only " + drawn);

// The view of who sits: windows of every size, boxes of the page or none
let sat = 0;
for (let i = 0; i < 4000; i++) {
    const width = 320 + (i * 37) % 1700, height = 300 + (i * 53) % 1100, row = 9 + (i % 11) * 0.5 + 0.25;
    const taken = { top: i % 3 ? 0 : 40 + i % 60, right: i % 4 ? 0 : 280, bottom: i % 5 ? 0 : 60 + i % 50, clear: i % 7 ? 0 : 34 };
    const px = C.sizeFor(width, height, row, taken);
    same("size " + i, px, P.SizeFor(width, height, row, new V.HallTaken(taken.top, taken.right, taken.bottom, taken.clear)));
    const stands = i % 6 === 0, at = { x: 7 + i % 9, y: row }, where = stands ? at : { x: 7 + i % 9, y: row + (i % 2 ? 1 : 0.5) }, one = { x: 1.5, y: -2 }, two = { x: 1.5, y: -2 };
    const map = i % 13 === 0 ? 0 : hall;
    C.frameHall(maps[map], px, one, width, height, at, { renderX: where.x, renderY: where.y });
    P.FrameHall(twin[map], px, two, width, height, at, Object.assign(new V.Person(), { RenderX: where.x, RenderY: where.y }));
    same("camera " + i, one, two);
    sat += one.x !== 1.5;
    heard("framed " + i);
}
check("some sat, some did not", sat > 1000 && sat < 4000);
// Nobody is told
C.openHall(HALL, {}); P.OpenHall(HALL, null, null);
both("nobody told", n++);
done("cinema" + (process.env.STILL ? ", less movement" : ""));
