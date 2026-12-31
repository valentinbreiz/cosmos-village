// objects.js and Handling.cs, with PieceBox.cs: a click on a piece, walking up to it, sitting,
// moving, deleting, with a server that answers late, or no, or something else.
// The furniture is the site's own (furniture.js) on the real scene, and one
// walks among what it blocks.
import { borrow, check, done, plain, port, same, scene, site } from "../village.mjs";
import { Answers, Both, chance, enter, Page } from "../fake-page.mjs";
enter(new Page("loading"));
const V = port(), O = await site("objects.js"), bases = await site("bases.js"), furniture = await site("furniture.js"), seats = await site("seats.js");
borrow(V.Bases, { TileAt: bases.tileAt, DepthOf: bases.depthOf });
const world = scene(), catalog = new Map(world.buildCatalog.map((item) => [item.key, item]));
bases.knowBases(world.buildCatalog);

/** What blocks on a map, by quarters of a tile: whether one may stand there. */
function ground(map, pieces) {
    const wide = map.width * 4, high = map.height * 4, shut = new Uint8Array(wide * high);
    const block = (box) => { for (let y = Math.max(0, box.y * 4); y < Math.min(high, (box.y + box.height) * 4); y++) for (let x = Math.max(0, box.x * 4); x < Math.min(wide, (box.x + box.width) * 4); x++) shut[y * wide + x] = 1; };
    for (const item of map.decorations) if (!catalog.has(item.definitionKey) && item.blocksMovement) bases.basesOf(item).forEach(block);
    for (const item of pieces) if (item.blocksMovement) bases.basesOf(item).forEach(block);
    for (const building of map.buildings ?? []) (building.collisionRects ?? [building]).forEach(block);
    (map.blockedTiles ?? []).forEach(block);
    return (x, y) => {
        const left = x * 4 + 1, top = y * 4 + 1;
        if (x < 0 || y < 0 || left + 1 >= wide || top + 1 >= high) return false;
        return !shut[top * wide + left] && !shut[top * wide + left + 1] && !shut[(top + 1) * wide + left] && !shut[(top + 1) * wide + left + 1];
    };
}

const WAYS = { down: [0, 0.25], left: [-0.25, 0], right: [0.25, 0], up: [0, -0.25] };
const SPAWN = world.characters.find((one) => one.isLocalPlayer);
let players = 0;

function sides(title, { finger = false, guest = false, bare = false, quiet = false, deeds = false, doors = false }) {
    const who = "@me" + ++players;
    return Both.of(title, (name) => {
        const page = new Page(name), own = scene(), answers = new Answers();
        const side = { page, scene: own, answers, who, map: "1", x: SPAWN.x, y: SPAWN.y, people: [], why: null, live: !guest, next: null, walks: 0, js: name === "js" };
        if (bare) delete own.buildCatalog;
        if (doors) own.maps[0].buildings.forEach((building, n) => { if (n % 3 < 2) delete building.entranceTiles; if (n % 3 === 1) delete building.entranceTile; });
        lay(side, 1280, 800, 180, 96);
        enter(page);
        side.pieces = furniture.makeFurniture(own);
        const maps = new Map(own.maps.map((map) => [map.id, map])), grounds = new Map();
        side.shut = () => grounds.clear();
        const engine = {
            setBuildMode(config) {
                const { definition, moving, Definition, Moving } = config, piece = moving ?? Moving;
                page.say(`setBuildMode ${JSON.stringify(plain(config))} ${(own.buildCatalog ?? []).indexOf(definition ?? Definition)} ${piece ? side.pieces.piece(side.map, piece.id) === piece : ""}`);
            },
            walkable(x, y) {
                side.walks++;
                // A piece nobody gets nearer to than that
                if (side.far && Math.max(side.far.x - x, x - (side.far.x + side.far.width - 1), 0) + Math.max(side.far.y - y, y - (side.far.y + side.far.height - 1), 0) < side.far.least) return false;
                if (!grounds.has(side.map)) grounds.set(side.map, ground(maps.get(side.map), side.pieces.of(side.map)));
                return grounds.get(side.map)(x, y);
            },
            step(direction) {
                page.say("step " + direction);
                // Refused while one is being made
                if (side.next) return false;
                side.next = direction;
                return true;
            },
        };
        const furnish = (question) => { page.say("furnish " + JSON.stringify(question)); return answers.ask(); };
        const sit = (map, id, place) => { page.say("sit " + JSON.stringify([map, id, place])); return answers.ask(); };
        const use = (map, id) => page.say("use " + JSON.stringify([map, id]));
        const kept = (map, piece) => { page.say(`kept ${map} ${piece.id}`); return piece.rooted ? "rooted" : side.why; };
        const run = (piece) => page.say("the deed on " + piece.id);
        const has = (piece) => deeds && piece.id.length % 2 === 0;
        const act = (piece, what) => page.say(`act ${piece.id} ${JSON.stringify(what)}`);
        const changed = () => page.say("change " + (side.objects ? JSON.stringify(side.read()) : ""));
        const canvas = page.$("village-canvas");
        if (side.js) {
            const live = { get people() { return side.people; }, furnish, sit, use };
            side.objects = O.makeObjects({
                engine, scene: own, canvas, furniture: side.pieces, finger, kept, who: () => who, where: () => ({ map: side.map, x: side.x, y: side.y }), server: () => (side.live ? live : null),
                ...(deeds ? { deed: (piece) => (has(piece) ? { label: "Feed", run } : null) } : {}),
                ...(quiet ? {} : { on: { act, change: changed } }),
            });
            side.do = side.objects;
            side.select = (id, map, at) => side.objects.select(id, map, at);
            side.state = () => side.objects.state;
            side.carrying = () => side.objects.carrying;
            side.seats = { at: seats.seatedAt, sits: seats.sits };
        } else {
            const live = { get People() { return side.people; }, Furnish: furnish, Sit: sit, Use: use };
            const options = Object.assign(new V.HandlingOptions(), {
                Engine: engine, Scene: own, Piece: side.pieces.piece, Finger: finger, Kept: kept, Who: () => who, Where: () => ({ map: side.map, x: side.x, y: side.y, f: 0 }), Server: () => (side.live ? live : null),
                ...(deeds ? { Deed: (piece) => (has(piece) ? new V.PieceDeed("Feed", run) : null) } : {}),
                ...(quiet ? {} : { Act: act, Change: changed }),
            });
            // Game has the walker, and tells it of each step and of what moved
            side.walker = options.Walker = new V.Walker(engine, own.maps, options.Where, () => { if (!quiet) changed(); }, () => side.objects.Say(V.Refusals.Sit.Of("far"), true));
            side.objects = new V.Handling(options, new V.PieceBox(canvas));
            side.do = Object.fromEntries([["close", "Close"], ["drop", "Drop"], ["placeOf", "PlaceOf"], ["say", "Say"], ["letGo", "LetGo"], ["put", "Put"], ["again", "Again"], ["stood", "Stood"]]
                .map(([what, called]) => [what, (...all) => side.objects[called](...all)]));
            side.do.walk = (...all) => side.walker.Walk(...all);
            side.do.moved = () => { side.objects.Moved(); side.walker.Moved(); };
            side.do.changed = () => { side.walker.LookAgain(); side.objects.Furnished(); };
            side.select = (id, map, at) => side.objects.Select(id, map, new V.MapClick(at.left, at.top, at.x, at.y, at.size));
            side.state = () => side.objects.State;
            side.carrying = () => side.objects.IsCarrying;
            side.seats = { at: V.Seats.SeatedAt, sits: V.Seats.Sits };
        }
        // The seats keep a clock of their own: asked once an action, not in the middle of one
        side.read = () => ({ state: side.state(), carrying: side.carrying(), sits: side.seats.sits(who) });
        return side;
    });
}
function lay({ page }, wide, high, across, down) {
    page.sizes["village-canvas"] = { width: wide, height: high };
    page.sizes["village-object"] = { offsetWidth: across, offsetHeight: down };
}
const press = (side, what) => side.page.click(side.page.$("village-object-" + what));
/** The step that was asked is made, and the page told; as the engine does. `most`: how many of them. */
async function walk(side, most) {
    for (let n = 0; n < most && side.next; n++) {
        const [dx, dy] = WAYS[side.next];
        side.next = null;
        Object.assign(side, { x: side.x + dx, y: side.y + dy });
        side.do.moved();
        await null;
    }
}
function goTo(side, map, x, y) {
    Object.assign(side, { map, x, y, next: null });
    side.do.drop();
    side.do.moved();
}
/** Somebody furnished: put in the furniture, then told, as host.js does. */
function furnished(side, change) {
    side.pieces.change(change);
    side.shut();
    side.do.changed();
}
const click = (piece, n = 0) => ({ left: 200 + (n * 37) % 900, top: 100 + (n * 53) % 600, x: piece.x + ((n * 3) % 8) / 8 * piece.width, y: piece.y + piece.height - 0.5, size: [16, 32, 41.6, 64][n % 4] });

// --- each kind there is, beside the player: the box, the way to it, what one does ---

const all = await sides("kinds", { deeds: false }), sold = world.buildCatalog.filter((item) => item.seat || item.act), near = { x: SPAWN.x + 3, y: SPAWN.y + 2 };
let sat = 0, used = 0, steps = 0;
for (let n = 0; n < sold.length; n++) {
    const kind = sold[n], id = "k" + n, name = kind.key;
    await all.do(name + " is put", (side) => { goTo(side, "1", SPAWN.x, SPAWN.y); furnished(side, { map: "1", put: [[id, kind.key, near.x, near.y]], gone: n ? ["k" + (n - 1)] : [] }); });
    await all.do(name + " is clicked", (side) => side.select(id, "1", click(side.pieces.piece("1", id), n)));
    await all.do(name + " is used", async (side) => { press(side, "use"); await walk(side, 400); });
    steps += all.last.filter((line) => line.startsWith("step")).length;
    used += all.last.some((line) => line.startsWith("use"));
    if (!kind.seat) continue;
    await all.do(name + " says yes", (side) => side.answers.give({}));
    sat += all.js.state().seat ? 1 : 0;
    for (let place = -1; place < 4; place += 0.5) await same(`${name}, place ${place}`, all.js.do.placeOf("1", id, place), all.cs.do.placeOf("1", id, place));
    await all.do(name + " is clicked by who sits there", (side) => side.select(id, "1", click(side.pieces.piece("1", id), n + 1)));
    await all.do(name + " is left", (side) => press(side, "use"));
    await all.do(name + " is taken", (side) => { side.answers.give({}); side.people = kind.seat.places.map((_, place) => ({ userId: "@" + place, seat: n % 3 || place ? [id, place] : null })); side.select(id, "1", click(side.pieces.piece("1", id), n)); });
    await all.do(name + " is free again", (side) => { side.people = []; side.do.close(); });
}
check("one sat on each seat", sat === sold.filter((item) => item.seat).length, `${sat} of ${sold.filter((item) => item.seat).length}`);
check("one used the rest", used === sold.filter((item) => !item.seat).length, `${used} of ${sold.filter((item) => !item.seat).length}`);
check("one walked", steps > 500, steps + " steps");

// --- each piece of the village as it was built ---

const built = await sides("built", { deeds: true });
let boxes = 0, stand = 0;
for (const map of world.maps) {
    const pieces = built.js.pieces.of(map.id), spawn = map.spawnTile ?? { x: 10, y: 10 };
    await built.do("to map " + map.id, (side) => goTo(side, map.id, spawn.x, spawn.y));
    stand += pieces.length;
    for (let n = 0; n < pieces.length; n++) {
        const id = pieces[n].id;
        await built.do(`map ${map.id}, piece ${id}`, (side) => side.select(id, map.id, click(side.pieces.piece(map.id, id), n)));
        boxes += built.js.state().piece ? 1 : 0;
    }
    for (let n = 0; n < pieces.length; n += Math.ceil(pieces.length / 14)) {
        const id = pieces[n].id;
        await built.do(`map ${map.id}, walk to ${id}`, async (side) => { side.select(id, map.id, click(side.pieces.piece(map.id, id), n)); press(side, "use"); await walk(side, 1700); });
        await built.do(`map ${map.id}, back from ${id}`, (side) => { while (side.answers.waiting.length) side.answers.give({}); goTo(side, map.id, spawn.x, spawn.y); });
    }
}
check("a box opened on each", boxes === stand && stand > 400, `${boxes} of ${stand}`);

// --- what the server says no to ---

/** Why a piece may be kept, as Rights.WhyKept says it: there are words for each. */
const KEPT = ["rooted", "closed", "home", "empty", "parcel"];
const ERRORS = [undefined, "refused", "unknown", "fixed", "outside", "taken", "people", "way", "desk", "loaded", "seated", "full", "parcel", "rooted", "closed", "home", "empty", "free", "lost", "far", "slow down", "not kept", "unreachable", "whatever", "", null];
const no = await sides("no", {});
await no.do("a bench and a table", (side) => furnished(side, { map: "1", put: [["bench", "forest.log.bench.long", near.x, near.y], ["fire", "forest.campfire", near.x, near.y + 2]] }));
for (const error of ERRORS) {
    const answer = error === undefined ? {} : { error }, title = "no: " + error + ", ";
    const at = (side, id) => side.select(id, "1", click(side.pieces.piece("1", id), 3));
    await no.do(title + "sit", async (side) => { goTo(side, "1", SPAWN.x, SPAWN.y); at(side, "bench"); press(side, "use"); await walk(side, 300); side.answers.give(answer); });
    await no.do(title + "again", (side) => { side.do.again(); side.answers.give(answer); });
    await no.do(title + "delete", (side) => { at(side, "bench"); press(side, "delete"); });
    await no.do(title + "delete, answered", (side) => { while (side.answers.waiting.length) side.answers.give(answer); });
    await no.do(title + "why", (side) => { side.why = KEPT.includes(error) ? error : null; at(side, "fire"); side.why = null; side.do.close(); });
    await no.do(title + "move", (side) => { at(side, "fire"); press(side, "move"); side.do.put(4, 5); side.do.put(4, 6); });
    await no.do(title + "move, answered", (side) => side.answers.give(answer));
    await no.do(title + "a while", (side) => side.page.pass(3000));
    await no.do(title + "a long while", (side) => side.page.pass(4600));
    await no.do(title + "let go", (side) => side.page.click(side.page.$("village-hand-cancel")));
    await no.do(title + "no server", (side) => { side.live = false; at(side, "fire"); at(side, "bench"); side.do.put(1, 1); side.live = true; });
    await no.do(title + "the server goes while one carries", (side) => { at(side, "fire"); press(side, "move"); side.live = false; side.do.put(1, 1); });
    await no.do(title + "and comes back", (side) => { side.live = true; side.do.drop(); });
}

// --- what one sits on, carries or has taken from them ---

const own = await sides("own", {}), on = (side, id, what) => { side.select(id, "1", click(side.pieces.piece("1", id), 2)); if (what) press(side, what); };
for (const answer of [{}, { error: "loaded" }, { error: "unknown" }]) for (const what of ["delete", "move"]) {
    const title = `own: ${what}, ${JSON.stringify(answer)}, `, say = (name, act) => own.do(title + name, act);
    await say("a bench", (side) => { goTo(side, "1", SPAWN.x, SPAWN.y); furnished(side, { map: "1", put: [["bench", "forest.log.bench.long", near.x, near.y], ["fire", "forest.campfire", near.x, near.y + 2]] }); });
    await say("on it", async (side) => { on(side, "bench", "use"); await walk(side, 300); });
    await say("sits", (side) => side.answers.give({}));
    check(title + "one sits", !!own.js.state().seat);
    await say("press", (side) => on(side, "bench", what));
    await say("one is up", (side) => side.answers.give({}));
    if (what === "move") await say("put", (side) => { side.do.put(7.25, 8.5); });
    await say("the server answers", (side) => side.answers.give(answer));
    await say("a while", (side) => side.page.pass(5000));
    // The same with a piece one does not sit on
    await say("press the fire", (side) => { side.do.drop(); on(side, "fire", what); });
    if (what === "move") await say("put the fire", (side) => { side.do.put(7.25, 8.5); });
    await say("the server answers for the fire", (side) => side.answers.give(answer));
    await say("nothing is shown", (side) => { side.do.drop(); side.do.close(); for (const one of ["use", "move", "delete"]) press(side, one); });
    await say("the box is left while the server thinks", (side) => { on(side, "fire", "delete"); side.do.close(); });
    await say("and it answers", (side) => side.answers.give(answer));
    await say("somebody moves what one carries", (side) => { on(side, "fire", "move"); furnished(side, { map: "1", put: [["fire", "forest.campfire", 9, 9]] }); });
    await say("somebody takes what one looks at", (side) => { on(side, "fire"); furnished(side, { map: "1", put: [["fire", "forest.campfire", 9, 10]] }); });
    await say("one moves it", (side) => { on(side, "fire", "move"); side.do.put(near.x, near.y + 2); });
    await say("and it is told before the answer", (side) => furnished(side, { map: "1", put: [["fire", "forest.campfire", near.x, near.y + 2]] }));
    await say("which comes", (side) => side.answers.give({}));
    await say("one sits again", async (side) => { on(side, "bench", "use"); await walk(side, 300); });
    await say("and does", (side) => side.answers.give({}));
    await say("the bench moves under them", (side) => furnished(side, { map: "1", put: [["bench", "forest.log.bench.long", near.x + 1, near.y]] }));
    await say("the bench goes", (side) => furnished(side, { map: "1", gone: ["bench"] }));
}
// It is moved, or they leave, while the server hears that they get up to carry it
for (const how of ["moved", "left"]) {
    await own.do(`own, ${how}: a bench`, (side) => { goTo(side, "1", SPAWN.x, SPAWN.y); furnished(side, { map: "1", put: [["bench", "forest.log.bench.long", near.x, near.y]] }); });
    await own.do(`own, ${how}: on it`, async (side) => { on(side, "bench", "use"); await walk(side, 300); });
    await own.do(`own, ${how}: sits`, (side) => side.answers.give({}));
    await own.do(`own, ${how}: lifts it`, (side) => { on(side, "bench", "move"); });
    await own.do(`own, ${how}: meanwhile`, (side) => (how === "moved" ? furnished(side, { map: "1", put: [["bench", "forest.log.bench.long", 9, 9]] }) : goTo(side, "2", 11, 12)));
    await own.do(`own, ${how}: is up`, (side) => side.answers.give({}));
    check(`own, ${how}: nothing in hand`, !own.js.carrying());
}
// As far as one uses it, or sits, and a quarter of a tile further
for (const [key, reach] of [["forest.campfire", 3], ["forest.log.bench.long", 1]]) for (const least of [reach - 0.25, reach, reach + 0.25, reach + 1]) {
    await own.do(`own, ${key} at ${least}: put`, (side) => { goTo(side, "1", SPAWN.x, SPAWN.y); furnished(side, { map: "1", put: [["far", key, near.x + 4, near.y + 1]] }); side.far = { ...side.pieces.piece("1", "far"), least }; });
    await own.do(`own, ${key} at ${least}: used`, async (side) => { on(side, "far", "use"); await walk(side, 400); });
    check(`own, ${key} at ${least}: ${least <= reach ? "in" : "out of"} reach`, own.last.some((line) => /^(use|sit) /.test(line)) === least <= reach);
    await own.do(`own, ${key} at ${least}: over`, (side) => { side.far = null; side.answers.give({}); side.do.drop(); });
}
// Doors: a building of one entrance, one of none said, one of several. They are walked around
const doors = await sides("doors", { doors: true });
for (const building of world.maps[0].buildings) for (const [x, y] of [[-1, 3], [2, 6], [9, 4]]) {
    const at = { x: building.x + x, y: building.y + y, width: 1, height: 1 };
    await doors.do(`doors: around ${building.name} to ${x},${y}`, async (side) => {
        goTo(side, "1", building.x + 4, building.y + 7);
        side.do.walk("1", () => at, 1, () => side.page.say("there"));
        await walk(side, 1700);
    });
}

// --- in any order ---

function pick(random, side) {
    const map = side.scene.maps.find((one) => one.id === side.map), own = side.pieces.of(side.map);
    const close = own.filter((piece) => Math.abs(piece.x - side.x) + Math.abs(piece.y - side.y) < 14), seat = own.filter((piece) => catalog.get(piece.definitionKey).seat);
    const piece = random.of([random.of(close.length ? close : own), random.of(seat.length ? seat : own), random.of(own)]) ?? { id: "none", x: 1, y: 1, width: 1, height: 1 };
    const n = random.below(500), id = piece.id, what = random.below(29);
    switch (what) {
        case 0: case 1: case 2: case 3: case 4: { const at = click(piece, n); return ["click " + id, (s) => s.select(id, s.map, at)]; }
        case 5: { const other = random.of([null, undefined, "nothing", "bench"]); return ["click on " + other, (s) => s.select(other, random.of([s.map]), click(piece, 1))]; }
        case 6: case 7: case 8: return ["use", (s) => press(s, "use")];
        case 9: case 10: { const does = what === 9 ? "move" : "delete", first = random.below(3) > 0, at = click(piece, n); return [`${does} ${first ? id : ""}`, (s) => { if (first) s.select(id, s.map, at); press(s, does); }]; }
        case 11: case 12: case 13: { const many = random.of([1, 3, 1700]); return ["walk " + many, (s) => walk(s, many)]; }
        case 14: case 15: case 16: { const error = random.of([undefined, undefined, undefined, ...ERRORS]), answer = error === undefined ? {} : { error }; return ["answer " + JSON.stringify(answer), (s) => s.answers.give(answer)]; }
        case 17: { const x = random.below(80) / 4, y = random.below(60) / 4; return [`put ${x},${y}`, (s) => { s.do.put(x, y); }]; }
        case 18: { const key = random.of(["Escape", "w"]), box = random.of(["village-canvas", "village-canvas", "village-chat-input", "village-build-kind"]); return [`${key} in ${box}`, (s) => { s.page.key(key, s.page.$(box)); }]; }
        case 19: { const x = Math.min(map.width - 2, random.below(80) / 4), y = Math.min(map.height - 2, random.below(60) / 4), gone = random.below(3) === 0; return [`${id} is ${gone ? "gone" : "moved"}`, (s) => furnished(s, gone ? { map: s.map, gone: [id] } : { map: s.map, put: [[id, piece.definitionKey, x, y]] })]; }
        case 20: { const which = random.below(side.scene.maps.length), to = side.scene.maps[which], at = to.spawnTile ?? { x: 8, y: 8 }; return ["to map " + to.id, (s) => goTo(s, to.id, at.x, at.y)]; }
        case 21: { const people = Array.from({ length: random.below(4) }, (_, i) => ({ userId: "@" + i, seat: random.below(2) ? [random.of([id, random.of(seat)?.id]), random.below(3)] : null })); return ["people " + JSON.stringify(people), (s) => { s.people = structuredClone(people); }]; }
        case 22: { const ms = random.of([100, 2000, 5000]); return ["a while " + ms, (s) => s.page.pass(ms)]; }
        case 23: { const does = random.of(["close", "drop", "letGo", "again", "stood", "changed", "moved"]); return [does, (s) => { s.do[does](); }]; }
        case 25: case 26: case 27: { const at = click(piece, n), many = random.of([1700, 1700, 4]); return [`all the way to ${id}, ${many}`, async (s) => { s.select(id, s.map, at); press(s, "use"); await walk(s, many); }]; }
        case 24: {
            const to = { x: Math.floor(random.below(60) / 4), y: Math.floor(random.below(50) / 4) }, reach = random.of([0.25, 1, 1.25, 3]), times = random.below(3) ? 1e9 : random.below(12);
            return [`walk to ${JSON.stringify(to)} for ${times}`, async (s) => { let left = times; const map = s.map; s.do.walk(map, () => (left-- > 0 ? { ...to, width: 1, height: 1 } : null), reach, (there) => s.page.say("there " + JSON.stringify(there))); await walk(s, 90); }];
        }
        default: {
            const [wide, high, across, down] = random.of([[1280, 800, 180, 96], [390, 700, 300, 120], [320, 200, 310, 190]]), why = random.of([null, null, null, "parcel", "home", "closed"]), live = random.below(6) > 0, words = random.below(2);
            return [`a window ${wide}, ${why}, ${live}`, (s) => { lay(s, wide, high, across, down); s.page.tell("resize"); s.page.fire(s.page.$("village-canvas"), "pointerdown", { pointerId: 1 }); s.why = why; s.live = live; if (words) s.do.say("Some words", wide > 1000); else s.do.say("Other words"); }];
        }
    }
}
const KINDS = [{}, { finger: true }, { guest: true }, { deeds: true }, { quiet: true, deeds: true }, { bare: true }];
const seen = { sit: 0, furnish: 0, "setBuildMode {\"definition": 0, there: 0, "the deed": 0 };
for (let n = 0; n < 60; n++) {
    const both = await sides("chance " + n, KINDS[n % KINDS.length]), random = chance(900 + n);
    for (let step = 0; step < 100; step++) {
        const [name, act] = pick(random, both.js);
        await both.do(`chance ${n} ${step}, ${name}`, act);
        for (const what in seen) seen[what] += both.last.filter((line) => line.startsWith(what)).length;
        // Drawn where they sit, or on the way there
        same(`chance ${n} ${step}, seated`, both.js.seats.at(both.js.who, both.js.map, both.js.x, both.js.y), both.cs.seats.at(both.cs.who, both.cs.map, both.cs.x, both.cs.y));
    }
    same(`chance ${n}, as many places were tried`, both.js.walks, both.cs.walks);
}
for (const what in seen) check(what + " happened", seen[what] > 20, seen[what] + " times");
done("objects");
