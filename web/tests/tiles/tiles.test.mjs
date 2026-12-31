// Tiles.cs, Tiles.Terrain.cs against engine/VillageTileRendering.js, and isCanonicalTilesetManifest
import { check, dice, done, manifest, port, same, scene, site } from "../village.mjs";
const V = port(), T = V.Tiles, S = await site("engine/VillageTileRendering.js"), P = await site("engine/VillageTilesetPacking.js");
/** Plain on both sides: the same keys, in the same order, null where it is null, every digit. */
const exact = (name, js, cs) => check(name, JSON.stringify(js) === JSON.stringify(cs), `js ${JSON.stringify(js)?.slice(0, 200)}\n     c# ${JSON.stringify(cs)?.slice(0, 200)}`);
const any = (list) => list[Math.floor(Math.random() * list.length)];

// --- reading a tileset ---
const file = manifest(), definitions = S.normalizeTileDefinitions(file.definitions), mine = T.NormalizeTileDefinitions(manifest().definitions);
check("there are definitions", definitions.length > 500 && definitions.length === mine.length);
definitions.forEach((one, i) => same("definition " + one.key, one, mine[i]));
const STATES = [true, false, 0, 1, 2, -0, null, undefined, "", " ", "0", "1", "false", "true", "TRUE ", "None", "Blocked", "solid", " Door", "door", "water", "empty", NaN, [], ["door"], {}, 1.5, 10n];
for (const state of STATES) {
    same("state " + String(state), S.normalizeCollisionState(state), T.NormalizeCollisionState(state));
    same("blocks " + String(state), S.collisionStateBlocksMovement(state), T.CollisionStateBlocksMovement(state));
}
const ODD = [null, undefined, 0, "", "x", 7, [], {}, { key: "" }, { key: null }, { Key: "a" }, { key: 5, Key: "b" }, { key: "k", width: 0, height: -3 }, { key: "k", width: "3", Height: "2", collision: ["door"] },
    { key: "k", width: 1.5, height: 1, collision: [1, 1, 1] }, { key: "k", width: 2.5, height: 1.7, Collision: [1, 0, "door", "x", true, 1] }, { key: "k", width: NaN, x: "a", X: 4, y: null, Y: 5 }, { key: "k", width: Infinity, height: 1 },
    { key: "k", collision: "solid", Collision: [true] }, { key: "k", collision: null }, { key: "k", name: "", Name: "N", kind: "", Kind: "Sprite" }, { key: "k", name: null, Name: "N" }, { key: true }, { key: { toString: () => "said" } },
    { key: { toString: null } }, { key: { toString: () => undefined } }, { key: "k", terrainKey: 4, terrainRole: " Outercorner ", terrainDirection: "NorthEast", terrainAgainst: null, terrainWeight: -2 },
    { key: "k", terrainWeight: "7", TerrainRole: "INNER", TerrainDirection: "up" }, { key: "k", terrainWeight: 2.5, terrainRole: "?", terrainDirection: "?" }, { key: "k", width: 2, height: 2, collision: [1, 1, 1, 1, 1, 1] },
    { key: "low", Key: "HIGH", name: "low", Name: "HIGH", kind: "low", Kind: "HIGH", x: 1, X: 91, y: 2, Y: 92, width: 3, Width: 93, height: 4, Height: 94, collision: ["low"], Collision: ["high"], terrainKey: "low", TerrainKey: "HIGH", terrainRole: "edge", TerrainRole: "corner",
        terrainDirection: "n", TerrainDirection: "s", terrainAgainst: "low", TerrainAgainst: "HIGH", terrainWeight: 5, TerrainWeight: 95 }];
ODD.forEach((one, i) => same("odd definition " + i, S.normalizeTileDefinition(one), T.NormalizeTileDefinition(one)));
for (const list of [ODD, null, undefined, "abc", {}, 5, []]) same("odd definitions", S.normalizeTileDefinitions(list), T.NormalizeTileDefinitions(list));
const TERRAINS = [null, undefined, 5, "", {}, { key: "a" }, { Key: "b", Name: "B", Priority: "3" }, { key: "c", name: "", priority: "x" }, { key: 4, priority: null }, { key: "d", name: "D", Name: "no", priority: 4, Priority: 5 }];
for (const list of [file.terrains, TERRAINS, null, "ab", {}, []]) same("terrains", S.normalizeTerrainDefinitions(list), T.NormalizeTerrainDefinitions(list));
const WORDS = ["n", "North", "UP", "e", "east", "right", "s", "south", "down", "w", "west", "left", "ne", "northeast", "upright", "se", "southeast", "downright", "sw", "southwest", "downleft", "nw", "northwest", "upleft", " N ", "", "none", "x",
    "base", "Variant", "edge", "corner", "outercorner", "OuterCorner", "inner", "innercorner", " Edge "];
for (const word of WORDS) {
    same("direction " + word, S.normalizeTerrainDirection(word), T.NormalizeTerrainDirection(word));
    same("role " + word, S.normalizeTerrainRole(word), T.NormalizeTerrainRole(word));
}
same("by key", S.createDefinitionMap(definitions), T.CreateDefinitionMap(mine));
for (const one of [file, null, undefined, {}, { format: file.format }, { format: file.format, version: "1" }, { format: file.format, version: 1 }, { format: file.format, version: 2 }, { format: "x", version: 1 }, "text", 4])
    same("canonical", P.isCanonicalTilesetManifest(one), T.IsCanonicalManifest(one));

// --- the grounds: every cell of every map, as the engine reads them ---
const index = S.buildTerrainIndex(S.normalizeTerrainDefinitions(file.terrains), definitions);
const index2 = T.BuildTerrainIndex(T.NormalizeTerrainDefinitions(file.terrains), mine);
same("terrain index", index, index2);
check("some grounds have edges", [...index.values()].some((entry) => entry.transitions.size));
const terrainOf = new Map(definitions.map((one) => [one.key, one.terrainKey]));
const seen = new Set();
const cells = (name, grid, width, height, js, cs, margin = 1) => {
    for (let y = -margin; y < height + margin; y++) for (let x = -margin; x < width + margin; x++) {
        const a = S.resolveTerrainCell(grid, width, height, x, y, js), b = T.ResolveTerrainCell(grid, width, height, x, y, cs);
        if (a) seen.add(a.terrainRole + a.terrainDirection);
        check(`${name} ${x},${y}`, (a?.key ?? null) === (b?.key ?? null) && (a?.terrainDirection ?? null) === (b?.terrainDirection ?? null), `js ${a?.key} c# ${b?.key}`);
    }
};
for (const map of scene().maps) {
    const grid = new Array(map.width * map.height).fill(map.mapKind === "Outdoor" ? "grass" : "");
    for (const item of map.groundTiles) if (item.zIndex <= -100) grid[item.y * map.width + item.x] = terrainOf.get(item.definitionKey) ?? "";
    cells("map " + map.id, grid, map.width, map.height, index, index2);
}
const KEYS = [...index.keys()];
dice(7);
for (let n = 0; n < 60; n++) {
    // Large patches first, then noise, holes, and grounds there are not
    const width = 3 + Math.floor(Math.random() * 18), height = 3 + Math.floor(Math.random() * 14), few = KEYS.filter(() => Math.random() < 0.35).concat(any(KEYS));
    const grid = Array.from({ length: width * height }, (_, i) => (n % 3 === 0 ? few[(Math.floor((i % width) / 3) + Math.floor(i / width / 3)) % few.length] : Math.random() < 0.06 ? any(["", undefined, "nowhere"]) : any(few)));
    cells("patches " + n, grid, width, height, index, index2);
}
// Every shape of the eight around, for every pair of grounds
for (const one of KEYS) for (const other of KEYS) for (let mask = 0; mask < 256; mask++) {
    const at = [1, 2, 5, 8, 7, 6, 3, 0], grid = new Array(9).fill(one);
    at.forEach((cell, bit) => { if (mask >> bit & 1) grid[cell] = other; });
    const a = S.resolveTerrainCell(grid, 3, 3, 1, 1, index), b = T.ResolveTerrainCell(grid, 3, 3, 1, 1, index2);
    check(`${one} in ${other} ${mask}`, a?.key === b?.key, `js ${a?.key} c# ${b?.key}`);
}
// Tilesets made up: weights, priorities that tie, pictures for one pair or for any, some missing
const ROLES = ["Base", "Edge", "Corner", "InnerCorner"], WAYS = ["N", "E", "S", "W", "NE", "SE", "SW", "NW", "None"], NAMES = ["a", "b", "c", "dd", "é"];
for (let n = 0; n < 80; n++) {
    const list = Array.from({ length: 10 + n * 2 }, (_, i) => ({ key: "t" + i, terrainKey: any([...NAMES, ""]), terrainRole: any(ROLES), terrainDirection: any(WAYS), terrainAgainst: any(["", "", ...NAMES]), terrainWeight: any([1, 1, 2, 3, 10, 0.5]) }));
    const known = NAMES.filter(() => Math.random() < 0.6).map((key) => ({ key, priority: any([0, 0, 1, 5]) }));
    const js = S.buildTerrainIndex(S.normalizeTerrainDefinitions(known), S.normalizeTileDefinitions(list)), cs = T.BuildTerrainIndex(T.NormalizeTerrainDefinitions(known), T.NormalizeTileDefinitions(list));
    same("made up index " + n, js, cs);
    const grid = Array.from({ length: 144 }, () => any(NAMES.slice(0, 2 + (n % 4))));
    cells("made up " + n, grid, 12, 12, js, cs);
}
for (const role of ["BaseNone", "EdgeN", "EdgeE", "EdgeS", "EdgeW", "CornerNE", "CornerSE", "CornerSW", "CornerNW", "InnerCornerNE", "InnerCornerSE", "InnerCornerSW", "InnerCornerNW"]) check("seen " + role, seen.has(role));
// Far cells, where the hash goes past 32 bits
for (let n = 0; n < 400; n++) {
    const x = Math.floor(Math.random() * 90000), y = Math.floor(Math.random() * 90000), grid = [];
    grid[y * 100000 + x] = "grass";
    same("far " + n, S.resolveTerrainCell(grid, 100000, 100000, x, y, index)?.key, T.ResolveTerrainCell(grid, 100000, 100000, x, y, index2)?.key);
}

// --- where a picture lies ---
definitions.forEach((one, i) => {
    for (const [x, y, foot] of [[0, 0, 1], [12, 7, one.height], [3.25, 4.5, 2], [-3, 90, 0]]) {
        exact("bounds " + one.key, S.getBottomAnchoredSpriteBounds(x, y, foot, one.width, one.height), T.GetBottomAnchoredSpriteBounds(x, y, foot, one.width, one.height));
        exact("cells " + one.key, S.getBottomAnchoredCollisionCells(x, y, foot, one), T.GetBottomAnchoredCollisionCells(x, y, foot, mine[i]));
    }
});
exact("least size", S.getBottomAnchoredSpriteBounds(1, 2, 0.5, 0.25, 0), T.GetBottomAnchoredSpriteBounds(1, 2, 0.5, 0.25, 0));

// --- the view ---
for (const width of [0, 320, 759, 759.9, 760, 1280, NaN]) for (const kind of ["Interior", "Outdoor", undefined, null, ""]) same(`scale ${width} ${kind}`, S.getVillageRenderScale(width, kind), T.GetVillageRenderScale(width, kind));
for (let zoom = -1; zoom < 3; zoom += 0.05) for (const step of [-2, -1, 0, 0.5, 1, 3]) exact(`zoom ${zoom} ${step}`, S.adjustVillageZoom(zoom, step), T.AdjustVillageZoom(zoom, step));
for (const zoom of [NaN, Infinity, -Infinity, undefined]) exact("zoom " + zoom, S.adjustVillageZoom(zoom, 1), T.AdjustVillageZoom(zoom, 1));
for (let n = 0; n < 500; n++) {
    const a = Array.from({ length: 5 }, () => (Math.random() - 0.2) * 300);
    exact("camera " + n, S.getPlayerCenteredCamera(...a), T.GetPlayerCenteredCamera(...a));
    exact("clamp " + n, S.clamp(...a), T.Clamp(...a));
}

// --- what one writes in ---
globalThis.HTMLElement = class { constructor(tagName, isContentEditable = false) { Object.assign(this, { tagName, isContentEditable }); } };
for (const one of [null, undefined, {}, { tagName: "INPUT" }, new HTMLElement("INPUT"), new HTMLElement("TEXTAREA"), new HTMLElement("select"), new HTMLElement("DIV"), new HTMLElement("DIV", true), new HTMLElement("CANVAS")])
    same("writes in " + one?.tagName, S.isTextInput(one), T.IsTextInput(one));

// --- the pictures: both sides ask the same of the same browser ---
const settled = () => new Promise((then) => setTimeout(then, 5));
async function pictures(load, atlasFails) {
    const said = [], images = [], cache = new Map();
    globalThis.Image = class { constructor() { images.push(this); said.push("new"); } set src(to) { said.push("src " + to); this.at = to; } set referrerPolicy(to) { said.push("policy " + to); } };
    globalThis.fetch = async (url) => { said.push("fetch " + url); if (atlasFails) throw new Error("no network"); return { ok: false, status: 404 }; };
    const state = (one) => one && { loaded: one.loaded ?? one.Loaded, failed: one.failed ?? one.Failed, image: images.indexOf(one.image ?? one.Image), kept: [...cache.values()].indexOf(one) };
    const tell = (name) => () => said.push("told " + name);
    said.push(load(cache, "", tell("empty")), load(cache, null), load(cache, undefined, tell("none")));
    const a = load(cache, "a.png", tell("a1"));
    said.push(state(a), load(cache, "a.png", tell("a2")) === a, load(cache, "a.png") === a, cache.size);
    await settled();
    said.push(state(a));
    // One who waits asks again while the others are told
    load(cache, "a.png", () => { said.push("told a3"); load(cache, "a.png", tell("a4")); });
    images[0].onload();
    said.push("loaded", state(a));
    await settled();
    load(cache, "a.png", tell("a5"));
    said.push("before");
    await settled();
    images[0].onload();
    const b = load(cache, "b.png", tell("b1"));
    await settled();
    images[1].onerror();
    said.push(state(b));
    load(cache, "b.png", tell("b2"));
    await settled();
    const c = load(cache, (atlasFails ? "c" : "d") + ".vtex.bin?v=1", tell("c1"));
    load(cache, (atlasFails ? "c" : "d") + ".vtex.bin?v=1", tell("c2"));
    said.push(state(c));
    await settled();
    said.push(state(c));
    return said;
}
for (const fails of [true, false]) {
    const js = await pictures(S.loadTexture, fails), cs = await pictures(T.LoadTexture, fails);
    check("all was told", js.filter((line) => String(line).startsWith("told")).length === 9, js.join(" | "));
    js.forEach((line, i) => same("pictures " + i, line, cs[i]));
    same("pictures, how many", js.length, cs.length);
}
done("tiles");
