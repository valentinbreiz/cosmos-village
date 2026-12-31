// animals.js and the nine fauna-*.js against Things/Animals*.cs and Things/Fauna.
//
// Where an animal is must be the same to the last bit on the page and on the
// server: every number here is compared with Object.is, not to 12 digits.
//
//     BUNDLE=out.js node animals.test.mjs            FEW=1: a tenth of it, for mutants.mjs
import { borrow, check, clock, done, pass, port, same, sameDrawing, scene, site } from "../village.mjs";

const V = port(), A = V.Animals, J = await site("animals.js"), sky = await site("sky.js");
// The sky is another's: the site's own, on both sides
borrow(V.Sky, { Chance: sky.chance, WeatherOf: sky.weatherOf });
const FEW = process.env.FEW ? 0.1 : 1;

// --- dice of our own: those of village.mjs are for the code under test ---

let drawn = 20261230;
const die = () => { drawn = (drawn * 48271) % 2147483647; return drawn / 2147483647; };
const among = (list) => list[Math.floor(die() * list.length)];
const from = (low, high) => low + die() * (high - low);

// --- comparing to the last bit ---

const upper = (key) => key[0].toUpperCase() + key.slice(1);
/** What differs between a value of the JavaScript and its C#, or null. A field x is X there. */
function differs(js, cs, at = "") {
    if (js === undefined || js === null) return cs === undefined || cs === null ? null : `${at}: nothing, and ${JSON.stringify(cs)}`;
    if (typeof js !== "object") return Object.is(js, cs) ? null : `${at}: ${Object.is(js, -0) ? "-0" : js}, and ${Object.is(cs, -0) ? "-0" : cs}`;
    if (typeof cs !== "object" || cs === null) return `${at}: ${JSON.stringify(js)}, and ${cs}`;
    if (Array.isArray(js)) {
        if (!Array.isArray(cs) || js.length !== cs.length) return `${at}: ${JSON.stringify(js)}, and ${JSON.stringify(cs)}`;
        for (let n = 0; n < js.length; n++) { const why = differs(js[n], cs[n], `${at}[${n}]`); if (why) return why; }
        return null;
    }
    for (const key in js) {
        const why = differs(js[key], key in cs ? cs[key] : cs[upper(key)], `${at}.${key}`);
        if (why) return why;
    }
    for (const key of Object.keys(cs)) {
        if (key in js || key[0] === "$" || key[0].toLowerCase() + key.slice(1) in js || typeof cs[key] === "function" || cs[key] === null || cs[key] === undefined) continue;
        return `${at}.${key}: only in C#, ${JSON.stringify(cs[key])}`;
    }
    return null;
}
function exact(name, js, cs) {
    const why = differs(js, cs);
    return check(why === null ? "" : typeof name === "function" ? name() : name, why === null, why);
}

// --- both know the real scene ---

const warned = [[], []];
let side = 0;
const warn = console.warn;
console.warn = (...words) => warned[side].push(words[0]);
const js = (does) => { side = 0; return does(); }, cs = (does) => { side = 1; return does(); };

async function know(book, picture = { name: "atlas", width: 2048, height: 2048 }) {
    J.knowAnimals(structuredClone(book)); await J.loadFauna();
    A.KnowAnimals(structuredClone(book)); A.LoadFauna();
    J.showAnimals(picture); A.ShowAnimals(picture);
}
const BOOK = scene().animals;
await know(BOOK);
const ONES = BOOK.animals.map((one) => [J.animalOf(one.id), A.AnimalOf(one.id)]), MAPS = [...new Set(BOOK.animals.map((one) => one.map))];
check("there are animals", ONES.length > 80 && ONES.every(([a, b]) => a && b));
check("every kind has one", new Set(BOOK.animals.map((one) => one.kind)).size === 9);
for (const [a, b] of ONES) {
    exact("one of " + a.id, a, b);
    exact("kind of " + a.id, J.kindOf(a), A.KindOf(b));
}
exact("nobody", J.animalOf("dog-1"), A.AnimalOf("dog-1"));

// --- where each is when nobody troubles it ---

const seenDoing = new Map();
const count = (key) => seenDoing.set(key, (seenDoing.get(key) ?? 0) + 1);
const START = clock.date / 1000;
const LIVES = Math.round(24000 * FEW);
for (let n = 0; n < LIVES; n++) {
    // Any hour of 300 of our days, and now and then a slot's very edge
    let at = START + from(-150, 150) * 86400;
    for (const [a, b] of ONES) {
        if (n % 50 === 0) { const { slot } = J.kindOf(a); at = Math.floor(at / slot) * slot - a.seed % slot; }
        const life = J.lifeAt(a, at);
        exact(() => `life of ${a.id} at ${at}`, life, A.LifeAt(b, at));
        count(`${a.kind} ${life.doing}`);
    }
}

// --- what the server says of them ---

/** As Animals.act of live.py makes one: [what, from, to, since, until], with [turns, takes] for one that finds its way. */
function act(one, at) {
    const kind = J.kindOf(one), what = among(["fled", "called", "called", "fed", "fed", "back"]), here = J.stateAt(one, at).at;
    const beside = [here[0] + Math.round(from(-28, 28)) / 4, here[1] + Math.round(from(-28, 28)) / 4, 0];
    const there = what === "fed" && die() < 0.7 ? here : what === "fled" ? among([one.home, ...one.spots]) : among([beside, beside, beside, one.home, ...one.spots]);
    const turns = kind.finds ? Array.from({ length: Math.floor(die() * 4) }, () => [here[0] + Math.round(from(-8, 8)) / 2, here[1] + Math.round(from(-8, 8)) / 2, 0]) : [];
    const points = [here, ...turns, there], long = points.slice(1).reduce((sum, to, n) => sum + Math.hypot(to[0] - points[n][0], to[1] - points[n][1], to[2] - points[n][2]), 0);
    const takes = die() < 0.05 ? 0 : long / among([kind.dash, kind.speed]), since = at + among([0, 0, 0, 0.5, -1]);
    return [what, here, there, since, since + takes + among([0, 1, 3, 4, 10]), ...(kind.finds ? [turns, takes] : [])];
}
function tell(said, page) {
    const copy = structuredClone(said);
    J.tellAnimals(said, page);
    A.TellAnimals(copy, page);
}

/** All one may ask of an animal, at this moment of both clocks. */
function compareAll(what) {
    for (const [a, b] of ONES) {
        const state = J.stateAt(a);
        exact(() => `${what}: state of ${a.id} at ${clock.date}`, state, A.StateAt(b));
        const seen = J.look(a);
        exact(() => `${what}: look of ${a.id} ${state.doing} at ${clock.date}`, seen, A.Look(b));
        exact(() => `${what}: hungry, wary ${a.id}`, [J.isHungry(a), J.isWary(a)], [A.IsHungry(b), A.IsWary(b)]);
        if (seen) {
            exact(() => `${what}: top of ${a.id}`, J.topOf(seen), A.TopOf(seen.X === undefined ? Object.assign({}, { X: seen.x, Y: seen.y, High: seen.high, Pose: seen.pose }) : seen));
            count(`${a.kind} ${seen.doing} seen`);
        }
        count(`${a.kind} ${state.doing}`);
    }
}

/** Both draw a map: what is laid, in which order, and each drawing. */
let lines = 0;
function compareDrawing(what, map, px, x, y, width = 960, height = 640) {
    lines += sameDrawing(what, (ctx) => {
        const laid = [];
        J.layAnimals(laid, ctx, map, px, x, y, width, height);
        laid.forEach((one) => { ctx.sort(String(one.sort)); one.draw(); });
    }, (ctx) => {
        const laid = [];
        A.LayAnimals(laid, ctx, map, px, x, y, width, height);
        laid.forEach((one) => { ctx.sort(String(one.Sort)); one.Draw(); });
    }) || 0;
    for (const [a] of ONES) if (a.map === map) exact(() => `${what}: box of ${a.id}`, J.boxOf(a.id), A.BoxOf(a.id));
}

const KEYS = ["bread", "apple", "donut", "fish.raw", "fish.grilled", "worm", "flower.red", "nonsense", undefined, null];
const DOES = ["feed", "feed", "pet", "kiss", "take", "silk"];
function tend(one) {
    const deed = { animal: one.id, id: "@me", do: among(DOES), key: among(KEYS), got: among([undefined, { rope: 1 }]), says: among([undefined, "Purr."]) };
    J.tendedAnimal(structuredClone(deed));
    A.TendedAnimal(structuredClone(deed));
}

const WINDOWS = Math.round(1400 * FEW), weathers = [0, 0, 0], hours = [0, 0];
let instants = 0;
for (let n = 0; n < WINDOWS; n++) {
    // Somewhere in 300 days, then on by frames, a few of which take long
    const jump = Math.round(from(-150, 150) * 86400000);
    clock.date = START * 1000 + jump;
    clock.now += from(0, 90000);
    if (n % 3 === 0) {
        // Another weather than the last window had, or one would hardly see a storm
        const wanted = Math.floor(n / 3) % 3;
        while (sky.weatherOf(Math.floor(clock.date / sky.SPELL_MS)) !== wanted) clock.date += sky.SPELL_MS;
    }
    weathers[sky.weatherOf(Math.floor(clock.date / sky.SPELL_MS))]++;
    hours[clock.date % sky.DAY_MS / sky.DAY_MS * 24 >= 12 ? 1 : 0]++;
    const quiet = n % 5 === 0, pace = among([16.7, 16.7, 50, 180, 420]), frames = 16;
    // The server's clock is not the page's
    if (n % 7 === 0) tell({ now: clock.date / 1000 + from(-3, 3) });
    if (quiet) tell({ map: undefined, acts: {}, fed: {} });
    for (let f = 0; f < frames; f++) {
        pass(die() < 0.04 ? 1700 : pace * from(0.7, 1.3));
        instants++;
        if (!quiet && f % 5 === 0) {
            const at = J.clock(), map = among([undefined, "1", ...MAPS]), acts = {}, fed = {}, mine = {};
            for (const [a] of ONES) {
                if (map !== undefined && a.map !== map) continue;
                if (die() < 0.35) acts[a.id] = act(a, at);
                if (die() < 0.2) fed[a.id] = at - from(0, 2500);
                if (die() < 0.2) mine[a.id] = Math.floor(die() * 5);
            }
            tell({ now: clock.date / 1000 + (J.clock() - clock.date / 1000), map, acts, fed, ...(die() < 0.5 ? { mine } : {}) }, clock.date / 1000);
        }
        if (!quiet && f % 3 === 1) for (const [a] of ONES) if (die() < 0.25) tend(a);
        compareAll(`window ${n}.${f}`);
        if ((n + f) % 4 === 0) {
            const [a] = among(ONES), at = J.stateAt(a).at, px = among([16, 24, 32, 48, 21.3]);
            compareDrawing(`drawing ${n}.${f} by ${a.id}`, a.map, px, at[0] * px - from(100, 860), at[1] * px - from(100, 540));
        }
        if (f % 4 === 2) {
            for (let k = 0; k < 6; k++) {
                const [a] = among(ONES), seen = J.look(a), x = (seen?.x ?? 20) + 0.5 + from(-1, 1), y = (seen?.y ?? 20) + 0.85 - (seen?.high ?? 0) + from(-1.4, 0.4);
                const found = J.animalAt(a.map, x, y);
                exact(() => `who is at ${x}, ${y}`, found?.id, A.AnimalAt(a.map, x, y)?.id);
                count(found ? "touched" : "missed");
            }
        }
    }
}

// --- the whole of a visit, of a dive, of a meal: many frames in a row, drawn ---

for (const [a, b] of ONES.filter(([one], n, all) => FEW === 1 || all.findIndex(([other]) => other.kind === one.kind) === n)) {
    const pick = Math.round(from(0, 200)) * 86400000;
    for (const what of ["called", "fed", "fled", "back"]) {
        clock.date = START * 1000 + pick + Math.round(from(0, 6000000));
        const at = J.clock(), here = J.stateAt(a, at).at, kind = J.kindOf(a), to = what === "fed" ? here : what === "called" ? [here[0] + 3, here[1] - 2.25, 0] : a.home;
        const takes = Math.hypot(to[0] - here[0], to[1] - here[1], to[2] - here[2]) / kind.dash;
        tell({ acts: { [a.id]: [what, here, to, at, at + takes + 3, ...(kind.finds ? [[], takes] : [])] } });
        for (let f = 0; f < 110; f++) {
            pass(f % 2 ? 33.4 : 97.1);
            if (f === 8) for (const [key, does] of [[among(kind.likes) ?? "bread", "feed"]]) {
                J.tendedAnimal({ animal: a.id, do: does, key });
                A.TendedAnimal({ animal: a.id, do: does, key });
            }
            if (f === 66) { J.tendedAnimal({ animal: a.id, do: "pet" }, clock.now - 20); A.TendedAnimal({ animal: a.id, do: "pet" }, clock.now - 20); }
            const seen = J.look(a);
            exact(() => `${what} ${a.id} ${f}`, seen, A.Look(b));
            const { at: spot, doing } = J.stateAt(a);
            count(`${a.kind} ${doing}`);
            if (seen) count(`${a.kind} ${doing} seen`);
            compareDrawing(`${what} ${a.id} ${f}`, a.map, 32, spot[0] * 32 - 60, spot[1] * 32 - 90, 120, 120);
        }
    }
}
tell({ now: clock.date / 1000, acts: {}, fed: {}, mine: {} }, clock.date / 1000);

// --- given a time, and not the clock's ---

for (let n = 0; n < 3000 * FEW; n++) {
    const [a, b] = ONES[n % ONES.length], at = START + from(-9, 9) * 86400, now = from(0, 1e7);
    exact(() => `look of ${a.id} at ${at}, ${now}`, J.look(a, at, now), A.Look(b, at, now));
    exact(() => `hungry ${a.id} at ${at}`, J.isHungry(a, at), A.IsHungry(b, at));
    const map = among([...MAPS, "nowhere"]), some = J.animalsOf(map, at, now), others = A.AnimalsOf(map, at, now);
    exact(() => `those of ${map}`, some.map(({ one, seen }) => ({ id: one.id, seen })), others.map(({ One, Seen }) => ({ id: One.id, seen: Seen })));
    pass(40);
}

// --- all that is told, odd or not ---

const [cat, crow] = ["cat-2", "crow-1"].map((id) => ONES.find(([one]) => one.id === id)), now = () => clock.date / 1000;
const told = [
    null, undefined, 0, "words", 12, true, [], {}, { now: NaN }, { now: "12" }, { now: null }, { now: now() + 5000 }, { now: now() },
    { acts: null, fed: null, mine: null }, { mine: { "cat-2": 2, "crow-1": 2 } }, { mine: { "cat-2": 1, "crow-1": 3 } }, { mine: {} },
    { fed: { "cat-2": now() - 999, "crow-1": now() - 751 } }, { fed: { "cat-2": now() - 1000 }, map: "3" }, { fed: { "crow-1": now() - 749 }, map: "1" }, { fed: {}, map: "2" }, { fed: {}, map: null }, { fed: {}, map: "1" },
    { map: "3", acts: { "cat-2": ["called", [4.5, 7, 0], [6, 8, 0], now() - 1, now() + 60, [[5, 7.5, 0]], 9] } },
    { map: "1", acts: { "crow-1": ["called", [7.5, 12.5, 4.25], [12, 20, 0], now() - 1, now() + 60] } },
    { map: null, acts: {} }, { map: "2", acts: {} }, { map: "3", acts: {} }, { acts: { "crow-1": ["back", [7.5, 12.5, 4.25], [7.5, 47, 4.25], now() - 2, now() + 2] } },
    { map: "nowhere", acts: { ghost: ["fed", [1, 1, 0], [1, 1, 0], 0, 1] } }, { map: "nowhere", acts: {} }, { acts: {} },
];
for (const [n, said] of told.entries()) for (const page of [undefined, now() + 3]) {
    tell(said, page);
    exact(`the clock after ${n}`, J.clock(), A.Clock());
    for (const [a, b] of [cat, crow]) {
        exact(`told ${n}, state of ${a.id}`, J.stateAt(a), A.StateAt(b));
        exact(`told ${n}, look of ${a.id}`, J.look(a), A.Look(b));
        exact(`told ${n}, ${a.id}`, [J.isHungry(a), J.isWary(a)], [A.IsHungry(b), A.IsWary(b)]);
    }
    pass(30);
}
J.tendedAnimal({ animal: "dog-1", do: "pet" }); A.TendedAnimal({ animal: "dog-1", do: "pet" });
exact("none is drawn elsewhere", J.boxOf("dog-1"), A.BoxOf("dog-1"));

// A way that leads nowhere, and takes its time: the end of it
for (const turns of [[], [[4.5, 7, 0]], [[6, 7, 0]]]) for (const part of [0, 0.4, 0.999]) {
    const at = now();
    tell({ acts: { "cat-2": ["called", [4.5, 7, 0], [4.5, 7, 0], at - 10 * part, at + 60, turns, 10] } }, at);
    exact(`nowhere, ${turns} ${part}`, J.stateAt(cat[0]), A.StateAt(cat[1]));
    exact(`nowhere, look ${turns} ${part}`, J.look(cat[0]), A.Look(cat[1]));
}

// The very ends of what they do: a moment before, there, a moment after
for (const [a, b] of ONES) {
    const kind = J.kindOf(a), at = Math.floor(now()), here = J.stateAt(a, at).at, to = [here[0] + 3, here[1] + 1, 0], takes = 2.5, until = at + 6;
    for (const what of ["called", "fed", "fled", "back"]) {
        tell({ acts: { [a.id]: [what, here, to, at, until, ...(kind.finds ? [[], takes] : [])] } });
        const away = Math.hypot(...J.lifeAt(a, until).at.map((value, n) => value - to[n])), back = Math.min(8, Math.max(0.5, away / kind.speed));
        for (const edge of [at, at + (kind.finds ? takes : Math.hypot(to[0] - here[0], to[1] - here[1], to[2] - here[2]) / kind.dash), until, until + 2, until + 0.5, until + 8, until + back]) {
            for (const off of [-0.005, -0.0001, 0, 0.0001, 0.005]) exact(() => `${what} ${a.id}, ${edge - at + off} s later`, J.stateAt(a, edge + off), A.StateAt(b, edge + off));
        }
    }
}
tell({ acts: {} });

// A frog on each tile of the pond, of its pier and around them
const [frog, frogs] = ONES.find(([one]) => one.kind === "frog");
for (let y = 53.5; y < 70; y += 0.25) for (let x = 60; x < 82; x += 0.25) {
    const at = now();
    tell({ acts: { [frog.id]: ["called", frog.home, [x, y, 0], at - 99, at + 9] } });
    exact(() => `a frog at ${x}, ${y}`, J.look(frog), A.Look(frogs));
}
tell({ acts: {} });

// More butterflies on one member than there is room for, that come one after another and leave
const FLOCK = ONES.filter(([one]) => one.kind === "butterfly");
for (let round = 0; round < 40; round++) {
    const at = now(), acts = {};
    for (const [a] of FLOCK) if (die() < 0.8) acts[a.id] = ["called", J.stateAt(a).at, [30 + among([0, 0, 0, 0.25, 9]), 30, 0], at, at + from(2, 9)];
    tell({ acts, now: at }, at);
    for (let f = 0; f < 60; f++) {
        pass(from(20, 180));
        for (const [a, b] of FLOCK) exact(() => `flock ${round}.${f} ${a.id}`, J.look(a), A.Look(b));
        if (f % 20 === 0) compareDrawing(`flock ${round}.${f}`, "1", 32, 700, 700);
    }
}
tell({ acts: {} });

// --- without the atlas, without scripts, with other animals than ours ---

compareDrawing("with the atlas", "1", 32, 300, 300);
J.showAnimals(null); A.ShowAnimals(null);
for (let n = 0; n < 40; n++) { pass(311); compareDrawing("without the atlas " + n, among(MAPS), 32, n * 40, n * 20, 1600, 1200); }

const kind = (more) => ({ ...BOOK.kinds.pigeon, hours: null, rain: "any", hop: 0, lift: 0, ...more });
const ODD = {
    tile: 8,
    kinds: {
        none: kind({ poses: { rest: "p.{look}", go: "p.{way}.{look}" }, ways: undefined, words: {}, likes: [] }),
        side: kind({ poses: { rest: "p.{way}" }, ways: ["down"], lift: 2, on: "air", slot: 11 }),
        tall: kind({ poses: { rest: "p.{way}", come: "p.{look}{look}", rested: "" }, ways: ["up", "left"], hop: 0.7, on: "ground", hours: [22, 4], rain: "out", unseen: ["shelter"] }),
        loft: kind({ poses: { rest: "p.left" }, ways: ["left"], hours: [4, 22], rain: "wakes", line: true, finds: true }),
    },
    poses: {
        "p.left": { at: [3, 4], size: [16, 16], box: [1, 2, 15, 16], count: 3, ms: 90 },
        "p.down": { at: null, size: [6, 3], box: [0, 0, 6, 3], count: 2, ms: 120, inks: { a: "010203", b: "0a0b0c" }, frames: [["aa.bba", "......", "a.a.a."], ["bbbbbb", ".b", "ab"]] },
        "p.up": { at: null, size: [6, 3], box: [0, 0, 6, 3], count: 1, ms: 50 },
    },
    animals: [
        { id: "n", kind: "none", look: "left", map: "m", spots: [[3, 3, 0], [5, 4, 1]], home: [1, 1, 0], seed: 77 },
        { id: "s", kind: "side", look: "", map: "m", spots: [[3, 3, 0], [9, 4, 0.5], [3, 8, 0]], home: [1, 1, 0], seed: 1234567 },
        { id: "t", kind: "tall", look: "x", map: "m", spots: [[3, 3, 0], [3, 3.5, 0]], home: [1, 1, 0], seed: 4321 },
        { id: "twice", kind: "side", look: "", map: "m", spots: [[1, 1, 0]], home: [1, 1, 0], seed: 5 },
        { id: "l", kind: "loft", look: "", map: "k", spots: [[3, 3, 0], [9, 3, 0]], home: [1, 1, 0], seed: 99, turns: { "0-1": [[4, 4, 0]], "2-0": [[2, 2, 0], [2, 1, 0]] } },
        { id: "twice", kind: "none", look: "down", map: "k", spots: [[2, 2, 0]], home: [1, 1, 0], seed: 6 },
    ],
};
side = 0; J.knowAnimals(structuredClone(ODD)); await J.loadFauna();
side = 1; A.KnowAnimals(structuredClone(ODD)); A.LoadFauna();
side = 0;
same("what was said of the scripts that are not there", warned[0], warned[1]);
check("something was said of them", warned[0].length === 4 && warned[0][0] === "village: fauna-none.js:");
const picture = { name: "atlas" };
for (let n = 0; n < 2500 * FEW; n++) {
    if (n % 50 === 0) { clock.date += 7777777; J.showAnimals(n % 100 ? picture : null); A.ShowAnimals(n % 100 ? picture : null); }
    pass(230);
    if (n % 40 === 0) {
        const acts = {};
        for (const id of ["n", "s", "t", "twice", "l"]) if (die() < 0.6) acts[id] = act(J.animalOf(id), J.clock());
        tell({ now: J.clock(), acts });
        const id = among(["n", "s", "t"]);
        J.tendedAnimal({ animal: id, do: "pet" }); A.TendedAnimal({ animal: id, do: "pet" });
    }
    for (const id of ["n", "s", "t", "twice", "l"]) {
        exact(() => `odd ${id} ${n}`, J.stateAt(J.animalOf(id)), A.StateAt(A.AnimalOf(id)));
        exact(() => `odd ${id} seen ${n}`, J.look(J.animalOf(id)), A.Look(A.AnimalOf(id)));
    }
    for (const map of ["m", "k"]) {
        exact(`the odd ones of ${map}`, J.animalsOf(map).map(({ one }) => one.id), A.AnimalsOf(map).map(({ One }) => One.id));
        compareDrawing(`odd ${map} ${n}`, map, 24, -30, -30, 400, 300);
        const x = from(0, 10), y = from(0, 9);
        exact(() => `odd one at ${x}, ${y}`, J.animalAt(map, x, y)?.id, A.AnimalAt(map, x, y)?.id);
    }
}

// Scripts given by hand, one of which fails
J.showAnimals(picture); A.ShowAnimals(picture);
warned[0].length = warned[1].length = 0;
const calls = [[], []];
side = 0;
await J.loadFauna(async (name) => { if (name === "tall") throw new Error("no"); return { place(seen) { calls[0].push(name); if (name === "loft") seen.pose = ""; } }; });
side = 1;
A.LoadFauna((name) => { if (name === "tall") throw new Error("no"); return { Place(seen) { calls[1].push(name); if (name === "loft") seen.Pose = ""; } }; });
side = 0;
for (const id of ["n", "s", "t", "l"]) exact("by hand " + id, J.look(J.animalOf(id)), A.Look(A.AnimalOf(id)));
same("scripts given by hand", calls[0], calls[1]);
same("one that fails", warned[0], warned[1]);
check("they were called", calls[0].length === 3 && warned[0].length === 1);

// Dots of any size, seen or not
for (let n = 0; n < 400 * FEW; n++) {
    const args = [from(-20, 20), from(-20, 20), from(0, 9), from(0, 9), among(["#fff", "#123456"]), ...among([[], [1], [0.4], [0], [-0.3], [1.7]])];
    J.loadFauna(async (name) => ({ over: (ink) => ink.dot(...args) }));
    A.LoadFauna(() => ({ Place() {}, Under() {}, Over: (ink) => ink.Dot(...args), Tends: false }));
    await new Promise((then) => setImmediate(then));
    compareDrawing(`dot ${args}`, "m", among([16, 24, 21.3, 7]), from(-60, 0), from(-60, 0), 400, 300);
}

// Nothing at all
for (const nothing of [null, undefined, {}]) {
    J.knowAnimals(nothing); A.KnowAnimals(nothing);
    same("no animals", [J.animalsOf("1"), J.animalOf("cat-1"), J.animalAt("1", 3, 3)], [A.AnimalsOf("1"), A.AnimalOf("cat-1"), A.AnimalAt("1", 3, 3)]);
    compareDrawing("no animals", "1", 32, 0, 0);
}

// --- was all of it there? ---

const need = [];
for (const [name, { hours: awake, rain, unseen }] of Object.entries(BOOK.kinds)) {
    const doings = ["rest", "go", ...(awake ? ["sleep"] : []), ...(rain === "in" || rain === "out" ? ["shelter"] : []), "flee", "fled", "come", "called", "fed", "back"];
    for (const doing of doings) need.push([`${name} ${doing}`, 30 * FEW]);
    for (const doing of doings) if (!unseen.includes(doing)) need.push([`${name} ${doing} seen`, 30 * FEW]);
}
for (const [what, least] of [...need, ["touched", 100 * FEW], ["missed", 100 * FEW]]) check(`too little of: ${what} (${seenDoing.get(what) ?? 0})`, (seenDoing.get(what) ?? 0) >= least);
check("all weathers, day and night " + weathers + " " + hours, weathers.every((many) => many > 200 * FEW) && hours.every((many) => many > 200 * FEW));
check("much was drawn", lines > 1e6 * FEW, String(lines));
console.warn = warn;
console.log(`${LIVES * ONES.length} lives, ${instants * ONES.length} looks of ${ONES.length} animals at ${instants} instants (fair, rain, storm: ${weathers}), ${lines} lines of drawing`);
done("animals, fauna");
