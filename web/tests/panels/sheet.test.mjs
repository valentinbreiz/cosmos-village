// The panels the game draws itself (game/Ui): the JavaScript of the site has none, so what is right is said here. A bag with
// every size of screen: all of it in sight and nothing over anything else, each part met by a pointer and reached by a stick.
//     BUNDLE=out.js node sheet.test.mjs
import { check, done, pen, port, scene } from "../village.mjs";
globalThis.document.baseURI = "https://a.page/village/";
const pictures = [];
globalThis.Image = class { constructor() { this.width = this.naturalWidth = 34; this.height = this.naturalHeight = 34; pictures.push(this); } };
const V = port(), BOOK = scene().items;
V.Items.Know(BOOK);

/** That object under the names the C# calls an interface by. */
const as = (type, one) => { for (const name of ["Show", "Hide", "Serve", "Draw", "TakeKey", "UseKey"]) if (name in one) Object.defineProperty(one, `Village$${type}$${name}`, { get: () => (typeof one[name] === "function" ? one[name].bind(one) : one[name]) }); return one; };
/** A stage that shows nothing: what is asked of it, and the pen the panel is drawn with. */
class Stage {
    shown = 0; hidden = 0; ctx = pen();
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

const SCREENS = { "a page": [292, 708, true], "a phone": [374, 422, true], "a phone, sideways": [744, 180, true], "a 3DS": [396, 236], "a Vita": [476, 268], "a Switch": [636, 356] };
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
    if (handheld || name === "a page") check(name + ": all of it is seen at once", hidden === 0, hidden + " parts are not");
    // Nothing over anything else
    const boxes = it.state().map((part) => [part.key, ...it.at(part.key)]);
    for (const [n, [a, ax, ay]] of boxes.entries()) for (const [b, bx, by] of boxes.slice(n + 1)) if (Math.abs(ax - bx) < 20 && Math.abs(ay - by) < 14) check(`${name}: ${a} beside ${b}`, false, `${ax},${ay} ${bx},${by}`);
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
    for (const one of pictures.slice(-9)) one.onload();
    check("drawn again as each picture comes", it.stage.shown === before + 9);
    it.stage.ctx.log.lines.length = 0;
    it.panel.DrawOn(it.stage.ctx);
    const lines = it.stage.ctx.log.lines;
    check("a frame is nine pieces", lines.filter((line) => line.startsWith("drawImage")).length >= 9 * 25, lines.length + " lines");
    check("nothing is drawn past it", lines.filter((line) => line.startsWith("clip")).length === 0);
}
done("sheet");
