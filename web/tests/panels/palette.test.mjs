// palette.js and Builder.cs, with BuildPanel.cs and BuildBar.cs: the panel one builds from, on the page of the
// site and the real scene. It is a canvas in the C#: it is pressed where its parts are, and what it says is
// compared with the elements of the JavaScript. So are the page around it after each action, all that is asked
// of the engine and of the server, and the pictures of the pieces.
import { borrow, check, done, pen, plain, port, same, scene, site } from "../village.mjs";
import { buildWay, builtByPage, builtByPanel } from "../shown.mjs";
import { Answers, Both, chance, enter, Page } from "../fake-page.mjs";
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
        // Whose picture is asked for first, and how often the map is given the keys: the canvas is pressed twice for a kind
        page.apart = ["village-build"]; page.own = ["village-build-open"]; page.unsaid = /^(image |focus village-canvas)/; page.sizes["village-build"] = { clientWidth: 292, clientHeight: 620 };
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
        const changed = () => page.say("change " + (side.palette ? JSON.stringify(side.now()) : ""));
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
            side.panel = new V.BuildPanel(new V.PagePanels(canvas), new V.Skin(() => {}), new V.BuildArt(own, (address, then) => { if (!broken) then({ width: 2560, height: 2560 }); }, () => {}));
            side.palette = new V.Builder(options, side.panel, new V.BuildBar(canvas));
            side.read = () => ({ opened: side.palette.IsOpen, tool: side.palette.Tool, item: side.palette.Item?.Key ?? null });
            side.offer = (may) => side.palette.Offer(may);
            for (const [what, called] of [["open", "Open"], ["close", "Close"], ["refresh", "Refresh"], ["chosen", "Chosen"], ["painted", "Painted"]]) side[what] = (...all) => side.palette[called](...all);
        }
        side.now = side.read;
        side.read = () => ({ ...side.now(), way: buildWay((id) => page.$(id), !side.panel), shown: opened(side) ? shownBy(side) : null });
        return side;
    });
}

const shownBy = (side) => (side.panel ? builtByPanel(side.panel) : builtByPage((id) => side.page.$(id)));
/** Presses it, as a pointer does: an element of the JavaScript, after which host.js gives the map its keys back, or a place on the canvas of the C#. */
function press(side, id, key) {
    if (!side.panel) {
        const one = key.startsWith("tool:") ? side.page.document.querySelectorAll("#village-build [data-tool]").find((one) => one.dataset.tool === key.slice(5)) : key.startsWith("item:") ? items(side)[id] : side.page.$(id);
        if (!one || one.hidden) return;
        side.page.click(one);
        return side.page.$("village-canvas").focus();
    }
    if (!side.panel.PlaceOf(key)) return;
    // Brought in sight first, as by a wheel
    side.panel.Scroll(side.panel.PlaceOf(key)[1] - 500);
    const [x, y] = side.panel.PlaceOf(key), sheet = side.page.$("village-build-sheet");
    for (const type of ["pointermove", "pointerdown", "pointerup", "click"]) side.page.fire(sheet, type, { button: 0, pointerType: "mouse", offsetX: x, offsetY: y });
}
const take = (side, tool) => press(side, null, "tool:" + tool);
/** The things listed: the JavaScript has a button for each, the C# a card. */
/** The button beside the map: that of the C# closes what it opened, as Done does. */
const turn = (side) => {
    if (!side.panel && opened(side)) press(side, "village-build-close", "close"); else side.page.click(side.page.$("village-build-open"));
    // host.js, of every button of the page
    side.page.$("village-canvas").focus();
};
const items = (side) => (side.panel ? side.panel.State.filter((part) => part.key.startsWith("item:")) : side.page.$("village-build-items").children);
const keyOf = (one) => (one.key ? one.key.slice(5) : one.dataset.key);
const choose = (side, n) => { const all = items(side); if (all.length) press(side, n % all.length, "item:" + keyOf(all[n % all.length])); };
const opened = (side) => (side.panel ? side.palette.IsOpen : side.palette.opened), painting = (side) => /^(Paint|Walls)$/.test(side.panel ? side.palette.Tool : side.palette.tool);
/** Neither the kinds nor the search show while one paints, nor anything once it is closed: nobody can use them. */
const looking = (side) => opened(side) && !painting(side);
function kind(side, name) {
    if (!looking(side)) return;
    if (side.panel) { press(side, null, "kind"); press(side, null, "kind:" + name); return; }
    const box = side.page.$("village-build-kind");
    box.value = name; side.page.fire(box, "change"); side.page.$("village-canvas").focus();
}
function search(side, words) {
    if (!looking(side)) return;
    const box = side.page.$("village-build-search");
    box.value = words; side.page.fire(box, "input");
}
const kinds = (side) => (side.panel ? side.palette.Kinds() : side.page.$("village-build-kind").children.map((one) => one.value));
const TOOLS = ["Pan", "Move", "Erase", "Paint", "Walls"];
let drawn = 0, asked = 0;

/** All there is to do, each with its numbers drawn beforehand: the same for both sides. */
function pick(random, side) {
    const what = random.below(23), n = random.below(4000), x = random.below(200) / 4, y = random.below(80) / 4;
    random.below(2);
    // An id of a piece, of a wall, of a house, or of nothing
    const map = side.map, piece = map.decorations[n % map.decorations.length], own = side.pieces.of(map.id), wall = map.decorations.find((one) => one.definitionKey.startsWith("wall:"));
    const id = random.of([piece?.id, own.length ? own[n % own.length].id : null, wall?.id, "house1", null, "w1"]);
    switch (what) {
        case 0: return ["the button", turn];
        case 1: return ["Done", (s) => { if (opened(s)) press(s, "village-build-close", "close"); }];
        case 2: return ["Escape", (s) => { s.page.key("Escape"); }];
        case 3: { const box = random.of(["village-build-search", "village-chat-input", "village-link-room", "village-build-kind", "village-build-items"]); return ["Escape in " + box, (s) => {
            if (/build/.test(box) && !looking(s)) return;
            const at = s.page.$(s.panel && /kind|items/.test(box) ? "village-build-sheet" : box);
            s.page.key("Escape", at); s.page.key("a", at);
        }]; }
        // Without a ground to paint with the JavaScript throws there; the C# has the tool, and nothing in hand
        case 4: case 5: { const tool = random.of(side.scene.paint ? TOOLS : TOOLS.filter((one) => one !== "Paint")); return ["tool " + tool, (s) => { if (opened(s)) take(s, tool); }]; }
        case 6: case 7: case 8: case 9: return ["entry " + n, (s) => { if (opened(s)) choose(s, n); }];
        case 10: { const words = random.of(["", " ", "table", "  OAK ", "chair", "zzz", "red", "e", "wall"]); return ["search " + words, (s) => search(s, words)]; }
        case 11: return ["kind " + n, (s) => { const all = kinds(s); kind(s, all[n % all.length]); }];
        case 12: case 13: case 14: return [`chosen ${x},${y} ${id}`, (s) => { s.chosen(x, y, id); }];
        case 15: { const many = Array.from({ length: 1 + random.below(9) }, () => ({ x: random.below(6), y: random.below(3) })), key = random.of(["", "grass", "floor.oak", "castle.plain"]); return ["painted " + key, (s) => { s.painted(structuredClone(many), key); }]; }
        case 16: case 17: case 18: {
            const error = random.of(ERRORS), count = random.of([0, 1, 1, 2, 7]), more = random.of([undefined, 0, 1, 3]);
            const answer = error === undefined ? {} : { error, ...(error === "pieces" ? { count, ...(more === undefined ? {} : { walls: more }) } : {}) };
            return ["answer " + JSON.stringify(answer), (s) => s.answers.give(answer)];
        }
        case 19: return ["yes, build", (s) => { if (opened(s)) press(s, "village-build-sure", "sure"); }];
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
await say("opened", turn);
await say("closed by it too", turn);
await say("and opened", turn);
await say("opened again", (s) => s.open());
check("the pieces are listed", items(first.js).length > 5, items(first.js).length + " are");
for (const name of ["Everything", "Nature", "Kitchen", "Houses"]) await say("kind " + name, (s) => kind(s, name));
for (let n = 0; n < world.houses.looks.length; n++) for (const answer of [{}, { error: "way" }, { error: "standing" }, { error: "home" }, ...[0, 1, 2].flatMap((count) => [undefined, 0, 1, 2].map((more) => ({ error: "pieces", count, walls: more }))), { error: "pieces" }]) {
    await say(`house ${n} in hand`, (s) => { take(s, "Pan"); choose(s, n); });
    await say(`house ${n} there`, (s) => { s.chosen(40, 20, null); });
    await say(`house ${n} answered ${JSON.stringify(answer)}`, (s) => s.answers.give(answer));
    await say(`house ${n}, yes`, (s) => press(s, "village-build-sure", "sure"));
    await say(`house ${n} stands`, (s) => { while (s.answers.waiting.length) s.answers.give({}); });
}
await say("everything", (s) => kind(s, "Everything"));
for (let n = 0; n < items(first.js).length; n++) await first.do("entry " + n, (s) => { choose(s, n); s.chosen(3.25, 4, null); s.answers.give({}); });
for (const tool of TOOLS) {
    await say(tool, (s) => take(s, tool));
    for (let n = 0; n < (tool === "Paint" || tool === "Walls" ? items(first.js).length : 0); n++) await say(`${tool} ${n}`, (s) => { choose(s, n); s.painted([{ x: 4, y: 2 }, { x: 5, y: 2 }, { x: 4, y: 3 }], keyOf(items(s)[n])); s.answers.give(n % 2 ? { error: "outer" } : {}); });
    for (const error of ERRORS) await say(`${tool}, ${error}`, (s) => {
        const piece = s.pieces.of("1")[3];
        if (tool === "Paint" || tool === "Walls") s.painted([{ x: 4, y: 2 }], "grass");
        else s.chosen(piece.x, piece.y, piece.id);
        s.answers.give(error === undefined ? {} : { error });
    });
}
await say("a wall is removed", (s) => { s.map = s.scene.maps[1]; take(s, "Erase"); s.chosen(1, 1, s.map.decorations.find((one) => one.definitionKey.startsWith("wall:")).id); });
await say("and it was not", (s) => s.answers.give({ error: "outer" }));
await say("a wall is removed again", (s) => { s.chosen(1, 1, s.map.decorations.find((one) => one.definitionKey.startsWith("wall:")).id); });
await say("and it was", (s) => s.answers.give({}));

// What only comes about in a certain order
const late = await sides("late", { lots: 1 }), then = (name, act) => late.do("late, " + name, act);
await then("open", (s) => { s.offer(true); s.open(); });
for (const lots of [0, 1, -1]) {
    await then(`${lots}: Escape in the search, with words then without`, (s) => { search(s, "table"); s.page.key("Escape", s.page.$("village-build-search")); });
    await then(`${lots}: Escape lets go`, (s) => { choose(s, 0); s.page.key("Escape", s.page.$("village-build-search")); });
    await then(`${lots}: Escape leaves`, (s) => { s.page.key("Escape"); });
    await then(`${lots}: in again`, (s) => s.open());
    await then(`${lots}: no longer painted`, (s) => { take(s, "Walls"); s.may = false; s.refresh(); });
    await then(`${lots}: opened where one may not paint`, (s) => { s.close(); s.open(); s.may = true; s.refresh(); });
    await then(`${lots}: a house in hand, then none to build`, (s) => { s.lots = 1; s.refresh(); take(s, "Pan"); choose(s, 0); s.lots = 0; s.refresh(); s.lots = lots; s.refresh(); });
    for (const what of ["chosen", "painted", "wall", "house"]) for (const error of [undefined, "unknown"]) {
        const ask = (s) => {
            s.lots = 1;
            s.refresh();
            const wall = s.scene.maps[1].decorations.find((one) => one.definitionKey.startsWith("wall:"));
            if (what === "chosen") { take(s, "Move"); s.chosen(1, 1, "2"); }
            if (what === "painted") { take(s, "Paint"); s.painted([{ x: 1, y: 1 }], "grass"); }
            if (what === "wall") { s.map = s.scene.maps[1]; take(s, "Erase"); s.chosen(1, 1, wall.id); s.map = s.scene.maps[0]; }
            if (what === "house") { take(s, "Pan"); choose(s, 0); s.chosen(1, 1, null); }
        };
        const answer = error ? { error } : {};
        await then(`${lots}: ${what}, closed before the answer`, (s) => { ask(s); s.close(); });
        await then(`${lots}: ${what}, answered ${error}`, (s) => s.answers.give(answer));
        await then(`${lots}: ${what}, another tool before the answer`, (s) => { s.open(); ask(s); take(s, "Erase"); });
        await then(`${lots}: ${what}, answered ${error} too`, (s) => s.answers.give(answer));
    }
    await then(`${lots}: a house is not removed so`, (s) => { take(s, "Erase"); s.chosen(1, 1, "house1"); });
    await then(`${lots}: nor what is no piece`, (s) => { s.chosen(1, 1, "nothing"); s.chosen(1, 1, null); });
    await then(`${lots}: in a room, then outside`, (s) => { s.close(); s.lots = 0; s.map = s.scene.maps[1]; s.open(); });
    await then(`${lots}: outside again`, (s) => { s.close(); s.lots = lots; s.map = s.scene.maps[0]; s.open(); });
}
const odd = await sides("odd", { odd: true });
await odd.do("odd, open", (s) => { s.offer(true); s.open(); });
await odd.do("odd, walls", (s) => take(s, "Walls"));

// The picture of each: the same cut of the atlas, as large as the page shows it. Of a wall, three tiles from one end to the other
{
    const both = await sides("pictures", { lots: 1 }), art = both.cs.panel._art, square = (choice) => (choice.IsHouse ? Infinity : 56);
    await both.do("pictures, open", (s) => { s.offer(true); s.open(); kind(s, "Everything"); });
    const compared = (what) => {
        const choices = both.cs.palette.Choices(), all = items(both.js);
        for (const [n, choice] of choices.entries()) {
            const [canvas] = all[n].children, size = art.SizeOf(choice, square(choice)), drawn = pen(), name = `${what} ${keyOf(all[n])}: `;
            art.Draw(drawn, choice, 0, 0, square(choice));
            const line = drawn.log.lines.find((one) => one.startsWith("drawImage(")), cut = (one) => /\(([^)]*)\)/.exec(one)?.[1].split(", ") ?? [];
            if (choice.Key === "") { same(name + "a dashed square", { x: 50, y: 50 }, size); check(name + "no picture", !line && canvas.dataset.none === ""); continue; }
            const js = choice.Wall ? [String(canvas.width), String(canvas.height)] : [canvas.style.width, canvas.style.height].map((one) => one.replace("px", ""));
            same(name + "its size", js, cut(line).slice(-2));
            same(name + "said beforehand", js.map(Number), [size.x, size.y]);
            if (!choice.Wall) same(name + "its cut", cut(canvas.log.lines.find((one) => one.startsWith("drawImage("))).slice(1, 5), cut(line).slice(1, 5));
        }
        return choices.length;
    };
    check("each piece and each house", compared("everything") === world.buildCatalog.length + world.houses.looks.length);
    const asked = [], render = V.Walls.RenderRoomWall;
    V.Walls.RenderRoomWall = (ctx, image, ...how) => { asked.push(how); render(ctx, image, ...how); };
    for (const tool of ["Paint", "Walls"]) { await both.do("pictures, " + tool, (s) => take(s, tool)); compared(tool); }
    V.Walls.RenderRoomWall = render;
    const masks = [walls.WALL_EAST, walls.WALL_EAST | walls.WALL_WEST, walls.WALL_WEST];
    same("the tiles of each wall, once", world.buildWallSets.flatMap((set) => masks.map((mask) => [set.originX, set.originY, mask, set.topColor])), asked);
}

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
