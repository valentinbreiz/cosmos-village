// Paint.cs against paint.js, with the site's own rules of tiles and walls on its side
import { check, dice, done, port, same, scene, site } from "../village.mjs";
const V = port(), S = await site("paint.js"), H = await site("houses.js"), tiles = await site("engine/VillageTileRendering.js"), walls = await site("engine/VillageWallRendering.js");
const exact = (name, js, cs) => {
    const a = JSON.stringify(js), b = JSON.stringify(cs);
    let i = 0;
    if (a !== b) while (a && b && a[i] === b[i]) i++;
    return check(name, a === b, `js ...${a?.slice(Math.max(0, i - 80), i + 160)}\n     c# ...${b?.slice(Math.max(0, i - 80), i + 160)}`);
};
const any = (list) => list[Math.floor(Math.random() * list.length)], int = (n) => Math.floor(Math.random() * n);
dice(11);

// --- the rows the server is told ---
for (let n = 0; n < 1500; n++) {
    const list = Array.from({ length: int(40) }, () => ({ x: int(12) - 1, y: int(6) })), before = JSON.stringify(list);
    exact("rows " + n, S.rowsOf(list), V.Paint.RowsOf(list));
    check("the tiles stay as they were", JSON.stringify(list) === before);
}

// --- two worlds, one for each side, with the rooms of the houses ---
const one = scene(), two = scene();
H.makeHouses(one); H.makeHouses(two);
const js = S.makePaint(one, tiles, walls), cs = new V.PaintKeeper(two);
const world = (name) => one.maps.forEach((map, i) => { exact(`${name}: ground of ${map.id}`, map.groundTiles, two.maps[i].groundTiles); exact(`${name}: walls of ${map.id}`, map.decorations, two.maps[i].decorations); });
exact("grounds", js.grounds, cs.Grounds);
exact("none painted", js.count, cs.Count);
for (const map of one.maps) { js.lay(map.id); cs.Lay(map.id); }
world("laid as built");

const GROUNDS = one.paint.grounds.map((ground) => ground.key), STYLES = one.buildWallSets.map((set) => set.key);
function stroke(map) {
    const kind = int(6), x = int(map.width + 4) - 2, y = int(map.height + 4) - 2;
    if (kind === 0) return [x, y, 1 + int(6)];
    if (kind === 1) return Array.from({ length: 1 + int(5) }, (_, i) => [x, y + i, 1 + int(5)]).flat();
    if (kind === 2) return [x, y, 1, x + 2, y, 1, x, y + 1, 3];
    if (kind === 3) return S.rowsOf(walls.buildRectangleCells({ x, y }, { x: x + int(7), y: y + int(5) }, Math.random() < 0.6));
    if (kind === 4) return [-3, y, 9, map.width - 2, y, 9, 0, map.height, 3, 0, -1, 2];
    // On what is there: a wall, a tile of the ground
    const item = any(Math.random() < 0.5 ? map.decorations.filter((piece) => piece.definitionKey.startsWith("wall:")).concat(map.groundTiles[0]) : map.groundTiles);
    return [item.x, item.y, 1 + int(3)];
}
const BROKEN = [null, undefined, "abc", 5, {}, [1, 2], [1, 2, 1.5], [1, "2", 3], ["1", "2", "3"], [3, 3, 0], [3, 3, -4], [NaN, 1, 1], [2, 2, 2, 4], [2, 2, 1e9], [], [null, 0, 2]];
const change = (map) => ({
    t: "painted", map: map.id,
    ...(Math.random() < 0.7 && { ground: Object.fromEntries(Array.from({ length: 1 + int(3) }, () => [any([...GROUNDS, "", "nowhere", "toString"]), Math.random() < 0.06 ? any(BROKEN) : stroke(map)])) }),
    ...(Math.random() < 0.7 && { walls: Object.fromEntries(Array.from({ length: 1 + int(2) }, () => [any([...STYLES, "", "", "nostyle"]), Math.random() < 0.06 ? any(BROKEN) : stroke(map)])) }),
});
const kinds = new Set();
for (let n = 0; n < 900; n++) {
    const i = n % 5 < 3 ? int(7) : int(one.maps.length), map = one.maps[i], told = change(map);
    exact("change " + n, js.change(told), cs.Change(structuredClone(told)));
    exact("count " + n, js.count, cs.Count);
    if (n % 3) { js.lay(map.id); cs.Lay(map.id); }
    exact(`ground ${n} of ${map.id}`, map.groundTiles, two.maps[i].groundTiles);
    exact(`walls ${n} of ${map.id}`, map.decorations, two.maps[i].decorations);
    for (const item of map.groundTiles) if (item.zIndex === -100) kinds.add(item.definitionKey);
    for (const item of [any(map.decorations), any(map.groundTiles), { id: "nothing" }]) exact("wall " + item?.id, js.wall(map.id, item?.id), cs.WallAt(map.id, item?.id));
}
check("fringes were drawn", [...kinds].filter((key) => /edge|corner|inner/i.test(key)).length > 6 || kinds.size > 25, [...kinds].join());
exact("wall of no map", js.wall("nowhere", "w1.1"), cs.WallAt("nowhere", "w1.1"));
for (const told of [undefined, {}, { map: "nowhere", ground: {} }, { map: 1 }, { map: null }]) exact("change of no map", js.change(told), cs.Change(told));
for (const map of one.maps) { js.lay(map.id); cs.Lay(map.id); }
world("after the strokes");

// --- all of it again, as a connection that comes back tells it ---
for (let n = 0; n < 40; n++) {
    const told = n % 10 === 0 ? any([null, undefined, {}]) : Object.fromEntries([...one.maps.filter(() => Math.random() < 0.3).map((map) => { const { ground, walls: built } = change(map); return [map.id, { ground, walls: built }]; }), ["nowhere", { ground: { grass: [0, 0, 1] } }]]);
    if (n % 7 === 3) Object.assign(told ?? {}, { 1: any([null, 5, "x", [], { ground: null, walls: null }, { ground: 4, walls: "ab" }, { ground: [[1, 1, 1]] }]) });
    const a = js.all(told), b = cs.All(told === undefined ? undefined : structuredClone(told));
    exact("all " + n, a, b);
    for (const id of a) { js.lay(id); cs.Lay(id); }
    exact("all, count " + n, js.count, cs.Count);
    world("all " + n);
}
js.all({}).forEach((id) => js.lay(id)); cs.All({}).forEach((id) => cs.Lay(id));
world("as built again");
exact("nothing painted", [js.count, 0], [cs.Count, 0]);

// --- a scene with next to nothing ---
const bare = () => ({ maps: [{ id: "a", width: 4, height: 3, mapKind: "Interior", groundTiles: [], decorations: [] }] }), left = bare(), right = bare();
const j = S.makePaint(left, tiles, walls), c = new V.PaintKeeper(right);
exact("bare change", j.change({ map: "a", ground: { grass: [0, 0, 2] }, walls: { x: [1, 1, 1], "": [0, 0, 1] } }), c.Change({ map: "a", ground: { grass: [0, 0, 2] }, walls: { x: [1, 1, 1], "": [0, 0, 1] } }));
j.lay("a"); c.Lay("a");
exact("bare", [left, j.count, j.grounds], [right, c.Count, c.Grounds]);

for (const id of ["nowhere", undefined]) { let threw = 0; for (const lay of [() => j.lay(id), () => c.Lay(id)]) try { lay(); } catch { threw++; } check("no such map to lay", threw === 2); }

// --- small maps made up, of one layer to three, every tile of the box somewhere, painted all over ---
const box = scene().paint, sets = scene().buildWallSets;
let turned = 0;
for (let n = 0; n < 400; n++) {
    const width = 4 + int(6), height = 3 + int(5), few = box.tiles.filter(() => Math.random() < 0.2).concat(box.tiles[n % box.tiles.length]), ground = [], built = [];
    for (let at = 0; at < width * height; at++) {
        const x = at % width, y = Math.floor(at / width);
        for (let layer = 0; layer < 1 + (n % 3); layer++) if (Math.random() < 0.85) ground.push({ id: `g${at}.${layer}`, definitionKey: any(few).key, kind: "x", x, y, width: 1, height: 1, zIndex: any([-100, -100, -100, -101, -102, -10]) });
        if (Math.random() < 0.25) built.push({ id: "b" + at, definitionKey: `wall:${any(sets).key}:${int(47)}`, x, y, zIndex: 10 });
    }
    const make = () => structuredClone({ paint: box, buildWallSets: sets, maps: [{ id: "a", width, height, mapKind: any(["Outdoor", "Interior"]), groundTiles: ground, decorations: built }] }), left = make(), right = structuredClone(left);
    const js = S.makePaint(left, tiles, walls), cs = new V.PaintKeeper(right);
    exact("made up, the first wall " + n, js.wall("a", built[0]?.id), cs.WallAt("a", built[0]?.id));
    for (let k = 0; k < 4; k++) {
        const told = { map: "a", ground: { [any(GROUNDS)]: [int(width), int(height), 1 + int(3), int(width), int(height), 1] }, walls: { [any([...STYLES, "", ""])]: [int(width), int(height), 1 + int(4)] } };
        exact(`made up ${n} ${k}`, js.change(told), cs.Change(told));
        js.lay("a"); cs.Lay("a");
        exact(`made up ${n} ${k}, laid`, left, right);
        turned += left.maps[0].groundTiles.filter((item) => item.id.startsWith("g") && item.kind !== "x").length;
    }
}
check("tiles beside what was painted turned", turned > 1000, String(turned));

// --- where one may paint ---
const TOOLS = ["Paint", "Walls", "Furnish", "Erase", "Move", "", undefined];
const commons = scene().maps[0], castle = scene().maps[6];
for (const [owned, paintable] of [[0, undefined], [0, true], [3, false], [5, true]]) for (const map of [commons, castle]) {
    map.paintable = paintable;
    (map.plots ?? []).forEach((plot, i) => { plot.isOwnedByLocalMember = i === owned; });
    for (const tool of TOOLS) {
        exact("areas " + tool, S.paintAreas(map, tool), V.Paint.PaintAreas(map, tool));
        for (let y = 0; y < map.height; y += tool === "Paint" ? 1 : 5) for (let x = 0; x < map.width; x += tool === "Paint" ? 1 : 7) if (S.paintFits(map, tool, x, y) !== V.Paint.PaintFits(map, tool, x, y)) check(`paint ${tool} ${x},${y}`, false);
        check("paint fits " + tool, true);
    }
}
check("a parcel was one's own", S.paintAreas({ ...commons, paintable: false }, "Paint").length === 1);
exact("no plots", [S.paintFits({}, "Paint", 1, 1), S.paintAreas({}, "Paint")], [V.Paint.PaintFits({}, "Paint", 1, 1), V.Paint.PaintAreas({}, "Paint")]);
for (const mine of [true, false]) for (const claimable of [true, false]) for (const paintable of [true, false]) {
    const map = { width: 9, height: 9, paintable, plots: [{ id: "p", x: 2, y: 2, width: 3, height: 4, claimable, isOwnedByLocalMember: mine }] };
    exact("one parcel", S.paintAreas(map, "Walls"), V.Paint.PaintAreas(map, "Walls"));
    for (let y = 0; y < 9; y++) for (let x = 0; x < 9; x++) exact(`one parcel ${x},${y}`, S.paintFits(map, "Walls", x, y), V.Paint.PaintFits(map, "Walls", x, y));
}
done("paint");
