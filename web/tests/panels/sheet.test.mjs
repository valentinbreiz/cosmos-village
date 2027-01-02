// The panels the game draws itself (game/Ui): the JavaScript of the site has none, so what is right is said here. A bag, then
// build mode, with every size of screen: all of it in sight and nothing over anything else, each part met by a pointer and
// reached by a stick. And what a stick points at on the map (Aim).
//     BUNDLE=out.js node sheet.test.mjs
import { check, done, pen, port, scene } from "../village.mjs";
globalThis.document.baseURI = "https://a.page/village/";
const pictures = [];
globalThis.Image = class { constructor() { this.width = this.naturalWidth = 34; this.height = this.naturalHeight = 34; pictures.push(this); } };
const V = port(), BOOK = scene().items;
V.Items.Know(BOOK);

/** That object under the names the C# calls an interface by. */
const as = (type, one) => { for (const name of ["Show", "Hide", "Stick", "Serve", "Draw", "TakeKey", "UseKey"]) if (name in one) Object.defineProperty(one, `Village$${type}$${name}`, { get: () => (typeof one[name] === "function" ? one[name].bind(one) : one[name]) }); return one; };
/** A stage that shows nothing: what is asked of it, and the pen the panel is drawn with. */
class Stage {
    shown = 0; hidden = 0; Stick = null; ctx = pen();
    constructor(wide, high, fills = false) { Object.assign(this, { wide, high, fills }); }
    Show(panel) { this.shown++; panel.Fit(this.ctx, this.wide, this.high, this.fills); }
    Hide() { this.hidden++; }
}
/** A bag with that in it, open on a screen that large. The server says yes to all of it at once. */
function open(wide, high, bag, on = {}, fills = false) {
    const stage = as("IPanelStage", new Stage(wide, high, fills)), asked = [], panel = new V.BagPanel(stage, new V.Skin(() => panel?.Draw()));
    const hand = as("IHandView", { TakeKey: "A", UseKey: "A", Serve() {}, Draw() {} });
    const keeper = new V.BagKeeper(Object.assign(new V.BagOptions(), { Room: BOOK.room, Where: () => ({ map: "1", x: 5, y: 5, f: 0 }), Ask: (what) => { asked.push(what); return new Promise(() => {}); }, Walk() {}, Say() {}, Free: () => true, Pieces: () => [] }), panel, hand);
    keeper.Offer(true);
    keeper.Know({ bag, on });
    keeper.Open();
    return { stage, asked, panel, keeper, state: () => panel.State, at: (key) => panel.PlaceOf(key), one: (key) => panel.State.find((part) => part.key === key) };
}
const KEYS = BOOK.kinds.map((kind) => kind.key), FULL = Object.fromEntries(KEYS.slice(0, BOOK.room).map((key, n) => [key, [1, 7, 99][n % 3]])), WORN = { hand: "rod", head: "hat.chef", face: "glasses" };
const click = (it, key) => { const [x, y] = it.at(key); it.panel.Hover(x, y); it.panel.Down(x, y); it.panel.Up(x, y); };
const inside = (it) => it.state().filter((part) => { const [x, y] = it.at(part.key); return x < 0 || x > it.panel.Width || y < 10 || y > it.panel.Height - 10; }).map((part) => part.key);

// --- every screen there is ---

const SCREENS = { "a page": [292, 708, true], "a page, over its bar": [764, 236, true], "a phone": [374, 422, true], "a phone, sideways": [744, 180, true], "a 3DS": [396, 236], "a Vita": [476, 268], "a Switch": [636, 356] };
for (const [name, [wide, high, fills]] of Object.entries(SCREENS)) {
    const it = open(wide, high, FULL, WORN, fills), handheld = !fills;
    check(name + ": no larger than its room", it.panel.Width <= wide && it.panel.Height <= high, `${it.panel.Width} x ${it.panel.Height}`);
    let hidden = 0;
    for (const [where, key] of [...Object.keys(FULL).map((key) => ["thing:" + key, key]), ...Object.entries(WORN).map(([slot, key]) => ["on:" + slot, key])]) {
        // Brought in sight, where not all of it is
        const at = it.at(where);
        if (at[1] > it.panel.Height - 40 || at[1] < 40) it.panel.Scroll(at[1] - it.panel.Height / 2);
        click(it, where);
        check(`${name}: ${where} is chosen`, it.one(where).on && it.keeper.Chosen?.key === key, JSON.stringify(it.keeper.Chosen));
        check(`${name}: ${where} is named`, it.one("name").words === BOOK.kinds.find((kind) => kind.key === key).name);
        const out = inside(it);
        hidden = Math.max(hidden, out.length);
        if (process.env.SHOW && out.length) console.log(name, where, out.join(), it.at(out[0])[1], it.panel.Height, it.one("hint").words, it.state().slice(-4).map((part) => part.words).join(" | "));
    }
    if (handheld || name.startsWith("a page")) check(name + ": all of it is seen at once", hidden === 0, hidden + " parts are not");
    // Nothing over anything else
    const boxes = it.state().map((part) => [part.key, ...it.at(part.key)]);
    for (const [n, [a, ax, ay]] of boxes.entries()) for (const [b, bx, by] of boxes.slice(n + 1)) if (Math.abs(ax - bx) < 20 && Math.abs(ay - by) < 14) check(`${name}: ${a} beside ${b}`, false, `${ax},${ay} ${bx},${by}`);
}

// Wide and low, as over the bar of the page: ten across at their own size, rather than five of small ones. A 3DS keeps its five
for (const [name, across, high] of [["a page, over its bar", 10, 48], ["a 3DS", 5, 34]]) {
    const it = open(...SCREENS[name].slice(0, 2), FULL, {}, SCREENS[name][2]), [first, second, last, next] = [0, 1, across - 1, across].map((n) => it.at("thing:" + Object.keys(FULL)[n]));
    check(`${name}: ${across} across`, last[1] === first[1] && next[1] > first[1] && next[0] === first[0], [first, last, next].join(" "));
    check(`${name}: each ${high} high`, next[1] - first[1] >= high && next[1] - first[1] < high + 8 && second[0] - first[0] >= high, next[1] - first[1]);
}

// --- the pointer ---

{
    const it = open(292, 708, { apple: 3, stick: 1 }, {}, true);
    check("nothing chosen, nothing to do", !it.one("use") && !it.one("lay") && it.one("name").words === "Choose something");
    click(it, "thing:apple");
    check("what one can do with three", ["use", "hold", "lay", "every"].every((key) => it.one(key)) && it.one("every").words === "Lay all 3 down");
    let [x, y] = it.at("lay");
    it.panel.Down(x, y); [x, y] = it.at("hold"); it.panel.Hover(x, y); it.panel.Up(x, y);
    check("down on one and up on another presses neither", it.asked.length === 0);
    [x, y] = it.at("lay"); it.panel.Down(x, y); [x, y] = it.at("hold"); it.panel.Drop(x, y); it.panel.Up(x, y);
    check("nor with a finger", it.asked.length === 0);
    click(it, "lay");
    check("a press asks the server", it.asked.length === 1 && it.asked[0].do === "lay" && it.asked[0].key === "apple");
    check("and waits for it", ["use", "hold", "lay", "every"].every((key) => it.one(key).off));
    let pressed = 0;
    it.keeper.LayEvery = () => { pressed++; };
    it.keeper.Draw();
    click(it, "every");
    check("nothing more is asked meanwhile", it.asked.length === 1 && pressed === 0);
    const shown = it.stage.shown;
    click(it, "close");
    check("closed, and drawn no more", !it.keeper.IsOpen && it.stage.hidden >= 1 && it.stage.shown === shown + 2, `${it.stage.shown - shown} times`);
}

// --- what is too high for the screen ---

{
    const it = open(292, 260, FULL, {}, true), top = it.at("close")[1];
    check("not all of it is seen", inside(it).length > 0);
    it.panel.Down(100, 200); it.panel.Hover(100, 197);
    check("a finger that hardly moves moves nothing", it.at("close")[1] === top);
    it.panel.Hover(100, 120);
    check("a finger drags it", it.at("close")[1] === top - 80);
    it.panel.Up(100, 120);
    check("and presses nothing", it.keeper.Chosen === null);
    it.panel.Scroll(100000);
    check("to its end and no further", it.at("lay") === null && it.at("hint")[1] < 260 && it.at("hint")[1] > 180, it.at("hint").join());
    it.panel.Scroll(-100000);
    check("and back", it.at("close")[1] === top);
}

{
    // Down to the end of it by the stick and up again, on a screen where little is seen at once
    const it = open(292, 170, FULL, WORN, true), seen = () => { const part = it.state().find((one) => one.press && one.words === it.panel.WordsOn); return it.at(part.key)[1]; };
    it.panel.Begin();
    for (const [way, times] of [[1, 8], [-1, 8]]) for (let n = 0; n < times; n++) { it.panel.Move(0, way); check(`step ${n}, ${way > 0 ? "down" : "up"}: in sight`, seen() >= 14 && seen() <= it.panel.Height - 16, it.panel.WordsOn + " " + seen()); }
}

// --- the stick, on each console ---

for (const [name, [wide, high, fills]] of Object.entries(SCREENS)) {
    const it = open(wide, high, FULL, WORN, fills), keys = Object.keys(FULL);
    it.panel.Begin();
    check(name + ": one begins on the first thing", it.keeper.Chosen?.key === keys[0]);
    // From wherever one is, by single steps, to each part that can be pressed
    const seen = new Set(), wanted = it.state().filter((part) => part.press).map((part) => part.key), queue = [[]];
    const play = (steps) => { const one = open(wide, high, FULL, WORN, fills); one.panel.Begin(); for (const step of steps) if (step === "yes") one.panel.Yes(); else one.panel.Move(...step); return one; };
    while (queue.length && !wanted.every((key) => seen.has(key))) {
        const steps = queue.shift(), one = play(steps), words = one.panel.WordsOn;
        const now = one.state().find((part) => part.press && part.words === words)?.key;
        if (seen.has(now)) continue;
        seen.add(now);
        const [, y] = one.at(now);
        check(`${name}: ${now} is brought in sight`, y >= 10 && y <= one.panel.Height - 10, String(y));
        for (const way of [[1, 0], [-1, 0], [0, 1], [0, -1], ...(now === "thing:" + keys[0] ? ["yes"] : [])]) queue.push([...steps, way]);
    }
    check(name + ": the stick goes everywhere", wanted.every((key) => seen.has(key)), wanted.filter((key) => !seen.has(key)).join());
}
{
    // What one held is gone from the bag: one is on the thing that took its place, and not on what closes it
    const it = open(396, 236, { apple: 3, stick: 1, rope: 1 }, {});
    it.panel.Begin(); it.panel.Move(1, 0); it.panel.Yes(); it.panel.Move(1, 0);
    check("beside what it is used for, holding it", it.panel.WordsOn === "Hold", it.panel.WordsOn);
    it.panel.Yes();
    check("is asked", it.asked.length === 1 && it.asked[0].do === "wear" && it.asked[0].key === "stick");
    it.keeper.Know({ bag: { apple: 3, rope: 1 }, on: { hand: "stick" } });
    check("then one is where it was", it.panel.WordsOn === "Rope", it.panel.WordsOn);
}
{
    const it = open(396, 236, { apple: 3 }, {});
    it.panel.Move(0, 0);
    check("a thing is chosen as one comes to it", it.keeper.Chosen?.key === "apple" && it.asked.length === 0);
    it.panel.Yes();
    check("yes leads to what it does", it.panel.WordsOn === "Eat" && it.asked.length === 0);
    it.panel.Yes();
    check("and yes again does it", it.asked.length === 1 && it.asked[0].do === "use");
    it.keeper.Know({ bag: {}, on: {} });
    check("the last one gone, one is on what is left", it.panel.WordsOn === "Close", it.panel.WordsOn);
    it.panel.Yes();
    check("which closes it", !it.keeper.IsOpen);
    it.keeper.Open(); it.panel.Down(5, 5); it.panel.Up(5, 5);
    check("a pointer takes the line around it away", it.panel.WordsOn === "");
}

// --- its pictures ---

{
    const it = open(292, 708, { apple: 1 }, {}, true), before = it.stage.shown;
    for (const one of pictures.slice(-11)) one.onload();
    check("drawn again as each picture comes", it.stage.shown === before + 11);
    it.stage.ctx.log.lines.length = 0;
    it.panel.DrawOn(it.stage.ctx);
    const lines = it.stage.ctx.log.lines;
    check("a frame is nine pieces", lines.filter((line) => line.startsWith("drawImage")).length >= 9 * 25, lines.length + " lines");
    check("nothing is drawn past it", lines.filter((line) => line.startsWith("clip")).length === 0);
}
// --- build mode ---

const WORLD = scene(), PLACE = { "a page": [292, 620, true], "a phone": [374, 388, true], "a phone, sideways": [292, 298, true], "a 3DS": [396, 236], "a Vita": [476, 268], "a Switch": [636, 356] };
const STICK = Object.assign(new V.Stick(), { Yes: "A", No: "B", Area: "Y" });
/** Build mode, open on a screen that large. The engine writes down what is asked of it, and has a piece in hand when `carries` says so. */
function build(wide, high, { fills = false, steered = !fills, lots = false, paint = true, kind = "Outdoor" } = {}) {
    const stage = as("IPanelStage", Object.assign(new Stage(wide, high, fills), { Stick: steered ? STICK : null })), said = [], asked = [], waiting = [], own = scene();
    const ask = (what) => (question) => { asked.push([what, question]); return new Promise((then) => waiting.push(then)); };
    const it = { stage, said, asked, may: paint, lots, middle: null, own };
    const engine = {
        Carried: null, setBuildMode: (config) => { said.push(["mode", config.Tool, config.SelectionKey, config.Enabled]); it.middle = config.Definition?.footprintWidth && !config.Definition.house && config.Tool === "Furnish" ? { x: config.Definition.footprintWidth / 2, y: 0.5 } : null; engine.Carried = null; },
        MiddleHeld: () => it.middle, PointAt: (x, y) => said.push(["at", x, y]), PointDown: (area) => said.push(["down", area]), PointUp: () => { said.push(["up"]); it.up?.(engine); }, LookFurther: (x, y) => said.push(["look", x, y]),
    };
    const tabs = new V.Tabs(), map = { ...own.maps[0], mapKind: kind, plots: own.maps[0].plots.map((plot, n) => (n ? plot : { ...plot, claimable: true, isOwnedByLocalMember: true })) };
    it.plot = map.plots[0];
    const panel = it.panel = new V.BuildPanel(stage, new V.Skin(() => {}), new V.BuildArt(own, () => {}, () => {}), tabs);
    it.builder = new V.Builder(Object.assign(new V.BuilderOptions(), {
        Engine: engine, Scene: own, Stick: stage.Stick, Has: () => true, Houses: () => (it.lots ? own.houses.looks : []), IsHouse: () => false, Where: () => map, Here: () => ({ map: map.id, x: 5.5, y: 6, f: 0 }),
        Server: () => ({ Furnish: ask("furnish"), Build: ask("build"), Paint: ask("paint") }), Grounds: own.paint.ground?.map?.((one) => one) ?? [], Wall: () => null, MayPaint: () => it.may,
    }), panel);
    it.answer = async (what) => { waiting.shift()?.(what); await new Promise((then) => setTimeout(then)); };
    tabs.Add("bag", "Bag", () => true, () => said.push(["bag"])); tabs.Add("build", "Build", () => it.builder.IsThere, () => it.builder.Open());
    it.tabs = tabs; it.engine = engine;
    it.builder.Offer(true); it.builder.Open();
    return Object.assign(it, { state: () => panel.State, at: (key) => panel.PlaceOf(key), one: (key) => panel.State.find((part) => part.key === key) });
}
/** Presses it, brought in sight first where it rolls. */
const touch = (it, key) => { const at = it.at(key); if (at[1] > it.panel.Height - 30 || at[1] < 30) it.panel.Scroll(at[1] - it.panel.Height / 2); click(it, key); };
const seenIn = (it, key) => { const [x, y] = it.at(key); return x > 0 && x < it.panel.Width && y > 8 && y < it.panel.Height - 8; };
const STILL = ["close", "tool:Pan", "tool:Move", "tool:Erase", "tool:Paint", "tool:Walls", "note", "kind"];
const first = (it) => it.state().find((part) => part.key.startsWith("item:"));

for (const [name, [wide, high, fills]] of Object.entries(PLACE)) {
    const it = build(wide, high, { fills }), small = name === "a phone, sideways", items = () => it.state().filter((part) => part.key.startsWith("item:"));
    check(`${name}: build mode takes all the height it has`, it.panel.Width <= wide && it.panel.Height === high, `${it.panel.Width} x ${it.panel.Height}`);
    check(`${name}: the tools and what one does next are seen`, STILL.every((key) => seenIn(it, key)), STILL.filter((key) => !seenIn(it, key)).join());
    const many = items().filter((part) => seenIn(it, part.key)).length;
    check(`${name}: some pieces are seen`, many >= (fills ? 2 : 19), String(many));
    // Nothing over anything else, of what is in sight
    const boxes = it.state().filter((part) => part.words && seenIn(it, part.key)).map((part) => [part.key, ...it.at(part.key)]);
    for (const [n, [a, ax, ay]] of boxes.entries()) for (const [b, bx, by] of boxes.slice(n + 1)) if (Math.abs(ax - bx) < 16 && Math.abs(ay - by) < 14) check(`${name}: ${a} beside ${b}`, false, `${ax},${ay} ${bx},${by}`);
    const top = STILL.map((key) => it.at(key)[1]);
    it.panel.Scroll(100000);
    check(`${name}: to the end of the list`, seenIn(it, items().at(-1).key) && (small || STILL.every((key, n) => it.at(key)[1] === top[n])));
    it.panel.Scroll(-100000);
    // What rolled under the tools is not pressed through them
    if (!small) { it.panel.Scroll(60); const [x, y] = it.at("tool:Move"); it.panel.Hover(x, y); it.panel.Down(x, y); it.panel.Up(x, y); check(`${name}: a tool is pressed, not what is under it`, it.builder.Tool === "Move", it.builder.Tool); if (!fills) it.builder.Back(); it.panel.Scroll(-60); touch(it, "tool:Pan"); if (!fills) it.builder.Back(); }
    // Each kind, by its button
    for (const kind of it.builder.Kinds()) {
        touch(it, "kind");
        check(`${name}: the kinds in place of the pieces`, !first(it) && it.builder.Kinds().every((one) => it.one("kind:" + one)));
        touch(it, "kind:" + kind);
        check(`${name}: ${kind} is listed`, it.one("kind").words === kind && items().length === it.own.buildCatalog.filter((one) => kind === "Everything" || one.category === kind).length, items().length + " are");
    }
    // Twice as large where all of them are seen at once that way
    if (!fills) {
        const apart = (kind) => { touch(it, "kind"); touch(it, "kind:" + kind); const [one, other] = items(); return it.at(other.key)[0] - it.at(one.key)[0]; };
        check(`${name}: few pieces are larger than many`, apart("Recreation") === 72 && apart("Castle") === 36, `${apart("Recreation")}, ${apart("Castle")}`);
    }
    touch(it, "kind"); touch(it, "kind");
    check(`${name}: pressed again, the pieces`, !!first(it));
    touch(it, first(it).key);
    check(`${name}: a piece is in hand`, it.builder.Tool === "Furnish" && it.builder.Item?.Key === first(it)?.key.slice(5));
    check(`${name}: ${fills ? "beside the map" : "out of the way of the map"}`, it.builder.Aim === null ? fills : it.builder.Aim.IsOn && it.stage.hidden > 0);
}

// --- what one writes in ---

{
    const it = build(292, 620, { fills: true });
    const [field] = it.panel.Fields, corner = it.panel.CornerOf(field);
    check("there is a field, in the row of the kind", it.panel.Fields.length === 1 && Math.abs(corner.y + field.Height / 2 - it.at("kind")[1]) < 1 && corner.x > 146 && corner.x + field.Width <= 276 && field.Hint === "Search", JSON.stringify(corner));
    it.panel.Scroll(300); it.panel.Write("search", " TREE"); it.panel.Write("nothing", "x");
    check("what is written is looked for", it.panel.Fields[0].Value === " TREE" && it.builder.Choices().length > 0 && it.builder.Choices().every((one) => /tree/i.test(one.Name)) && it.at(first(it).key)[1] < 300);
    it.panel.Write("search", "zzz");
    it.panel.Write("search", "a"); const top = it.at(first(it).key)[1];
    it.panel.Write("search", " TREE"); it.panel.Scroll(300); it.panel.Write("search", "a");
    check("from its beginning, whatever one looked at", it.at(first(it).key)[1] === top, `${it.at(first(it).key)[1]}, ${top}`);
    touch(it, "kind"); touch(it, "kind:Castle");
    check("a kind is all of it, not what was written", it.builder.Typed === "" && it.builder.Choices().length === it.own.buildCatalog.filter((one) => one.category === "Castle").length);
    it.panel.Write("search", "zzz");
    check("and may not be there", it.one("none")?.words === "Nothing by that name." && !first(it));
    check("none with a stick", build(396, 236).panel.Fields.length === 0);
}

// --- with a stick ---

for (const [name, [wide, high, fills]] of Object.entries(PLACE)) {
    if (fills) continue;
    const start = () => { const it = build(wide, high); it.panel.Begin(); return it; }, it = start();
    check(name + ": one begins on the first piece", it.panel.WordsOn === first(it).words, it.panel.WordsOn);
    check(name + ": the panels one goes to", it.one("tab:bag") && it.one("tab:build").on && !it.one("title"));
    // From there, by single steps, to each tool and each piece
    const wanted = it.state().filter((part) => part.press).map((part) => part.key), reached = new Set(), queue = [[]];
    const play = (steps) => { const one = start(); for (const step of steps) one.panel.Move(...step); return one; };
    while (queue.length && reached.size < wanted.length) {
        const steps = queue.shift(), one = play(steps), now = one.panel._on;
        if (reached.has(now)) continue;
        reached.add(now);
        check(`${name}: ${now} is brought in sight`, seenIn(one, now), String(one.at(now)));
        for (const way of [[1, 0], [-1, 0], [0, 1], [0, -1]]) queue.push([...steps, way]);
    }
    check(name + ": the stick goes everywhere in build mode", wanted.every((key) => reached.has(key)), wanted.filter((key) => !reached.has(key)).join());
}
{
    const it = build(396, 236), last = () => it.said.at(-1), of = (what) => it.said.filter(([one]) => one === what), at = () => of("at").at(-1).slice(1).join();
    it.panel.Begin(); it.panel.Move(1, 0);
    const second = it.panel.WordsOn, on = it.panel._on, hidden = it.stage.hidden;
    it.panel.Yes();
    const wide = it.builder.Item.Piece.footprintWidth;
    check("yes takes it to the map", it.builder.Aim.IsOn && it.builder.Item.Name === second && it.stage.hidden > hidden && at() === [5 + wide / 2, 7.5].join(), at());
    check("with the names of the buttons", it.builder.Note === "A: put it there. Hold Y for small steps. B: back.", it.builder.Note);
    it.builder.Aim.Move(1, 0, false); it.builder.Aim.Move(0, 0, false);
    check("a step is a tile", at() === [6 + wide / 2, 7.5].join() && of("at").length === 2, at());
    it.builder.Aim.Move(0, -1, true);
    check("or a quarter", at() === [6 + wide / 2, 7.25].join(), at());
    it.builder.Aim.Press(true);
    check("no rectangle of a piece", of("down").length === 0);
    it.builder.Aim.Press(false); it.builder.Aim.Release();
    check("put there", last()[0] === "up" && of("down").length === 1);
    it.builder.Aim.Move(-1, 0, false); for (let n = 0; n < 40; n++) it.builder.Aim.Move(-1, -1, false);
    check("no further than the map", at() === [wide / 2, 0.5].join(), at());
    const far = scene().maps[0];
    for (let n = 0; n < 230; n++) it.builder.Aim.Move(1, 1, false);
    check("on no side", at() === [far.width - 1 + wide / 2, far.height - 0.5].join(), at());
    for (let n = 0; n < 230; n++) it.builder.Aim.Move(-1, -1, false);
    it.builder.Back();
    check("back on the panel, where one was", !it.builder.Aim.IsOn && it.panel._on === on && it.panel.WordsOn === second && it.builder.Item.Name === second);
    it.panel.Yes();
    check("and out again, where one pointed", at() === [wide / 2, 0.5].join(), at());
    it.builder.Back(); it.builder.Back();
    check("back once more leaves", !it.builder.IsOpen);
    it.builder.Open(); it.panel.Begin(); it.panel.Yes();
    check("the next time, from where one stands", of("at").at(-1)[2] === 7.5);
    it.builder.Close();
    check("closed from the map", !it.builder.IsOpen && !it.builder.Aim.IsOn);
}
{
    // To look around, to move a piece, to paint
    const it = build(396, 236), of = (what) => it.said.filter(([one]) => one === what);
    touch(it, "tool:Pan");
    it.builder.Aim.Move(1, -1, false); it.builder.Aim.Press(false); it.builder.Aim.Release();
    check("the stick moves what is seen", it.builder.Aim.IsOn && JSON.stringify(of("look")) === '[["look",2,-2]]' && of("at").length === 0 && of("down").length === 0);
    it.builder.Back(); touch(it, "tool:Move");
    check("a tile is pointed at", of("at").at(-1).join() === "at,5.5,7.5", of("at").at(-1).join());
    it.up = (engine) => { engine.Carried = { x: 8.25, y: 3 }; it.middle = { x: 1, y: 0.5 }; };
    it.builder.Aim.Press(true);
    check("no rectangle to pick with", of("down").length === 0);
    it.builder.Aim.Press(false); it.builder.Aim.Release(); it.up = null;
    check("the piece stays where it stood", of("at").at(-1).join() === "at,9.25,3.5", of("at").at(-1).join());
    it.builder.Back();
    check("back lets go of it first", it.builder.Aim.IsOn && it.engine.Carried === null && it.builder.Tool === "Move");
    it.builder.Back();
    check("then goes back to the panel", !it.builder.Aim.IsOn && it.builder.IsOpen);
    touch(it, "tool:Walls");
    check("walls are chosen first", !it.builder.Aim.IsOn && first(it).key === "item:" + it.own.buildWallSets[0].key && first(it).on);
    it.panel.Begin(); it.panel.Lead("tool:Walls"); it.builder.Pick("Walls"); it.panel.Yes();
    check("yes again leads to them", it.panel.WordsOn === it.own.buildWallSets[0].name, it.panel.WordsOn);
    it.panel.Yes(); it.builder.Aim.Press(true);
    check("four walls with the other button", it.builder.Aim.IsOn && of("down").at(-1)[1] === true);
    it.may = false; it.builder.Refresh();
    check("no longer painted: back to the panel", !it.builder.Aim.IsOn && it.builder.Tool === "Pan" && !it.one("tool:Walls"));
}
{
    // A house, which is asked twice
    const it = build(396, 236, { lots: true }), at = () => it.said.filter(([one]) => one === "at").at(-1).slice(1).join();
    it.panel.Begin();
    check("houses first, for who has a parcel", it.builder.Kind === "Houses" && it.panel.WordsOn === "Red house");
    check("the words are of the panel", it.one("note").words === "Choose a piece, then put it where it goes.");
    check("large enough to be told apart", it.at(it.state().filter((part) => part.key.startsWith("item:"))[1].key)[0] - it.at(first(it).key)[0] >= 70);
    it.panel.Yes();
    check("on one's own parcel", at() === [it.plot.x + Math.floor(it.plot.width / 2) + 0.5, it.plot.y + Math.floor(it.plot.height / 2) + 0.5].join(), at());
    check("which goes by tiles", it.builder.Note === "A: build it there. B: back.", it.builder.Note);
    it.builder.Chosen(3, 4, null);
    await it.answer({ error: "pieces", count: 2 });
    check("the panel comes back with the question", !it.builder.Aim.IsOn && it.one("sure") && it.panel._on === "sure" && /^2 pieces stand/.test(it.one("note").words), it.one("note").words);
    it.panel.Yes();
    check("yes builds", it.asked.length === 2 && it.asked[1]?.[1].clear === true && !it.one("sure"), JSON.stringify(it.asked));
    await it.answer({});
    it.lots = false; it.builder.Refresh();
    check("and there is no other to build", it.builder.Item === null && !it.builder.Kinds().includes("Houses"));
}
{
    // From one panel to the other
    const it = build(396, 236), other = () => it.said.filter(([one]) => one === "bag").length;
    it.panel.Turn(1); it.panel.Turn(-1);
    check("the shoulders go to the bag", other() === 2);
    click(it, "tab:bag");
    check("so does its button", other() === 3);
    click(it, "tab:build");
    check("its own does nothing", other() === 3 && it.builder.IsOpen);
    it.panel.Beside();
    check("a finger beside the panel goes to the map", it.builder.Aim.IsOn && it.builder.IsOpen);
    it.builder.Close();
    check("the same panel again", it.tabs.Open() && it.builder.IsOpen);
    it.builder.Offer(false); it.builder.Close();
    check("where one may not build, the bag", it.tabs.Open() && other() === 4 && !it.builder.IsOpen);
}

done("sheet");
