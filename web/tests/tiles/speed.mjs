// How long the C# takes, against the same JavaScript, on what runs at each frame or once on much.
//     BUNDLE=out.js node tests/speed.mjs
import fs from "node:fs";
import path from "node:path";
import { borrow, manifest, port, scene, site, SITE } from "../village.mjs";
const V = port(), bases = await site("bases.js"), tiles = await site("engine/VillageTileRendering.js"), walls = await site("engine/VillageWallRendering.js"), parcels = await site("parcels.js"), atlas = await site("engine/VillageAtlasProtection.js"), houses = await site("houses.js"), paint = await site("paint.js"), forest = await site("forest.js");
borrow(V.Woods, { InThicket: forest.inThicket });
const world = scene(), map = world.maps[0], items = map.decorations, definitions = tiles.normalizeTileDefinitions(manifest().definitions), file = new Uint8Array(fs.readFileSync(path.join(SITE, "media/library-atlas.vtex.bin")));
bases.knowBases(world.buildCatalog); V.Bases.Know(world.buildCatalog);
houses.makeHouses(world);
const a = parcels.makeParcels(world), index = tiles.buildTerrainIndex(tiles.normalizeTerrainDefinitions(manifest().terrains), definitions), index2 = V.Tiles.BuildTerrainIndex(tiles.normalizeTerrainDefinitions(manifest().terrains), definitions), keys = [...index.keys()];
a.tell(Object.fromEntries(map.plots.map((plot) => [plot.id, "@a"])), "@b");
const ctx = { save() {}, restore() {}, fillRect() {}, fillText() {}, drawImage() {}, measureText: (text) => ({ width: text.length * 5 }) }, grid = Array.from({ length: 6400 }, (_, i) => keys[(i * 7 + (i >> 3)) % keys.length]);
const cup = world.buildCatalog.find((item) => item.placementLayer === "Furniture"), build = { tool: "Furnish", definition: cup, movingObject: null }, build2 = Object.assign(new V.BuildState(), { Tool: "Furnish", Definition: cup });
const told = () => ({ 1: { ground: { grass: Array.from({ length: 300 }, (_, i) => [i % 200, i % 80, 5]).flat() }, walls: { "castle.plain": Array.from({ length: 60 }, (_, i) => [i * 3, 20, 2]).flat() } } });
const one = scene(), two = scene(), p1 = paint.makePaint(one, tiles, walls), p2 = new V.PaintKeeper(two);
const each = (list, make) => () => { let kept = 0; for (let i = 0; i < list.length; i++) if (make(list[i], i)) kept++; return kept; };
const RUNS = {
    "depth of every piece": [each(items, (item) => bases.depthOf(item)), each(items, (item) => V.Bases.DepthOf(item)), 4000],
    "bases of every piece": [each(items, (item) => bases.basesOf(item)), each(items, (item) => V.Bases.BasesOf(item)), 4000],
    "is it a wall": [each(world.maps[1].decorations, (item) => walls.parseWallDefinitionKey(item.definitionKey)), each(world.maps[1].decorations, (item) => V.Walls.ParseKey(item.definitionKey)), 4000],
    "bounds": [each(items, (item) => tiles.getBottomAnchoredSpriteBounds(item.x, item.y, item.height, 2, 3)), each(items, (item) => V.Tiles.GetBottomAnchoredSpriteBounds(item.x, item.y, item.height, 2, 3)), 8000],
    "parcels": [() => parcels.drawParcels(ctx, map, 32, 0, 0, 9000, 9000, true), () => V.Parcels.DrawParcels(ctx, map, 32, 0, 0, 9000, 9000, true), 8000],
    "does it fit": [() => bases.pieceFits(map, build, 60, 40, 1, 1, [], () => true), () => V.Bases.PieceFits(map, build2, 60, 40, 1, 1, [], () => true), 8000],
    "6400 cells of ground": [each(grid, (_, i) => tiles.resolveTerrainCell(grid, 80, 80, i % 80, Math.floor(i / 80), index)), each(grid, (_, i) => V.Tiles.ResolveTerrainCell(grid, 80, 80, i % 80, Math.floor(i / 80), index2)), 40],
    "a wall": [() => walls.renderRoomWall(ctx, null, 0, 0, 85, "#fff"), () => V.Walls.RenderRoomWall(ctx, null, 0, 0, 85, "#fff"), 1500],
    "the atlas": [() => atlas.decodeVillageAtlas(file), () => V.Atlas.DecodeVillageAtlas(file), 12],
    "all that is painted": [() => p1.all(told()).forEach((id) => p1.lay(id)), () => p2.All(told()).forEach((id) => p2.Lay(id)), 60],
};
const { hrtime } = process, time = (run, times) => { const from = hrtime.bigint(); for (let i = 0; i < times; i++) run(); return Number(hrtime.bigint() - from) / 1e6 / times; };
for (const [name, [js, cs, times]] of Object.entries(RUNS)) {
    time(js, times); time(cs, times);
    const left = [], right = [];
    for (let n = 0; n < 7; n++) { left.push(time(js, times)); right.push(time(cs, times)); }
    const x = Math.min(...left), y = Math.min(...right);
    console.log(`${name.padEnd(24)} js ${x.toFixed(4)} ms   c# ${y.toFixed(4)} ms   x${(y / x).toFixed(2)}`);
}
process.exit(0);
