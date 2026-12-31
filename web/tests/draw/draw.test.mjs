// Everything the engine draws, by engine/village.js and by the C#, on every
// map of the real scene: each function alone first, then whole pictures.
import { check, clock, done, pass, pen, same, sameDrawing, surface } from "../village.mjs";
import { ATLAS, S, V, bubbles, chat, ghosts, laid, rules, seats, textureOf, tiles, twins, voices } from "./twins.mjs";

const E = V.Engine;
/** The same drawings and the same answer, of two functions run by both.run(). How many lines were drawn. */
function alike(name, both, theirs, ours) {
    const { js, cs, a, b } = both.run(theirs, ours);
    same(name + ", what it gives back", js, cs);
    let i = 0;
    while (i < a.length && a[i] === b[i]) i++;
    check(name, i === a.length && i === b.length, `line ${i} of ${a.length} and ${b.length}\n     js ${a.slice(Math.max(0, i - 1), i + 3).join(" | ")}\n     c# ${b.slice(Math.max(0, i - 1), i + 3).join(" | ")}`);
    return a.length;
}
const counts = {};
const count = (what, lines) => { counts[what] = (counts[what] ?? 0) + (lines > 0 ? 1 : 0); };

const both = twins();
const MAPS = both.js.scene.maps.map((map) => map.id), here = (state) => state.scene?.maps?.find((map) => map.id === state.currentMapId) ?? state._scene.maps.find((map) => map.id === state._currentMapId);
const PX = [16, 20.8, 32, 41.6, 57.3, 96, 128];

// --- a map as houses.js furnishes the village: some houses stand, some pieces have no picture ---

const LOOK = "buildings.house-medium.brown";
/** Added to both scenes: buildings and pieces the real one has none of, for each way to draw one. */
function more(scene) {
    const outside = scene.maps[0], room = scene.maps[1], hall = scene.maps[4];
    const piece = (id, key, x, y, extra = {}) => ({ id, kind: key, definitionKey: key, x, y, width: 1, height: 1, zIndex: 0, color: "#123456", textureUrl: null, blocksMovement: true, rotation: 0, ownerMemberId: null, isOwnedByLocalMember: false, ...extra });
    outside.buildings.push({ id: "h1", name: "Brown", x: 55, y: 14, width: 8, height: 5, frontY: 17, color: "#d7c29d", roofColor: "#8d6049", hint: "", spriteKey: LOOK, interiorMapId: "h100714", plotId: "100714", entranceTile: { x: 57, y: 16 }, entranceTiles: [{ x: 57, y: 16 }] },
        { id: "h2", name: "No picture", x: 30, y: 20, width: 5, height: 4, color: "#abcdef", roofColor: "#fedcba", hint: "", spriteKey: "buildings.nothing", interiorMapId: null, entranceTile: null, entranceTiles: [] },
        { id: "h3", name: "No picture, two doors", x: 20, y: 22, width: 4, height: 3, frontY: null, color: "#abcdef", roofColor: "#fedcba", hint: "", spriteKey: "buildings.nothing", interiorMapId: null, entranceTile: null, entranceTiles: [{ x: 22, y: 24 }, { x: 21, y: 24 }] });
    outside.portals.push({ kind: "Door", x: 28, y: 26, targetMapId: "2", targetX: 1, targetY: 1 });
    outside.decorations.push(piece("t1", "nothing", 27, 24, { kind: "Tree" }), piece("t2", "nothing", 25, 27, { width: 3, height: 2 }), piece("t3", "nothing", 23, 26, { width: 2, height: 3, textureUrl: "tile.png" }),
        piece("t4", "nothing", 24, 23, { textureUrl: "never.png" }), piece("w1", "wall:none.such:12", 29, 24), piece("w2", "wall:plain:46", 30, 24), piece("w3", "wall:blob:5", 31, 24),
        piece("lamp", "decor.table-lamp.blue", 26.25, 23.5, { zIndex: 5 }), piece("s1", "castle.spikes", 21, 21, { zIndex: 2, width: 2 }));
    scene.buildWallSets.push({ ...scene.buildWallSets[0], key: "plain", layout: "Sheet", topColor: "", faceColor: "" }, { ...scene.buildWallSets[3], key: "blob", layout: "Blob", imageUrl: null },
        { ...scene.buildWallSets[3], key: "unpainted", topColor: "" });
    // On tables: in the middle of one, at its edge, wider than it, on none
    for (const [n, at] of [[0, 0], [1, 0.25], [2, 1.75], [3, 2]]) hall.decorations.push(piece("on" + n, n === 2 ? "kitchen.blender" : "decor.fruit-basket.citrus", 8 + at, 6, { zIndex: 5, width: n === 3 ? 0.5 : 1 }));
    room.decorations.push(piece("table", "castle.table", 12, 8, { width: 3, height: 2 }), piece("lamp2", "decor.table-lamp.cream", 13.25, 8.5, { zIndex: 5 }), piece("lamp3", "decor.table-lamp.red", 14, 9, { zIndex: 5 }),
        piece("small", "bedroom.nightstand.cream", 16, 9), piece("wide", "decor.fruit-basket.orchard", 16, 9, { zIndex: 5 }), piece("w9", "wall:unpainted:3", 15, 7, { zIndex: 10 }));
    scene.characters.push({ userId: "@keeper", name: "Keeper", mapId: "2", x: 6, y: 7, isLocalPlayer: false, avatarUrl: "tall.png", accentColor: "#aa3300" }, { userId: "@other", name: "Elsewhere", mapId: "9", x: 6, y: 7, isLocalPlayer: false, avatarUrl: "", accentColor: "" });
}

// --- one function at a time ---

for (let n = 0; n < 400; n++) {
    const r = (k, most) => ((n * k) % 997) / 997 * most, args = [r(31, 300) - 50, r(57, 200), r(71, 90) + 1, r(91, 60) + 1, r(13, 40), n % 2 === 0, n % 3 === 0];
    sameDrawing("roundRect " + n, (ctx) => S.roundRect(ctx, ...args), (ctx) => E.RoundRect(ctx, ...args));
}

const TEXTS = ["", " ", "one", "a few words that go on for a while and then some more until they no longer fit in three lines of a bubble so that the end is lost",
    "averyveryverylongwordwithoutanyspacethatisneverbroken", "  leading and trailing  ", "tabs\tand\nnew lines\u00a0and more", "emoji 😀 😀 😀 😀 and é ü ñ", "x".repeat(400), "a b c d e f g h i j k l m n o p q r s t u v w x y z a b c d e f g h i j k l m n o p q r s t u v w x y z"];
for (const text of TEXTS) for (const most of [10, 40, 96, 192, 400, 768, ...Array.from({ length: 30 }, (_, n) => 10 * 0.55 * (n + 1))]) {
    sameDrawing(`wrapBubbleText ${most}`, (ctx) => S.wrapBubbleText(ctx, text, most), (ctx) => E.WrapBubbleText(ctx, text, most));
}
for (const px of PX) for (const text of TEXTS) for (const [alpha, offset, tail] of [[1, 0, true], [0.4, 33, false], [-0.5, 12.5, true], [1.5, 80, false]]) {
    both.set({ map: "1", camera: [131, -47] });
    const x = 3.25, y = 4.5;
    alike("drawBubble", both, (ctx, state) => S.drawBubble(ctx, state, px, x, y, text, alpha, offset, tail),
        (ctx) => E.DrawBubble(ctx, px, (x + 0.5) * px - 131, (y + 0.35) * px + 47 - px * 0.42 - offset, text, alpha, tail));
}
for (const px of [8, ...PX]) for (const name of ["", undefined, "Ada", "名前 with a long long name"]) {
    sameDrawing("drawCharacterName", (ctx) => S.drawCharacterName(ctx, null, px, 101.5, 77.25, { name }), (ctx) => E.DrawCharacterName(ctx, px, 101.5, 77.25, name));
}
for (const camera of [[0, 0], [-300, 41], [777, 1200]]) for (const size of [[1280, 800], [390, 700]]) {
    both.set({ camera, size });
    for (const px of PX) for (let n = 0; n < 60; n++) {
        const x = (n * 7) % 45 - 9, y = (n * 11) % 41 - 9, w = 1 + n % 5, h = 1 + n % 7;
        same("isVisible", S.isVisible(both.js, px, x, y, w, h), both.cs.IsVisible(px, x, y, w, h));
        if (n % 10 === 0) alike("drawDoorTile", both, (ctx, state) => S.drawDoorTile(ctx, x, y, state, px, "#0f0"), (ctx, engine) => engine.DrawDoorTile(ctx, x, y, px, "#0f0"));
        const js = { image: { name: "sheet" }, sx: n, sy: 2 * n, sw: 16 * w, sh: 16 * h, tilesWide: w, tilesHigh: h }, cs = new V.Sprite(js.image, js.sx, js.sy, js.sw, js.sh, w, h);
        if (n % 5 === 0) alike("drawSpriteAtBase", both, (ctx, state) => S.drawSpriteAtBase(ctx, state, px, js, x, y, h - 1), (ctx, engine) => engine.DrawSpriteAtBase(ctx, px, cs, x, y, h - 1));
        if (n % 5 === 1) alike("drawSpriteAtBase, lifted", both, (ctx, state) => S.drawSpriteAtBase(ctx, state, px, js, x, y, h - 1, 0.5), (ctx, engine) => engine.DrawSpriteAtBase(ctx, px, cs, x, y, h - 1, 0.5));
    }
}

// The walls: every frame of every set, there or not
for (const late of [[], ["walls"]]) for (const offscreen of [false, true]) {
    if (offscreen) globalThis.OffscreenCanvas = class { constructor(width, height) { Object.assign(this, surface(width, height)); } getContext() { return this.pen ??= pen(this); } };
    const pair = twins({ change: more, late }).set({ map: "2", camera: [40, 12] });
    for (const set of [null, ...pair.js.wallSets.values()]) for (let frame = 0; frame < 47; frame++) {
        const ours = set && pair.cs._wallSets.get(set.key), px = PX[frame % PX.length], x = frame % 9, y = frame % 5;
        for (const again of ["", " again"]) alike(`drawWallTile ${set?.key} ${frame}${again}`, pair, (ctx, state) => void S.drawWallTile(ctx, state, here(state), px, x, y, set ?? undefined, frame),
            (ctx, engine) => engine.DrawWallTile(ctx, here(engine), px, x, y, ours, frame));
        if (!offscreen) alike("drawWallFallback", pair, (ctx, state) => S.drawWallFallback(ctx, state, px, x, y, set, frame), (ctx, engine) => engine.DrawWallFallback(ctx, px, x, y, ours, frame));
    }
    for (const [key, set] of pair.js.wallSets) same("the frames that are kept " + key, [...set.renderedFrames?.keys() ?? []], [...pair.cs._wallFrames.get(key)?.keys() ?? []]);
    alike("drawWallFallback, a post", pair, (ctx, state) => S.drawWallFallback(ctx, state, 32, 1, 2, null), (ctx, engine) => engine.DrawWallFallback(ctx, 32, 1, 2, null));
    delete globalThis.OffscreenCanvas;
}

// Every piece and every building of every map, with its picture and without
for (const options of [{ change: more }, { change: more, late: [ATLAS, "walls", "tile.png"] }, { change: more, bare: true }]) {
    const pair = twins(options);
    let n = 0;
    for (const id of MAPS) {
        const a = pair.mapOf(pair.js.scene, id), b = pair.mapOf(pair.cs._scene, id);
        for (const on of [id, id === "1" ? "2" : "1"]) {
            pair.set({ map: on, me: { tileX: 7, tileY: 15.5 } });
            // The rooms of the houses are one room twelve times
            if (id.startsWith("h") && id !== "h100714") continue;
            for (let i = 0; i < a.decorations.length; i++) {
                const p = a.decorations[i], q = b.decorations[i], px = PX[++n % PX.length], x = Math.round(p.x * px) - 300 - n % 400, y = Math.round(p.y * px) - 200 - n % 500;
                pair.set({ camera: [x, y] });
                same("getDecorationDepth " + p.definitionKey, S.getDecorationDepth(p, a), E.GetDecorationDepth(q, b));
                same("isDecorationVisible " + p.definitionKey, S.isDecorationVisible(pair.js, a, p, px), pair.cs.IsDecorationVisible(b, q, px));
                pair.set({ camera: [x + (n % 5) * 160, y + (n % 3) * 200] });
                same("isDecorationVisible " + p.definitionKey, S.isDecorationVisible(pair.js, a, p, px), pair.cs.IsDecorationVisible(b, q, px));
                count("pieces", alike(`drawDecoration ${id} ${p.definitionKey}`, pair, (ctx, state) => S.drawDecoration(ctx, p, a, state, px), (ctx, engine) => engine.DrawDecoration(ctx, q, b, px)));
                pass(37);
            }
            for (let i = 0; i < a.buildings.length; i++) for (const px of PX) {
                const p = a.buildings[i], q = b.buildings[i];
                pair.set({ camera: [Math.round(p.x * px) - 300, Math.round(p.y * px) - 200] });
                same("isBuildingVisible", S.isBuildingVisible(pair.js, a, p, px), pair.cs.IsBuildingVisible(b, q, px));
                for (const selected of [false, true]) alike("drawBuilding " + p.id, pair, (ctx, state) => S.drawBuilding(ctx, p, a, state, px, selected), (ctx, engine) => engine.DrawBuilding(ctx, q, b, px, selected));
                for (let k = 0; k < 24; k++) {
                    const x = p.x - 2 + k % 12, y = p.y - 9 + (k * 5) % 16;
                    same("buildingContainsTile", S.buildingContainsTile(pair.js, a, p, x, y), pair.cs.BuildingContainsTile(b, q, x, y));
                }
                pass(130);
            }
        }
    }
}

// Where a picture goes when what it is on is wider, narrower, or nothing
{
    const pair = twins({ change: more }), a = pair.mapOf(pair.js.scene, "2"), b = pair.mapOf(pair.cs._scene, "2");
    for (let n = 0; n < 1500; n++) {
        const item = { x: 10 + (n % 32) / 4, y: 7 + (n % 13) / 4, width: 1 + (n % 5) / 4, height: 1 + n % 2, zIndex: n % 3 ? 5 : n % 2 ? 0 : -10, definitionKey: "decor.table-lamp.blue" }, wide = 1 + n % 4, high = 1 + n % 3;
        const js = { tilesWide: wide, tilesHigh: high }, cs = new V.Sprite(null, 0, 0, 0, 0, wide, high);
        same("getDecorationSpriteBounds " + n, S.getDecorationSpriteBounds(item, js, a), E.GetDecorationSpriteBounds(item, cs, b));
        if (n % 7 === 0) same("getDecorationSpriteBounds, no map " + n, S.getDecorationSpriteBounds(item, js), E.GetDecorationSpriteBounds(item, cs));
        same("getDecorationDepth " + n, S.getDecorationDepth(item, a), E.GetDecorationDepth(item, b));
    }
}

// --- the ground ---

/** Maps whose ground has a picture of its own, or none of its tiles, or a tile that is not there. */
function odd(scene) {
    more(scene);
    scene.maps[2].baseTileTextureUrl = "tile.png";
    scene.maps[3].baseTileTextureUrl = "tile.png";
    scene.maps[3].baseTileDefinitionKey = "nothing";
    scene.maps[4].baseTileDefinitionKey = "";
    scene.maps[5].groundTiles[7].definitionKey = "nothing";
    scene.maps[8].groundTiles = undefined;
    scene.maps[8].decorations = undefined;
}
for (const options of [{ change: odd }, { change: odd, late: [ATLAS] }, { change: odd, late: ["tile.png"] }, { change: odd, sheet: null }]) {
    const pair = twins(options);
    for (const id of MAPS.slice(0, 9)) for (const px of id === "1" ? [12, 16] : [8, 16, 32.5]) {
        const a = pair.mapOf(pair.js.scene, id), b = pair.mapOf(pair.cs._scene, id);
        pair.set({ map: id, camera: [Math.round(a.width * px / 3), Math.round(a.height * px / 4)], layer: null, zoom: [1, 1], me: { tileX: 3, tileY: 3 } });
        alike("drawMapBase " + id, pair, (ctx, state) => S.drawMapBase(ctx, a, state, px), (ctx, engine) => engine.DrawMapBase(ctx, b, px));
        alike("drawGroundTiles " + id, pair, (ctx, state) => S.drawGroundTiles(ctx, a, state, px), (ctx, engine) => engine.DrawGroundTiles(ctx, b, px));
        alike("drawInteriorBoundaryMask " + id, pair, (ctx, state) => S.drawInteriorBoundaryMask(ctx, a, state, px), (ctx, engine) => engine.DrawInteriorBoundaryMask(ctx, b, px));
        alike("drawPortalHints " + id, pair, (ctx, state) => S.drawPortalHints(ctx, a, state, px), (ctx, engine) => engine.DrawPortalHints(ctx, b, px));
        for (const plot of [null, a.plots[0]?.id, a.plots[7]?.id]) alike("drawPlots " + id, pair, (ctx, state) => S.drawPlots(ctx, a.plots, plot, state, px), (ctx, engine) => engine.DrawPlots(ctx, b.plots, plot ?? null, px));
        /** What is on the picture that is kept, line by line. */
        const layers = (name) => {
            const js = S.ensureStaticLayer(pair.js, a, px), cs = pair.cs.EnsureStaticLayer(b, px);
            same(name + " " + id, js && [js.mapId, js.px, js.canvas.width, js.canvas.height], cs && [cs.MapId, cs.Px, cs.Canvas.width, cs.Canvas.height]);
            if (!js || !cs) return;
            const x = js.canvas.log.lines, y = cs.Canvas.log.lines, i = x.findIndex((line, n) => line !== y[n]);
            check(`${name} ${id}, ${x.length} lines`, i < 0 && x.length === y.length, `line ${i}: ${x[i]}\n     c# ${y[i]}`);
            count("layers", x.length);
        };
        pair.js.ctx = pen(); pair.cs._ctx = pen();
        layers("ensureStaticLayer");
        const [first, second] = [pair.js.staticLayer, pair.cs._staticLayer];
        layers("the same one again");
        same("kept", first === pair.js.staticLayer, second === pair.cs._staticLayer);
        // Another scale: kept while the zoom glides, made again once it rests
        pair.set({ zoom: [1, 1.5] });
        same("while it glides", S.ensureStaticLayer(pair.js, a, px * 1.5)?.px, pair.cs.EnsureStaticLayer(b, px * 1.5)?.Px);
        pair.set({ zoom: [1.5, 1.5] });
        same("once it rests", S.ensureStaticLayer(pair.js, a, px * 1.5)?.px, pair.cs.EnsureStaticLayer(b, px * 1.5)?.Px);
        same("too large", S.ensureStaticLayer(pair.js, a, 900), pair.cs.EnsureStaticLayer(b, 900));
        same("too large", pair.js.staticLayer, pair.cs._staticLayer);
        same("too small", S.ensureStaticLayer(pair.js, a, 0.001), pair.cs.EnsureStaticLayer(b, 0.001));
        same("textures asked for", [...pair.js.textureCache.values()].map((t) => t.pending.length), [...pair.cs.twin.textureCache.values()].map((t) => t.pending.length));
    }
}
// The smallest and the largest that are kept: one pixel, twelve million
{
    const pair = twins(), plain = { groundTiles: [], decorations: [], forest: null };
    for (const [width, height, px] of [[1, 3, 1], [3, 1, 1], [1, 3, 1.2], [3, 1, 1.2], [3, 1, 0.4], [1, 3, 0.4], [1, 3, 0.99], [300, 100, 20], [300, 100, 20.001], [300, 100, 19.999]]) {
        const [a, b] = [pair.js.scene, pair.cs._scene].map((s) => ({ ...s.maps[1], ...plain, id: `${width}x${height}`, width, height }));
        pair.set({ map: "2", layer: null, zoom: [1, 1] });
        const js = S.ensureStaticLayer(pair.js, a, px), cs = pair.cs.EnsureStaticLayer(b, px);
        same(`a map of ${width} by ${height}, ${px} a tile`, js && [js.canvas.width, js.canvas.height, js.canvas.log.lines.length], cs && [cs.Canvas.width, cs.Canvas.height, cs.Canvas.log.lines.length]);
    }
}
// A picture that comes late: the ground is painted again, once, and only by the layer that is still the one shown
{
    const pair = twins({ change: odd, late: [ATLAS, "tile.png"] }).set({ map: "3", scale: 1, size: [640, 400], me: { tileX: 4, tileY: 4 }, zoom: [1, 1] });
    alike("before it comes", pair, (ctx, state) => S.draw(state), (ctx, engine) => engine.Draw());
    alike("another scale", pair.set({ scale: 0.5 }), (ctx, state) => S.draw(state), (ctx, engine) => engine.Draw());
    for (const url of ["tile.png", ATLAS]) {
        const settle = (cache) => { const one = cache.get(url), all = one.pending; one.loaded = true; one.pending = []; all.forEach((then) => then()); return all.length; };
        const lines = alike(url + " comes", pair, (ctx, state) => settle(state.textureCache), (ctx, engine) => settle(engine.twin.textureCache));
        check(url + " made it draw again", lines > 10, String(lines));
    }
    const js = await tiles.loadTexture(pair.js.textureCache, ATLAS);
    check("the same texture each time", textureOf(js) === textureOf(js));
}

// --- the joystick ---

for (const covers of [790, 700, 100]) for (const size of [[1280, 800], [390, 700]]) for (const [active, moved] of [[false, false], [true, false], [true, true], [false, true]]) for (const enabled of [false, true]) for (const [showTouch, pinch] of [[true, false], [true, true], [false, false]]) {
    both.covers.top = covers;
    for (const [dx, dy] of [[0, 0], [30, -20], [-500, 3], [1, 90]]) {
        both.set({ map: "1", size, build: { enabled }, showTouch, pinch, touch: { active, moved, originX: 200, originY: 444, dx, dy } });
        count("sticks", alike("drawTouchStick", both, (ctx, state) => S.drawTouchStick(ctx, state), (ctx, engine) => engine.DrawTouchStick(ctx)));
    }
}
both.covers.top = 760;

// --- members, and what they say ---

const FACES = ["", undefined, "face.png", "tall.png", "late.png"];
const chairs = { "@guest:localhost": { map: "1", x: 26.5, y: 24.25, front: 25, behind: true }, "@sits": { map: "2", x: 5, y: 6.25, front: 7, behind: false }, "@behind": { map: "2", x: 9, y: 6.25, front: 7, behind: true }, "@small.sits": { map: "1", x: 27, y: 24.25, front: 25, behind: true } };
/** Whoever sits, for each side in the words of its own seats. */
function seat(id, place) {
    seats.seat(id, place);
    V.Seats.Seat(id, place && Object.assign(new V.SeatPlace(), { Map: place.map, X: place.x, Y: place.y, Front: place.front, Behind: place.behind }));
}
for (const px of PX) for (const avatarUrl of FACES) for (const userId of ["@a", "@small", "@dead", "@dead.small"]) for (const accentColor of ["", undefined, "#c0ffee"]) for (const local of [false, true]) {
    if (px === PX[0]) for (const id of ["@dead", "@dead.small"]) ghosts.become(id, true, 0);
    pass(41);
    both.set({ map: "1", camera: [clock.now % 90, 55] });
    const x = 3 + (clock.now % 1000) / 500, y = 4.25, one = { userId, name: "Somebody", avatarUrl, accentColor };
    alike("drawCharacter " + userId, both, (ctx, state) => S.drawCharacter(ctx, state, px, x, y, one, local), (ctx, engine) => engine.DrawCharacter(ctx, px, x, y, userId, one.name, avatarUrl, accentColor, local));
}

const PEOPLE = [{ userId: "@a", name: "Ada", avatarUrl: "face.png", tileX: 24, tileY: 25 }, { userId: "@small", name: "Bob", avatarUrl: "", tileX: 25.5, tileY: 24.25, renderX: 25.1, renderY: 24 },
    { userId: "@sits", name: "Cleo", avatarUrl: "tall.png", tileX: 5, tileY: 8 }, { userId: "@behind", name: "Dan", avatarUrl: null, tileX: 9, tileY: 8 }, { userId: "@small.sits", name: "Eve", avatarUrl: "never.png", tileX: 27, tileY: 26 },
    { userId: "@dead", name: "Fay", avatarUrl: "face.png", tileX: 10, tileY: 10 }, { userId: "@out", name: "Far away", avatarUrl: "", tileX: 900, tileY: 900 }];
const says = (at) => [["@guest:localhost", [{ text: "I am here", bornAt: at - 7400 }, { text: "a second thing, longer than the first one was", bornAt: at - 100 }]],
    ["@a", [{ text: "hello", bornAt: at - 9000 }, { text: "at its last moment", bornAt: at - 8200 }, { text: "one", bornAt: at - 8100 }, { text: "two", bornAt: at - 500 }, { text: "three", bornAt: at }]], ["@small", [{ text: "gone", bornAt: at - 8201 }]],
    ["@ghost", [{ text: "boo", bornAt: at - 50 }]], ["@nobody", [{ text: "not here", bornAt: at }]], ["piece 7", [{ text: "Welcome to the village, whoever you are", bornAt: at - 20 }, { text: "I am a sign", bornAt: at }]],
    ["piece gone", [{ text: "Not any more", bornAt: at }]], ["@sits", [{ text: "read aloud", bornAt: at }, { text: "not read", bornAt: at }]], ["@dead", [{ text: "with a picture", bornAt: at, messageId: "$pic" }, { text: "and words", bornAt: at, messageId: "$none" }]]];
voices.speak("piece 7", "1", () => ({ x: 26.5, y: 23 }));
voices.speak("piece gone", "1", () => null);
voices.recite("@sits", "read aloud");
bubbles.keepPicture("$pic", "@dead", { name: "photo", naturalWidth: 640, naturalHeight: 480 }, "look at this, it goes on for more than a line of it");
ghosts.haunt("@ghost", "Gus", "1");
Object.assign(ghosts.list()[0], { x: 22, y: 21 });
for (const id of ["1", "2", "5"]) for (const px of PX) for (const camera of [[0, 0], [600, 500], [-100, 90]]) for (let n = 0; n < 6; n++) {
    both.set({ map: id, me: { tileX: 26, tileY: 25, renderX: 25.75 }, camera, remotes: PEOPLE, bubbles: says(clock.now), size: n % 2 ? [390, 700] : [1280, 800] });
    if (n === 3) for (const who in chairs) seat(who, chairs[who]);
    if (n === 5) for (const who in chairs) seat(who, null);
    count("bubbles", alike("drawBubbles " + id, both, (ctx, state) => S.drawBubbles(ctx, state, px), (ctx, engine) => engine.DrawBubbles(ctx, px)));
    same("the bubbles that stay", [...both.js.bubbles].map(([who, list]) => [who, list.map((b) => b.text)]), [...both.cs._bubbles].map(([who, list]) => [who, list.map((b) => b.Text)]));
    for (const [who] of says(0)) same("resolveBubbleAnchor " + who, S.resolveBubbleAnchor(both.js, who), both.cs.ResolveBubbleAnchor(who));
    pass(47);
}
same("how long they stay", [chat.VILLAGE_BUBBLE_HOLD_MS, chat.VILLAGE_BUBBLE_FADE_MS], [V.ChatBubbles.HoldMs, V.ChatBubbles.FadeMs]);

// --- the whole picture ---

const all = [twins({ change: more }), twins({ change: odd, late: [ATLAS, "face.png"] }), twins({ change: odd, bare: true })];
/** The camera of the site for a player there. */
const cameraFor = (pair, me, px, [width, height]) => [Math.round((me.tileX + 0.5) * px - width / 2), Math.round((me.tileY + 0.35) * px - height / 2)];
let pictures = 0;
for (const [k, pair] of all.entries()) for (const id of MAPS.slice(0, k ? 8 : 9)) {
    const map = pair.mapOf(pair.js.scene, id), places = [[map.width / 2, map.height / 2], [0, 0], [map.width - 1, map.height - 1], id === "1" ? [58, 18] : [2, map.height - 3], id === "1" ? [27.25, 24.5] : [11.5, 7.75]];
    for (const [n, [x, y]] of places.entries()) for (const zoom of k ? [0.65, 1.2] : [0.25, 0.5, 0.65, 0.8125, 1.37, 2]) for (const size of [[1280, 800], [390, 700]]) {
        const scale = (map.mapKind === "Interior" ? 3 : 2) * zoom / (size[0] < 760 ? 1.5 : 1), me = { tileX: x, tileY: y, moving: n % 2 === 1, startX: x, startY: y - 0.25, targetX: x + 0.25, targetY: y + 0.25, progressMs: 12, stepMs: 75, facing: 1 + n % 3, buildingId: "6", name: "Me", avatarUrl: "face.png", accentColor: "#777" };
        pictures++;
        if (pictures % 7 === 0) for (const who in chairs) seat(who, chairs[who]);
        if (pictures % 7 === 3) for (const who in chairs) seat(who, null);
        laid.things = [-1, y + 0.6, y + 1, 1e300].slice(pictures % 3);
        laid.animals = [y + 1, y + 0.99, 3];
        const near = PEOPLE.map((p, i) => ({ ...p, tileX: i % 3 ? p.tileX : x + i, tileY: i % 3 ? p.tileY : y - i, renderX: undefined }));
        pair.set({ map: id, size, scale, zoom: [zoom, pictures % 5 ? zoom : 1], me, camera: cameraFor(pair, me, 32 * scale, size), remotes: pictures % 4 ? near : [], bubbles: pictures % 3 ? says(clock.now) : [],
            building: pictures % 2 ? map.buildings.at(-1)?.id ?? null : null, plot: map.plots.at(pictures % 9)?.id ?? null, showTouch: pictures % 2 === 0, touch: { active: pictures % 6 === 5, moved: true, originX: 80, originY: 600, dx: 33, dy: 9 } });
        pair.set({ build: { enabled: pictures % 8 === 1, tool: "Furnish", hoverX: null, hoverY: null } });
        const lines = alike(`draw ${k}: map ${id} at ${x},${y} zoom ${zoom} ${size}`, pair, (ctx, state) => S.draw(state), (ctx, engine) => engine.Draw());
        check("something was drawn", lines > 20, String(lines));
        // As another map is drawn small in the corner: its things and nobody
        if (n === 0 && zoom < 1) {
            pair.set({ camera: [0, 0] });
            const was = [pair.js.currentMapId, pair.js.localPlayerByMap, pair.js.remotes, pair.cs._currentMapId, pair.cs._localPlayerByMap, pair.cs._remotes];
            pair.js.currentMapId = pair.cs._currentMapId = null;
            pair.js.localPlayerByMap = new Map([[null, null]]); pair.cs._localPlayerByMap = new Map([[null, null]]);
            pair.js.remotes = new Map(); pair.cs._remotes = new Map();
            const a = pair.mapOf(pair.js.scene, id), b = pair.mapOf(pair.cs._scene, id);
            alike("drawWorldSorted, nobody there " + id, pair, (ctx, state) => S.drawWorldSorted(ctx, a, state, 16), (ctx, engine) => engine.DrawWorldSorted(ctx, b, 16));
            [pair.js.currentMapId, pair.js.localPlayerByMap, pair.js.remotes, pair.cs._currentMapId, pair.cs._localPlayerByMap, pair.cs._remotes] = was;
        }
        pass(211);
    }
}
// The player on a seat, sitting down, and up again with their first step
for (const behind of [true, false]) {
    const at = { map: "2", x: 12.5, y: 8.25, front: 9, behind }, pair = all[0].set({ map: "2", size: [1280, 800], scale: 1.5, zoom: [0.5, 0.5], camera: [0, 0], remotes: PEOPLE, bubbles: says(clock.now), layer: null });
    pair.set({ build: { enabled: false } });
    seat("@guest:localhost", null);
    pass(500);
    for (let n = 0; n < 24; n++) {
        if (n === 1 || n === 20) seat("@guest:localhost", at);
        if (n === 10) seat("@guest:localhost", null);
        pair.set({ me: { tileX: 12, tileY: 10, moving: n === 22 } });
        alike(`draw, seated ${n}`, pair, (ctx, state) => S.draw(state), (ctx, engine) => engine.Draw());
        pass(29);
    }
}
// The camera at the edge of a map and past it, on each side
for (const id of ["2", "6"]) for (const scale of [0.5, 0.7]) {
    const map = all[0].mapOf(all[0].js.scene, id), w = map.width * 32 * scale, h = map.height * 32 * scale;
    for (const camera of [[w, 0], [0, h], [w, h], [w + 40, 5], [5, h + 40], [w - 0.2, 0], [0, h - 0.2], [w - 1, h - 1], [-1280, 0], [0, -800], [-1279.8, 0], [0, -799.8], [-1300, -900]]) {
        all[0].set({ map: id, me: { tileX: 4, tileY: 4 }, size: [1280, 800], scale, zoom: [0.5, 0.5], camera, layer: null, remotes: [], bubbles: [] });
        alike(`draw, at the edge ${camera}`, all[0], (ctx, state) => S.draw(state), (ctx, engine) => engine.Draw());
    }
}
// The window changed and nobody said so: the picture is made for the one there is
for (const [from, to] of [[[1280, 800], [900, 500]], [[900, 500], [390, 844]], [[390, 844], [1920, 1080]]]) for (const id of ["1", "3"]) {
    const pair = all[0].set({ map: id, me: { tileX: 9, tileY: 9 }, size: from, scale: 1, zoom: [0.65, 0.65], camera: [0, 0], layer: null });
    Object.assign(pair.rect, { width: to[0], height: to[1], bottom: pair.rect.top + to[1] });
    alike(`draw, ${from} is now ${to}`, pair, (ctx, state) => S.draw(state), (ctx, engine) => { [pair.canvas.width, pair.canvas.height] = from; engine.Draw(); });
    same("its size", [pair.js.viewportWidth, pair.js.viewportHeight, pair.js.currentScale, pair.js.renderCameraX, pair.js.renderCameraY], [pair.cs._viewportWidth, pair.cs._viewportHeight, pair.cs._currentScale, pair.cs._renderCameraX, pair.cs._renderCameraY]);
    same("not the one before", pair.js.viewportWidth, to[0]);
}
// No map: nothing at all
both.set({ map: "nowhere" });
for (const [who] of says(0)) same("resolveBubbleAnchor, no map " + who, S.resolveBubbleAnchor(both.js, who), both.cs.ResolveBubbleAnchor(who));
same("no map", alike("draw, no map", both, (ctx, state) => S.draw(state), (ctx, engine) => engine.Draw()), 0);

check("what was compared did draw", counts.pieces > 3000 && counts.layers > 50 && counts.sticks > 20 && counts.bubbles > 100, JSON.stringify(counts));
check("the rules are those of the site", rules.pieceFits === null);
console.log(`     ${pictures} whole pictures, ${JSON.stringify(counts)}`);
done("draw");
