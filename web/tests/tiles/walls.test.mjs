// Walls.cs against engine/VillageWallRendering.js
import { check, done, port, same, sameDrawing, scene, site } from "../village.mjs";
const V = port(), W = V.Walls, S = await site("engine/VillageWallRendering.js");
const exact = (name, js, cs) => check(name, JSON.stringify(js) === JSON.stringify(cs), `js ${JSON.stringify(js)}\n     c# ${JSON.stringify(cs)}`);

for (const [js, cs] of [["WALL_DEFINITION_PREFIX", "DefinitionPrefix"], ["WALL_FRAME_COUNT", "FrameCount"], ["WALL_NORTH", "North"], ["WALL_NORTH_EAST", "NorthEast"], ["WALL_EAST", "East"], ["WALL_SOUTH_EAST", "SouthEast"], ["WALL_SOUTH", "South"],
    ["WALL_SOUTH_WEST", "SouthWest"], ["WALL_WEST", "West"], ["WALL_NORTH_WEST", "NorthWest"], ["ROOM_WALL_SIZE", "RoomWallSize"], ["ROOM_WALL_RISE", "RoomWallRise"]]) exact(js, S[js], W[cs]);

// Every mask, and some that are too large
const MASKS = [...Array(256).keys(), -1, -128, 256, 511, 1e9, NaN];
for (const mask of MASKS) {
    exact("mask " + mask, S.normalizeWallMask(mask), W.NormalizeWallMask(mask));
    exact("frame of " + mask, S.resolveWallFrame(mask), W.ResolveWallFrame(mask));
    for (let y = -2; y <= 18; y++) for (let x = -2; x <= 18; x++) if (S.roomWallContains(mask, x, y) !== W.RoomWallContains(mask, x, y)) check(`pixel ${mask} ${x},${y}`, false);
    check("pixels of " + mask, true);
}
for (let frame = -3; frame < 60; frame++) exact("mask of " + frame, S.wallMaskForFrame(frame), W.MaskForFrame(frame));

// Neighbours: every way they may stand, asked in the same order
for (let mask = 0; mask < 256; mask++) for (const [x, y] of [[0, 0], [12, 7]]) {
    const asked = [[], []], has = (n) => (a, b) => { asked[n].push([a, b]); return !!(mask >> (asked[n].length - 1) & 1); };
    exact("neighbours " + mask, S.getWallNeighborMask(has(0), x, y), W.GetNeighborMask(has(1), x, y));
    exact("asked " + mask, asked[0], asked[1]);
}

// Keys: those of the scene, and what is none
const KEYS = [null, undefined, "", "wall:", "wall", "wall:a", "wall::", "wall::3", "wall:a:", "wall:a:3", "wall:a:46", "wall:a:47", "wall:a:0046", "wall:a:-1", "wall:a:1.5", "wall:a:1e1", "wall:a b:3", "wall:a:b:3", "wall:é:3", "Wall:a:3", " wall:a:3",
    "wall:a:3 ", "wall:a:3\n", "wall:a\n:3", "wall:" + "a".repeat(64) + ":1", "wall:" + "a".repeat(65) + ":1", "wall:a._-Z9:12", "wall:a:99999999999999999999", "wall:a:٣", 5, {}, [], true, ["wall:a:3"]];
const world = scene(), all = new Set(world.maps.concat(world.houses.inside).flatMap((map) => [...map.decorations, ...map.groundTiles]).map((item) => item.definitionKey));
check("the scene has walls", [...all].filter((key) => key.startsWith("wall:")).length > 20);
for (const key of [...KEYS, ...all]) {
    const js = S.parseWallDefinitionKey(key);
    same("parse " + String(key), js, W.ParseKey(key));
    if (js) exact("and back " + key, S.makeWallDefinitionKey(js.wallSetKey, js.frame), W.MakeKey(js.wallSetKey, js.frame));
}
const SETS = [...world.buildWallSets.map((set) => set.key), "", null, undefined, "a b", "a".repeat(64), "a".repeat(65), "a:b", "é", 5];
for (const set of SETS) {
    same("valid " + set, S.isValidWallSetKey(set), W.IsValidWallSetKey(set));
    for (const frame of [...Array(50).keys(), -1, 1.5, NaN, undefined]) same(`make ${set} ${frame}`, S.makeWallDefinitionKey(set, frame), W.MakeKey(set, frame));
}

// Rectangles, from any corner
for (const [a, b, c, d] of [[0, 0, 0, 0], [0, 0, 5, 3], [5, 3, 0, 0], [2, 8, 6, 1], [-3, -2, 1, 1], [4, 4, 4, 9], [1, 1, 2, 2], [0.5, 0.25, 3.5, 2.25]]) for (const outline of [true, false, undefined])
    exact("rectangle " + [a, b, c, d, outline], S.buildRectangleCells({ x: a, y: b }, { x: c, y: d }, outline), W.BuildRectangleCells({ x: a, y: b }, { x: c, y: d }, outline));

// The pictures: every mask, of every style the village has
let lines = 0;
for (const set of world.buildWallSets) for (let mask = 0; mask < 256; mask++) {
    if (set !== world.buildWallSets[0] && mask % 5) continue;
    const image = { name: "atlas", width: 2048, height: 2048 };
    lines += sameDrawing(`wall ${set.key} ${mask}`, (ctx) => S.renderRoomWall(ctx, image, set.originX, set.originY, mask, set.topColor), (ctx) => W.RenderRoomWall(ctx, image, set.originX, set.originY, mask, set.topColor));
}
check("walls were drawn", lines > 50000, String(lines));
done("walls");
