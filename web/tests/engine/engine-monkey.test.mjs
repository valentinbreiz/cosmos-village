// Anything, in any order: what a page, a player and a network do at random,
// several at once now and then, the same on both sides. SEEDS and STEPS make it
// longer, FROM starts at another seed; a run that differs says its seed (SEED=n runs that one alone).
import { check, done, scene } from "../village.mjs";
import { Both, V, WHOLE, element, inner, items, pass, trouble } from "./both.mjs";

const seeds = process.env.SEED ? [Number(process.env.SEED)] : Array.from({ length: Number(process.env.SEEDS ?? 30) }, (_, n) => n + Number(process.env.FROM ?? 1)), STEPS = Number(process.env.STEPS ?? 420);
const maps = scene().maps, pieces = maps.map((map) => map.decorations.slice(0, 40));
const KEYS = ["w", "a", "s", "d", "ArrowUp", "ArrowDown", "ArrowLeft", "ArrowRight", "x"], WAYS = ["up", "down", "left", "right", "up-left", "up-right", "down-left", "down-right"];
const config = (own, said) => own.side === "js" ? said : said && Object.assign(new V.BuildConfig(), { Enabled: said.enabled, Tool: said.tool, Definition: said.definition, WallSet: said.wallSet, Moving: said.moving, SelectionKey: said.selectionKey });
const result = (own, said) => own.side === "js" ? said : Object.assign(new V.BuildResult(), { MapId: said.mapId, RemovedObjectIds: said.removedObjectIds, Decorations: said.decorations });
let acts = 0, kinds = 0;
// With the whole port and WHOLE=1, all that is drawn is compared too
if (WHOLE) { V.Bases.Know(scene().buildCatalog); items.knowThings(scene().items); V.Items.Know(scene().items); }
const visited = new Set(), done_ = new Map();

for (const seed of seeds) {
    let state = seed * 7919;
    const random = () => (state = (state * 48271) % 2147483647) / 2147483647, some = (list) => list[Math.floor(random() * list.length)], less = (n) => Math.floor(random() * n);
    let mood = 0;   // what the page does as it is told of something
    const both = await Both.start({ mobile: seed % 2 === 0, setup: (own) => { own.hud = seed % 3 ? {} : { "chat-composer": 610 }; own.noLayer = seed % 5 === 0; }, answer(name, args, own) {
        const n = (mood * 31 + name.length * 7 + String(args[0]).length) % 97;
        if (name === "OnMapChanged" && n < 25) return false;
        if (name === "OnLocalMoved" && n < 30) own.engine.step(WAYS[n % 8]);
        if (name === "OnObjectSelected" && n < 40) own.engine.setSelection(null, maps[0].plots[n % 5]?.id);
        if (name === "OnZoomChanged" && n > 90) own.engine.zoomTo(0.8);
        if (n === 41 || n === 57) throw new Error("the page broke");
        return undefined;
    } });
    const down = new Set(), held = new Set();
    const place = () => { const map = inner.getCurrentMap(both.js.state); return [less(map.width * 4) / 4, less(map.height * 4) / 4]; };
    const point = () => [less(1100), less(700)];
    /** One thing to do: its name, and what does it on a side. */
    const ACTS = {
        map() { const id = some([...maps.map((map) => map.id), "nowhere"]); return (own) => { own.engine.setMap(id); }; },
        put() { const [x, y] = place(); return (own) => own.engine.put(x, y); },
        door() { const map = inner.getCurrentMap(both.js.state), door = some([...map.buildings.flatMap((b) => inner.getBuildingEntrances(b)), ...map.portals]), way = less(4); return (own) => { own.engine.put(door.x + [0, 0, 0.75, -0.75][way], door.y + [0.75, -0.75, 0, 0][way]); own.engine.step(["up", "down", "left", "right"][way]); }; },
        step() { const way = some(WAYS); return (own) => own.engine.step(way); },
        walkable() { const [x, y] = place(); return (own) => own.engine.walkable(x, y); },
        zoom() { const by = some(["zoomIn", "zoomOut", "resetZoom"]), to = 0.3 + random() * 2; return less(2) ? (own) => own.engine[by]() : (own) => own.engine.zoomTo(to); },
        far() { const on = less(3) === 0; return () => { items.lookFar(on); if (WHOLE) V.Items.LookFar(on); }; },
        people() { const list = Array.from({ length: less(5) }, () => { const [x, y] = place(); return { userId: "@" + less(6), name: some(["", "Ann", "Bob"]), avatarUrl: some(["", "a.png", "b.png"]), buildingId: some([null, "3"]), x, y, facing: less(4) }; }); return (own) => own.engine.setPresences(structuredClone(list)); },
        near() { const by = random() * 4 - 2; return (own) => own.engine.setPresences([...(own.side === "js" ? [...own.state.remotes.values()] : [...own.engine._remotes.values()].map((p) => ({ userId: p.UserId, tileX: p.TileX, tileY: p.TileY })))].map((p) => ({ userId: p.userId, x: p.tileX + by, y: p.tileY - by / 2 }))); },
        bubble() { const who = "@" + less(4), id = some([null, "m" + less(20)]); return (own) => own.engine.pushBubble(who, "words", id); },
        select() { const [a, b] = [some([null, "6", "7", "none"]), some([null, maps[0].plots[less(9)]?.id])]; return (own) => own.engine.setSelection(a, b); },
        build() { const tool = some(["Furnish", "Move", "Erase", "Paint", "Walls", "Pan"]), piece = some(some(pieces)); const said = less(3) ? { enabled: true, tool, definition: { key: "k" }, wallSet: { key: "castle.plain" }, moving: less(2) ? piece : null, selectionKey: "grass" } : some([null, { enabled: false }]); return (own) => own.engine.setBuildMode(config(own, said)); },
        change() { const n = less(maps.length), piece = some(pieces[n]), [x, y] = place(); const said = { mapId: some([maps[n].id, null]), removedObjectIds: less(2) ? [some(pieces[n])?.id] : [], decorations: piece && less(2) ? [{ ...piece, x, y, zIndex: some([-10, 0, 5]) }] : [] }; return (own) => own.engine.applyBuildResult(result(own, structuredClone(said))); },
        rollback: () => (own) => own.engine.rollbackBuildPreview(),
        whole() { const id = some(maps).id, px = some([2, 8, 16]); return (own) => own.engine.drawWhole({ drawImage() {} }, id, px); },
        window() { const [width, height] = [some([0.5, 390, 800, 1400]), some([0, 400, 700, 1000])], ratio = some([1, 2, 1.5]); return (own) => { Object.assign(own.box, { width, height }); own.ratio = ratio; if (width > 500) own.fire("window", "resize", {}); }; },
        sight() { const shown = less(4) > 0, hidden = less(5) === 0; return (own) => { own.hidden = hidden; own.watchers.find((one) => one.kind === "sight").then([{ isIntersecting: shown }]); }; },
        key() { const key = some(KEYS), type = held.has(key) && less(2) ? "keyup" : "keydown", shiftKey = less(4) === 0, target = less(12) ? null : element("INPUT"); held[type === "keyup" ? "delete" : "add"](key); return (own) => own.fire("window", type, { type, key, code: "", shiftKey, target, preventDefault() {} }); },
        word() { const [key, code] = some([["Escape", "Escape"], [" ", "Space"]]), type = some(["keydown", "keyup"]); return (own) => own.fire("window", type, { type, key, code, shiftKey: false, target: null, preventDefault: () => own.say("prevent") }); },
        blur: () => (own) => own.fire("window", "blur", {}),
        wheel() { const deltaY = less(600) - 300, deltaMode = less(3) ? 0 : 1; return (own) => own.fire("canvas", "wheel", { deltaY, deltaMode, preventDefault() {} }); },
        pointer() {
            const id = 1 + less(3), type = !down.has(id) ? "pointerdown" : less(4) ? "pointermove" : some(["pointerup", "pointerup", "pointercancel"]), [clientX, clientY] = point(), button = less(9) ? 0 : 1, pointerType = less(6) ? "touch" : "mouse", shiftKey = less(4) === 0;
            if (type === "pointerdown") down.add(id); else if (type !== "pointermove") down.delete(id);
            return (own) => own.fire("canvas", type, { type, pointerId: id, pointerType, button, clientX, clientY, shiftKey, preventDefault: () => own.say("prevent") });
        },
        click() { const [clientX, clientY] = point(); return (own) => own.fire("canvas", "click", { type: "click", clientX, clientY }); },
    };
    const names = [...Object.keys(ACTS), "key", "key", "key", "key", "pointer", "pointer", "pointer", "pointer", "step", "door", "door", "put"];
    kinds = Object.keys(ACTS).length;
    let good = true;
    for (let n = 0; n < STEPS && good; n++) {
        mood = less(97);
        trouble.submit = less(20) === 0;
        const what = Array.from({ length: less(6) ? 1 : 2 + less(2) }, () => some(names)), many = what.map((name) => ACTS[name]());
        for (const name of what) done_.set(name, (done_.get(name) ?? 0) + 1);
        good = await both.on(`seed ${seed}, ${n}: ${what.join(" + ")}`, (own) => { for (const act of many) act(own); });
        acts += many.length;
        if (less(3) === 0) pass(less(700));
        for (let i = less(5); i > 0 && good; i--) good = await both.step(some([16, 16, 17, 8, 33, 120]), `seed ${seed}, ${n}, a frame after ${what.join(" + ")}`);
        visited.add(both.js.state.currentMapId);
    }
    trouble.submit = false;
    items.lookFar(false);
    if (WHOLE) V.Items.LookFar(false);
    await both.done();
    if (!good) break;
}
if (seeds.length > 20) {
    check("each map was seen", visited.size === maps.length, [...visited].join());
    check("each thing was done", done_.size === kinds, `${done_.size}: ${[...done_].map((one) => one.join(" ")).join(", ")}`);
}
console.log(`${seeds.length} runs, ${acts} things done`);
done("engine, anything in any order");
