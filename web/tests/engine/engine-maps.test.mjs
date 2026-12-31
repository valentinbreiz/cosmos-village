// The maps: tilesets, sprites, what blocks (each quarter of a tile of each
// map), entrances, doors, the player taken from a map to another.
import { check, done, manifest, scene } from "../village.mjs";
import { Both, V, cinema, equal, inner, seats, tiles, trouble, IMAGE } from "./both.mjs";

const E = V.Engine;
/** The same tiles block: "x,y" of the JavaScript, one number in C#. */
const keysOf = (set) => [...set].map((key) => { const [x, y] = key.split(",").map(Number); return E.TileKey(x, y); });

// --- small functions, with no state ---
for (let n = 0; n < 400; n++) {
    const x = (n % 37) / 4 - 3, y = (n % 23) / 4 - 2, rect = { x: (n % 7) / 4, y: (n % 5) / 4 - 1, width: 1 + (n % 3), height: 1 + (n % 4) / 4 };
    equal("rectContains " + n, inner.rectContains(rect, x, y), E.RectContains(rect, x, y));
    equal("lerp " + n, inner.lerp(x, y, n / 400), E.Lerp(x, y, n / 400));
    equal("easing " + n, inner.easeInOutQuad(n / 399), E.EaseInOutQuad(n / 399));
    const handled = n % 9 === 0 ? null : { x: 10, y: 20, at: 1000 }, Handled = handled && Object.assign(new V.HandledPointer(), { X: 10, Y: 20, At: 1000 });
    const event = { type: ["click", "click", "pointerup"][n % 3], clientX: 10 + (n % 5) / 2 - 1, clientY: 20 + (n % 7) / 3 - 1 };
    equal("handled click " + n, inner.isHandledPointerClick(event, handled, 1000 + n * 2), E.isHandledPointerClick(event, Handled, 1000 + n * 2));
}
for (const way of ["up", "down", "left", "right", "up-left", "down-right", "", null]) {
    equal("vector " + way, inner.directionToVector(way), E.DirectionToVector(way));
    equal("facing " + way, inner.facingFromDirection(way), E.FacingFromDirection(way));
}
for (const building of [
    { x: 3, y: 4, width: 5, height: 6 }, { x: 3, y: 4, width: 4, height: 1, entranceTiles: [] }, { x: 3, y: 4, width: 4, height: 1, entranceTile: { x: 9, y: 8 } }, { x: 0, y: 0, width: 1, height: 1, entranceTiles: "no list" },
    { x: 3, y: 4, width: 4, height: 1, entranceTile: { x: 9, y: 8 }, entranceTiles: [{ x: 1, y: 2 }, { x: 2, y: 2 }] }, { x: 3, y: 4, width: 4, height: 1, entranceTiles: [{ x: 1, y: 2 }] }]) {
    equal("entrance", inner.getBuildingEntrance(building), E.GetBuildingEntrance(building));
    equal("entrances", inner.getBuildingEntrances(building), E.GetBuildingEntrances(building));
}
for (const [x, y] of [[0, 0], [2.4, 2.5], [2.5, -2.5], [-0.5, 7.49]]) {
    const js = inner.createPlayerState(x, y), cs = E.CreatePlayerState(x, y);
    equal("a player " + x, [js.tileX, js.tileY, js.renderX, js.targetY, js.startX, js.moving, js.progressMs], [cs.TileX, cs.TileY, cs.RenderX, cs.TargetY, cs.StartX, cs.Moving, cs.ProgressMs]);
}

// --- a key of a tile is one of its own: as many numbers as there are texts ---
{
    // Whole quarters as far as 2^25, then places between two of them, on a map of 1024 tiles and around it
    for (const values of [[-33554432, -33554431, -8388609, -65536, -4096, -1025, -5, -4, -1, -0, 0, 1, 2, 3, 4, 63, 64, 65, 880, 1023, 1024, 4095, 4096, 65536, 1048576, 33554430, 33554431],
        [-4095.75, -1025, -5.5, -1, -0.5, -0.25, -1 / 8192, -0, 0, 1 / 8192, 0.1, 0.25, 0.3, 0.5, 0.75, 1 - 1 / 8192, 1, 1.4, 1.5, 2, 3, 64, 64.0625, 880, 880.5, 1023.9, 2048, 4095.5, 4095 + 8191 / 8192]]) {
        const texts = new Set(), numbers = new Set(), pairs = new Map();
        for (const x of values) for (const y of values) {
            const text = inner.tileKey(x, y), key = E.TileKey(x, y);
            texts.add(text);
            numbers.add(key);
            check("one place a key " + text, !pairs.has(key) || pairs.get(key) === text, `${pairs.get(key)} and ${text} are ${key}`);
            pairs.set(key, text);
        }
        equal("as many keys", texts.size, numbers.size);
    }
    const all = new Set();
    for (let y = -80; y < 420; y++) for (let x = -80; x < 960; x++) all.add(E.TileKey(x, y));
    equal("as many keys around the largest map", all.size, 500 * 1040);
}

// --- each map, before the tileset is there and once it is ---
const ids = scene().maps.map((map) => map.id);
/** Whether one may stand at each quarter of a tile, inside and all around. */
function standing(both, id, name) {
    const js = both.js.scene.maps.find((map) => map.id === id), cs = both.cs.scene.maps.find((map) => map.id === id);
    let same = 0, free = 0, wrong = null;
    for (let y = -1.5; y <= js.height + 1; y += 0.25) for (let x = -1.5; x <= js.width + 1; x += 0.25) {
        const a = inner.isWalkableTile(both.js.state, js, x, y), b = both.cs.engine.IsWalkableTile(cs, x, y);
        if (a === b) same++;
        else wrong ??= [x, y, a, b];
        if (a) free++;
        check(name + ", one may stand", a === b, String(wrong));
    }
    check(name + " has both", free > 100 && free < same, `${free} of ${same}`);
    equal(name + ", what blocks", keysOf(inner.getCollisionSet(both.js.state, js)), [...both.cs.engine.GetCollisionSet(cs)]);
    return [free, same];
}
for (const ready of [false, true]) {
    const both = await Both.start({ ready });
    for (const id of ids) console.log(ready ? "with its tileset" : "without", id, ...standing(both, id, `map ${id} ${ready}`));
    await both.done();
}

// Every kind of thing that blocks, or does not
{
    const keys = tiles.normalizeTileDefinitions(manifest().definitions);
    const solid = keys.find((one) => one.collision?.some(Boolean) && !one.collision.every(Boolean) && one.width > 1 && !one.key.startsWith("buildings.")), free = keys.find((one) => one.collision && !one.collision.some(Boolean));
    const house = keys.find((one) => one.key.startsWith("buildings.") && one.collision?.some(Boolean));
    console.log("a picture that blocks in part:", solid?.key, "none of it:", free?.key, "a building:", house?.key);
    const piece = (id, definitionKey, x, y, more = {}) => ({ id, kind: definitionKey, definitionKey, x, y, width: 2, height: 1, zIndex: 0, color: "#123456", blocksMovement: true, rotation: 0, ...more });
    const both = await Both.start({ change(scene) {
        const map = scene.maps[1];
        map.blockedTiles = [{ x: 3, y: 3, width: 1.5, height: 0.75 }, null, { x: -2, y: -2, width: 3, height: 3 }, { x: 5.25, y: 3, width: 0, height: 1 }, { x: 6.1, y: 3, width: 1, height: 1 }];
        map.decorations.push(...[solid, free, house].filter(Boolean).flatMap((one, n) => [piece("p" + n, one.key, 3 + n * 5, 6), piece("q" + n, one.key.toUpperCase(), 3 + n * 5, 9, { height: 2 }), piece("r" + n, one.key, 3.25 + n * 5, 11.5, { blocksMovement: false })]),
            piece("none", undefined, 8, 3), piece("odd", "nothing.like.it", 12, 3), piece("built", "buildings.unknown", 16, 3));
        map.buildings = [{ id: "b", x: 14, y: 8, width: 3, height: 2, collisionRects: [{ x: 14, y: 8, width: 3, height: 2 }] }, { id: "c", x: 18, y: 8, width: 3, height: 2 }];
        map.portals.push({ x: 3, y: 3, targetMapId: "1", targetX: 1, targetY: 1 });
        const bare = scene.maps[2];
        for (const name of ["blockedTiles", "decorations", "buildings", "portals"]) delete bare[name];
    } });
    standing(both, "2", "all that blocks");
    equal("a bare map", inner.getCollisionSet(both.js.state, both.js.scene.maps[2]).size, both.cs.engine.GetCollisionSet(both.cs.scene.maps[2]).size);
    await both.done();
}

// --- pictures ---
{
    const both = await Both.start({ ready: false, change: (scene) => { scene.buildWallSets.push(null, { key: "" }, { key: "odd", tileSize: "x", columns: 0, rows: -3, originX: -8, originY: "4" }, { key: "far", imageUrl: IMAGE, columns: "5", tileSize: 8, originX: 3, originY: 5 }); } });
    const plain = (sprite) => sprite && [sprite.image?.address, sprite.sx, sprite.sy, sprite.sw, sprite.sh, sprite.tilesWide, sprite.tilesHigh], Plain = (sprite) => sprite && [sprite.Image?.address, sprite.Sx, sprite.Sy, sprite.Sw, sprite.Sh, sprite.TilesWide, sprite.TilesHigh];
    const keys = [...tiles.normalizeTileDefinitions(manifest().definitions).map((one) => one.key), ...scene().buildWallSets.flatMap((set) => [0, 7, 19, 46, 47].map((frame) => `wall:${set.key}:${frame}`)), "wall:odd:3", "wall:far:13", "wall:none:1", "", null, undefined, "nothing"];
    async function all(name, every) {
        await both.on(name, (own) => {
            const { maps } = own.scene, bare = { ...maps[0], tilesetKey: "" }, other = { ...maps[0], tilesetKey: "another" };
            return [maps[0], bare, other].map((map, n) => keys.filter((key, i) => n === 0 || i % 40 === 0 || !key).filter((key, i) => i % every === 0).map((key) => (own.side === "js"
                ? [key, plain(inner.resolveSprite(own.state, map, key)), inner.resolveDefinition(own.state, map, key)?.key] : [key, Plain(own.engine.ResolveSprite(map, key)), own.engine.ResolveDefinition(map, key)?.key])));
        });
    }
    equal("the walls", [...both.js.state.wallSets], [...both.cs.engine._wallSets]);
    await all("sprites with nothing there", 5);
    await both.arrive();
    await all("sprites without the pictures", 5);
    await both.settleImages();
    await all("sprites", 1);
    check("there are sprites", both.js.gave[0].filter(([, one]) => one).length > 200, String(both.js.gave[0].filter(([, one]) => one).length));
    await both.done();
}

// --- the tileset that comes, or does not ---
for (const fetches of ["good", "missing", "foreign", "empty", "broken", "offline", "bare"]) for (const came of [true, false]) {
    const both = await Both.start({ ready: false, setup: (own) => { own.fetches = fetches; } });
    await both.on("walk before " + fetches, (own) => own.engine.walkable(30, 30));
    await both.arrive();
    await both.on("the tileset " + fetches, (own) => { const set = own.side === "js" ? own.state.tilesets.get("exterior-tileset-0") : own.engine._tilesets.get("exterior-tileset-0"); return [set.frames ?? set.Frames, set.sway ?? set.Sway, set.lamps ?? set.Lamps, set.panes ?? set.Panes]; });
    await both.settleImages(came);
    await both.on("walk after " + fetches, (own) => own.engine.walkable(30, 30));
    await both.done();
}
{
    // The page closes while the file is on its way; two maps with tilesets of their own; a drawing that fails as it comes
    const gone = await Both.start({ ready: false });
    await gone.done();
    await gone.arrive();
    const many = await Both.start({ ready: false, change: (scene) => { scene.maps[1].tilesetKey = "a b/é"; scene.maps[2].tilesetKey = ""; scene.maps[0].baseTileTextureUrl = "grass.png"; scene.maps[1].decorations[0].textureUrl = "lamp.png"; scene.characters[0].avatarUrl = "me.png"; delete scene.buildWallSets; } });
    await many.arrive();
    await many.arrive();
    await many.settleImages();
    trouble.draw = true;
    const failing = await Both.start({ ready: false }).catch(() => null);
    trouble.draw = false;
    const later = await Both.start({ ready: false });
    trouble.draw = true;
    await later.arrive();
    trouble.draw = false;
    await later.walk(3);
    await later.done();
    await many.done();
    check("starting is told", failing !== undefined);
}

// --- doors ---
const outside = scene().maps[0];
/** Walks onto one of those tiles from a free one beside it. */
async function through(both, doors, there) {
    const map = inner.getCurrentMap(both.js.state), Map = both.cs.engine.GetCurrentMap(), has = (x, y) => doors.some((door) => door.x === x && door.y === y);
    // Both are asked: whoever is asked first works out what blocks, and keeps it
    const free = (x, y) => both.cs.engine.IsWalkableTile(Map, x, y) & inner.isWalkableTile(both.js.state, map, x, y);
    for (const door of doors) for (const [key, dx, dy] of [["ArrowUp", 0, 1], ["s", 0, -1], ["d", -1, 0], ["ArrowLeft", 1, 0]]) {
        const from = [door.x + dx, door.y + dy];
        if (has(...from) || !free(...from) || !free(door.x + dx / 2, door.y + dy / 2)) continue;
        await both.on("beside a door", (own) => own.engine.put(...from));
        await both.walk(6);
        await both.key(key);
        for (let i = 0; i < 40 && !there(); i++) await both.step();
        await both.walk(3);
        await both.key(key, "keyup");
        if (there()) return;
    }
    // One that nobody walks up to in the scene: from the tile of the door beside it
    await both.on("on the other tile of the door", (own) => own.engine.put(doors[1].x + 0.25, doors[1].y));
    await both.key("ArrowLeft");
    for (let i = 0; i < 40 && !there(); i++) await both.step();
    await both.key("ArrowLeft", "keyup");
    await both.walk(3);
}
for (const [n, building] of outside.buildings.entries()) for (const refused of [false, true, "fails"]) {
    let told = 0;
    const both = await Both.start({ answer(name, args) {
        if (name !== "OnMapChanged" || args[0] !== building.interiorMapId) return undefined;
        told++;
        if (refused === "fails") throw new Error("the page broke");
        return refused ? false : undefined;
    } });
    await both.on("a zoom of one's own", (own) => own.engine.zoomTo(1.2));
    await through(both, inner.getBuildingEntrances(building), () => told > 0);
    check("one went to the door " + building.name, told > 0);
    if (!refused) {
        check("inside " + building.name, both.js.state.currentMapId === building.interiorMapId);
        await through(both, scene().maps.find((map) => map.id === building.interiorMapId).portals, () => both.js.state.currentMapId === "1");
        check("out of " + building.name, both.js.state.currentMapId === "1");
    } else check("still outside " + building.name, both.js.state.currentMapId === "1");
    await both.walk(12);
    await both.done();
}

// --- setMap ---
{
    let nested = null;
    const both = await Both.start({ answer(name, args, own) { nested?.(name, args, own); return undefined; } });
    for (const id of ["2", "2", "nowhere", "1", "6", "3", "7", "1"]) {
        await both.on("setMap " + id, (own) => own.engine.setMap(id));
        await both.key("w");
        await both.walk(8);
        await both.on("zoom", (own) => own.engine.zoomIn());
        await both.walk(4);
        await both.key("w", "keyup");
    }
    // Two at once: the second one is for nothing. And one put while on the way
    await both.on("twice", (own) => { own.engine.setMap("2"); own.engine.put(40, 40); return own.engine.setMap("3"); });
    await both.on("back", (own) => own.engine.setMap("1"));
    await both.on("walk then door", (own) => { own.engine.put(41, 40); own.engine.setMap("4"); own.engine.step("up"); });
    // The page asks for another map as it is told of one, closes, or fails at any call
    nested = (name, args, own) => { if (name === "OnMapChanged" && args[0] === "5") own.engine.setMap("6"); };
    await both.on("a map in a map", (own) => own.engine.setMap("5"));
    nested = (name) => { if (name !== "OnMapChanged") throw new Error(name + " broke"); };
    await both.on("a page that fails", (own) => own.engine.setMap("1"));
    await both.walk(3);
    nested = null;
    trouble.draw = true;
    await both.on("a drawing that fails", (own) => own.engine.setMap("2"));
    trouble.draw = false;
    await both.on("after it", (own) => own.engine.setMap("1"));
    nested = (name, args, own) => { if (name === "OnMapChanged") own.engine.dispose(); };
    await both.on("closed on the way", (own) => own.engine.setMap("3"));
    await both.done();
}
{
    // A map without a spawn, one without a size of tile, one smaller than the window
    const both = await Both.start({ change(scene) { delete scene.maps[1].spawnTile; delete scene.maps[1].portals; scene.maps[2].tileSize = 0; delete scene.maps[2].plots; scene.maps[3].portals.push({ x: 11, y: 13, targetMapId: "nowhere", targetX: 1, targetY: 1 }, { x: 11, y: 12, targetMapId: "6", targetX: 4.25, targetY: 9 }); } });
    for (const id of ["2", "3", "4"]) { await both.on("setMap " + id, (own) => own.engine.setMap(id)); await both.walk(3); }
    await both.key("w");
    for (let i = 0; i < 60 && both.js.state.currentMapId === "4"; i++) await both.step();
    check("a door goes where it says", both.js.state.currentMapId === "6");
    await both.key("w", "keyup");
    await both.done();
}

// --- somebody who starts inside, and goes out for the first time ---
for (const zoom of [null, 1.5]) {
    const both = await Both.start({ change: (scene) => { scene.startingMapId = "3"; scene.characters[0].mapId = "3"; scene.characters[0].x = 11.4; scene.characters[0].y = 12.5; } });
    if (zoom) await both.on("a zoom inside", (own) => own.engine.zoomTo(zoom));
    await both.walk(4);
    for (const id of ["1", "2", "1", "3"]) { await both.on("setMap " + id, (own) => { own.engine.setMap(id); return own.engine.targetZoom(); }); await both.walk(4); }
    await both.done();
}

// --- the cinema: the camera of whoever sits ---
{
    const both = await Both.start();
    const rows = [];
    cinema.openHall("6", { place() {}, sits: (row) => rows.push(row) });
    await both.on("the cinema", (own) => own.engine.setMap("6"));
    const seat = { map: "6", x: 8, y: 11.25, front: 12, behind: false }, Seat = Object.assign(new V.SeatPlace(), { Map: "6", X: 8, Y: 11.25, Front: 12, Behind: false });
    const me = both.js.state.localAppearance.userId;
    seats.seat(me, seat);
    V.Seats.Seat(me, Seat);
    await both.walk(20);
    check("the hall was told", rows.some((row) => row !== null));
    await both.on("one builds there", (own) => own.engine.setBuildMode(own.side === "js" ? { enabled: true, tool: "Pan" } : Object.assign(new V.BuildConfig(), { Enabled: true, Tool: "Pan" })));
    await both.walk(3);
    seats.seat(me, null);
    V.Seats.Seat(me, null);
    await both.on("no more", (own) => own.engine.setBuildMode(null));
    await both.walk(20);
    cinema.openHall(null, {});
    await both.done();
}

// --- the furniture that changes ---
{
    const both = await Both.start();
    const result = (own, said) => own.side === "js" ? said : said && Object.assign(new V.BuildResult(), { MapId: said.mapId, ...(said.removedObjectIds && { RemovedObjectIds: said.removedObjectIds }), ...(said.decorations && { Decorations: said.decorations }) });
    const furniture = (own) => own.scene.maps.map((map) => [map.id, (map.groundTiles ?? []).map((item) => item.id + item.x), (map.decorations ?? []).map((item) => item.id + item.x)]);
    const [first, second] = outside.decorations, new1 = { ...first, x: first.x + 1 }, rug = { ...second, id: "rug", zIndex: -10, x: 24, y: 24, blocksMovement: false }, block = { ...second, id: "block", definitionKey: "nothing", x: 27, y: 25, width: 1, height: 1, blocksMovement: true };
    const said = [{ mapId: "1", removedObjectIds: [], decorations: [] }, { mapId: "1", removedObjectIds: [first.id], decorations: [block] }, { mapId: null, removedObjectIds: ["none"], decorations: [new1, rug, rug] }, null, undefined, { mapId: "9" },
        { mapId: "2", removedObjectIds: [], decorations: [{ ...block, id: "b2", x: 4, y: 4 }] }, { removedObjectIds: ["block", "rug"], decorations: [] }];
    for (const [n, one] of said.entries()) {
        await both.on("result " + n, (own) => { own.engine.walkable(27, 25); own.engine.applyBuildResult(result(own, one && structuredClone(one))); return [furniture(own), own.engine.walkable(27, 25), own.engine.walkable(26.5, 25)]; });
        await both.key("d");
        await both.walk(9);
        await both.key("d", "keyup");
    }
    for (const id of [block.id, "other"]) {
        await both.on("one is moved", (own) => { const moving = { ...block }; own.engine.setBuildMode(own.side === "js" ? { enabled: true, tool: "Move", moving, definition: { key: "k" } } : Object.assign(new V.BuildConfig(), { Enabled: true, Tool: "Move", Moving: moving, Definition: { key: "k" } })); });
        await both.on("and put " + id, (own) => { own.engine.applyBuildResult(result(own, { mapId: "1", removedObjectIds: [], decorations: [{ ...block, id }] })); return furniture(own); });
    }
    await both.on("a map without furniture", (own) => { const map = own.scene.maps[3]; delete map.groundTiles; delete map.decorations; own.engine.applyBuildResult(result(own, { mapId: "4", removedObjectIds: [], decorations: [{ ...block, id: "b4" }] })); return furniture(own); });
    await both.on("the stroke goes back", (own) => own.engine.rollbackBuildPreview());
    await both.done();
}

// --- a whole map drawn aside ---
for (const ready of [false, true]) for (const layer of [true, false]) {
    const both = await Both.start({ ready, setup: (own) => { own.noLayer = !layer; } });
    await both.on("somebody is there", (own) => { own.engine.setPresences([{ userId: "@a", name: "A", x: 3, y: 3 }]); own.engine.setSelection(outside.buildings[0].id, null); });
    for (const [id, px] of [["1", 16], ["2", 4], ["nowhere", 8], ["7", 2.5]]) await both.on("drawWhole " + id, (own) => {
        const lines = [], gave = own.engine.drawWhole({ drawImage: (picture, ...at) => lines.push([picture.name, ...at]) }, id, px);
        return [gave, lines];
    });
    trouble.draw = true;
    await both.on("drawWhole that fails", (own) => own.engine.drawWhole({ drawImage() {} }, "2", 16));
    trouble.draw = false;
    await both.walk(4);
    await both.done();
}
done("engine, the maps");
