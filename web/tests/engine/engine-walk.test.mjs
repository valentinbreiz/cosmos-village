// Keys, fingers, the wheel, clicks, the zoom, the camera, the others, the
// building tools as the input drives them, and what the page is told.
import { check, done, scene } from "../village.mjs";
import { Both, V, element, equal, inner, items, pass, stride, trouble } from "./both.mjs";

const config = (own, said) => own.side === "js" ? said : said && Object.assign(new V.BuildConfig(), { Enabled: said.enabled, Tool: said.tool, Definition: said.definition, WallSet: said.wallSet, Moving: said.moving, SelectionKey: said.selectionKey });
const named = (both, name) => both.said.filter(([, what]) => what === name).map(([, , ...rest]) => rest);
const CALLS = ["w", "s", "a", "d"];

// --- the keys: every pair and every last one, walked and sprinted ---
for (const mobile of [false, true]) {
    const both = await Both.start({ mobile });
    let steps = 0;
    for (const one of CALLS) for (const two of [...CALLS, null]) for (const shiftKey of [false, true]) {
        await both.key(one, "keydown", { shiftKey });
        await both.walk(7);
        if (two) await both.key(two, "keydown", { shiftKey });
        for (let i = 0; i < 9; i++) { await both.step(i % 3 ? 16 : 23); steps += named(both, "OnLocalMoved").length; }
        await both.key(one, "keyup", { shiftKey });
        await both.walk(6);
        if (two) await both.key(two, "keyup");
        await both.walk(4);
    }
    check("one walked", steps > 100, String(steps));
    // The names of a key, a repeat, what is no way, what is written elsewhere, a canvas that does not show
    for (const key of ["ArrowUp", "arrowdown", "LEFT", "Right", "W", "S", "A", "D", "q", "Enter", "Escape", " ", "Shift"]) {
        for (let i = 0; i < 3; i++) await both.key(key, "keydown", { code: key === " " ? "Space" : "" });
        await both.walk(3);
        await both.key(key, "keyup", { code: key === " " ? "Space" : "" });
        await both.walk(3);
    }
    for (const target of [element("INPUT"), element("textarea"), element("SELECT"), element("DIV", { isContentEditable: true }), element("DIV"), { tagName: "INPUT" }]) { await both.key("w", "keydown", { target }); await both.walk(3); await both.key("w", "keyup", { target }); await both.walk(6); }
    await both.on("a key without a name", (own) => own.fire("window", "keydown", { type: "keydown", key: undefined, code: "", shiftKey: true, preventDefault() {} }));
    for (const [name, change, back] of [["hidden canvas", (c) => (c.offsetParent = null), (c) => (c.offsetParent = {})], ["no canvas", (c) => (c.isConnected = false), (c) => (c.isConnected = true)]]) {
        for (const own of both.sides) change(own.canvas);
        await both.key("d");
        await both.walk(4);
        for (const own of both.sides) back(own.canvas);
        await both.fire(name + ", blur", "window", "blur");
    }
    await both.key("a"); await both.key("s"); await both.walk(9);
    await both.fire("blur", "window", "blur");
    await both.walk(12);
    // After a meal, and on an empty stomach
    for (const [name, act] of [["fed", (s, S) => { s.hasten(1); S.Hasten(1); }], ["hungry", (s, S) => { s.starve(true); S.Starve(true); }], ["neither", (s, S) => { s.starve(false); S.Starve(false); }]]) {
        act(stride, V.Stride);
        await both.key("d", "keydown", { shiftKey: true });
        await both.walk(24, 16, name);
        await both.key("d", "keyup");
        await both.walk(8);
    }
    // Frames that are late, very late, and one before the other
    await both.key("a");
    for (const ms of [0, 1, 4, 39, 40, 41, 300, 5000, 16, 75, 0, 16]) await both.step(ms);
    await both.key("a", "keyup");
    await both.done();
    for (const own of both.sides) check("nothing listens any more", own.listeners.length === 0 && own.watchers.every((one) => one.gone));
    await both.on("after the end", (own) => { own.engine.zoomTo(2); own.engine.setPresences([]); return [own.engine.step("up"), own.engine.targetZoom()]; });
    await both.walk(2);
}

// --- steps the page asks for, and those it asks for as it is told of one ---
{
    let going = null;
    const both = await Both.start({ answer(name, args, own) { if (name === "OnLocalMoved") going?.(own, args); return undefined; } });
    const WAYS = ["up", "down", "left", "right", "up-left", "up-right", "down-left", "down-right", "nowhere", "", null];
    for (let n = 0; n < 88; n++) { await both.on("step " + n, (own) => own.engine.step(WAYS[n * 7 % 11])); await both.walk(n % 8); }
    going = (own, [x, y]) => own.engine.step((x + y) % 1 ? "down" : "right");
    await both.on("a way of its own", (own) => own.engine.step("right"));
    await both.walk(60);
    await both.key("w");
    await both.walk(20);
    await both.key("w", "keyup");
    going = (own) => own.engine.put(26.25, 25.5);
    await both.walk(3).then(() => { going = null; });
    going = (own) => { throw new Error("no"); };
    await both.on("a page that fails", (own) => own.engine.step("left"));
    await both.walk(8);
    going = null;
    for (const [x, y] of [[26, 25], [0, 0], [219.75, 81.5], [-3, 400], [30.25, 25.75], [26, 25]]) { await both.on("put " + x, (own) => own.engine.put(x, y)); await both.walk(2); for (const way of ["left", "down"]) { await both.on(way, (own) => own.engine.step(way)); await both.walk(6); } }
    for (const [x, y] of [[26, 25], [1e9, 0], [NaN, 2], [0.1, 0.2], [30.3, 40.7]]) await both.on("walkable", (own) => own.engine.walkable(x, y));
    await both.done();
}

// --- a finger: every way, near and far, and the resting joystick ---
for (const hud of [{}, { "chat-composer": 600, "movement-hint": 560 }, { "movement-hint": 100 }, { "chat-composer": 900 }]) {
    const both = await Both.start({ mobile: true, setup: (own) => { own.hud = hud; } });
    await both.on("the joystick", (own) => (own.side === "js" ? [inner.getBottomHudInset(own.state), inner.getTouchStickAnchor(own.state)] : [own.engine.GetBottomHudInset(), own.engine.GetTouchStickAnchor()]));
    let id = 1;
    for (let n = 0; n < 48; n++) {
        const angle = n / 48 * Math.PI * 2, far = [10, 17.9, 18, 40, 64, 65, 200][n % 7], x = 300 + (n % 5) * 60, y = 250;
        await both.pointer("pointerdown", ++id, x, y);
        for (const part of [0.5, 1, 1, 0.1, 1]) { await both.pointer("pointermove", id, x + Math.cos(angle) * far * part, y + Math.sin(angle) * far * part); await both.walk(3); }
        await both.pointer(n % 6 ? "pointerup" : "pointercancel", id, x, y);
        await both.walk(3);
    }
    // On the joystick, at its edge, out of it
    for (const [x, y] of [[96, 590], [140, 590], [153, 590], [155, 590], [96, 480], [96, 420]]) { await both.pointer("pointerdown", ++id, x, y); await both.pointer("pointermove", id, x + 3, y - 2); await both.walk(2); await both.pointer("pointerup", id, x + 3, y - 2); await both.walk(4); }
    // Around the edge of it, 58 pixels from its middle, to a tenth of one
    const { x: middle, y: height } = inner.getTouchStickAnchor(both.js.state), { left, top } = both.js.box;
    for (const away of [56.9, 57.4, 57.9, 58, 58.1, 59]) for (const angle of [0, 0.9, -Math.PI / 2]) {
        const x = left + middle + Math.cos(angle) * away, y = top + height + Math.sin(angle) * away;
        await both.pointer("pointerdown", ++id, x, y); await both.pointer("pointerup", id, x, y);
    }
    // A key held under a finger, a mouse, a pen, a pointer nobody can capture, moves of others
    await both.key("w"); await both.pointer("pointerdown", ++id, 400, 300); await both.pointer("pointermove", id, 480, 300); await both.walk(12); await both.pointer("pointerup", id, 480, 300); await both.walk(6); await both.key("w", "keyup");
    await both.pointer("pointerdown", ++id, 400, 300, { pointerType: "mouse" }); await both.pointer("pointermove", id, 480, 300, { pointerType: "mouse" }); await both.pointer("pointerup", id, 480, 300, { pointerType: "mouse" });
    await both.pointer("pointerdown", 901, 400, 300, { pointerType: "pen" }); await both.pointer("pointermove", 902, 480, 300); await both.pointer("pointermove", 901, 480, 300); await both.walk(9); await both.pointer("pointerup", 902, 480, 300); await both.pointer("pointerup", 901, 480, 300);
    // The hint goes away: it is looked for again
    for (const own of both.sides) own.hud = {};
    await both.on("the joystick again", (own) => (own.side === "js" ? inner.getTouchStickAnchor(own.state) : own.engine.GetTouchStickAnchor()));
    for (const own of both.sides) { const hudOf = own.side === "js" ? own.state.bottomHudElements?.list : own.engine._bottomHudElements?.List; for (const one of hudOf ?? []) if (one) one.isConnected = false; }
    await both.on("the joystick once more", (own) => (own.side === "js" ? inner.getTouchStickAnchor(own.state) : own.engine.GetTouchStickAnchor()));
    for (const own of both.sides) own.canvas.parentElement = null;
    await both.on("no parent", (own) => (own.side === "js" ? inner.getTouchStickAnchor(own.state) : own.engine.GetTouchStickAnchor()));
    await both.done();
}

// --- two fingers ---
{
    const both = await Both.start();
    for (const [n, spread] of [[0, [100, 150, 220, 300]], [1, [300, 200, 90, 20, 0]], [2, [0, 1, 2, 400]], [3, [250, 251, 249]]]) {
        await both.pointer("pointerdown", 11, 400, 300); await both.pointer("pointermove", 11, 430, 300); await both.walk(4);
        await both.pointer("pointerdown", 12, 430 + spread[0], 300);
        for (const wide of spread) { await both.pointer("pointermove", 12, 430 + wide, 300 + wide / 3); await both.walk(5); }
        if (n === 1) { await both.pointer("pointerdown", 13, 500, 500); await both.pointer("pointermove", 13, 520, 520); await both.pointer("pointermove", 14, 520, 520); await both.pointer("pointerup", 13, 520, 520); }
        await both.pointer("pointerup", n % 2 ? 11 : 12, 430, 300);
        await both.pointer("pointermove", n % 2 ? 12 : 11, 600, 300); await both.walk(3);
        await both.pointer("pointerup", n % 2 ? 12 : 11, 600, 300);
        await both.walk(20);
    }
    await both.pointer("pointerdown", 21, 400, 300); await both.pointer("pointerdown", 22, 500, 300); await both.fire("blur", "window", "blur"); await both.pointer("pointermove", 21, 100, 300); await both.pointer("pointerup", 21, 100, 300);
    await both.done();
}

// --- the zoom: the wheel, the buttons, the binoculars ---
{
    const both = await Both.start();
    for (const [deltaY, deltaMode] of [[100, 0], [-100, 0], [3, 1], [-3, 1], [1, 2], [-5000, 0], [90000, 0], [-40, 0], [0, 0]]) { await both.fire(`wheel ${deltaY}`, "canvas", "wheel", { deltaY, deltaMode }); await both.walk(9, 20); }
    for (const far of [false, true, false]) {
        items.lookFar(far);
        for (const act of ["zoomIn", "zoomIn", "zoomOut", "zoomOut", "zoomOut", "zoomOut", "resetZoom", "zoomIn", "zoomIn", "zoomIn", "zoomIn", "zoomIn"]) { await both.on(act, (own) => { own.engine[act](); return own.engine.targetZoom(); }); await both.walk(7, 24); }
        for (const zoom of [0, 0.3, 0.5, 0.65, 0.651, 1.7, 9, NaN, Infinity, -Infinity, undefined, "1", 0.9]) { await both.on("zoomTo " + zoom, (own) => { own.engine.zoomTo(zoom); return own.engine.targetZoom(); }); await both.walk(8, 33); }
        await both.walk(60);
    }
    check("the page was told of zooms", both.js.state.zoom === both.js.state.targetZoom);
    // Out of sight the zoom waits, one still walks
    for (const own of both.sides) own.hidden = true;
    await both.on("zoom", (own) => own.engine.zoomTo(1.5));
    await both.key("d"); await both.walk(12);
    for (const own of both.sides) own.hidden = false;
    await both.walk(5);
    await both.on("covered", (own) => own.watchers.find((one) => one.kind === "sight").then([{ isIntersecting: true }, { isIntersecting: false }]));
    await both.walk(9);
    await both.on("uncovered", (own) => own.watchers.find((one) => one.kind === "sight").then([{ isIntersecting: false }, { isIntersecting: true }]));
    await both.walk(12); await both.key("d", "keyup");
    await both.done();
}

// --- the window, and the camera in it, on each map ---
{
    const both = await Both.start();
    const sizes = [[1000, 640, 1], [390, 700, 3], [759.5, 500.25, 2.625], [760, 500, 1.1], [2560, 1300, 1], [0.5, 300, 1], [300, 0, 1], [320, 200, 0.75], [1400, 900, 0], [5000, 4000, 1]];
    for (const id of ["1", ...scene().maps.slice(1).map((map) => map.id)]) {
        await both.on("setMap " + id, (own) => own.engine.setMap(id));
        for (const [n, [width, height, ratio]] of sizes.entries()) {
            for (const own of both.sides) { Object.assign(own.box, { width, height, left: n * 3.5, top: n }); own.ratio = ratio; }
            // Told by the window, by the observer, or found by the next drawing
            if (n % 3 === 0) await both.fire("resize", "window", "resize");
            else if (n % 3 === 1) await both.on("observed", (own) => own.watchers.find((one) => one.kind === "size").then([]));
            for (const [x, y] of [[0, 0], [11, 9.25], [200, 70], [5.75, 14]]) { await both.on("put", (own) => own.engine.put(x, y)); await both.step(); }
            await both.on("zoom", (own) => own.engine.zoomTo(0.5 + n * 0.17));
            await both.walk(4, 30);
            await both.on("the pointer's tile", (own) => [[0, 0], [500, 300], [-900, 9000], [33.3, 77.7]].map(([clientX, clientY]) => (own.side === "js"
                ? inner.pointerTile(own.state, { clientX, clientY }, inner.getCurrentMap(own.state)) : own.engine.PointerTile({ clientX, clientY }, own.engine.GetCurrentMap()))));
        }
        await both.on("the size", (own) => (own.side === "js" ? inner.tilePixelSize(own.state) : own.engine.TilePixelSize()));
    }
    await both.done();
}

// --- the others ---
{
    const both = await Both.start();
    const who = (n, more) => ({ userId: "@" + n, name: "N" + n, avatarUrl: n % 2 ? `face${n}.png` : "", buildingId: null, x: 20 + n, y: 20, facing: n % 4, ...more });
    const lists = [[who(1), who(2), who(3)], [who(1, { x: 21.25 }), who(2, { x: 24, y: 23.5, name: "", avatarUrl: "" }), who(3, { x: 26.1 })], [who(1, { x: 30, name: undefined, avatarUrl: null, facing: undefined, buildingId: "7" }), who(3, { x: 23, avatarUrl: "other.png", name: "New" })],
        [who(1, { x: 30.009, y: 19.995 }), who(3, { x: 26, y: 23 }), who(4, { facing: null, name: null, avatarUrl: undefined, buildingId: undefined })], [who(4, { y: 23.01 }), who(4, { y: 21 })], [], null, [who(5)], undefined, [who(1), who(2)]];
    for (let round = 0; round < 3; round++) for (const [n, list] of lists.entries()) {
        await both.on("people " + n, (own) => own.engine.setPresences(structuredClone(list)));
        await both.walk(3 + n * 2, [16, 7, 33][round]);
        await both.on("their places", (own) => { const one = own.side === "js" ? inner.updateRemotes(own.state, 5) : own.engine.UpdateRemotes(5); return one; });
    }
    for (let n = 0; n < 9; n++) { await both.on("a word " + n, (own) => own.engine.pushBubble("@" + (n % 2), ["Hello", "", "  ", "Bye", null, "a", "b", "c", "d"][n], n % 3 ? "m" + n : null)); pass(120); }
    await both.on("the same word", (own) => own.engine.pushBubble("@1", "again", "m1"));
    await both.done();
}

// --- clicks: buildings, parcels, furniture, the ground, by a mouse and by a finger ---
for (const id of ["1", "2", "7"]) {
    let nested = null;
    const both = await Both.start({ answer(name, args, own) { nested?.(name, args, own); return undefined; } });
    await both.on("setMap", (own) => own.engine.setMap(id));
    let hits = 0, seen = new Set();
    const map = scene().maps.find((map) => map.id === id);
    const places = [...map.buildings.map((b) => [b.x + b.width / 2, b.y + 2]), ...(map.plots ?? []).slice(0, 6).map((p) => [p.x + 0.5, p.y + 0.5]), ...map.decorations.filter((_, n) => n % 17 === 0).map((d) => [d.x + d.width / 2, d.y + d.height / 2]), [0.2, 0.2], [map.width - 0.1, map.height - 0.1]];
    for (const [n, [x, y]] of places.entries()) {
        await both.on("go there", (own) => own.engine.put(Math.round(x), Math.round(y)));
        await both.walk(1);
        const px = inner.tilePixelSize(both.js.state), clientX = x * px - both.js.state.renderCameraX + 12, clientY = y * px - both.js.state.renderCameraY + 34;
        nested = n % 5 === 1 ? (name, args, own) => { if (name === "OnObjectSelected") own.engine.setSelection(null, null); } : n % 5 === 2 ? (name) => { if (name === "OnBuildingSelected") throw new Error("no"); } : null;
        if (n % 2) await both.fire("click", "canvas", "click", { clientX, clientY });
        else { await both.pointer("pointerdown", 50 + n, clientX, clientY); await both.pointer("pointerup", 50 + n, clientX, clientY); }
        const [told] = named(both, "OnObjectSelected"), [house] = named(both, "OnBuildingSelected");
        if (told) hits++, seen.add(house?.[0] ? "building" : told[0] ? "piece" : "ground");
        nested = null;
    }
    check("clicks were told on " + id, hits === places.length, `${hits} of ${places.length}`);
    check("of more than one kind on " + id, seen.size > (id === "1" ? 2 : 0), [...seen].join());
    for (const [building, plot] of [[map.buildings[0]?.id, null], [null, map.plots?.[0]?.id], ["none", "none"], [undefined, undefined], [map.buildings.at(-1)?.id, map.plots?.at(-1)?.id]]) await both.on("select", (own) => own.engine.setSelection(building, plot));
    trouble.draw = true;
    await both.fire("a click whose drawing fails", "canvas", "click", { clientX: 300, clientY: 300 });
    trouble.draw = false;
    await both.done();
    check("the drawing that failed was told", both.loose === 1, String(both.loose));
}
{
    // A map that is none, a map without parcels
    const both = await Both.start({ change: (scene) => { scene.startingMapId = "none"; delete scene.maps[1].plots; scene.characters = scene.characters.map((one) => ({ ...one, isLocalPlayer: false })); } });
    await both.fire("click nowhere", "canvas", "click", { clientX: 300, clientY: 300 });
    await both.key("d"); await both.walk(5); await both.pointer("pointerdown", 1, 300, 300); await both.pointer("pointermove", 1, 390, 300); await both.walk(3);
    await both.on("walkable", (own) => own.engine.walkable(3, 3));
    await both.on("put nowhere", (own) => { own.engine.put(3, 3); }).catch(() => {});
    await both.on("setMap", (own) => own.engine.setMap("2"));
    await both.walk(3);
    await both.fire("click", "canvas", "click", { clientX: 300, clientY: 300 });
    await both.done();
}
for (const own of [await Both.start({ id: "no such canvas", ready: false }).catch(() => null)]) check("no canvas: neither starts", !own || (own.js.failed && own.cs.failed));

// --- the building tools, as the pointer drives them ---
{
    const both = await Both.start();
    const definition = { key: "chair", footprintWidth: 1, footprintHeight: 1 }, wallSet = { key: "castle.plain" }, moving = { id: "77", definitionKey: "chair" };
    const tools = [{ enabled: true, tool: "Furnish", definition }, { enabled: true, tool: "Move", definition, moving }, { enabled: true, tool: "Erase" }, { enabled: true, tool: "Paint", definition, selectionKey: "grass" }, { enabled: true, tool: "Walls", wallSet, selectionKey: "castle.plain" },
        { enabled: true, tool: "Pan" }, { enabled: true }, { enabled: false }, null, undefined];
    let id = 100;
    for (const tool of tools) for (const variant of [{}, { shiftKey: true }, { button: 1 }, { button: 2 }, { pointerType: "mouse" }, { cancel: true }, { space: true }, { nowhere: true }, { fails: true }]) {
        await both.on("build " + tool?.tool, (own) => own.engine.setBuildMode(config(own, tool)));
        if (variant.space) await both.fire("space", "window", "keydown", { code: "Space", key: " ", shiftKey: false });
        for (const own of both.sides) own.noHover = !!variant.nowhere;
        trouble.submit = !!variant.fails;
        const more = { shiftKey: !!variant.shiftKey, button: variant.button ?? 0, pointerType: variant.pointerType ?? "touch" };
        await both.pointer("pointermove", ++id, 300, 300, more);
        await both.pointer("pointerdown", id, 300, 300, more);
        await both.pointer("pointerdown", id + 500, 320, 300, more);
        for (const [x, y] of [[310, 300], [380, 330], [380, 330], [290, 420]]) await both.pointer("pointermove", id, x, y, more);
        await both.pointer("pointermove", id + 500, 10, 10, more);
        await both.walk(2);
        await both.pointer("pointerup", id + 500, 320, 300, more);
        await both.pointer(variant.cancel ? "pointercancel" : "pointerup", id, 290, 420, more);
        // The browser's own click comes right after it, or a new one later, or elsewhere
        await both.fire("its click", "canvas", "click", { clientX: 290, clientY: 420 });
        await both.fire("a click beside", "canvas", "click", { clientX: 293, clientY: 420 });
        pass(600);
        await both.fire("a click later", "canvas", "click", { clientX: 290, clientY: 420 });
        if (variant.space) await both.fire("space", "window", "keyup", { code: "Space", key: " ", shiftKey: false });
        await both.on("step", (own) => own.engine.step("left"));
        await both.key("w"); await both.walk(3); await both.key("w", "keyup");
        await both.key("Escape");
        trouble.submit = false;
        for (const own of both.sides) own.noHover = false;
    }
    // One builds while walking, blurs in the middle of a stroke, walks through a door in build mode
    await both.on("no more", (own) => own.engine.setBuildMode(null));
    await both.key("d"); await both.walk(3);
    await both.on("build on the way", (own) => own.engine.setBuildMode(config(own, tools[3])));
    await both.walk(8);
    await both.pointer("pointerdown", 1, 300, 300); await both.pointer("pointermove", 1, 380, 300); await both.fire("blur", "window", "blur"); await both.pointer("pointerup", 1, 380, 300);
    await both.on("look around", (own) => own.engine.setBuildMode(config(own, tools[5])));
    await both.pointer("pointerdown", 1, 300, 300); await both.pointer("pointermove", 1, 350, 260); await both.walk(2); await both.fire("blur", "window", "blur"); await both.pointer("pointermove", 1, 380, 200); await both.walk(2);
    await both.on("another map", (own) => own.engine.setMap("2"));
    await both.walk(3);
    await both.done();
    check("the tools that failed were told", both.loose > 10, String(both.loose));
}
done("engine, the input and the walk");
