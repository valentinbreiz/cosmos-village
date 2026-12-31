// palette.js and Builder.cs, with BuildPanel.cs: the panel one builds from, on the page of the
// site and the real scene. What is compared: the page after each action, all
// that is asked of the engine and of the server, and the pictures of the pieces.
import { borrow, check, done, plain, port, same, scene, site } from "../village.mjs";
import { Answers, Both, chance, enter, Page } from "./page.mjs";
enter(new Page("loading"));
const V = port(), P = await site("palette.js"), paint = await site("paint.js"), furniture = await site("furniture.js"), bases = await site("bases.js");
const atlas = await site("engine/VillageAtlasProtection.js"), walls = await site("engine/VillageWallRendering.js"), tiles = await site("engine/VillageTileRendering.js");
borrow(V.Atlas, { ResolvePreviewImages: async (urls) => new Map(Object.entries(await atlas.resolveVillagePreviewImages(urls))) });
borrow(V.Walls, { RenderRoomWall: walls.renderRoomWall });
borrow(V.Paint, { RowsOf: paint.rowsOf });
same("the walls' numbers", [walls.WALL_EAST, walls.WALL_WEST, walls.ROOM_WALL_SIZE, walls.ROOM_WALL_RISE], [V.Walls.East, V.Walls.West, V.Walls.RoomWallSize, V.Walls.RoomWallRise]);

// The words, one by one
same("NOT_DONE", Object.entries(P.NOT_DONE), V.Refusals.Furnish.Names.map((name) => [name, V.Refusals.Furnish.Of(name)]));
for (const error of [...Object.keys(P.NOT_DONE), "whatever", "", null, undefined]) same("why not: " + error, P.NOT_DONE[error] ?? P.NOT_DONE.unreachable, V.Refusals.Furnish.Of(error));

const world = scene();
// Decoded once for both: who asks first is no difference between them
await atlas.resolveVillagePreviewImages([world.buildCatalogImageUrl]);
bases.knowBases(world.buildCatalog);
const ERRORS = [undefined, "refused", "unknown", "fixed", "outside", "taken", "people", "way", "desk", "loaded", "seated", "full", "parcel", "rooted", "closed", "home", "empty", "free", "lost", "slow down", "not kept", "unreachable", "house", "standing", "long", "outer", "manager", "whatever", "", null, "pieces"];

function sides(title, { finger = false, bare = false, broken = false, lots = 0, quiet = false, odd = false }) {
    return Both.of(title, (name) => {
        const page = new Page(name), own = scene(), answers = new Answers(), side = { page, scene: own, answers, lots, may: true, map: own.maps[0] };
        page.images = () => ({ width: 2560, height: 2560, broken });
        if (bare) for (const key of ["buildCatalog", "buildWallSets", "paint", "buildCatalogImageUrl"]) delete own[key];
        // No picture of the pieces, no colour of a wall, no nature
        if (odd) {
            own.buildCatalog = own.buildCatalog.filter((item) => item.category === "Kitchen" || item.category === "Office");
            own.buildCatalogImageUrl = null;
            own.buildWallSets.forEach((set, n) => { set.topColor = [undefined, "", "#123456"][n % 3]; });
        }
        enter(page);
        const pieces = furniture.makeFurniture(own), painted = paint.makePaint(own, tiles, walls);
        side.pieces = pieces;
        const looks = own.houses.looks, asked = (what) => (question) => { page.say(what + " " + JSON.stringify(question)); return answers.ask(); };
        const engine = {
            setBuildMode(config) {
                const { definition, wallSet } = Object.fromEntries(Object.entries(config).map(([key, value]) => [key[0].toLowerCase() + key.slice(1), value]));
                // The very object of the scene, not one that looks like it
                const which = [(own.buildCatalog ?? []).indexOf(definition), looks.indexOf(definition), (own.buildWallSets ?? []).indexOf(wallSet)];
                page.say("setBuildMode " + JSON.stringify(plain(config)) + " " + which + " " + (definition ? Object.keys(definition) : ""));
            },
        };
        const houses = () => (side.lots < 0 ? looks.slice(0, 1) : side.lots ? looks : []);
        const has = pieces.has, isHouse = (id) => id.startsWith("house");
        const changed = () => page.say("change " + (side.palette ? JSON.stringify(side.read()) : ""));
        const canvas = page.$("village-canvas");
        if (name === "js") {
            side.palette = P.makePalette({
                engine, scene: own, canvas, finger, has, houses, isHouse, where: () => ({ id: side.map.id, outdoors: side.map.mapKind === "Outdoor" }),
                ask: asked("furnish"), build: asked("build"),
                paint: { grounds: painted.grounds, wall: painted.wall, may: () => side.may, ask: asked("paint") },
                ...(quiet ? {} : { on: { change: changed } }),
            });
            side.read = () => ({ opened: side.palette.opened, tool: side.palette.tool, item: side.palette.item });
            side.offer = (may) => side.palette.offer(may);
            for (const what of ["open", "close", "refresh", "chosen", "painted"]) side[what] = side.palette[what];
        } else {
            const live = { Furnish: asked("furnish"), Build: asked("build"), Paint: asked("paint") };
            const options = Object.assign(new V.BuilderOptions(), {
                Engine: engine, Scene: own, Finger: finger, Has: has, Houses: houses, IsHouse: isHouse, Where: () => side.map, Server: () => live,
                Grounds: painted.grounds, Wall: painted.wall, MayPaint: () => side.may,
                ...(quiet ? {} : { Change: changed }),
            });
            side.palette = new V.Builder(options, new V.BuildPanel(canvas, own));
            side.read = () => ({ opened: side.palette.IsOpen, tool: side.palette.Tool, item: side.palette.Item?.Key ?? null });
            side.offer = (may) => side.palette.Offer(may);
            for (const [what, called] of [["open", "Open"], ["close", "Close"], ["refresh", "Refresh"], ["chosen", "Chosen"], ["painted", "Painted"]]) side[what] = (...all) => side.palette[called](...all);
        }
        return side;
    });
}

const button = (side, tool) => side.page.document.querySelectorAll("#village-build [data-tool]").find((one) => one.dataset.tool === tool);
const items = (side) => side.page.$("village-build-items").children;
const TOOLS = ["Pan", "Move", "Erase", "Paint", "Walls"];
let drawn = 0, asked = 0;

/** All there is to do, each with its numbers drawn beforehand: the same for both sides. */
function pick(random, side) {
    const what = random.below(23), n = random.below(4000), x = random.below(200) / 4, y = random.below(80) / 4, detail = random.below(2);
    // An id of a piece, of a wall, of a house, or of nothing
    const map = side.map, piece = map.decorations[n % map.decorations.length], own = side.pieces.of(map.id), wall = map.decorations.find((one) => one.definitionKey.startsWith("wall:"));
    const id = random.of([piece?.id, own.length ? own[n % own.length].id : null, wall?.id, "house1", null, "w1"]);
    switch (what) {
        case 0: return ["the button", (s) => s.page.click(s.page.$("village-build-open"))];
        case 1: return ["Done", (s) => s.page.click(s.page.$("village-build-close"))];
        case 2: return ["Escape", (s) => { s.page.key("Escape"); }];
        case 3: { const box = random.of(["village-build-search", "village-chat-input", "village-link-room", "village-build-kind", "village-build-items"]); return ["Escape in " + box, (s) => { s.page.key("Escape", s.page.$(box)); s.page.key("a", s.page.$(box)); }]; }
        // Without a ground to paint with the JavaScript throws there; the C# has the tool, and nothing in hand
        case 4: case 5: { const tool = random.of(side.scene.paint ? TOOLS : TOOLS.filter((one) => one !== "Paint")); return ["tool " + tool, (s) => s.page.click(button(s, tool), detail)]; }
        case 6: case 7: case 8: case 9: return ["entry " + n, (s) => { const all = items(s); if (all.length) s.page.click(all[n % all.length], detail); }];
        case 10: { const words = random.of(["", " ", "table", "  OAK ", "chair", "zzz", "red", "e", "wall"]); return ["search " + words, (s) => { s.page.$("village-build-search").value = words; s.page.fire(s.page.$("village-build-search"), "input"); }]; }
        case 11: return ["kind " + n, (s) => { const box = s.page.$("village-build-kind"), all = box.children; if (all.length) box.value = all[n % all.length].value; s.page.fire(box, "change"); }];
        case 12: case 13: case 14: return [`chosen ${x},${y} ${id}`, (s) => { s.chosen(x, y, id); }];
        case 15: { const many = Array.from({ length: 1 + random.below(9) }, () => ({ x: random.below(6), y: random.below(3) })), key = random.of(["", "grass", "floor.oak", "castle.plain"]); return ["painted " + key, (s) => { s.painted(structuredClone(many), key); }]; }
        case 16: case 17: case 18: {
            const error = random.of(ERRORS), count = random.of([0, 1, 1, 2, 7]), more = random.of([undefined, 0, 1, 3]);
            const answer = error === undefined ? {} : { error, ...(error === "pieces" ? { count, ...(more === undefined ? {} : { walls: more }) } : {}) };
            return ["answer " + JSON.stringify(answer), (s) => s.answers.give(answer)];
        }
        case 19: return ["yes, build", (s) => s.page.click(s.page.$("village-build-sure"))];
        case 20: { const now = random.of([0, 1, -1]), may = random.below(4) > 0; return [`houses ${now}, paint ${may}`, (s) => { s.lots = now; s.may = may; s.refresh(); }]; }
        case 21: { const which = random.below(side.scene.maps.length); return ["to map " + which, (s) => { s.map = s.scene.maps[which]; }]; }
        default: { const may = random.below(5) > 0; return ["offer " + may, (s) => { s.offer(may); if (may) s.open(); else s.close(); }]; }
    }
}

// Once through each thing, in the order one would
const first = await sides("once", { lots: 1 });
const say = (name, act) => first.do("once, " + name, act);
await say("nothing offered", (s) => { s.open(); s.chosen(1, 1, "2"); s.painted([{ x: 1, y: 1 }], "grass"); s.refresh(); });
await say("offered", (s) => s.offer(true));
await say("opened", (s) => s.page.click(s.page.$("village-build-open")));
await say("opened again", (s) => s.open());
check("the pieces are listed", items(first.js).length > 5, items(first.js).length + " are");
for (const kind of ["Everything", "Nature", "Kitchen", "Houses"]) await say("kind " + kind, (s) => { s.page.$("village-build-kind").value = kind; s.page.fire(s.page.$("village-build-kind"), "change"); });
for (let n = 0; n < world.houses.looks.length; n++) for (const answer of [{}, { error: "way" }, { error: "standing" }, { error: "home" }, ...[0, 1, 2].flatMap((count) => [undefined, 0, 1, 2].map((more) => ({ error: "pieces", count, walls: more }))), { error: "pieces" }]) {
    await say(`house ${n} in hand`, (s) => { s.page.click(button(s, "Pan")); s.page.click(items(s)[n]); });
    await say(`house ${n} there`, (s) => { s.chosen(40, 20, null); });
    await say(`house ${n} answered ${JSON.stringify(answer)}`, (s) => s.answers.give(answer));
    await say(`house ${n}, yes`, (s) => s.page.click(s.page.$("village-build-sure")));
    await say(`house ${n} stands`, (s) => { while (s.answers.waiting.length) s.answers.give({}); });
}
await say("everything", (s) => { s.page.$("village-build-kind").value = "Everything"; s.page.fire(s.page.$("village-build-kind"), "change"); });
for (let n = 0; n < items(first.js).length; n++) await first.do("entry " + n, (s) => { s.page.click(items(s)[n]); s.chosen(3.25, 4, null); s.answers.give({}); });
for (const tool of TOOLS) {
    await say(tool, (s) => s.page.click(button(s, tool)));
    for (let n = 0; n < (tool === "Paint" || tool === "Walls" ? items(first.js).length : 0); n++) await say(`${tool} ${n}`, (s) => { s.page.click(items(s)[n]); s.painted([{ x: 4, y: 2 }, { x: 5, y: 2 }, { x: 4, y: 3 }], items(s)[n].dataset.key); s.answers.give(n % 2 ? { error: "outer" } : {}); });
    for (const error of ERRORS) await say(`${tool}, ${error}`, (s) => {
        const piece = s.pieces.of("1")[3];
        if (tool === "Paint" || tool === "Walls") s.painted([{ x: 4, y: 2 }], "grass");
        else s.chosen(piece.x, piece.y, piece.id);
        s.answers.give(error === undefined ? {} : { error });
    });
}
await say("a wall is removed", (s) => { s.map = s.scene.maps[1]; s.page.click(button(s, "Erase")); s.chosen(1, 1, s.map.decorations.find((one) => one.definitionKey.startsWith("wall:")).id); });
await say("and it was not", (s) => s.answers.give({ error: "outer" }));
await say("a wall is removed again", (s) => { s.chosen(1, 1, s.map.decorations.find((one) => one.definitionKey.startsWith("wall:")).id); });
await say("and it was", (s) => s.answers.give({}));

// What only comes about in a certain order
const late = await sides("late", { lots: 1 }), then = (name, act) => late.do("late, " + name, act), search = (side, words) => { side.page.$("village-build-search").value = words; side.page.fire(side.page.$("village-build-search"), "input"); };
await then("open", (s) => { s.offer(true); s.open(); });
for (const lots of [0, 1, -1]) {
    await then(`${lots}: Escape in the search, with words then without`, (s) => { search(s, "table"); s.page.key("Escape", s.page.$("village-build-search")); });
    await then(`${lots}: Escape lets go`, (s) => { s.page.click(items(s)[0]); s.page.key("Escape", s.page.$("village-build-search")); });
    await then(`${lots}: Escape leaves`, (s) => { s.page.key("Escape"); });
    await then(`${lots}: in again`, (s) => s.open());
    await then(`${lots}: no longer painted`, (s) => { s.page.click(button(s, "Walls")); s.may = false; s.refresh(); });
    await then(`${lots}: opened where one may not paint`, (s) => { s.close(); s.open(); s.may = true; s.refresh(); });
    await then(`${lots}: a house in hand, then none to build`, (s) => { s.lots = 1; s.refresh(); s.page.click(button(s, "Pan")); s.page.click(items(s)[0]); s.lots = 0; s.refresh(); s.lots = lots; s.refresh(); });
    for (const what of ["chosen", "painted", "wall", "house"]) for (const error of [undefined, "unknown"]) {
        const ask = (s) => {
            s.lots = 1;
            s.refresh();
            const wall = s.scene.maps[1].decorations.find((one) => one.definitionKey.startsWith("wall:"));
            if (what === "chosen") { s.page.click(button(s, "Move")); s.chosen(1, 1, "2"); }
            if (what === "painted") { s.page.click(button(s, "Paint")); s.painted([{ x: 1, y: 1 }], "grass"); }
            if (what === "wall") { s.map = s.scene.maps[1]; s.page.click(button(s, "Erase")); s.chosen(1, 1, wall.id); s.map = s.scene.maps[0]; }
            if (what === "house") { s.page.click(button(s, "Pan")); s.page.click(items(s)[0]); s.chosen(1, 1, null); }
        };
        const answer = error ? { error } : {};
        await then(`${lots}: ${what}, closed before the answer`, (s) => { ask(s); s.close(); });
        await then(`${lots}: ${what}, answered ${error}`, (s) => s.answers.give(answer));
        await then(`${lots}: ${what}, another tool before the answer`, (s) => { s.open(); ask(s); s.page.click(button(s, "Erase")); });
        await then(`${lots}: ${what}, answered ${error} too`, (s) => s.answers.give(answer));
    }
    await then(`${lots}: a house is not removed so`, (s) => { s.page.click(button(s, "Erase")); s.chosen(1, 1, "house1"); });
    await then(`${lots}: nor what is no piece`, (s) => { s.chosen(1, 1, "nothing"); s.chosen(1, 1, null); });
    await then(`${lots}: in a room, then outside`, (s) => { s.close(); s.lots = 0; s.map = s.scene.maps[1]; s.open(); });
    await then(`${lots}: outside again`, (s) => { s.close(); s.lots = lots; s.map = s.scene.maps[0]; s.open(); });
}
const odd = await sides("odd", { odd: true });
await odd.do("odd, open", (s) => { s.offer(true); s.open(); });
await odd.do("odd, walls", (s) => s.page.click(button(s, "Walls")));

const KINDS = [{}, { finger: true }, { lots: 1 }, { broken: true, lots: 1 }, { bare: true }, { quiet: true, lots: -1 }, { odd: true }];
for (let n = 0; n < 42; n++) {
    const both = await sides("chance " + n, KINDS[n % KINDS.length]), random = chance(500 + n);
    await both.do(`chance ${n}, open`, (s) => { s.offer(true); s.open(); });
    for (let step = 0; step < 90; step++) {
        const [name, act] = !both.js.palette.opened && random.below(3) ? ["open again", (s) => { s.offer(true); s.open(); }] : pick(random, both.js);
        await both.do(`chance ${n} ${step}, ${name}`, act);
        asked += both.last.filter((line) => /^(furnish|build|paint) /.test(line)).length;
    }
    drawn += items(both.js).length;
}
check("the server was asked", asked > 150, asked + " times");
check("some lists were left open", drawn > 300, drawn + " entries");
done("palette");
