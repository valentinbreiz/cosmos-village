// Two engines side by side: engine/village.js, whose inner functions are not
// exported, as a copy with the same text and more exports, and the C# one,
// made without its constructor. Both on the real scene, each with a copy of
// its own, and both in the same state after set().
//
// What another agent writes is borrowed from the site for the C# side. What
// keeps pictures from one drawing to the next (the sky, the dance floor, the
// hall) is replaced for both by the same stand-in, which writes on the canvas
// what it was asked: here it matters that it is asked the same thing.
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";
import { SITE, borrow, manifest, pen, plain, port, scene, site, surface } from "../village.mjs";

const here = path.dirname(fileURLToPath(import.meta.url));
export const V = port();

// --- pictures off the page: what is on them is read once, line by line ---

/** The lines of a canvas, and one number of all of them: a ground is twenty thousand, and each drawing of it asks for them. */
class Lines extends Array {
    #a = 2166136261; #b = 5381;
    push(line) {
        for (let i = 0; i < line.length; i++) { const c = line.charCodeAt(i); this.#a = Math.imul(this.#a ^ c, 16777619); this.#b = (Math.imul(this.#b, 33) + c) | 0; }
        return super.push(line);
    }
    join() { return `${this.length} ${this.#a} ${this.#b}`; }
}
const create = globalThis.document.createElement;
globalThis.document.createElement = (tag) => { const made = create(tag); if (made.log) made.log.lines = new Lines(); return made; };

// --- the stand-ins, for both sides ---

/** Somebody, however their side writes it: a player of the engine has no id. */
const FIELDS = ["userId", "name", "avatarUrl", "accentColor", "tileX", "tileY", "renderX", "renderY", "facing", "buildingId", "startX", "startY", "targetX", "targetY", "progressMs", "stepMs", "moving"];
const who = (p) => p && FIELDS.map((k) => p[k] || p[k[0].toUpperCase() + k.slice(1)] || null);
const words = (v) => JSON.stringify(plain(v));
const picture = (s) => ["sx", "sy", "sw", "sh", "tilesWide", "tilesHigh"].map((k) => s[k] ?? s[k[0].toUpperCase() + k.slice(1)]).join();
/** The things and the animals that are laid among the rest: at the depths where it shows if the order differs. */
export const laid = { things: [], animals: [] };
export const standIns = {
    drawWet: (ctx, map, ...rest) => ctx.drawWet(map.id, ...rest),
    drawClubFloor: (ctx, map, ...rest) => ctx.drawClubFloor(map.id, ...rest),
    drawClubLights: (ctx, map, px, x, y, w, h, people, now) => ctx.drawClubLights(map.id, px, x, y, w, h, words(people.map(who)), now),
    drawHall: (ctx, map, px, x, y, w, h, people, now) => ctx.drawHall(map.id, px, x, y, w, h, words(people.map(who)), now),
    drawSky: (ctx, map, px, x, y, w, h, people, lamps, now) => ctx.drawSky(map.id, px, x, y, w, h, words(people.map(who)), lamps ? Object.keys(lamps).length : "none", now),
    drawMist: (ctx, map, ...rest) => ctx.drawMist(map.id, ...rest),
    drawMoonlight: (ctx, map, ...rest) => ctx.drawMoonlight(map.id, ...rest),
    drawRisen: (ctx) => ctx.drawRisen(),
    // Asked for the picture of a ghost and for what covers the foot of the window, as the real one does
    drawGhosts: (ctx, load, map, px, x, y, w, h, taken, now) => {
        const texture = load("ghost.png");
        ctx.drawGhosts(map.id, px, x, y, w, h, taken(), now, !!(texture?.loaded ?? texture?.Loaded), load("") ?? "none");
    },
    drawPanes: (ctx, windows, id, sprite, ...rest) => { if (windows) ctx.drawPanes(windows.length, String(id), picture(sprite), ...rest); },
    drawCurtain: (ctx, ...rest) => ctx.drawCurtain(...rest),
    drawCanopy: (ctx, ...rest) => ctx.drawCanopy(...rest),
    drawDoor: (ctx, building, frames, sprite, x, y, px, player, now) => ctx.drawDoor(building.id, frames ? Object.keys(frames).length : "none", picture(sprite), x, y, px, words(who(player)), now),
    sizeOf: (userId) => (/small/.test(userId) ? 0.55 : 1),
    drawWorn: (ctx, ...rest) => ctx.drawWorn(...rest),
    layThings: (drawables, ctx, map, px, x, y, w, h, player, outside = false) => {
        ctx.layThings(map, px, x, y, w, h, words(who(player)), outside);
        for (const sort of laid.things) drawables.push(drawables.made(sort, () => ctx.thing(sort)));
    },
    layAnimals: (drawables, ctx, map, px, x, y, w, h) => {
        ctx.layAnimals(map, px, x, y, w, h);
        for (const sort of laid.animals) drawables.push(drawables.made(sort, () => ctx.animal(sort)));
    },
};
const laying = (lay, made) => (drawables, ...rest) => { drawables.made = made; lay(drawables, ...rest); };
const forJs = { ...standIns, layThings: laying(standIns.layThings, (sort, draw) => ({ sort, draw })), layAnimals: laying(standIns.layAnimals, (sort, draw) => ({ sort, draw })) };
/** What a test puts in the place of a rule of the site for both sides: rules.pieceFits = () => null. */
export const rules = { pieceFits: null };
globalThis.villageStandIns = { ...forJs, pieceFits: (...all) => (rules.pieceFits ?? modules["bases.js"].pieceFits)(...all) };

// --- engine/village.js, with its inner functions ---

const FUNCTIONS = ["draw", "ensureStaticLayer", "textureForCompose", "resolveStaticSprite", "drawSpriteAtBase", "isVisible", "drawWorldSorted", "isDecorationVisible", "drawMapBase",
    "drawGroundTiles", "drawPlots", "drawBuildOverlay", "submitBuildSelection", "addBuildStrokeCell", "addBuildStrokeLine", "applyOptimisticTerrainStroke", "submitBuildStroke",
    "updateBuildHover", "isEditableBuildBounds", "rectanglesOverlap", "findBuildObjectAt", "drawWallFallback", "isStrokeBuildTool", "drawBuilding", "isBuildingVisible",
    "buildingContainsTile", "drawPortalHints", "drawDoorTile", "drawTouchStickGhost", "drawTouchStick", "drawBubbles", "resolveBubbleAnchor", "drawBubble", "wrapBubbleText",
    "drawCharacter", "drawCharacterName", "roundRect",
    // Of the other half, for the C# side to borrow
    "resolveSprite", "resolveDefinition", "getBottomHudInset", "getTouchStickAnchor", "getBuildingEntrance", "rectContains", "getCurrentMap", "tilePixelSize", "ensureLocalPlayerPosition", "ensureCanvasSize"];
const original = fs.readFileSync(path.join(SITE, "engine/village.js"), "utf8");
const inModule = /import \{([^}]*)\} from "(\.\.?\/[^"]+)";/g;
let copy = original.replace(inModule, (all, names, from) => {
    const url = pathToFileURL(path.resolve(SITE, "engine", from)).href;
    const theirs = [], ours = [];
    for (const name of names.split(",").map((n) => n.trim()).filter(Boolean)) (name in globalThis.villageStandIns ? ours : theirs).push(name);
    return (theirs.length ? `import { ${theirs.join(", ")} } from "${url}";` : "") + (ours.length ? `\nconst { ${ours.join(", ")} } = globalThis.villageStandIns;` : "");
}).replace(/from "\.\/VillageAtlasProtection\.js"/, `from "${pathToFileURL(path.join(SITE, "engine/VillageAtlasProtection.js")).href}"`);
// The state as init() writes it, word for word
const state = /const state = (\{\n[\s\S]*?\n    \});/.exec(copy)[1];
copy += `\nexport { ${FUNCTIONS.join(", ")} };\nexport const makeState = (canvas, ctx, dotNetRef, scene, localAppearance, isMobile) => (${state});\n`;
const file = path.join(here, "village.instrumented.mjs");
if (!fs.existsSync(file) || fs.readFileSync(file, "utf8") !== copy) fs.writeFileSync(file, copy);

const modules = {};
for (const name of ["bases.js", "paint.js", "houses.js", "parcels.js", "forest.js", "seats.js", "bubbles.js", "voices.js", "ghosts.js", "wind.js", "sky.js",
    "engine/VillageTileRendering.js", "engine/VillageWallRendering.js", "engine/VillageChatBubbles.js", "engine/VillageTilesetPacking.js"]) modules[name] = await site(name);
export const { "bases.js": bases, "paint.js": paint, "houses.js": houses, "parcels.js": parcels, "forest.js": forest, "seats.js": seats, "bubbles.js": bubbles, "voices.js": voices,
    "ghosts.js": ghosts, "wind.js": wind, "sky.js": sky, "engine/VillageTileRendering.js": tiles, "engine/VillageWallRendering.js": walls, "engine/VillageChatBubbles.js": chat } = modules;
export const S = await import(pathToFileURL(file).href);

// --- the tileset and the pictures, there or not yet ---

const given = manifest(), definitions = tiles.normalizeTileDefinitions(given.definitions);
const index = tiles.buildTerrainIndex(tiles.normalizeTerrainDefinitions(given.terrains), definitions), byKey = tiles.createDefinitionMap(definitions);
export const ATLAS = "atlas.png";
export const tileset = { definitions: byKey, terrainIndex: index, imageUrl: ATLAS, frames: given.frames, sway: given.sway, lamps: given.lamps, panes: given.panes, tileSize: given.tileSize };
const image = (name, width, height) => ({ name, width, height, naturalWidth: width, naturalHeight: height });
const images = { [ATLAS]: image("atlas", 2048, 4096), "face.png": image("face", 64, 48), "tall.png": image("tall", 30, 77), "tile.png": image("tile", 32, 32), "ghost.png": image("ghost", 40, 40) };
/** What the engine has fetched: `late` are asked for and not there yet, any other address fails. */
export const texture = (url, late) => ({ url, image: images[url] ?? image(url, 8, 8), loaded: url in images && !late.includes(url), failed: !(url in images), pending: [] });

// --- the C# engine, on what it borrows ---

const seen = new WeakMap();
/** A texture of the site as the C# reads one: the same one each time, there when the other is. */
export const textureOf = (js) => {
    if (!js) return null;
    if (!seen.has(js)) seen.set(js, Object.defineProperties(new V.Texture(), { Image: { get: () => js.image }, Loaded: { get: () => js.loaded }, Failed: { get: () => js.failed } }));
    return seen.get(js);
};
const spriteOf = (s) => s && new V.Sprite(s.image, s.sx, s.sy, s.sw, s.sh, s.tilesWide, s.tilesHigh);
const jsSprite = (s) => s && { image: s.Image, sx: s.Sx, sy: s.Sy, sw: s.Sw, sh: s.Sh, tilesWide: s.TilesWide, tilesHigh: s.TilesHigh };
const people = (list) => list.map((p) => ({ tileX: p.TileX, tileY: p.TileY }));
const toolOf = (b) => ({ tool: b.Tool, definition: b.Definition, movingObject: b.MovingObject });
const now = (value) => value ?? undefined;

/**
 * REAL=1, on a bundle where all the parts are together: the rules of the
 * others and the other half of the engine are then their own C#, and only
 * what keeps pictures, and what fetches them, is still borrowed.
 */
const REAL = !!process.env.REAL;
const lend = (type, functions) => { if (!REAL) borrow(type, functions); };
lend(V.Walls, {
    ParseKey: (value) => { const key = walls.parseWallDefinitionKey(value); return key && Object.assign(new V.WallKey(), { WallSetKey: key.wallSetKey, Frame: key.frame }); },
    MakeKey: walls.makeWallDefinitionKey, ResolveWallFrame: walls.resolveWallFrame, GetNeighborMask: walls.getWallNeighborMask, MaskForFrame: walls.wallMaskForFrame,
    BuildRectangleCells: walls.buildRectangleCells, RenderRoomWall: walls.renderRoomWall,
});
lend(V.Tiles, { GetBottomAnchoredSpriteBounds: tiles.getBottomAnchoredSpriteBounds, ResolveTerrainCell: tiles.resolveTerrainCell });
const fitsOf = V.Bases.PieceFits;
lend(V.Bases, {
    BasesAt: bases.basesAt, BasesOf: bases.basesOf, DepthOf: bases.depthOf, HoldersOf: bases.holdersOf,
    HeldAt: (build, strokes, x, y) => bases.heldAt(toolOf(build), strokes, x, y),
});
borrow(V.Bases, { PieceFits: (map, build, x, y, w, h, all, editable) => (REAL && !rules.pieceFits ? fitsOf(map, build, x, y, w, h, all, editable)
    : globalThis.villageStandIns.pieceFits(map, toolOf(build), x, y, w, h, people(all), editable)) });
lend(V.Paint, { PaintFits: paint.paintFits, PaintAreas: paint.paintAreas });
lend(V.Houses, { HousePlace: houses.housePlace, HouseFits: (map, definition, x, y, all) => houses.houseFits(map, definition, x, y, people(all)) });
lend(V.Parcels, { DrawParcels: parcels.drawParcels });
lend(V.Woods, { Standing: forest.standing, FloorSize: forest.floorSize, DrawFloor: (ctx, map, px, sprite) => forest.drawFloor(ctx, map, px, (key) => jsSprite(sprite(key))) });
lend(V.ChatBubbles, { Alpha: (age) => chat.getVillageBubbleAlpha(age) });
lend(V.Wind, { Blow: (at, x, y, sky) => wind.wind(at, x, y, now(sky)), DrawSwaying: (ctx, sprite, ...rest) => wind.drawSwaying(ctx, jsSprite(sprite), ...rest) });
borrow(V.Bubbles, { DrawPictured: bubbles.drawPictured });
borrow(V.Voices, { DrawSaid: voices.drawSaid, VoiceAt: voices.voiceAt });
borrow(V.Ghosts, { GhostAt: (id, map, at) => ghosts.ghostAt(id, map, now(at)), DrawGhosts: standIns.drawGhosts,
    DrawHaunted: (ctx, id, one, x, cx, cy, px, at) => ghosts.drawHaunted(ctx, id, one && { loaded: one.Loaded, image: one.Image }, x, cx, cy, px, now(at)) });
const drawable = (sort, draw) => new V.Drawable(sort, draw);
borrow(V.Items, { SizeOf: standIns.sizeOf, DrawWorn: standIns.drawWorn, DrawRisen: standIns.drawRisen, LayThings: laying(standIns.layThings, drawable) });
borrow(V.Animals, { LayAnimals: laying(standIns.layAnimals, drawable) });
borrow(V.Weather, { DrawWet: standIns.drawWet, DrawPanes: standIns.drawPanes, DrawSky: standIns.drawSky });
borrow(V.Castle, { DrawDoor: standIns.drawDoor, DrawMist: standIns.drawMist, DrawMoonlight: standIns.drawMoonlight });
borrow(V.Cinema, { DrawCurtain: standIns.drawCurtain, DrawHall: standIns.drawHall, DrawCanopy: standIns.drawCanopy });
borrow(V.Club, { DrawFloor: standIns.drawClubFloor, DrawLights: standIns.drawClubLights });

// The other half of the engine. `twin`: a state of the JavaScript that has this side's scene and pictures
lend(V.Engine, { GetBuildingEntrance: S.getBuildingEntrance, RectContains: S.rectContains });
borrow(V.Engine.prototype, { LoadTexture(url, then) { return textureOf(tiles.loadTexture(this.twin.textureCache, url, then ?? undefined)); } });
lend(V.Engine.prototype, {
    GetCurrentMap() { return this._scene.maps.find((map) => map.id === this._currentMapId) ?? null; },
    TilePixelSize() { const map = this.GetCurrentMap(); return (map?.tileSize > 0 ? map.tileSize : 32) * this._currentScale; },
    EnsureLocalPlayerPosition(mapId) {
        if (!this._localPlayerByMap.has(mapId)) {
            const made = S.ensureLocalPlayerPosition(this.twin, mapId);
            if (made) this._localPlayerByMap.set(mapId, personOf(made));
        }
        return this._localPlayerByMap.get(mapId) ?? null;
    },
    EnsureCanvasSize() {
        const { twin } = this, { width, height } = twin.canvas;
        twin.ctx = this._ctx;
        S.ensureCanvasSize(twin);
        if (twin.canvas.width === width && twin.canvas.height === height) return;
        [this._viewportWidth, this._viewportHeight, this._currentScale, this._renderCameraX, this._renderCameraY] = [twin.viewportWidth, twin.viewportHeight, twin.currentScale, twin.renderCameraX, twin.renderCameraY];
    },
    ResolveSprite(map, key) { return spriteOf(S.resolveSprite(this.twin, map, key)); },
    ResolveDefinition(map, key) { return S.resolveDefinition(this.twin, map, key); },
    GetBottomHudInset() { return S.getBottomHudInset(this.twin); },
    GetTouchStickAnchor() { return S.getTouchStickAnchor(this.twin); },
});
/** The terrains of the tileset as this side reads them. */
const terrains = REAL ? V.Tiles.BuildTerrainIndex(V.Tiles.NormalizeTerrainDefinitions(given.terrains), V.Tiles.NormalizeTileDefinitions(given.definitions)) : index;

// --- both, in the same state ---

export const clone = (v) => (v === undefined ? undefined : structuredClone(v));
/** What each side is told: [the name of the call, what it was given]. `answer`: what it waits for. */
function hosts() {
    const js = { calls: [], answer: () => undefined }, cs = { calls: [], answer: () => undefined };
    js.host = { invokeMethodAsync(name, ...args) { js.calls.push([name, clone(args)]); return js.answer(); } };
    cs.host = {};
    for (const name of ["OnBuildTileSelected", "OnBuildTerrainStrokeSelected", "OnBuildWallStrokeSelected"]) {
        cs.host["Village$IEngineHost$" + name] = (...args) => { cs.calls.push([name, clone(args)]); return cs.answer() ?? Promise.resolve(); };
    }
    return { js, cs };
}

const player = (p) => ({ tileX: 0, tileY: 0, startX: 0, startY: 0, targetX: 0, targetY: 0, moving: false, progressMs: 0, ...p, renderX: p.renderX ?? p.tileX, renderY: p.renderY ?? p.tileY });
/** Somebody of the JavaScript as the C# has them. What JavaScript leaves out stays as the class has it. */
const personOf = (p) => { const made = new V.Person(); for (const key in p) if (p[key] !== undefined) made[key[0].toUpperCase() + key.slice(1)] = p[key]; return made; };
const strokeOf = (s) => {
    if (!s) return null;
    const made = new V.Stroke();
    made.SelectionKey = s.selectionKey; made.Cells = new Map([...s.cells].map(([k, c]) => [k, { ...c }])); made.OptimisticToken = s.optimisticToken ?? null; made.Area = !!s.area; made.Origin = { ...s.origin };
    return made;
};

/**
 * A pair of engines. `maps(scene)` may change the scene of each side alike.
 * `late`: the pictures that are not there yet. `bare`: no tileset. `sheet`: its picture, or none.
 */
export function twins({ change = () => {}, late = [], bare = false, sheet = ATLAS } = {}) {
    const made = () => { const s = scene(); houses.makeHouses(s); change(s); return s; };
    const js = made(), cs = made();
    bases.knowBases(js.buildCatalog);
    if (REAL) V.Bases.Know(cs.buildCatalog);
    const told = hosts(), rect = { left: 12, top: 34, width: 1280, height: 800, bottom: 834 };
    const covers = { top: 760 };
    const canvas = Object.assign(surface(1280, 800), { rect, getBoundingClientRect: () => ({ ...rect }),
        parentElement: { querySelector: (what) => (/composer/.test(what) ? { isConnected: true, getBoundingClientRect: () => covers } : null) } });
    const stateOf = (from, host) => {
        const one = S.makeState(canvas, null, host, from, from.characters.find((c) => c.isLocalPlayer), false);
        for (const set of from.buildWallSets) one.wallSets.set(set.key, { ...set });
        if (!bare) one.tilesets.set("exterior-tileset-0", { ...tileset, imageUrl: sheet });
        for (const url of [ATLAS, "face.png", "tall.png", "tile.png", "ghost.png", ...from.buildWallSets.map((set) => set.imageUrl)]) {
            one.textureCache.set(url, Object.assign(texture(url, late), images[url] ? {} : { loaded: !late.includes("walls"), failed: false, image: image("walls", 512, 2100) }));
        }
        return one;
    };
    const one = stateOf(js, told.js.host), twin = stateOf(cs, null);
    const engine = Object.assign(Object.create(V.Engine.prototype), {
        $init: {}, twin, _canvas: canvas, _element: canvas, _ctx: null, _host: told.cs.host, _scene: cs, _localAppearance: twin.localAppearance, _currentMapId: cs.startingMapId,
        _transitioning: false, _destroyed: false, _selectedBuildingId: null, _selectedPlotId: null, _zoom: 0.65, _targetZoom: 0.65, _currentScale: 2, _renderCameraX: 0, _renderCameraY: 0,
        _viewportWidth: 1280, _viewportHeight: 800, _devicePixelRatio: 1, _localPlayerByMap: new Map(), _collisionByMap: new Map(), _remotes: new Map(), _bubbles: new Map(), _tilesets: new Map(),
        _wallSets: twin.wallSets, _wallFrames: new Map(), _textureCache: new Map(), _touch: new V.TouchState(), _pinch: new V.PinchState(), _build: new V.BuildState(), _showTouchControls: false, _staticLayer: null,
    });
    if (!bare) {
        engine._tilesets.set("exterior-tileset-0", Object.assign(new V.Tileset(), { Definitions: byKey, TerrainIndex: terrains, ImageUrl: sheet, Frames: given.frames, Sway: given.sway, Lamps: given.lamps, Panes: given.panes, TileSize: given.tileSize }));
    }
    // Every map was walked on: what blocks there is known, until its ground changes
    for (const map of js.maps) { one.collisionByMap.set(map.id, new Set()); engine._collisionByMap.set(map.id, new Set()); }
    one.viewportWidth = twin.viewportWidth = 1280;
    one.viewportHeight = twin.viewportHeight = 800;
    const both = {
        js: one, cs: engine, told, canvas, rect, covers,
        mapOf: (state, id) => state.maps.find((map) => map.id === id),
        /** Puts both in that state. What is not said stays as it was. */
        set(to) {
            if ("map" in to) { one.currentMapId = twin.currentMapId = engine._currentMapId = to.map; }
            if ("me" in to) {
                const at = player(to.me);
                one.localPlayerByMap.set(one.currentMapId, { ...at });
                twin.localPlayerByMap.set(one.currentMapId, { ...at });
                engine._localPlayerByMap.set(one.currentMapId, personOf(at));
            }
            if ("size" in to) {
                [rect.width, rect.height] = to.size; rect.bottom = rect.top + rect.height;
                [canvas.width, canvas.height] = to.size;
                one.viewportWidth = twin.viewportWidth = engine._viewportWidth = to.size[0];
                one.viewportHeight = twin.viewportHeight = engine._viewportHeight = to.size[1];
            }
            if ("scale" in to) one.currentScale = twin.currentScale = engine._currentScale = to.scale;
            if ("zoom" in to) { [one.zoom, one.targetZoom] = [twin.zoom, twin.targetZoom] = to.zoom; [engine._zoom, engine._targetZoom] = to.zoom; }
            if ("camera" in to) { [one.renderCameraX, one.renderCameraY] = to.camera; [engine._renderCameraX, engine._renderCameraY] = to.camera; }
            if ("remotes" in to) {
                one.remotes = new Map(to.remotes.map((p) => [p.userId, { buildingId: null, facing: 0, ...player(p), startX: undefined, startY: undefined, targetX: undefined, targetY: undefined, moving: undefined, progressMs: undefined }]));
                engine._remotes = new Map(to.remotes.map((p) => [p.userId, personOf({ facing: 0, ...player(p) })]));
                for (const [id, p] of one.remotes) for (const key in p) if (p[key] === undefined) delete p[key];
            }
            if ("bubbles" in to) {
                one.bubbles = new Map(to.bubbles.map(([id, list]) => [id, list.map((b) => ({ ...b }))]));
                engine._bubbles = new Map(to.bubbles.map(([id, list]) => [id, list.map((b) => Object.assign(new V.ChatBubble(), { Text: b.text, BornAt: b.bornAt, MessageId: b.messageId ?? null }))]));
            }
            if ("building" in to) one.selectedBuildingId = engine._selectedBuildingId = to.building;
            if ("plot" in to) one.selectedPlotId = engine._selectedPlotId = to.plot;
            if ("touch" in to) { Object.assign(one.touch, to.touch); for (const key in to.touch) engine._touch[key[0].toUpperCase() + key.slice(1)] = to.touch[key]; }
            if ("pinch" in to) one.pinch.active = engine._pinch.Active = to.pinch;
            if ("showTouch" in to) one.showTouchControls = engine._showTouchControls = to.showTouch;
            if ("layer" in to) one.staticLayer = engine._staticLayer = null;
            if ("build" in to) both.build(to.build);
            return both;
        },
        /** The building tools: `moving` is the id of a piece of the map, the rest as state.build has it. */
        build(to) {
            const a = one.build, b = engine._build;
            for (const [key, name] of Object.entries({ enabled: "Enabled", tool: "Tool", selectionKey: "SelectionKey", submitting: "Submitting", hoverX: "HoverX", hoverY: "HoverY", lastSubmitKey: "LastSubmitKey", lastSubmitAt: "LastSubmitAt" })) {
                if (key in to) a[key] = b[name] = to[key];
            }
            if ("definition" in to) { a.definition = clone(to.definition); b.Definition = clone(to.definition); }
            if ("wallSet" in to) { a.wallSet = js.buildWallSets.find((set) => set.key === to.wallSet) ?? null; b.WallSet = cs.buildWallSets.find((set) => set.key === to.wallSet) ?? null; }
            if ("moving" in to) {
                const find = (from) => { const map = both.mapOf(from, one.currentMapId); return [...(map.decorations ?? []), ...(map.groundTiles ?? [])].find((item) => item.id === to.moving) ?? null; };
                a.movingObject = find(js); b.MovingObject = find(cs);
            }
            if ("stroke" in to) { a.stroke = to.stroke && { optimisticToken: null, area: false, origin: { x: 0, y: 0 }, ...to.stroke, cells: new Map(to.stroke.cells ?? []) }; b.Stroke = strokeOf(a.stroke); }
            if ("pan" in to) { a.pan = to.pan; b.Pan = to.pan ? Object.assign(new V.Pan(), { X: to.pan.x }) : null; }
        },
        /** Runs the same on both, each on a new pen: gives what was drawn on the two. */
        run(theirs, ours) {
            const a = pen(canvas, 1), b = pen(Object.assign(surface(canvas.width, canvas.height)), 1);
            a.log.lines = []; b.log.lines = [];
            one.ctx = a; twin.ctx = engine._ctx = b;
            const x = theirs(a, one), lines = a.log.lines, y = ours(b, engine);
            return { js: x, cs: y, a: lines, b: b.log.lines };
        },
        /** All that the building tools may have changed, of each side. */
        after() {
            // All of the ground of the map one is on, in few words: there are a thousand tiles
            const tile = (g) => `${g.id} ${g.kind} ${g.definitionKey} ${g.x},${g.y} ${g.width}x${g.height} ${g.zIndex} ${g.blocksMovement} ${g.rotation} ${g.ownerMemberId ?? null} ${g.isOwnedByLocalMember} ${g.color ?? null}`;
            const ground = (list) => list && [list.length, list.map(tile).join("\n")];
            const mapsOf = (s) => s.maps.map((m) => (m.id === one.currentMapId ? [m.id, ground(m.groundTiles)] : m.groundTiles?.length));
            const rollbackOf = (r) => r && [r.token ?? r.Token, r.mapId ?? r.MapId, ground(r.groundTiles ?? r.GroundTiles), (r.terrainGrid ?? r.TerrainGrid).join("|"), [...(r.paintedCells ?? r.PaintedCells)]];
            const a = one.build, b = engine._build;
            return [
                [mapsOf(js), rollbackOf(a.optimisticRollback), a.nextOptimisticId, a.submitting, a.lastSubmitKey, a.lastSubmitAt, a.hoverX, a.hoverY, a.definition?.key, a.movingObject, a.stroke && [...a.stroke.cells], a.stroke?.optimisticToken,
                    one.staticLayer && [one.staticLayer.mapId, one.staticLayer.px], [...one.collisionByMap.keys()], told.js.calls],
                [mapsOf(cs), rollbackOf(b.OptimisticRollback), b.NextOptimisticId, b.Submitting, b.LastSubmitKey, b.LastSubmitAt, b.HoverX, b.HoverY, b.Definition?.key, b.MovingObject, b.Stroke && [...b.Stroke.Cells], b.Stroke?.OptimisticToken,
                    engine._staticLayer && [engine._staticLayer.MapId, engine._staticLayer.Px], [...engine._collisionByMap.keys()], told.cs.calls],
            ];
        },
    };
    return both;
}
