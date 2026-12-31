// meet.js against Meeting.cs, with MeetingBox.cs: the same clicks on two pages that are alike,
// and all that is read there, asked, said and waited for.
//
//     BUNDLE=out.js node meet.test.mjs            FEW=1: a tenth of it, for mutants.mjs
import { borrow, check, clock, done, pass, port, same, scene, site } from "../village.mjs";

// --- timers that only our clock runs ---

const timers = [], turn = () => new Promise((then) => setImmediate(then));
globalThis.setTimeout = (then, ms = 0, ...more) => {
    if (!ms) return void setImmediate(then, ...more);
    timers.push({ at: clock.now + ms, then });
    return timers.length;
};
/** So long goes by, and all that was to happen then does, on both sides. */
async function wait(ms) {
    pass(ms);
    const due = timers.filter(({ at }) => at <= clock.now);
    for (const one of due) timers.splice(timers.indexOf(one), 1);
    for (const { then } of due) then();
    for (let n = 0; n < 6; n++) await turn();
}

const V = port(), A = V.Animals, J = await site("animals.js"), M = await site("meet.js"), sky = await site("sky.js");
borrow(V.Sky, { Chance: sky.chance, WeatherOf: sky.weatherOf });
const FEW = process.env.FEW ? 0.1 : 1;

let drawn = 4242;
const die = () => { drawn = (drawn * 48271) % 2147483647; return drawn / 2147483647; };
const among = (list) => list[Math.floor(die() * list.length)];
const from = (low, high) => low + die() * (high - low);

const BOOK = scene().animals;
J.knowAnimals(structuredClone(BOOK)); await J.loadFauna();
A.KnowAnimals(structuredClone(BOOK)); A.LoadFauna();
// The names of things are the game's
V.Items.Know(scene().items);

// --- a page of each side's own ---

class Element {
    constructor(tag) { Object.assign(this, { tag, text: "", hidden: true, style: {}, dataset: {}, children: [], className: "", heard: {} }); }
    get textContent() { return this.text; }
    set textContent(value) { this.text = String(value); }
    replaceChildren(...children) { this.children = children; }
    addEventListener(name, then) { (this.heard[name] ??= []).push(then); }
    say(name, event = {}) { for (const then of this.heard[name] ?? []) then(event); }
    // As large as what is written in it
    get offsetWidth() { return 120 + this.long(); }
    get offsetHeight() { return 40 + Math.floor(this.long() / 3); }
    long() { return Object.values(this.parts ?? {}).reduce((sum, part) => sum + (part.hidden ? 0 : part.text.length + 9 * part.children.length), 0); }
    seen() {
        return { tag: this.tag, text: this.text, hidden: this.hidden, style: { ...this.style }, data: { ...this.dataset }, type: this.type, look: this.className, children: this.children.map((child) => child.seen()) };
    }
}

/** What the village does for a meeting, all of it written down. */
class Side {
    said = [];
    walks = [];
    hand = null;
    constructor() {
        this.parts = { "village-animal": new Element("div"), "village-animal-name": new Element("strong"), "village-animal-note": new Element("p"), "village-animal-do": new Element("div") };
        const { "village-animal": box, ...parts } = this.parts;
        box.parts = parts;
        this.window = new Element("window");
        this.canvas = { focus: (how) => this.note("focus", how), getBoundingClientRect: () => ({ left: 10, top: 20, width: world.room[0], height: world.room[1] }) };
    }
    note(...words) { this.said.push([clock.now, ...words.map((word) => (word && typeof word === "object" ? JSON.stringify(word) : word))]); }
    has = (key) => this.hand === key || world.bag.has(key);
    held = () => this.hand;
    hold(key) {
        this.note("hold", key);
        const does = world.holds;
        if (does) this.hand = key;
        return Promise.resolve(does);
    }
    named = (key) => V.Items.NameOf(key);
    ask(change) {
        this.note("ask", change);
        return Promise.resolve(structuredClone(world.answer));
    }
    walk(map, find, reach, then) {
        this.note("walk", map, reach);
        this.walks.push({ find, then });
    }
    say = (words) => this.note("say", words);
    gained = (got) => this.note("gained", typeof got === "string" ? got : Object.entries(got).map(([key, many]) => `+${many} ${this.named(key)}`).join(", "));
    seen() { return Object.values(this.parts).map((part) => part.seen()); }
}
const world = { where: { map: "1", x: 20, y: 20 }, may: true, bag: new Set(), holds: true, answer: {}, room: [1000, 700] };

/** Makes something of that side while its page is the one there is. */
function on(which, make) {
    const { document } = globalThis;
    globalThis.document = { getElementById: (id) => which.parts[id], createElement: (tag) => new Element(tag) };
    globalThis.addEventListener = (name, then) => which.window.addEventListener(name, then);
    try { return make(); } finally { globalThis.document = document; }
}
const one = new Side(), two = new Side(), task = (promise) => globalThis.System.Threading.Tasks.Task.fromPromise(promise, 0);
const jsMeeting = on(one, () => M.makeMeeting({
    canvas: one.canvas, where: () => ({ ...world.where }), may: () => world.may, has: one.has, held: one.held, hold: (key) => one.hold(key), named: one.named,
    ask: (change) => one.ask(change), walk: (...all) => one.walk(...all), say: one.say, gained: one.gained,
}));
// What one got is said by the game itself
V.Items.SayGained = (words) => two.gained(words);
const csMeeting = on(two, () => new V.Meeting(Object.assign(new V.MeetingOptions(), {
    Where: () => ({ ...world.where, f: 0 }), May: () => world.may, Has: two.has, Held: two.held, Hold: (key) => task(two.hold(key)),
    Ask: (change) => task(two.ask(change)), Walk: (...all) => two.walk(...all), Say: two.say,
}), new V.MeetingBox(two.canvas)));

let words = 0;
function compare(name) {
    same(name + ", the page", one.seen(), two.seen());
    same(name + ", its state", jsMeeting.state, csMeeting.State);
    same(name + ", what was asked for", one.said, two.said);
    for (const [, what, more] of one.said) { count(what === "say" ? "say " + more : what); words++; }
    one.said.length = two.said.length = 0;
}
const counted = new Map(), count = (key) => counted.set(key, (counted.get(key) ?? 0) + 1);
const both = (does) => { on(one, () => does(one, jsMeeting)); on(two, () => does(two, csMeeting)); };
const select = (id, at) => { on(one, () => jsMeeting.select(id, at)); on(two, () => csMeeting.Select(id, at.left, at.top, at.size)); };

compare("before anything");

const ERRORS = ["far", "away", "scared", "asleep", "fed", "later", "wary", "nothing", "full", "stack", "refused", "lost", "slow down", "not kept", "unreachable", "something else"];
const LIKED = ["bread", "worm", "fish.raw", "fish.grilled", "donut", "apple", "flower.red", "sunflower"];
const all = BOOK.animals, START = clock.date;

function tell(id, long) {
    const animal = J.animalOf(id), at = J.clock(), here = J.stateAt(animal).at, kind = J.kindOf(animal), what = among(["called", "called", "fed", "fled", "back"]);
    const to = what === "fed" ? here : [here[0] + from(-6, 6), here[1] + from(-6, 6), 0], takes = Math.hypot(to[0] - here[0], to[1] - here[1]) / kind.dash;
    const said = { map: animal.map, acts: { [id]: [what, here, to, at, at + takes + long, ...(kind.finds ? [[], takes] : [])] } };
    J.tellAnimals(structuredClone(said)); A.TellAnimals(structuredClone(said));
}

for (let n = 0; n < Math.round(6000 * FEW); n++) {
    // Another moment, and another state of the player
    clock.date = START + Math.round(from(-9, 9) * 86400000);
    // One of each kind as often as another, few as some are
    const kind = among(Object.keys(BOOK.kinds)), animal = among(all.filter((other) => other.kind === kind)), { id } = animal, likes = BOOK.kinds[kind].likes;
    world.where = { map: animal.map, x: Math.round(from(10, 60) * 4) / 4, y: Math.round(from(10, 60) * 4) / 4 };
    world.may = die() < 0.88;
    world.bag = new Set(LIKED.filter(() => die() < 0.25).concat(die() < 0.5 ? likes : []));
    one.hand = two.hand = among([null, null, "stick", ...likes, ...likes]);
    world.holds = die() < 0.8;
    const error = die() < 0.5 ? { error: among(ERRORS) } : {}, mine = die() < 0.7 ? { mine: { [id]: Math.floor(die() * 5) } } : {}, got = die() < 0.4 ? { got: { rope: 1 } } : {};
    world.answer = { ...error, ...mine, ...got };
    world.room = among([[1000, 700], [360, 640], [140, 90]]);
    const at = J.clock(), news = { map: animal.map, acts: {}, fed: { [id]: at - from(0, 2400) }, mine: { [id]: Math.floor(die() * 5) } };
    J.tellAnimals(structuredClone(news)); A.TellAnimals(structuredClone(news));
    if (die() < 0.25) tell(id, 5);

    select(id, { left: from(-20, world.room[0] + 20), top: from(-20, world.room[1] + 20), size: among([16, 32, 48, 80]) });
    compare(`${n}, a click on ${id}`);
    count(jsMeeting.state ? `${kind} opened` : `${kind} not there`);
    const buttons = one.parts["village-animal-do"].children;
    if (!world.may) check("a guest has no button", buttons.length === 0 || !jsMeeting.state);
    if (jsMeeting.state && buttons.length && die() < 0.9) {
        const which = Math.floor(die() * buttons.length);
        count(`${kind} ${buttons[which].dataset.deed}`);
        // Or it left while they were reading
        if (die() < 0.1) {
            const at = J.clock(), said = { acts: { [id]: ["fled", animal.home, animal.home, at - 1, at + 5] } };
            J.tellAnimals(structuredClone(said)); A.TellAnimals(structuredClone(said));
        }
        both((side) => side.parts["village-animal-do"].children[which].say("click"));
        for (let k = 0; k < 6; k++) await turn();
        compare(`${n}, the button ${which}`);
        // It may come to them, or they may walk off meanwhile
        const steps = among([2, 5, 16]), comes = Math.floor(die() * 4), leaves = die() < 0.2 ? Math.floor(die() * 5) : -1;
        for (let step = 0; step < steps; step++) {
            if (step === comes && die() < 0.6) tell(id, 2);
            if (step === leaves) { world.where = { ...world.where, ...among([{ map: "2" }, { x: 1 }, { y: 1 }]) }; count("left"); }
            await wait(among([100, 100, 100, 40, 2500]));
            compare(`${n}, after a while ${step}`);
        }
        // They are led there, and are there
        same(`${n}, how many ways`, one.walks.length, two.walks.length);
        for (let side = 0; side < Math.min(one.walks.length, two.walks.length); side++) {
            for (let k = 0; k < 3; k++) { same(`${n}, where it is ${k}`, one.walks[side].find(), two.walks[side].find()); pass(700); }
            if (die() < 0.2) one.hand = two.hand = null;
            one.walks[side].then(); two.walks[side].then();
            for (let k = 0; k < 6; k++) await turn();
            compare(`${n}, once there`);
        }
    }
    // Whoever still waits for one gives up
    world.where = { map: "nowhere", x: 0, y: 0 };
    for (let k = 0; k < 2; k++) await wait(100);
    compare(`${n}, given up`);
    one.walks.length = two.walks.length = 0;
    const last = among(["key", "escape", "resize", "close", "none"]);
    select(id, { left: 300, top: 300, size: 32 });
    if (last === "key") both((side) => side.window.say("keydown", { key: "a" }));
    if (last === "escape") both((side) => side.window.say("keydown", { key: "Escape" }));
    if (last === "resize") both((side) => side.window.say("resize"));
    if (last === "close") { jsMeeting.close(); csMeeting.Close(); }
    compare(`${n}, ${last}`);
}
for (const id of ["dog-1", undefined, null]) { select(id, { left: 1, top: 1, size: 32 }); compare("nobody " + id); }

check("nothing waits any more", timers.length === 0, String(timers.length));
const wanted = [...Object.keys(BOOK.kinds).map((kind) => kind + " opened"), "walk", "ask", "gained", "hold", "focus", "left", "say You have nothing it likes.", "say It is too far away.", "say No answer: try again in a moment.",
    ...Object.entries(BOOK.kinds).flatMap(([kind, { deeds }]) => Object.keys(deeds).map((deed) => `${kind} ${deed}`))];
for (const what of wanted) check(`too little of: ${what} (${counted.get(what) ?? 0})`, (counted.get(what) ?? 0) >= 20 * FEW);
console.log([...counted].sort().map(([what, many]) => what + " " + many).join(", "));
done("meet");
