// club.js and Club.cs on every map of the village, through whole loops of the lights, dark, fading and lit again.
import { check, clock, done, elementCanvas, pass, people, port, same, sameDrawing, scene, site, VIEWS } from "./lights.mjs";
if (process.env.NO_OFFSCREEN) { delete globalThis.OffscreenCanvas; globalThis.document.createElement = elementCanvas; }
const V = port(), C = await site("club.js"), P = V.Club;

same("constants", [C.BEAT_MS, C.LOOP_BEATS, C.FADE_MS, C.PICTURE_MS, C.FLOOR], [P.BeatMs, P.LoopBeats, P.FadeMs, P.PictureMs, { x: P.FloorX, y: P.FloorY, width: P.FloorWidth, height: P.FloorHeight }]);
for (let step = 0; step < 70; step++) for (let y = 0; y < 9; y++) for (let x = 0; x < 8; x++) same(`tile ${x} ${y} ${step}`, C.tile(x, y, step), P.Tile(x, y, step));

const maps = scene().maps, twin = scene().maps, studio = maps.findIndex((map) => map.name === "Studio Interior");
// The furniture of the Studio is the live server's to say: speakers before the wall, cabinets to play at,
// one half off the map, one between two pixels
for (const map of [maps[studio], twin[studio]]) map.decorations.push(...[2, 4.25, 6, 8].map((x) => ({ x, y: 0.5, definitionKey: "music.speaker" })), { x: 5, y: 3, definitionKey: "recreation.arcade.red" }, { x: 18.25, y: 14.53, definitionKey: "recreation.arcade.green" }, { x: -0.4, y: -1.7, definitionKey: "music.speaker" });
maps.push({ id: "bare", width: 9, height: 7 }); twin.push({ id: "bare", width: 9, height: 7 });

let lit = 0;
function both(name, n, seen = VIEWS[n % VIEWS.length]) {
    const [px, cameraX, cameraY, width, height] = seen, now = clock.now;
    const list = Array.from({ length: n % 4 }, (_, i) => ["@" + i, 3 + i * 1.37 + n % 7 / 4, 5 + (n + i) % 9 / 4]);
    const [js, cs] = people(V, list);
    for (const at of [studio, n % maps.length]) {
        lit += sameDrawing(`${name}, floor of ${maps[at].id}`, (ctx) => C.drawClubFloor(ctx, maps[at], px, cameraX, cameraY, now), (ctx) => P.DrawFloor(ctx, twin[at], px, cameraX, cameraY, now)) > 0;
        lit += sameDrawing(`${name}, lights of ${maps[at].id}`, (ctx) => C.drawClubLights(ctx, maps[at], px, cameraX, cameraY, width, height, js, now), (ctx) => P.DrawLights(ctx, twin[at], px, cameraX, cameraY, width, height, cs, now)) > 0;
        same(`${name}, level of ${maps[at].id}`, C.level(maps[at].id, now), P.Level(maps[at].id, now));
    }
    same(`${name}, level by itself`, C.level(maps[studio].id), P.Level(maps[studio].id, null));
}

const ID = maps[studio].id;
C.unlight(); P.Unlight(null);
both("nothing plays", 0);
let n = 0;
for (const [map, late] of [[ID, 0], [ID, 73456.7], [maps[1].id, -900], ["bare", 5000]]) {
    C.light(map, clock.now - late); P.Light(map, clock.now - late, null);
    // Two whole loops, at every distance from the beat
    for (let i = 0; i < 260; i++) { both(`${map} late ${late}, ${i}`, n++); pass(i % 5 === 0 ? 17 : 131.7); }
    // Told again: the same party, which began a moment sooner
    C.light(map, clock.now - late - 1234.5); P.Light(map, clock.now - late - 1234.5, null);
    for (let i = 0; i < 20; i++) { both(`${map} told again, ${i}`, n++); pass(41); }
    C.unlight(); P.Unlight(null);
    for (let i = 0; i < 30; i++) { both(`${map} ends, ${i}`, n++); pass(67); if (i === 9) { C.unlight(); P.Unlight(null); } }
}
// One that starts while the one before fades
C.light(ID, clock.now); P.Light(ID, clock.now, null); pass(700);
C.unlight(); P.Unlight(null); pass(300);
C.light(ID, clock.now - 60, clock.now); P.Light(ID, clock.now - 60, clock.now);
for (let i = 0; i < 60; i++) { both("again, " + i, n++); pass(33); }
C.unlight(clock.now + 100); P.Unlight(clock.now + 100);
for (let i = 0; i < 60; i++) { both("off, " + i, n++); pass(33); }
check("most of it was lit", lit > 1500, "only " + lit);
done("club" + (process.env.NO_OFFSCREEN ? ", without OffscreenCanvas" : ""));
