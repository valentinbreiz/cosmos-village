// The engine of the site and the one in C#, side by side: the same scene, the
// same clock, and for each a page of its own (canvas, listeners, frames,
// images, fetch) that writes down whatever is asked of it. What belongs to the
// other half of the port (the drawing, the building tools) is the same
// stand-in on both sides, which writes down who called it and with what.
import { registerHooks } from "node:module";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";
import { SITE, borrow, check, clock, dice, manifest, pass, pen, port, scene, site, surface } from "../village.mjs";

/** The whole port, of all its parts: nothing is borrowed, nothing stands in, all that is drawn is compared (engine-whole.test.mjs). */
export const WHOLE = !!process.env.WHOLE;

// --- the functions engine/village.js keeps to itself ---

const REPLACED = ["draw", "loadTexture", "resolveSprite", "ensureStaticLayer", "drawMapBase", "drawInteriorBoundaryMask", "drawWorldSorted", "submitBuildSelection", "addBuildStrokeCell",
    "replaceBuildStrokeArea", "addBuildStrokeLine", "applyOptimisticTerrainStroke", "restoreOptimisticTerrain", "submitBuildStroke", "updateBuildHover"];
const INNER = [...REPLACED, "setTargetZoom", "updateZoom", "createPlayerState", "loadTilesetsForScene", "resolveDefinition", "tilePixelSize", "getCurrentMap", "ensureCanvasSize", "resizeCanvas",
    "updatePlayer", "queueMovement", "ensureLocalPlayerPosition", "updateCamera", "primeMapTextures", "pointerTile", "updateRemotes", "reportLocalPosition", "facingFromDirection", "getTouchStickAnchor",
    "getBottomHudInset", "isWalkableTile", "getCollisionSet", "tileKey", "checkPortalTransition", "transitionToMap", "getBuildingEntrance", "getBuildingEntrances", "rectContains", "teleportPlayer",
    "notifySelection", "acceptsInput", "directionToVector", "getActiveDirectionKey", "easeInOutQuad", "lerp", "isHandledPointerClick", "buildingContainsTile", "findBuildObjectAt", "isStrokeBuildTool"];
registerHooks({
    load(url, context, next) {
        const loaded = next(url, context);
        if (!url.endsWith("/engine/village.js")) return loaded;
        let text = Buffer.from(loaded.source).toString("utf8");
        const start = "const state = {\n        canvas,";
        if (text.split(start).length !== 2) throw new Error("engine/village.js is not the one this test knows");
        text = text.replace(start, "const state = globalThis.villageState = {\n        canvas,");
        text += `\nexport const inner = { ${INNER.join(", ")} };\nexport function replace(name, by) { switch (name) { ${REPLACED.map((name) => `case "${name}": ${name} = by; break;`).join(" ")} default: throw new Error(name); } }\n`;
        return { ...loaded, source: text };
    },
});

// --- a page for each side ---

let page = null;    // the one of the side that runs now
class HTMLElement { constructor(tagName, more = {}) { this.tagName = tagName; this.isContentEditable = false; Object.assign(this, more); } }
globalThis.HTMLElement = HTMLElement;
export const element = (tag, more) => new HTMLElement(tag, more);

export class Page {
    constructor(side) {
        Object.assign(this, { side, log: [], tick: 0, listeners: [], frames: new Map(), frame: 0, images: [], watchers: [], waiting: [], hidden: false, ratio: 1, box: { left: 12, top: 34, width: 1000, height: 640 }, hud: {}, fetches: "good" });
        const own = this, surface = { width: 300, height: 150 };
        this.pen = pen(surface);
        this.canvas = Object.assign(new HTMLElement("CANVAS"), {
            isConnected: true, offsetParent: {},
            getContext: (kind) => (kind === "2d" ? this.pen : null),
            getBoundingClientRect: () => ({ ...this.box, bottom: this.box.top + this.box.height, right: this.box.left + this.box.width }),
            classList: { toggle: (name, on) => this.say("toggle", name, on), add: (name) => this.say("add", name), remove: (name) => { if (!name.startsWith("admin-")) this.say("remove", name); } },
            addEventListener: (type, then, options) => this.listen("canvas", type, then, options),
            removeEventListener: (type, then) => this.unlisten("canvas", type, then),
            setPointerCapture: (id) => { this.say("capture", id); if (id >= 900) throw new Error("NotFoundError"); },
            releasePointerCapture: (id) => { this.say("release", id); if (id >= 900) throw new Error("NotFoundError"); },
            focus: (options) => this.say("focus", options),
        });
        for (const side of ["width", "height"]) Object.defineProperty(this.canvas, side, { get: () => surface[side], set(value) { own.say("canvas " + side, value); surface[side] = value; } });
        this.canvas.parentElement = {
            querySelector: (selector) => {
                this.say("query", selector);
                const top = this.hud[selector.split(".village-")[1]];
                return top === undefined ? null : { isConnected: true, getBoundingClientRect: () => ({ top }) };
            },
        };
    }
    say(...words) { this.log.push([this.tick, ...words]); }
    listen(on, type, then, options) { this.say("listen", on, type, options ?? null); this.listeners.push({ on, type, then }); }
    unlisten(on, type, then) {
        const at = this.listeners.findIndex((one) => one.on === on && one.type === type && one.then === then);
        this.say("unlisten", on, type, at >= 0);
        if (at >= 0) this.listeners.splice(at, 1);
    }
    fire(on, type, event) { for (const one of this.listeners.filter((one) => one.on === on && one.type === type)) one.then(event); }
}

Object.assign(globalThis, {
    addEventListener: (type, then, options) => page?.listen("window", type, then, options),
    removeEventListener: (type, then) => page?.unlisten("window", type, then),
    requestAnimationFrame: (then) => { page.frames.set(++page.frame, then); return page.frame; },
    cancelAnimationFrame: (id) => { page.say("cancel frame", page.frames.delete(id)); },
    ResizeObserver: class { constructor(then) { this.then = then; this.kind = "size"; } observe(what) { page.say("observe size", what === page.canvas); page.watchers.push(this); } disconnect() { page.say("forget size"); this.gone = true; } },
    IntersectionObserver: class { constructor(then) { this.then = then; this.kind = "sight"; } observe(what) { page.say("observe sight", what === page.canvas); page.watchers.push(this); } disconnect() { page.say("forget sight"); this.gone = true; } },
    Image: class { width = 1536; height = 1600; constructor() { page.images.push(this); } set src(address) { this.address = address; } get src() { return this.address; } },
    document: {
        baseURI: pathToFileURL(SITE + "/").href, get hidden() { return page.hidden; },
        getElementById: (id) => { page.say("element", id); return id === "village-canvas" ? page.canvas : null; },
        createElement: (tag) => (WHOLE && tag === "canvas" ? surface() : { getContext: () => pen(), style: {}, dataset: {}, append() {}, setAttribute() {}, addEventListener() {} }),
        querySelector: () => null, querySelectorAll: () => [], addEventListener() {}, documentElement: { dataset: {} }, readyState: "loading",
    },
});
Object.defineProperty(globalThis, "devicePixelRatio", { get: () => page?.ratio ?? 1, configurable: true });
const answers = {
    good: (said) => ({ ok: true, json: async () => said }), missing: () => ({ ok: false, json: async () => { throw new Error("read all the same"); } }),
    foreign: (said) => ({ ok: true, json: async () => ({ ...said, format: "something else" }) }), empty: () => ({ ok: true, json: async () => null }),
    broken: () => ({ ok: true, json: async () => { throw new SyntaxError("no JSON"); } }), bare: (said) => ({ ok: true, json: async () => ({ format: said.format, version: said.version, definitions: said.definitions, tileSize: 0 }) }),
};
if (WHOLE) globalThis.OffscreenCanvas = function (width, height) { return surface(width, height); };
URL.createObjectURL = (blob) => "blob:" + blob.size;
globalThis.fetch = async (address, options) => {
    if (!String(address).includes("/tilesets/")) {
        const file = path.join(SITE, "media", path.basename(String(address).split("?")[0]));
        return { ok: true, arrayBuffer: async () => { const read = fs.readFileSync(file); return read.buffer.slice(read.byteOffset, read.byteOffset + read.length); } };
    }
    page.say("fetch", String(address), options);
    // It comes when the test says so (arrive): never in the turn it was asked in, as from a network
    const { fetches, waiting } = page;
    return new Promise((resolve, reject) => { waiting.push(() => (fetches === "offline" ? reject(new TypeError("Failed to fetch")) : resolve(answers[fetches](manifest())))); });
};
console.warn = (...words) => (page ? page.say("warn", words[0], String(words[1]?.message ?? words[1])) : console.log(...words));
// A failure nobody waits for: the browser writes it on the console for a promise of JavaScript, Transpose for one of C#
const LOOSE = "Unhandled exception in an async void method: ";
const loose = { js: [], cs: [] };
process.on("unhandledRejection", (error) => loose.js.push(String(error?.message ?? error)));
console.error = (...words) => {
    const said = String(words[0]);
    if (said.startsWith(LOOSE)) loose.cs.push(said.slice(LOOSE.length).split("\n")[0].replace(/^[\w.]+: /, ""));
    else if (words[0] instanceof Error || words[0]?.$tpsException || words[0]?.errorStack) return; // the same one once more, whole
    else if (page) page.say("error", said);
    else console.log(...words);
};

// --- both sides ---

export const V = port();
const js = await site("engine/village.js");
export const tiles = await site("engine/VillageTileRendering.js");
const walls = await site("engine/VillageWallRendering.js"), packing = await site("engine/VillageTilesetPacking.js");
const atlas = await site("engine/VillageAtlasProtection.js"), bases = await site("bases.js"), chat = await site("engine/VillageChatBubbles.js");
export const cinema = await site("cinema.js"), items = await site("items.js"), stride = await site("stride.js"), seats = await site("seats.js");
export const { inner } = js;
bases.knowBases(scene().buildCatalog);
// The atlas is decoded once for the page, whoever asks first: before either does
export const IMAGE = new URL(manifest().image, document.baseURI).href;
for (const address of new Set([IMAGE, ...scene().buildWallSets.map((set) => set.imageUrl)])) await atlas.resolveVillageImageUrl(address);

const small = (sprite) => sprite && { image: sprite.Image, sx: sprite.Sx, sy: sprite.Sy, sw: sprite.Sw, sh: sprite.Sh, tilesWide: sprite.TilesWide, tilesHigh: sprite.TilesHigh };
const real = { ...inner };
if (!WHOLE) js.replace("resolveSprite", (state, map, key) => (state.cs ? small(state.cs.ResolveSprite(map, key)) : real.resolveSprite(state, map, key)));
if (!WHOLE) js.replace("loadTexture", (state, url, then) => { page.say("load", url, !!then); return real.loadTexture(state, url, then); });

if (!WHOLE) borrow(V.Tiles, {
    IsTextInput: tiles.isTextInput, NormalizeTileDefinitions: tiles.normalizeTileDefinitions, NormalizeTerrainDefinitions: tiles.normalizeTerrainDefinitions, CreateDefinitionMap: tiles.createDefinitionMap,
    BuildTerrainIndex: tiles.buildTerrainIndex, GetVillageRenderScale: tiles.getVillageRenderScale, AdjustVillageZoom: tiles.adjustVillageZoom, GetPlayerCenteredCamera: tiles.getPlayerCenteredCamera,
    GetBottomAnchoredCollisionCells: tiles.getBottomAnchoredCollisionCells, IsCanonicalManifest: packing.isCanonicalTilesetManifest,
    // The JavaScript's own cache, whose records are seen under the names C# has for them
    LoadTexture(cache, url, then) {
        page.say("load", url, !!then);
        const under = shadows.get(cache) ?? shadows.set(cache, new Map()).get(cache), texture = tiles.loadTexture(under, url, then ?? undefined);
        if (texture && !cache.has(url)) cache.set(url, { get Loaded() { return texture.loaded; }, get Failed() { return texture.failed; }, get Image() { return texture.image; } });
        return texture && cache.get(url);
    },
});
const shadows = new WeakMap();
if (!WHOLE) borrow(V.Walls, { ParseKey(key) { const wall = walls.parseWallDefinitionKey(key); return wall && Object.assign(new V.WallKey(), { WallSetKey: wall.wallSetKey, Frame: wall.frame }); } });
if (!WHOLE) borrow(V.Bases, { FeetAt: bases.feetAt, TileAt: bases.tileAt, BlockedBy: bases.blockedBy });
if (!WHOLE) borrow(V.Items, { LeastZoom: items.leastZoom });
if (!WHOLE) borrow(V.Cinema, { FrameHall: (on, px, camera, width, height, at, player) => cinema.frameHall(on, px, camera, width, height, at, { renderX: player.RenderX, renderY: player.RenderY }) });
if (!WHOLE) borrow(V.ChatBubbles, { Enqueue: chat.enqueueVillageBubble });

// The other half of the engine. `of`: what a stand-in reads of either side
const jsOf = (state) => ({ state, build: state.build, px: () => inner.tilePixelSize(state), map: () => inner.getCurrentMap(state), size: () => inner.ensureCanvasSize(state), camera: [state.renderCameraX, state.renderCameraY],
    seen: [state.currentMapId, state.renderCameraX, state.renderCameraY, state.zoom, state.viewportWidth, state.selectedBuildingId, state.selectedPlotId, state.localPlayerByMap.size, state.remotes.size, !!state.staticLayer], draw: () => drawn(jsOf(state)),
    hover(x, y) { state.build.hoverX = x; state.build.hoverY = y; }, layer: (layer) => (state.staticLayer = layer), makeLayer: (mapId, px, canvas) => ({ mapId, px, canvas }) });
const csOf = (engine) => ({ state: engine, build: engine._build, px: () => engine.TilePixelSize(), map: () => engine.GetCurrentMap(), size: () => engine.EnsureCanvasSize(), camera: [engine._renderCameraX, engine._renderCameraY],
    seen: [engine._currentMapId, engine._renderCameraX, engine._renderCameraY, engine._zoom, engine._viewportWidth, engine._selectedBuildingId, engine._selectedPlotId, engine._localPlayerByMap.size, engine._remotes.size, !!engine._staticLayer], draw: () => engine.Draw(),
    hover(x, y) { engine._build.HoverX = x; engine._build.HoverY = y; }, layer: (layer) => (engine._staticLayer = layer), makeLayer: (mapId, px, canvas) => new V.StaticLayer(mapId, px, canvas) });
const strokes = (tool) => tool === "Paint" || tool === "Walls";
const cellsOf = (stroke) => [...(stroke?.cells ?? stroke?.Cells ?? new Map()).values()].map(({ x, y }) => [x, y]);
let token = 0;
/** What a test may make fail: the drawing, the tools. */
export const trouble = { draw: false, submit: false };
const drawn = (of) => { page.say("draw", ...of.seen); if (trouble.draw) throw new Error("the drawing failed"); if (of.map()) of.size(); };
const stand = {
    draw: drawn,
    ensureStaticLayer(of, map, px) { page.say("layer", map.id, px, ...of.seen); return page.noLayer ? null : of.layer(of.makeLayer(map.id, px, { name: "ground of " + map.id })); },
    drawMapBase: (of, ctx, map, px) => { page.say("base", map.id, px, ...of.seen); },
    drawInteriorBoundaryMask: (of, ctx, map, px) => { page.say("mask", map.id, px, ...of.seen); },
    drawWorldSorted: (of, ctx, map, px) => { page.say("world", map.id, px, ...of.seen); if (trouble.draw) throw new Error("the drawing failed"); },
    submitBuildSelection: (of, map, x, y) => { page.say("choose", map.id, x, y); return trouble.submit ? Promise.reject(new Error("no")) : Promise.resolve(); },
    addBuildStrokeCell(of, map, x, y) { page.say("cell", map.id, x, y); (of.build.stroke ?? of.build.Stroke)[of.build.stroke ? "cells" : "Cells"].set(x + "," + y, { x, y }); },
    replaceBuildStrokeArea(of, map, start, end) { const cells = (of.build.stroke ?? of.build.Stroke)[of.build.stroke ? "cells" : "Cells"]; page.say("area", map.id, start, end); cells.clear(); cells.set("a", { ...start }); cells.set("b", { ...end }); },
    addBuildStrokeLine(of, map, start, end) { page.say("line", map.id, start ?? null, end); (of.build.stroke ?? of.build.Stroke)[of.build.stroke ? "cells" : "Cells"].set(end.x + "," + end.y, { ...end }); },
    applyOptimisticTerrainStroke(of, stroke) { page.say("show", cellsOf(stroke), stroke.area ?? stroke.Area, stroke.selectionKey ?? stroke.SelectionKey); return cellsOf(stroke).length % 3 ? 100 + cellsOf(stroke).length : null; },
    restoreOptimisticTerrain: () => { page.say("restore"); },
    submitBuildStroke: (of, stroke) => { page.say("paint", cellsOf(stroke), stroke.optimisticToken ?? stroke.OptimisticToken ?? null); return trouble.submit ? Promise.reject(new Error("no")) : Promise.resolve(); },
    updateBuildHover(of, event) {
        const px = of.px(), x = Math.floor((event.clientX - page.box.left + of.camera[0]) / px), y = Math.floor((event.clientY - page.box.top + of.camera[1]) / px);
        page.say("hover", x, y);
        if (page.noHover) of.hover(null, null);
        else of.hover(x, y);
        of.draw();
    },
};
if (!WHOLE) for (const [name, then] of Object.entries(stand)) {
    const inJs = ["drawMapBase", "drawInteriorBoundaryMask", "drawWorldSorted"].includes(name)
        ? (ctx, map, state, px) => then(jsOf(state), ctx, map, px) : (state, ...more) => then(jsOf(state), ...more);
    js.replace(name, inJs);
    const cs = name[0].toUpperCase() + name.slice(1);
    if (typeof V.Engine.prototype[cs] !== "function") throw new Error("no " + cs);
    V.Engine.prototype[cs] = function (...more) { return then(csOf(this), ...more); };
}
if (!WHOLE) V.Engine.IsStrokeBuildTool = strokes;
// Their own JavaScript, on the sprites the C# finds
const seenBy = (engine) => ({ cs: engine });
if (!WHOLE) V.Engine.prototype.BuildingContainsTile = function (map, building, x, y) { return inner.buildingContainsTile(seenBy(this), map, building, x, y); };
if (!WHOLE) V.Engine.prototype.FindBuildObjectAt = function (map, x, y) { return inner.findBuildObjectAt(seenBy(this), map, x, y); };

const CALLS = ["OnZoomChanged", "OnMapChanged", "OnLocalMoved", "OnObjectSelected", "OnBuildingSelected", "OnPlotSelected", "OnBuildTileSelected", "OnBuildTerrainStrokeSelected", "OnBuildWallStrokeSelected"];

// --- what each side is, now ---

const spot = (at) => at && { x: at.x, y: at.y };
const player = (p) => p && { tileX: p.tileX, tileY: p.tileY, renderX: p.renderX, renderY: p.renderY, startX: p.startX, startY: p.startY, targetX: p.targetX, targetY: p.targetY, moving: p.moving, progressMs: p.progressMs, stepMs: p.stepMs ?? 0 };
const Player = (p) => p && { tileX: p.TileX, tileY: p.TileY, renderX: p.RenderX, renderY: p.RenderY, startX: p.StartX, startY: p.StartY, targetX: p.TargetX, targetY: p.TargetY, moving: p.Moving, progressMs: p.ProgressMs, stepMs: p.StepMs };
// Person has no null name nor picture: what the JavaScript keeps as undefined is ""
const remote = (p) => ({ userId: p.userId, name: p.name ?? "", avatarUrl: p.avatarUrl ?? "", buildingId: p.buildingId, tileX: p.tileX, tileY: p.tileY, renderX: p.renderX, renderY: p.renderY, facing: p.facing });
const Remote = (p) => ({ userId: p.UserId, name: p.Name, avatarUrl: p.AvatarUrl, buildingId: p.BuildingId ?? null, tileX: p.TileX, tileY: p.TileY, renderX: p.RenderX, renderY: p.RenderY, facing: p.Facing });
const stroke = (s) => s && { selectionKey: s.selectionKey, cells: cellsOf(s), optimisticToken: s.optimisticToken, area: s.area, origin: spot(s.origin) };
const Stroke = (s) => s && { selectionKey: s.SelectionKey, cells: cellsOf(s), optimisticToken: s.OptimisticToken, area: s.Area, origin: spot(s.Origin) };
const words = (queue) => queue.map((one) => [one.text ?? one.Text, one.bornAt ?? one.BornAt, one.messageId ?? one.MessageId ?? null]);
const each = (map, make) => [...map].map(([key, value]) => [key, make(value)]);
export function stateOf(state) {
    const t = state.touch, b = state.build;
    return {
        map: state.currentMapId, transitioning: state.transitioning, building: state.selectedBuildingId, plot: state.selectedPlotId, keys: [...state.keys], last: state.lastDirectionKey ?? null, visible: state.canvasVisible,
        destroyed: state.destroyed, stamp: state.lastTimestamp, zoom: state.zoom, zooms: [...state.zoomByMap], target: state.targetZoom, reported: state.lastReportedZoomPercent, reportedAt: state.lastZoomReportAt, scale: state.currentScale,
        camera: [state.cameraX, state.cameraY, state.renderCameraX, state.renderCameraY], view: [state.viewportWidth, state.viewportHeight, state.devicePixelRatio], players: each(state.localPlayerByMap, player), remotes: each(state.remotes, remote),
        touch: { active: t.active, pointerId: t.pointerId, originX: t.originX, originY: t.originY, dx: t.dx, dy: t.dy, moved: t.moved, direction: t.direction, far: !!t.far }, pointers: each(state.pointers, spot),
        pinch: { active: state.pinch.active, distance: state.pinch.startDistance, zoom: state.pinch.startZoom }, show: state.showTouchControls, sprints: !!state.sprints, bubbles: each(state.bubbles, words), known: [...state.collisionByMap.keys()],
        textures: [...state.textureCache.keys()], tilesets: each(state.tilesets, (set) => [set.definitions.size, set.terrainIndex.size, set.imageUrl, set.tileSize]), layer: !!state.staticLayer, frame: state.animationFrame,
        build: { enabled: b.enabled, tool: b.tool, definition: b.definition?.key ?? null, wallSet: b.wallSet?.key ?? null, selectionKey: b.selectionKey, moving: b.movingObject?.id ?? null, hoverX: b.hoverX, hoverY: b.hoverY, pointerId: b.pointerId,
            last: spot(b.lastDragTile), stroke: stroke(b.stroke), submitting: b.submitting, offset: spot(b.cameraOffset) ?? null, pan: b.pan ? [b.pan.pointerId, b.pan.x, b.pan.y] : null, panKey: !!b.panKey,
            handled: b.handledPointerUp ? [b.handledPointerUp.x, b.handledPointerUp.y, b.handledPointerUp.at] : null },
    };
}
export function StateOf(engine) {
    const t = engine._touch, b = engine._build;
    return {
        map: engine._currentMapId, transitioning: engine._transitioning, building: engine._selectedBuildingId ?? null, plot: engine._selectedPlotId ?? null, keys: [...engine._keys], last: engine._lastDirectionKey ?? null, visible: engine._canvasVisible,
        destroyed: engine._destroyed, stamp: engine._lastTimestamp, zoom: engine._zoom, zooms: [...engine._zoomByMap], target: engine._targetZoom, reported: engine._lastReportedZoomPercent, reportedAt: engine._lastZoomReportAt, scale: engine._currentScale,
        camera: [engine._cameraX, engine._cameraY, engine._renderCameraX, engine._renderCameraY], view: [engine._viewportWidth, engine._viewportHeight, engine._devicePixelRatio], players: each(engine._localPlayerByMap, Player), remotes: each(engine._remotes, Remote),
        touch: { active: t.Active, pointerId: t.PointerId, originX: t.OriginX, originY: t.OriginY, dx: t.Dx, dy: t.Dy, moved: t.Moved, direction: t.Direction, far: t.Far }, pointers: each(engine._pointers, spot),
        pinch: { active: engine._pinch.Active, distance: engine._pinch.StartDistance, zoom: engine._pinch.StartZoom }, show: engine._showTouchControls, sprints: engine._sprints, bubbles: each(engine._bubbles, words), known: [...engine._collisionByMap.keys()],
        textures: [...engine._textureCache.keys()], tilesets: each(engine._tilesets, (set) => [set.Definitions.size, set.TerrainIndex.size, set.ImageUrl, set.TileSize]), layer: !!engine._staticLayer, frame: engine._animationFrame,
        build: { enabled: b.Enabled, tool: b.Tool, definition: b.Definition?.key ?? null, wallSet: b.WallSet?.key ?? null, selectionKey: b.SelectionKey, moving: b.MovingObject?.id ?? null, hoverX: b.HoverX, hoverY: b.HoverY, pointerId: b.PointerId,
            last: spot(b.LastDragTile), stroke: Stroke(b.Stroke), submitting: b.Submitting, offset: spot(b.CameraOffset) ?? null, pan: b.Pan ? [b.Pan.PointerId, b.Pan.X, b.Pan.Y] : null, panKey: b.PanKey,
            handled: b.HandledPointerUp ? [b.HandledPointerUp.X, b.HandledPointerUp.Y, b.HandledPointerUp.At] : null },
    };
}

/** To the last bit: a number is the same number, not one near it. undefined and null are one. */
export const exact = (value) => JSON.stringify(value, (key, x) => (x === undefined ? null : typeof x === "number" && !Number.isFinite(x) ? String(x) : x));
export function equal(name, a, b) {
    const x = exact(a), y = exact(b);
    let i = 0;
    if (x !== y) while (x[i] === y[i]) i++;
    return check(name, x === y, `js ...${x.slice(Math.max(0, i - 80), i + 160)}\n     c# ...${y.slice(Math.max(0, i - 80), i + 160)}`);
}

/** The two engines, started. `answer(name, args, side)`: what the page says to a call; `ready`: whether to let the tileset and its pictures come. */
export class Both {
    static async start({ mobile = false, change = () => {}, setup = () => {}, answer = () => undefined, ready = true, id = "village-canvas" } = {}) {
        const both = new Both();
        both.answer = answer;
        both.ticks = 0;
        for (const side of ["js", "cs"]) {
            const mine = both[side] = new Page(side);
            mine.scene = scene();
            change(mine.scene, side);
            setup(mine);
        }
        await both.on("start", (own) => {
            const said = (name, args) => { own.say(name, ...args); return both.answer(name, args, own) ?? (name === "OnMapChanged" ? true : undefined); };
            if (own.side === "js") {
                own.engine = js.init(id, { invokeMethodAsync: async (name, ...args) => said(name, args) }, own.scene, mobile);
                own.state = globalThis.villageState;
            } else {
                own.engine = own.state = new V.Engine(id, Object.fromEntries(CALLS.map((name) => ["Village$IEngineHost$" + name, (...args) => said(name, args)])), own.scene, mobile);
            }
        });
        if (ready) { await both.arrive(); await both.settleImages(); }
        return both;
    }
    get sides() { return [this.js, this.cs]; }
    /** Does that on one side then on the other, and lets the promises run out. */
    async play(act) {
        const seed = clock.seed;
        for (const own of this.sides) {
            page = own;
            own.tick = 0;
            clock.seed = seed;
            own.failed = null;
            try { own.gave = act(own); } catch (error) { own.failed = String(error?.message ?? error).toLowerCase(); own.gave = null; }
            if (own.gave && typeof own.gave === "object" && (own.gave.then || own.gave.continueWith)) V.gave = own.gave, globalThis.Transpose.toPromise(own.gave).then(() => own.say("over"), (error) => own.say("over, failed", String(error?.message ?? error)));
            for (own.tick = 1; own.tick < 48; own.tick++) await null;
        }
        page = null;
    }
    /** Does that on one side then on the other, lets the promises run out, and compares what each is and what each asked of its page. */
    async on(name, act) {
        await this.play(act);
        const { js, cs } = this;
        const gave = (own) => (own.gave && typeof own.gave === "object" && (own.gave.then || own.gave.continueWith) ? "promise" : own.gave);
        const same = equal(name + ", what it gives", [gave(js), js.failed], [gave(cs), cs.failed]) & equal(name + ", what it asks", js.log.map(([, ...words]) => words), cs.log.map(([, ...words]) => words))
            & equal(name + ", what it is", stateOf(js.state), StateOf(cs.state)) & equal(name + ", its pen", js.pen.log.lines, cs.pen.log.lines);
        // The turns of the promises: told apart, since nothing of the page can see one more
        if (exact(js.log.map(([tick]) => tick)) !== exact(cs.log.map(([tick]) => tick))) { this.ticks++; this.later ??= [name, js.log.map(([t, w]) => t + " " + w).join(" "), cs.log.map(([t, w]) => t + " " + w).join(" ")]; }
        this.said = js.log;
        this.drawn = (this.drawn ?? 0) + js.pen.log.lines.length;
        for (const line of js.pen.log.lines) if (line.startsWith("drawImage")) this.pictures = (this.pictures ?? 0) + 1;
        for (const own of this.sides) { own.log = []; own.pen.log.lines = []; }
        return !!same;
    }
    fire(name, on, type, event = {}) {
        return this.on(name, (own) => own.fire(on, type, { type, target: null, preventDefault: () => own.say("prevent"), ...event }));
    }
    key(way, type = "keydown", more = {}) { return this.fire(type + " " + way, "window", type, { key: way, code: "", shiftKey: false, ...more }); }
    pointer(type, id, x, y, more = {}) { return this.fire(`${type} ${id} ${x},${y}`, "canvas", type, { pointerId: id, pointerType: "touch", button: 0, clientX: x, clientY: y, shiftKey: false, ...more }); }
    /** One frame of the loop, that long after the one before. */
    async step(ms = 16, name = "frame") {
        pass(ms);
        return this.on(name, (own) => { const now = [...own.frames.values()]; own.frames.clear(); for (const then of now) then(clock.now); });
    }
    async walk(frames, ms = 16, name = "frame") { let good = true; for (let i = 0; i < frames; i++) good = (await this.step(ms, name + " " + i)) && good; return good; }
    /** What was fetched comes. */
    arrive() { return this.on("the tileset", (own) => { for (const then of own.waiting.splice(0)) then(); }); }
    /** Every image that was asked for comes, or none of them. */
    settleImages(came = true) { return this.on("images", (own) => { for (const image of own.images.splice(0)) came ? image.onload?.() : image.onerror?.(); }); }
    async done() {
        await this.on("dispose", (own) => own.engine.dispose());
        // Node tells of a promise that failed once there is nothing left to do
        await new Promise((resolve) => setTimeout(resolve, 5));
        equal("what failed with nobody to tell", loose.js, loose.cs);
        this.loose = loose.js.length;
        loose.js.length = loose.cs.length = 0;
        return this;
    }
}
export { dice, pass, clock };
