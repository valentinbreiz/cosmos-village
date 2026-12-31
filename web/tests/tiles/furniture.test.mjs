// Furniture.cs against furniture.js, then the four keepers at once, as the page has them, on one world each
import { borrow, check, dice, done, port, same, scene, site } from "../village.mjs";
const V = port(), S = await site("furniture.js"), bases = await site("bases.js"), H = await site("houses.js"), P = await site("parcels.js"), paint = await site("paint.js"), forest = await site("forest.js");
const tiles = await site("engine/VillageTileRendering.js"), walls = await site("engine/VillageWallRendering.js");
borrow(V.Woods, { InThicket: forest.inThicket });
const exact = (name, js, cs) => {
    const a = JSON.stringify(js), b = JSON.stringify(cs);
    let i = 0;
    if (a !== b) while (a && b && a[i] === b[i]) i++;
    return check(name, a === b, `js ...${a?.slice(Math.max(0, i - 80), i + 160)}\n     c# ...${b?.slice(Math.max(0, i - 80), i + 160)}`);
};
const any = (list) => list[Math.floor(Math.random() * list.length)], int = (n) => Math.floor(Math.random() * n);
/** What goes to the engine, under one set of names. */
const plain = (result) => result && { mapId: result.mapId ?? result.MapId, removedObjectIds: result.removedObjectIds ?? result.RemovedObjectIds, decorations: result.decorations ?? result.Decorations };
dice(13);
const one = scene(), two = scene();
const js = { houses: H.makeHouses(one) }, cs = { houses: new V.HouseKeeper(two) };
bases.knowBases(one.buildCatalog); V.Bases.Know(two.buildCatalog);
Object.assign(js, { furniture: S.makeFurniture(one), parcels: P.makeParcels(one), paint: paint.makePaint(one, tiles, walls) });
Object.assign(cs, { furniture: new V.FurnitureKeeper(two), parcels: new V.ParcelKeeper(two), paint: new V.PaintKeeper(two) });
const maps = one.maps, catalog = one.buildCatalog, IDS = maps.map((map) => map.id), F = js.furniture, G = cs.furniture;

function shown(name, id) {
    exact(`${name}, pieces of ${id}`, F.of(id), G.Of(id));
    exact(`${name}, count of ${id}`, F.count(id), G.Count(id));
}
for (const id of [...IDS, "nowhere", undefined]) shown("as built", id);
check("there is furniture", F.count("1") > 50 && F.count("h100714") > 0, F.count("1") + " " + F.count("h100714"));

let made = 0;
const id = (map) => (Math.random() < 0.5 && F.count(map) ? any(F.of(map)).id : "n" + int(200)), place = (n) => int(n * 4 + 8) / 4 - 1;
const entry = (map) => (Math.random() < 0.08
    ? any([null, 5, "abc", {}, [], ["a"], [7, catalog[0].key, 1, 1], ["a", "nothing", 1, 1], ["a", catalog[0].key, 0.1, 1], ["a", catalog[0].key, 1, "1"], ["a", catalog[0].key, 1], [null, catalog[0].key, 1, 1]])
    : [id(map.id), any(catalog).key, place(map.width), place(map.height)]);
const some = (n, make) => Array.from({ length: int(n) }, make);
/** What the engine does with it (applyBuildResult): enough of it for the world to change. */
function apply(world, result) {
    if (!result) return;
    const map = world.maps.find((item) => item.id === result.mapId), gone = new Set([...result.removedObjectIds, ...result.decorations.map((item) => item.id)]);
    map.groundTiles = map.groundTiles.filter((item) => !gone.has(item.id)).concat(result.decorations.filter((item) => item.zIndex < 0));
    map.decorations = map.decorations.filter((item) => !gone.has(item.id)).concat(result.decorations.filter((item) => item.zIndex >= 0));
}
function both(name, a, b) {
    exact(name, plain(a), plain(b));
    if (a) made++;
    apply(one, plain(a)); apply(two, plain(b));
}
function world(name) { maps.forEach((map, i) => exact(`${name}: map ${map.id}`, { ...map, forest: 0 }, { ...two.maps[i], forest: 0 })); }

// --- the furniture alone ---
for (let n = 0; n < 2500; n++) {
    const map = any(maps), told = { t: "furniture", map: map.id, ...(Math.random() < 0.8 && { put: some(5, () => entry(map)) }), ...(Math.random() < 0.6 && { gone: some(4, () => id(map.id)) }) };
    if (n % 60 === 0) Object.assign(told, any([{ map: "nowhere" }, { map: undefined }, { put: null, gone: null }, { put: "abc", gone: 5 }, { put: {}, gone: {} }]));
    both("change " + n, F.change(structuredClone(told)), G.Change(structuredClone(told)));
    if (n % 5 === 0) shown("change " + n, map.id);
    const asked = id(map.id);
    exact("has " + asked, [F.has(map.id, asked), F.piece(map.id, asked)], [G.Has(map.id, asked), G.PieceOf(map.id, asked) ?? null]);
    // Of the world's own: another object once moved, the same until then
    exact("the very piece", map.decorations.includes(F.piece(map.id, asked)), two.maps[maps.indexOf(map)].decorations.includes(G.PieceOf(map.id, asked)));
}
exact("nothing told", [F.change(), F.change({}), F.has("nowhere", "a"), F.piece("nowhere", "a")], [G.Change(), G.Change({}), G.Has("nowhere", "a"), G.PieceOf("nowhere", "a") ?? null]);
world("after the changes");
for (let n = 0; n < 60; n++) {
    const told = n % 9 === 0 ? any([null, undefined, {}]) : Object.fromEntries([...maps.filter(() => Math.random() < 0.4).map((map) => [map.id, any([{}, { put: some(6, () => entry(map)) }, { gone: some(6, () => id(map.id)) }, { put: some(6, () => entry(map)), gone: some(6, () => id(map.id)) }])]), ["nowhere", { gone: ["a"] }]]);
    const a = F.all(told && structuredClone(told)), b = G.All(told && structuredClone(told));
    exact("all, how many " + n, a.length, b.length);
    a.forEach((result, i) => both(`all ${n} ${i}`, result, b[i]));
    IDS.forEach((map) => shown("all " + n, map));
}
world("after all of it");
check("much was changed", made > 1500, String(made));

// --- the four at once: whoever plays builds, furnishes, paints, claims ---
const plots = maps[0].plots, looks = one.houses.looks.map((look) => look.key), GROUNDS = [...one.paint.grounds.map((ground) => ground.key), ""], STYLES = [...one.buildWallSets.map((set) => set.key), "", ""];
const lay = (ids, others) => { exact("what is painted", ids, others); ids.forEach((map) => { js.paint.lay(map); cs.paint.Lay(map); }); };
for (let n = 0; n < 1200; n++) {
    const map = any([maps[0], maps[0], any(maps)]), i = maps.indexOf(map), what = int(6);
    if (what === 0) { const told = Object.fromEntries(plots.filter(() => Math.random() < 0.5).map((plot) => [plot.id, [any(looks), plot.x + int(6), plot.y + 4 + int(6)]])); exact("houses " + n, js.houses.tell(told), cs.houses.Tell(told)); }
    if (what === 1) { const told = Object.fromEntries(plots.filter(() => Math.random() < 0.6).map((plot) => [plot.id, any(["@a", "@b", "@c", ""])])); js.parcels.tell(told, "@a"); cs.parcels.Tell(told, "@a"); js.parcels.name("@b", "Bea"); cs.parcels.Name("@b", "Bea"); }
    if (what === 2) { const told = { map: map.id, ground: { [any(GROUNDS)]: [int(map.width), int(map.height), 1 + int(5)] }, walls: { [any(STYLES)]: [int(map.width), int(map.height), 1 + int(5)] } }; lay([js.paint.change(told)], [cs.paint.Change(told)]); }
    if (what === 3 && n % 12 === 3) { const told = Object.fromEntries(maps.filter(() => Math.random() < 0.3).map((item) => [item.id, { ground: { grass: [int(item.width), int(item.height), 4] } }])); lay(js.paint.all(told), cs.paint.All(told)); }
    if (what >= 4) { const told = { map: map.id, put: some(4, () => entry(map)), gone: some(3, () => id(map.id)) }; both("furnished " + n, F.change(structuredClone(told)), G.Change(structuredClone(told))); }
    const item = any(map.decorations), definition = any(Math.random() < 0.3 ? one.houses.looks : catalog), x = int(map.width * 4) / 4, y = int(map.height * 4) / 4, own = two.maps[i];
    exact("kept " + n, js.parcels.kept(map.id, item), cs.parcels.Kept(map.id, own.decorations[map.decorations.indexOf(item)]));
    exact("place " + n, H.housePlace(map, definition, Math.floor(x), Math.floor(y)), V.Houses.HousePlace(own, definition, Math.floor(x), Math.floor(y)));
    exact("house " + n, H.houseFits(map, definition, Math.floor(x), Math.floor(y), []), V.Houses.HouseFits(own, definition, Math.floor(x), Math.floor(y), []));
    const held = { tool: "Furnish", definition, movingObject: null }, w = definition.footprintWidth ?? 1, h = definition.footprintHeight ?? 1;
    exact("fits " + n, bases.pieceFits(map, held, x, y, w, h, [], () => true), V.Bases.PieceFits(own, Object.assign(new V.BuildState(), { Tool: "Furnish", Definition: definition }), x, y, w, h, [], () => true));
    if (n % 40 === 0) world("together " + n);
}
world("together, at the end");
exact("counts", [js.paint.count, js.houses.count, js.parcels.owners], [cs.paint.Count, cs.houses.Count, cs.parcels.Owners]);
done("furniture, and the four together");
