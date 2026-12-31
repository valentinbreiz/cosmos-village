// minimap.js and Minimap.cs: how large, where everybody is, and the two maps
// on the page, drawn from the real scene.
import { check, done, port, same, sameDrawing, scene, site } from "../village.mjs";
import { Both, chance, enter, Page } from "../fake-page.mjs";
enter(new Page("loading"));
const V = port(), M = await site("minimap.js");
const world = scene();
same("where the choice is kept", M.CHOICE_KEY, V.Minimap.ChoiceKey);

// --- the sizes ---

const ODD = [{ id: "a", width: 1, height: 1 }, { id: "b", width: 500, height: 3 }, { id: "c", width: 7, height: 400 }];
const MAPS = [...world.maps, ...ODD];
for (const map of MAPS) {
    for (const wide of [0, 1, 320, 390, 760, 760.5, 761, 1024, 1280, 1599, 1600, 1920, 3840]) same(`scale of ${map.id} at ${wide}`, M.scaleFor(map, wide), V.Minimap.ScaleFor(map, wide));
    for (const across of [40, 333, 390, 700, 1200, 1903, 3820]) for (const down of [30, 280, 600, 777, 1000, 2100]) for (const dense of [1, 1.25, 1.5, 2, 2.625, 3]) {
        same(`large scale of ${map.id} in ${across}x${down} at ${dense}`, M.largeScaleFor(map, across, down, dense), V.Minimap.LargeScaleFor(map, across, down, dense));
    }
}

// --- who is where ---

const dice = chance(11);
const place = (map) => ({ x: Math.floor((dice.next() * (map.width + 4) - 2) * 4) / 4, y: Math.floor((dice.next() * (map.height + 4) - 2) * 4) / 4 });
const spotOf = (spot) => spot && { x: spot.x, y: spot.y, ...(spot.many ? { many: spot.many } : { person: spot.person }) };
const spotCs = (spot) => spot && { x: spot.X, y: spot.Y, ...(spot.Many ? { many: spot.Many } : { person: spot.Person }) };
const person = (n, map) => ({ userId: "@" + n, name: "n" + n, avatarUrl: ["", null, undefined, "wide.png", "tall.png", "square.png"][n % 6], map, ...(map ? {} : place(world.maps[0])) });
for (let n = 0; n < 3000; n++) {
    const map = dice.of(MAPS), at = place(map), scale = dice.of([0.5, 1, 1.5, 2, 3.5, 7.45, 16]), radius = dice.of([undefined, 7, 12, 23.4]);
    const [x, y] = M.spotOf(at, map, scale, radius);
    same("spot " + n, { x, y }, V.Minimap.SpotOf(at.x, at.y, map, scale, radius));
}
const faces = { "wide.png": { name: "wide", width: 300, height: 100 }, "tall.png": { name: "tall", width: 64, height: 333 }, "square.png": { name: "square", width: 96, height: 96 } };
const faceOf = (address) => faces[address] ?? null;
const insides = [...world.maps.flatMap((map) => (map.buildings ?? []).map((one) => one.interiorMapId)), "nowhere"];
let crowds = 0, lines = 0;
for (let n = 0; n < 1500; n++) {
    const map = n % 5 ? world.maps[0] : dice.of(MAPS), scale = dice.of([0.5, 1, 1.5, 2, 5.9, 8]), radius = dice.of([undefined, 7, 12, 19]);
    const indoors = Array.from({ length: dice.below(n % 9 === 0 ? 260 : 14) }, (_, i) => person(i, n % 9 === 0 ? "2" : dice.of(insides)));
    const js = M.onBuildings(indoors, map, scale, radius), cs = V.Minimap.OnBuildings(indoors, map, scale, radius);
    crowds += js.filter((spot) => spot.many).length;
    same("in the buildings " + n, js.map(spotOf), cs.map(spotCs));
    const standing = Array.from({ length: dice.below(6) }, (_, i) => ({ ...person(i), ...(i === 2 ? { me: true } : {}) }));
    const one = [...js, ...standing.map((who) => ({ person: who, x: who.x, y: who.y }))], two = [...cs, ...standing.map((who) => new V.MinimapSpot(who, 0, who.x, who.y))];
    lines += sameDrawing("people " + n, (ctx) => { M.drawPeople(ctx, one, faceOf, radius); }, (ctx) => { V.Minimap.DrawPeople(ctx, two, faceOf, radius); });
}
check("some buildings were full", crowds > 200, crowds + " were");
check("people were drawn", lines > 30000, lines + " lines");

// --- on the page ---

const FACES = { "wide.png": { width: 300, height: 100 }, "tall.png": { width: 64, height: 333 }, "square.png": { width: 96, height: 96 }, "me.png": { width: 96, height: 96 }, "broken.png": { broken: true } };
const LAYOUTS = [[1280, 720], [1920, 1080], [390, 700], [760, 500], [2560, 1300], [340, 300]];
function sides(title, { kept = null, keeps = true, quiet = false }) {
    return Both.of(title, (name) => {
        const page = new Page(name), maps = scene().maps, side = { page, maps, map: maps[0], name: "Village Commons", player: { x: 12.25, y: 30.5, avatarUrl: "me.png" }, loaded: true, drawn: 0 };
        page.keeps = keeps;
        if (kept !== null) page.kept.set("village.minimap", kept);
        page.images = (address) => FACES[address] ?? { width: 32, height: 32 };
        lay(side, 0);
        enter(page);
        const engine = {
            // The engine's own drawing, in short: what is on the map, so that a change shows
            drawWhole(ctx, id, px) {
                const map = maps.find((one) => one.id === id);
                page.say(`drawWhole ${id} ${px}`);
                side.drawn++;
                for (const item of map.decorations.slice(0, 40)) ctx.fillRect(item.x * px, item.y * px, item.width * px, item.height * px);
                return side.loaded;
            },
        };
        const changed = () => page.say("change " + JSON.stringify(side.minimap?.state ?? null));
        const canvas = page.$("village-canvas");
        canvas.addEventListener("pointerdown", (event) => page.say(`the village got ${event.type} ${event.clientX},${event.clientY}`));
        canvas.addEventListener("pointermove", (event) => page.say(`the village got ${event.type} ${event.clientX},${event.clientY}`));
        // As the engine, which listens to the window
        const heard = (event) => page.say("the engine heard " + event.type + " " + event.key);
        if (name === "js") {
            side.minimap = M.makeMinimap({ engine, village: canvas, where: () => ({ map: side.map, name: side.name }), player: () => side.player, ...(quiet ? {} : { on: { change: changed } }) });
        } else {
            const options = new V.MinimapOptions();
            Object.assign(options, { Engine: engine, Canvas: canvas, Where: () => new V.MinimapPlace(side.map, side.name), Player: () => side.player, ...(quiet ? {} : { Change: changed }) });
            side.minimap = new V.Minimap(options);
        }
        page.window.addEventListener("keydown", heard);
        page.window.addEventListener("keyup", heard);
        side.read = () => side.minimap.state;
        return side;
    });
}
function lay({ page }, which) {
    const [wide, high] = LAYOUTS[which];
    page.innerWidth = wide;
    page.sizes["village-atlas-room"] = { clientWidth: wide - 32, clientHeight: high - 32 };
    page.sizes["village-atlas-frame"] = { offsetWidth: 312, clientWidth: 300, offsetHeight: 212, clientHeight: 200 };
    page.sizes["village-atlas-head"] = { offsetHeight: 37 };
}
const at = (side, id) => side.page.$(id);
const DOES = {
    hide: (side) => side.page.click(at(side, "village-minimap-close")),
    show: (side) => side.page.click(at(side, "village-minimap-open")),
    open: (side) => { if (!at(side, "village-atlas").open) side.page.click(at(side, "village-minimap-wider")); },
    "open by a key": (side) => { if (!at(side, "village-atlas").open) side.page.click(at(side, "village-minimap-wider"), 0); },
    close: (side) => side.page.click(at(side, "village-atlas-close")),
    "press beside": (side) => { side.page.fire(at(side, "village-atlas-room"), "mousedown"); side.page.click(at(side, "village-atlas-room")); },
    "press on the edge": (side) => { side.page.fire(at(side, "village-atlas"), "mousedown"); side.page.click(at(side, "village-atlas")); },
    "press in, let go beside": (side) => { side.page.fire(at(side, "village-atlas-picture"), "mousedown"); side.page.click(at(side, "village-atlas-room")); },
    "press beside, let go in": (side) => { side.page.fire(at(side, "village-atlas-room"), "mousedown"); side.page.click(at(side, "village-atlas-picture")); },
    "key w": (side) => { side.page.key("w"); side.page.fire(at(side, "village-canvas"), "keyup", { key: "w" }); },
    "a frame": (side) => side.page.frame(),
    "a while": (side) => side.page.pass(450),
    "a long while": (side) => side.page.pass(2000),
    "the pictures are there": (side) => { side.loaded = true; },
    "the pictures are not there": (side) => { side.loaded = false; side.minimap.changed(side.map?.id ?? "none"); },
};
const drag = (kind, far) => (side) => {
    const wider = at(side, "village-minimap-wider"), pointer = { pointerId: 5, pointerType: kind, isPrimary: true };
    side.page.fire(wider, "pointermove", { ...pointer, clientX: 90, clientY: 90 });
    side.page.fire(wider, "pointerdown", { ...pointer, clientX: 100, clientY: 100 });
    side.page.fire(wider, "pointermove", { ...pointer, clientX: 110, clientY: 104 });
    side.page.fire(wider, "pointermove", { ...pointer, pointerId: 6, clientX: 300, clientY: 104 });
    side.page.fire(wider, "pointermove", { ...pointer, clientX: 100 + far, clientY: 100 });
    side.page.fire(wider, "pointermove", { ...pointer, clientX: 150 + far, clientY: 100 });
    if (!at(side, "village-atlas").open) side.page.click(wider);
};
DOES["a finger taps"] = drag("touch", 3);
DOES["a finger steers"] = drag("touch", 18);
DOES["a finger almost steers"] = drag("touch", 17.9);
DOES["a mouse drags"] = drag("mouse", 60);

let draws = 0;
async function go(both, title, steps, random) {
    for (let n = 0; n < steps; n++) {
        const what = random.below(10);
        let name, act;
        if (what < 5) {
            name = random.of(Object.keys(DOES));
            act = DOES[name];
        } else if (what === 5) {
            const x = random.below(80) / 4, y = random.below(60) / 4;
            name = "a step";
            act = (side) => { Object.assign(side.player, { x, y }); side.minimap.moved(); };
        } else if (what === 6) {
            const which = random.below(9);
            name = "to map " + which;
            act = (side) => { side.map = side.maps[which] ?? null; side.name = side.map?.name ?? ""; side.minimap.moved(); };
        } else if (what === 7) {
            const addresses = ["", null, "wide.png", "tall.png", "square.png", "broken.png", "a" + n];
            const list = Array.from({ length: random.below(5) }, (_, i) => ({ userId: "@" + i, name: "n", avatarUrl: random.of(addresses), x: random.below(90) / 4, y: random.below(60) / 4 }));
            const indoors = Array.from({ length: random.below(9) }, (_, i) => ({ userId: "+" + i, avatarUrl: random.of(addresses), map: random.of(["2", "2", "3", "4", "7"]) }));
            name = `${list.length} people, ${indoors.length} indoors`;
            act = (side) => (indoors.length ? side.minimap.people(structuredClone(list), structuredClone(indoors)) : side.minimap.people(structuredClone(list)));
        } else if (what === 8) {
            const which = random.below(3), x = random.below(20);
            name = "furnished " + which;
            act = (side) => { side.maps[which].decorations[0].x = x; side.minimap.changed(side.maps[which].id); };
        } else {
            const which = random.below(LAYOUTS.length), dense = random.of([1, 1, 1.5, 2, 0, 3]);
            name = `a window ${LAYOUTS[which]} at ${dense}`;
            act = (side) => { lay(side, which); side.page.devicePixelRatio = dense; side.page.tell("resize"); };
        }
        await both.do(`${title} ${n}, ${name}`, act);
    }
    draws += both.js.drawn;
}
// Once through all of it, then in any order
const first = await sides("once", {});
for (const name of ["a frame", "open", "press in, let go beside", "press beside, let go in", "key w", "close", "key w", "open by a key", "press beside", "open", "press on the edge", "a finger taps", "a finger steers", "open", "close", "a finger almost steers", "a mouse drags", "hide", "show", "the pictures are not there", "a long while", "a while", "a while", "the pictures are there", "a while"]) {
    await first.do("once, " + name, DOES[name]);
}
// Pictures that never come: it gives up
await first.do("no pictures", DOES["the pictures are not there"]);
for (let n = 0; n < 60; n++) await first.do("no pictures " + n, DOES["a while"]);
check("it gave up", first.js.page.timers.length === 0);
// The same with the small one alone, which counts one by one
await first.do("the large one is closed", DOES.close);
await first.do("pictures again", (side) => { side.loaded = true; side.minimap.changed("1"); });
await first.do("a long while", DOES["a long while"]);
await first.do("no pictures any more", DOES["the pictures are not there"]);
for (let n = 0; n < 60; n++) await first.do("no pictures any more " + n, DOES["a while"]);
check("it gave up again", first.js.page.timers.length === 0);
const KINDS = [{}, { kept: "off" }, { keeps: false }, { quiet: true }];
for (let n = 0; n < 40; n++) {
    const both = await sides("chance " + n, KINDS[n % KINDS.length]);
    await go(both, "chance " + n, 100, chance(100 + n));
}
check("the map was drawn many times", draws > 200, draws + " times");
done("minimap");
