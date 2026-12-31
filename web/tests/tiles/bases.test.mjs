// Bases.cs against bases.js. The thicket is another's: the site's own forest.js on both sides
import { borrow, check, dice, done, port, same, scene, site } from "../village.mjs";
const V = port(), B = V.Bases, S = await site("bases.js"), forest = await site("forest.js"), W = await site("engine/VillageWallRendering.js");
borrow(V.Woods, { InThicket: forest.inThicket });
const exact = (name, js, cs) => check(name, JSON.stringify(js) === JSON.stringify(cs), `js ${JSON.stringify(js)?.slice(0, 300)}\n     c# ${JSON.stringify(cs)?.slice(0, 300)}`);
const any = (list) => list[Math.floor(Math.random() * list.length)];
const world = scene(), catalog = world.buildCatalog, maps = world.maps.concat(world.houses.inside);

for (const value of [0, 1, 0.25, 0.5, -3.75, 0.1, 1 / 3, NaN, Infinity, "1", null, undefined, {}, [1], true, 2 ** 53, 1e300, -0]) same("place " + String(value), S.isPlace(value), B.IsPlace(value));
for (let x = -3; x < 6; x += 0.125) for (let y = -2; y < 3; y += 0.25) {
    exact(`feet ${x},${y}`, S.feetAt(x, y), B.FeetAt(x, y));
    exact(`tile ${x},${y}`, S.tileAt(x, y), B.TileAt(x, y));
}

// Before the catalog is known, with none, then with it
const pieces = maps.flatMap((map) => [...map.groundTiles, ...map.decorations, ...(map.buildings ?? [])]);
function everyPiece(name) {
    for (const item of pieces) {
        exact(`${name} bases of ${item.id}`, S.basesOf(item), B.BasesOf(item));
        exact(`${name} blocked by ${item.id}`, S.blockedBy(item), B.BlockedBy(item));
        same(`${name} depth of ${item.id}`, S.depthOf(item), B.DepthOf(item));
    }
}
everyPiece("unknown");
S.knowBases(undefined); B.Know(undefined);
S.knowBases(null); B.Know(null);
S.knowBases(catalog); B.Know(catalog);
everyPiece("known");
check("some blocks, some do not", pieces.some((item) => S.blockedBy(item)) && pieces.some((item) => !S.blockedBy(item)));

// Every piece of the catalog
for (const item of [...catalog, { key: "nothing" }, { key: undefined }]) for (const [x, y] of [[0, 0], [12.25, 7.5], [-1.75, 81]]) {
    const w = item.footprintWidth ?? 1, h = item.footprintHeight ?? 1;
    exact("bases at " + item.key, S.basesAt(item.key, x, y, w, h), B.BasesAt(item.key, x, y, w, h));
    for (const zIndex of [-10, 0, 1, 2, 5]) same(`depth ${item.key} ${zIndex}`, S.depthOf({ definitionKey: item.key, x, y, width: w, height: h, zIndex }), B.DepthOf({ definitionKey: item.key, x, y, width: w, height: h, zIndex }));
}

// What one has in hand: the same for each side, under its own names
const hand = (tool, definition = null, movingObject = null) => [{ tool, definition, movingObject }, Object.assign(new V.BuildState(), { Tool: tool, Definition: definition, MovingObject: movingObject })];
const TOOLS = ["Furnish", "Move", "Erase", "Paint", "Walls", "Pan"], houses = world.houses.looks, moving = pieces.find((item) => item.zIndex === 0);
dice(3);
for (const item of [...catalog, ...houses, null]) for (const tool of TOOLS) for (const held of [null, moving]) {
    const [js, cs] = hand(tool, item, held), x = Math.random() * 60, y = Math.random() * 60, strokes = tool === "Paint" || tool === "Walls";
    exact(`held ${item?.key} ${tool}`, S.heldAt(js, strokes, x, y), B.HeldAt(cs, strokes, x, y));
    exact(`held ${item?.key} ${tool}, no stroke`, S.heldAt(js, false, x, y), B.HeldAt(cs, false, x, y));
}

for (const item of [{ key: "bare" }, { key: "wide", footprintWidth: 3 }, { key: "high", footprintHeight: 2 }]) { const [js, cs] = hand("Furnish", item); exact("held " + item.key, S.heldAt(js, false, 7, 9), B.HeldAt(cs, false, 7, 9)); }

// Desks: what holds what, everywhere
let holders = 0;
for (const map of maps) {
    for (const item of map.decorations) {
        const js = S.holdersOf(map, item), cs = B.HoldersOf(map, item);
        holders += js.length;
        check(`holders ${map.id} ${item.id}`, js.length === cs.length && js.every((one, i) => one === cs[i]));
    }
}
same("no furniture", S.holdersOf({}, moving), B.HoldersOf({}, moving));
check("some desks hold something", holders > 10, String(holders));
// Every desk of the catalog, with something at each quarter of a tile on it and around it
holders = 0;
for (const desk of catalog.filter((item) => item.supportsItems)) for (const zIndex of [0, 5]) {
    const w = desk.footprintWidth ?? 1, h = desk.footprintHeight ?? 1, stands = { id: "d", definitionKey: desk.key, x: 3, y: 4, width: w, height: h, zIndex }, map = { width: 20, height: 20, decorations: [stands, { ...stands, id: "e", x: 4 }] };
    for (let y = 3; y <= 5 + h; y += 0.25) for (let x = 2; x <= 5 + w; x += 0.25) for (const [across, down] of [[1, 1], [0.5, 0.5], [w, h]]) {
        const box = { x, y, width: across, height: down }, js = S.holdersOf(map, box);
        holders += js.length;
        exact(`${desk.key} at ${x},${y}`, js, B.HoldersOf(map, box));
    }
}
check("every desk holds something", holders > 1000, String(holders));

// Whether it fits: every piece of the catalog, on every map, at random, near what is there, and at the edges
const answers = new Map(), count = (js) => answers.set(String(js), (answers.get(String(js)) ?? 0) + 1);
function fits(name, map, tool, definition, held, x, y, w, h, people, may) {
    const [js, cs] = hand(tool, definition, held), asked = [[], []];
    const editable = (n) => (box) => { asked[n].push({ ...box }); return may(box); };
    const a = S.pieceFits(map, js, x, y, w, h, people, editable(0)), b = B.PieceFits(map, cs, x, y, w, h, people, editable(1));
    count(a);
    check(name, a === b, `js ${a} c# ${b}`);
    exact(name + ", what was asked", asked[0], asked[1]);
}
const lots = world.maps[0].plots;
lots.filter((_, i) => i % 4 === 0).forEach((plot) => { plot.forSale = true; });
const crowd = (map) => Array.from({ length: 5 }, () => { const x = Math.floor(Math.random() * map.width * 4) / 4, y = Math.floor(Math.random() * map.height * 4) / 4; return { tileX: x, tileY: y, TileX: x, TileY: y }; });
for (let n = 0; n < 24000; n++) {
    const map = maps[n % maps.length], definition = catalog[(n * 7) % catalog.length], w = definition.footprintWidth ?? 1, h = definition.footprintHeight ?? 1;
    const near = any(definition.placementLayer === "Surface" ? map.decorations.filter((item) => item.zIndex === 0) : map.decorations);
    let x = Math.floor(Math.random() * (map.width + 2) * 4) / 4 - 1, y = Math.floor(Math.random() * (map.height + 2) * 4) / 4 - 1;
    if (n % 3 === 0) { x = near.x + any([0, 0, 0.25, 0.5, -0.5, 1, near.width]); y = near.y + any([0, 0, 0.25, -0.25, 1, near.height]); }
    const people = crowd(map);
    if (n % 5 === 0) { const x0 = x + Math.random(), y0 = y + Math.random(); people.push({ tileX: x0, tileY: y0, TileX: x0, TileY: y0 }); }
    const held = n % 4 === 1 ? near : null, limit = Math.random() < 0.1 ? map.width / 2 : Infinity;
    fits(`fits ${n} ${definition.key} on ${map.id}`, map, held ? "Move" : "Furnish", definition, held, x, y, w, h, people, (box) => box.x < limit);
}
for (let n = 0; n < 3000; n++) {
    const map = maps[n % maps.length], tool = any(["Walls", "Walls", "Walls", "Paint", "Erase", "Furnish"]), x = Math.floor(Math.random() * map.width), y = Math.floor(Math.random() * map.height);
    fits(`tool ${n} ${tool}`, map, tool, n % 2 ? null : any(catalog), null, x, y, 1, 1, crowd(map), () => true);
}
// Where a wall stands already, and with next to nothing on a map
for (const map of maps) for (const item of map.decorations.filter((one) => W.parseWallDefinitionKey(one.definitionKey))) fits(`wall over ${item.id}`, map, "Walls", null, null, item.x, item.y, 1, 1, [], () => true);
for (const definition of catalog) fits("a bare map " + definition.key, { width: 9, height: 9 }, "Furnish", definition, null, 2, 2, 1, 1, [], () => true);
// One thing alone on a map, and a piece on it, beside it, and where it only touches
const chair = catalog.find((item) => item.blocksMovement && item.placementLayer === "Furniture" && !item.base), rug = catalog.find((item) => item.placementLayer === "Floor"), cup = catalog.find((item) => item.placementLayer === "Surface"), table = catalog.find((item) => item.supportsItems);
const thing = { id: "t", x: 5, y: 5, width: 2, height: 1 }, alone = { width: 14, height: 14 };
for (const definition of [chair ?? catalog[0], rug, cup, table, null]) for (let y = 3; y < 8; y += 0.25) for (let x = 3; x < 9; x += 0.25) {
    const tool = definition ? "Furnish" : "Walls", go = (name, map, held = null) => fits(`${name} ${definition?.key} ${x},${y}`, { ...alone, ...map }, tool, definition, held, x, y, 1, 1, [], () => true);
    go("a building", { buildings: [thing] });
    go("a parcel for sale", { plots: [{ ...thing, forSale: true }] });
    go("a parcel", { plots: [{ ...thing, forSale: false }] });
    go("the first tile", { spawnTile: { x: 5, y: 5 } });
    for (const zIndex of [-101, -100, -99.5, -99, -50, -11, -10.5, -10, -9, 0]) go("the ground at " + zIndex, { groundTiles: [{ ...thing, zIndex, definitionKey: "x" }] });
    for (const definitionKey of ["world.stage", "wall:a:3", table.key, cup.key, undefined]) for (const zIndex of [0, 1, 5]) go(`${definitionKey} at ${zIndex}`, { decorations: [{ ...thing, zIndex, definitionKey }] });
    go("itself", { decorations: [{ ...thing, zIndex: 0, definitionKey: table.key }], groundTiles: [{ ...thing, zIndex: -10, definitionKey: rug.key }] }, { id: "t" });
}
check("each answer was given", answers.get("true") > 1500 && answers.get("false") > 1500 && answers.get("null") > 300, JSON.stringify([...answers]));
done("bases");
