import { check, clock, done, pass, port, same, sameDrawing, scene, site } from "../village.mjs";
import { made, numbers, people, sheet, sprites, still, summed } from "./world.mjs";
const V = port(), C = V.Weather, S = await site("weather.js"), K = await site("sky.js"), any = numbers(19);
const one = scene(), two = scene();
const setting = (what) => { K.pretend(what); V.Sky.Pretend(what); };
const seen = { wet: 0, panes: 0, sky: 0, lines: 0 };

/** One picture, in the order of the engine: the ground, the houses, the pieces one lives in, the sky. */
function picture(name, js, cs, px, x, y, { width = 1280, height = 800, building = false, who = [], lamps = sheet.lamps, shown = true } = {}) {
    const now = clock.now, crowd = people(V, who), before = made.length;
    let mine = 0;
    const wet = sameDrawing(name + ", the ground", (ctx) => S.drawWet(ctx, js, px, x, y, width, height, building, now), (ctx) => C.DrawWet(ctx, cs, px, x, y, width, height, building, now));
    mine = made.length - before;
    // The two sides make their canvases in turn: count them at the end of each half
    const pieces = (js.decorations ?? []).filter((d) => sheet.panes[d.definitionKey]).map((d) => [d.id + d.x + d.y, d.definitionKey, d.x, d.y + d.height]);
    const houses = (js.buildings ?? []).filter((b) => sprites(V, b.spriteKey)).map((b) => [b.id, b.spriteKey, b.x, b.y + b.height]);
    let panes = 0;
    for (const [id, key, tileX, low] of [...houses, ...pieces]) {
        const sprite = sprites(V, key), at = tileX * px - x, top = (low - sprite.js.tilesHigh) * px - y;
        if (at > width || top > height || at + sprite.js.tilesWide * px < 0 || top + sprite.js.tilesHigh * px < 0) continue;
        const windows = shown ? sheet.panes[key] : null;
        panes += sameDrawing(`${name}, the windows of ${id}`, (ctx) => S.drawPanes(ctx, windows, id, sprite.js, at, top, px, x, y), (ctx) => C.DrawPanes(ctx, windows, id, sprite.cs, at, top, px, x, y));
    }
    const sky = sameDrawing(name + ", the sky", (ctx) => S.drawSky(ctx, js, px, x, y, width, height, crowd.js, lamps, now), (ctx) => C.DrawSky(ctx, cs, px, x, y, width, height, crowd.cs, lamps, now));
    if (wet) seen.wet++;
    if (panes) seen.panes++;
    if (sky) seen.sky++;
    seen.lines += wet + panes + sky;
    return { wet, panes, sky };
}
const around = (map, n) => Array.from({ length: n % 6 }, () => [any(0, map.width), any(0, map.height)]);
const camera = (map, px, near) => (near ? [near[0] * px - any(200, 1000), near[1] * px - any(200, 700)] : [any(-20, map.width) * px, any(-15, map.height) * px]).map(Math.round);

// The lamps of a forest are looked up once: when the tileset is not there yet at the first night, they stay dark (as on the site)
const early = scene().maps[0], Early = scene().maps[0];
setting({ hour: 1, weather: 0 });
picture("before the tileset", early, Early, 41.6, 2000, 1000, { lamps: undefined });
picture("then with it", early, Early, 41.6, 2000, 1000);

// Every map, at each hour, in each weather, from all sides
const HOURS = [0, 3, 5.5, 6.4, 7.5, 9, 12, 17.3, 18.4, 19, 20.3, 21.5, 22.4, 23.6], WEATHERS = [0, 1, 2], SCALES = [16, 20.8, 32, 41.6, 64, 128];
let n = 0;
for (let m = 0; m < one.maps.length; m++) {
    const js = one.maps[m], cs = two.maps[m], rounds = m === 0 ? 6 : 1;
    for (let round = 0; round < rounds; round++) for (const hour of HOURS) for (const weather of WEATHERS) {
        setting({ hour, weather, side: n % 7 === 3 ? undefined : n % 2 ? 1 : -1, ...(n % 11 === 5 ? { flash: any(0, 1) } : {}), ...(n % 5 === 2 ? { wet: any(0, 1) } : {}) });
        const px = SCALES[n % SCALES.length], house = js.buildings?.[n % (js.buildings.length || 1)], who = around(js, n);
        const [x, y] = camera(js, px, n % 3 && house ? [house.x, house.y] : n % 3 === 1 && js.light ? [any(5, 40), any(5, 45)] : null);
        still.matches = n % 13 === 6;
        for (let k = 0; k < 3; k++) {
            picture(`${js.name} ${hour} h, weather ${weather}, ${px} a tile, ${n}.${k}`, js, cs, px, x + k * 7, y - k * 3, {
                building: n % 17 === 9, shown: n % 19 !== 8, who: [...who, [(x + 600) / px, (y + 400) / px]],
                width: n % 4 === 1 ? 390 : 1280, height: n % 4 === 1 ? 844 : 800,
            });
            pass(k ? 1003.7 : 16.7);
        }
        n++;
    }
}
still.matches = false;

// As it is on the site: no trial, the sky of the clock, for hours of the village and each change of its weather
setting(null);
const js = one.maps[0], cs = two.maps[0];
let storms = 0, flashes = 0;
for (let k = 0; k < 900; k++) {
    if (k % 3 === 0) {
        // From one spell to the next, to its first minute or to its middle, on a day with some bad weather
        const spell = Math.floor(clock.date / K.SPELL_MS) + 1;
        clock.date = (spell + (k % 9 ? 0 : 3)) * K.SPELL_MS + any(0, k % 2 ? 75000 : 800000);
        clock.now += any(0, 100000);
    }
    const sky = K.sky();
    if (sky.storm) storms++;
    if (sky.flash) flashes++;
    const px = 41.6, house = js.buildings[k % 6], [x, y] = camera(js, px, [house.x, house.y]);
    picture("the hour's own sky " + k, js, cs, px, x, y, { who: around(js, k) });
    pass(any(5, 60));
}
check("storms came by", storms > 50, String(storms));

// A storm from close, for its lightning: seconds of pictures one after another
let bolts = 0;
setting(null);
for (let spell = Math.floor(clock.date / K.SPELL_MS), found = 0; found < 2; spell++) {
    if (K.weatherOf(spell) !== K.STORM) continue;
    found++;
    clock.date = spell * K.SPELL_MS + 100000;
    for (let k = 0; k < 500; k++) {
        if (K.sky().flash > 0.01) bolts++;
        picture(`lightning ${found} ${k}`, js, cs, 20.8, 100, 300, { width: 640, height: 400, who: [[20, 24]] });
        pass(33);
    }
}
check("it flashed", bolts > 20, String(bolts));

// Somebody lays stones: the hollows are worked out anew
setting({ hour: 12, weather: 1 });
for (let k = 0; k < 40; k++) {
    for (const map of [js, cs]) for (let i = 0; i < 9; i++) map.groundTiles.push({ definitionKey: "floor.limestone", x: 30 + i, y: 40 + k, width: 1, height: 1 });
    picture("new stones " + k, js, cs, 32, 700, 1000);
    if (k === 20) for (const map of [js, cs]) map.groundTiles.length -= 120;
}
// Maps of little: nothing on them, no lists at all, a light of their own
for (const map of [{ mapKind: "Outdoor", width: 9, height: 9 }, { mapKind: "Interior", width: 9, height: 9 }, { mapKind: "Interior", width: 9, height: 9, light: [30, 40, 50] }]) {
    setting({ hour: 23, weather: 2 });
    picture("a bare map", map, map, 32, -100, -100, { who: [[1, 1]], lamps: null });
}

// The browser that has them draws on OffscreenCanvas
globalThis.OffscreenCanvas = function (width, height) { return summed(width, height); };
for (let k = 0; k < 60; k++) {
    setting({ hour: HOURS[k % 14], weather: k % 3 });
    picture("off the screen " + k, js, cs, 41.6, 700 + k * 90, 300 + k * 11, { width: 1280 + k * 40, height: 800 + k * 20, who: [[30, 20]] });
    pass(200);
}
check("all of it was drawn", seen.wet > 300 && seen.panes > 200 && seen.sky > 900, JSON.stringify(seen));
console.log(`${seen.lines} calls to the canvas compared, and ${made.length} canvases of their own`);
done("weather");
