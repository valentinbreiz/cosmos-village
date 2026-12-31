// acts.js against Things/Acts*.cs and ActPen.cs: each act from its first
// instant to its last, on the member and on the map, done in every direction,
// with and without something that came of it; where a line lands around the
// real pond; what is said over whoever got better.
//
//     BUNDLE=out.js node acts.test.mjs            FEW=1: a part of it, for mutants.mjs
import { check, clock, done, pass, same, sameDrawing } from "../village.mjs";
import { A, both, FEW, I, KEYS, know, Lot, meet, met, sameLaid, V, wanted, WORLD } from "./sides.mjs";

const T = V.Acts, lot = new Lot(77), STEP = FEW < 1 ? 47 : 19;

// --- where there is water ---

const FORESTS = WORLD.maps.filter((map) => map.forest?.floor);
both("castFrom", "CastFrom", "1", 5, 5, 0);
for (const maps of [undefined, [], [{ id: 1 }, { id: 2, forest: {} }], [{ id: 9, forest: { floor: { keys: { a: "forest.floor.pond.all.1", b: "forest.floor.grass", c: "forest.floor.ripple.2", d: "forest.floor.pond.edge", e: "x.forest.floor.ripple." }, layers: [["aab..", "bcdea"], [".b..."], ["..a..", "z...b", "aaaaa"]] } } }],
    [{ id: 9, forest: { floor: { keys: { a: "forest.floor.pond.all.1", b: "forest.floor.grass" }, layers: [["aab..", "bbbba"], [".b...", null]] } } }], WORLD.maps]) {
    A.knowWater(maps); T.KnowWater(maps);
    for (const id of ["1", 1, "2", "9", 9, "nowhere"]) for (let x = -4; x < 9; x++) for (let y = -4; y < 6; y++) for (const f of [0, 3]) spot(id, x, y, f);
}
/** Where that line lands, on both sides. */
function spot(map, x, y, f, id) {
    const js = A.castFrom(map, x, y, f, id), cs = T.CastFrom(map, x, y, f, id);
    same(`a line of ${id} from ${x}, ${y} on ${map}`, js, cs && [cs.x, cs.y]);
    return js;
}
const banks = [];       // [x, y, f, where the line goes]
for (const { id, width, height } of FORESTS) for (let x = 0; x < width; x += 0.75) for (let y = 0; y < height; y += 0.75) {
    const f = Math.floor(x * 4 + y) % 4, cast = spot(String(id), x, y, f, "@me");
    if (cast) banks.push([x, y, f, cast]);
}
check("one can fish somewhere", banks.length > 100, String(banks.length));
for (const [x, y] of banks) for (const f of [0, 1, 2, 3, 4, undefined, null, "1", -1]) if (lot.is(0.3)) spot("1", x, y, f, lot.of(["@me", "@you", "é🍎", 7, "", undefined]));

know();

// --- what is only counted ---

same("how long it bounces", A.BOUNCE_MS, T.BounceMs);
for (let t = -60; t < 1500; t += 0.5) { both("dug", "Dug", t); both("risen", "Risen", t); both("soaked", "IsSoaked", t); both("bounce", "Bounce", t); }
for (const t of [Infinity, -Infinity, 299.999, 300.001, 329.99, 330.01, 419.99, 420.01, 519.99]) { both("dug", "Dug", t); both("risen", "Risen", t); both("soaked", "IsSoaked", t); both("bounce", "Bounce", t); }
for (let t = -20; t < 1700; t += 7) for (const pixel of [1, 2, 3.6]) sameDrawing(`the lights of ${t}`, (ctx) => A.drawRise(ctx, pixel, 100.5, 80.25, t), (ctx) => T.DrawRise(ctx, pixel, 100.5, 80.25, t));

// --- one act, at each instant ---

const ENDLESS = Symbol("goes on");
/** Everything that is seen and said of @me at this instant. */
function look(name, px) {
    for (const id of ["@me", "@nobody"]) { both("doing", "Doing", id); both("untilShown", "UntilShown", id); both("untilEaten", "UntilEaten", id); }
    const laid = sameLaid(name + ", on the map", (all, ctx) => A.drawOnMap(all, ctx, "1", px, 60.5, 40, { draw: I.drawThing, sizeOf: I.sizeOf }), (all, ctx) => T.DrawOnMap(all, ctx, "1", px, 60.5, 40));
    sameLaid(name + ", on another map", (all, ctx) => A.drawOnMap(all, ctx, "2", px, 60.5, 40, { draw: I.drawThing, sizeOf: I.sizeOf }), (all, ctx) => T.DrawOnMap(all, ctx, "2", px, 60.5, 40));
    const worn = sameDrawing(name + ", on them", (ctx) => I.drawWorn(ctx, "@me", px, 200, 150.5, "#5a8dee"), (ctx) => V.Items.DrawWorn(ctx, "@me", px, 200, 150.5, "#5a8dee"));
    if (laid) meet("on the map"); if (worn) meet("on them");
    return A.doing("@me");
}
/** One act from its beginning to its end and a little more; `ends`: after how long the server says so, and with what. `edges`: just before, at and just after every ten ms. */
function play(name, said, { ends = ENDLESS, got, px = 32, most = 5200, step = STEP, edges = false } = {}) {
    A.stopAll(); T.StopAll();
    // From a whole number: what is worked out of the clock is then as exact as its edges
    pass(Math.ceil(clock.now) - clock.now);
    both("act", "Act", { id: "@me", map: "1", x: 20, y: 12, ...said });
    let after = 0;
    for (let t = 0, over = false, n = 0, by = step; t < most; t += by, n++) {
        by = edges ? [0.5, 9, 0.5][n % 3] : step;
        if (!over && ends !== ENDLESS && t >= ends) { over = true; both("endAct", "EndAct", "@me", got); }
        if (!look(`${name} at ${t}`, px)) { if (++after > 2) break; }
        else meet(said.do);
        pass(by);
    }
    // It is over: another end changes nothing
    if (ends !== ENDLESS) both("endAct", "EndAct", "@me", { rope: 1 });
}
const hold = (hand) => { I.dress("@me", { hand, head: "cap.red" }); V.Items.Dress("@me", { hand, head: "cap.red" }); };

const ROUND = [[0, 1], [1, 0], [-1, 0], [0, -1], [1, 1], [-1, -1], [-0.25, 1], [0.25, -1], [0.5, 0.75], [-0.75, 0.25], [0, 0]];
const near = (dx, dy) => [20 + dx, 12 + dy];
const GOT = [null, undefined, {}, { "rope": 1 }, { "nothing": 1, "worm": 2 }];
const few = (list, n) => (FEW < 1 ? [list[n % list.length]] : list);

// Eaten and drunk: every thing there is, some with crumbs, some that smoke
hold("apple");
for (const key of KEYS) for (const what of ["eat", "shrink"]) if (FEW === 1 || ["apple", "coffee"].includes(key)) play(`${what} ${key}`, { do: what, key }, { px: what === "eat" ? 32 : 48.5 });
play("eat and get", { do: "eat", key: "apple", got: { rope: 1 } });
hold(undefined); play("eat with nothing in the hand", { do: "eat", key: "bread" }); play("eat nothing", { do: "eat" });
// Dug, in every direction
hold("shovel");
for (const [n, at] of ROUND.entries()) for (const got of few(GOT, n)) play(`dig ${at} for ${Object.keys(got ?? {})}`, { do: "dig", key: "shovel", to: [near(...at)], got }, { px: n % 2 ? 32 : 17.6 });
play("dig nowhere", { do: "dig", to: [] }); play("dig nowhere at all", { do: "dig" }); play("dig twice", { do: "dig", to: [near(1, 0), near(5, 5)] });
// Planted
for (const [n, key] of ["flower.pink", "sunflower", "flower.red", "flower.white"].entries()) for (const [i, at] of ROUND.entries()) if (FEW === 1 || i % 4 === n) { hold(i % 3 ? key : undefined); play(`plant ${key} ${at}`, { do: "plant", key, to: i === 10 ? [] : [near(...at)], got: GOT[i % 5] }); }
// Watered: one, some, a row on the left, all around
hold("bucket.full");
for (const to of [[], [near(1, 0)], [near(-1, 0)], [near(0, 1)], [near(-0.05, 0.5)], [near(-0.25, 4.5)], [near(-0.25, 5.5)], [near(-1, 0), near(-1, 1), near(-0.25, 1.5)], [near(1, 0), near(-1, 0)], ROUND.map((at) => near(...at))]) play(`water ${to.length} from ${to[0]}`, { do: "water", key: "bucket.full", to });
// Filled, at a piece on each side of them
hold("bucket");
const PIECES = [null, { x: 21, y: 12, width: 2, height: 1 }, { x: 17, y: 11, width: 3, height: 2 }, { x: 19, y: 14, width: 2, height: 2 }, { x: 19.5, y: 9, width: 2, height: 1 }, { x: 19.5, y: 11.6, width: 2, height: 1 }];
for (const piece of PIECES) for (const got of [null, { "bucket.full": 1 }]) play(`fill at ${piece?.x}`, { do: "fill", key: "bucket", piece, got });
play("fill, half way", { do: "fill", key: "bucket", piece: PIECES[1] }, { step: 25 });
// Unlocked
for (const piece of PIECES) for (const got of GOT) if (FEW === 1 || got) play(`open ${piece?.x}`, { do: "open", key: "key", piece, got, to: piece ? [[piece.x, piece.y]] : [] });
// The door, and the water, right where they stand, on the first row of the map; and no door at all there
play("open from where the door is", { do: "open", key: "key", y: 0, piece: { x: 20, y: 0, width: 2, height: 1 }, got: { worm: 1 } }); play("fill from where the water is", { do: "fill", key: "bucket", y: 0, piece: { x: 20, y: 0, width: 1, height: 1 } });
play("open nothing on the first row", { do: "open", key: "key", y: 0 });
// As near as one may be and still have a side
play("dig a pixel away", { do: "dig", to: [[20.0625, 12]] }); play("dig less than a pixel away", { do: "dig", to: [[20.0624, 12]] });
play("open a piece that is far", { do: "open", key: "key", piece: { x: 25, y: 20, width: 3, height: 4 }, got: { "cap.red": 1 } });
// Made
for (const got of GOT) for (const key of ["rod", undefined]) play("make", { do: "make", key, got });
// Read aloud, by whoever holds the book or not
for (const hand of ["book", undefined]) { hold(hand); play("read", { do: "read", key: "book" }); }
// Thrown
for (const [n, at] of [...ROUND, null].entries()) for (const f of n < 4 || !at || !at[0] ? [0, 1, 2, 3, 9] : [0]) { hold(n % 5 ? "basketball" : undefined); play(`throw ${at} ${f}`, { do: "throw", key: "basketball", f, to: at ? [near(...at.map((way) => way * 4))] : [] }, { step: 7 }); }
// Things nobody can do, and those that go on for ever
hold("apple");
for (const what of ["dance", "", undefined]) { play("no such act", { do: what }); check("nothing is done", A.doing("@me") === null && T.Doing("@me") === null); }

// Grilled, at a fire on each side, and brought back early, half done, done, turned twice; or left
hold("fish.raw");
for (const piece of PIECES) for (const [ends, got] of [[120, { "fish.raw": 1 }], [900, null], [1650, { "fish.grilled": 1 }], [2600, { "fish.grilled": 2 }], [1000, {}], [ENDLESS, null]]) if (FEW === 1 || ends === 2600 || !piece) play(`grill at ${piece?.x} for ${String(ends)}`, { do: "grill", key: "fish.raw", piece }, { ends, got });

// Fished, the line thrown to each side; caught, lost, left, by day and by night, by somebody small too
hold("rod");
const sides = [[], [], [], []];
for (const bank of banks) { const dx = bank[3][0] - bank[0] - 0.5, dy = bank[3][1] - bank[1] - 0.35; sides[Math.abs(dx) > Math.abs(dy) ? (dx < 0 ? 0 : 1) : dy < 0 ? 2 : 3].push(bank); }
for (const [n, side] of sides.entries()) {
    check("one fishes to side " + n, side.length > 0);
    for (let k = 0; k < (FEW < 1 ? 1 : 5); k++) {
        const [x, y, f] = lot.of(side);
        for (const [ends, got] of [[100, {}], [300, { "fish.raw": 1 }], [600, { worm: 1 }], [780, {}], [1500, { "fish.raw": 1 }], [2350, {}], [2400, null], [ENDLESS, null]]) {
            if (k === 1) { both("shrink", "Shrink", "@me", 4); }
            play(`fish from ${x}, ${y} for ${String(ends)}`, { do: "fish", key: "rod", x, y, f }, { ends, got, px: [32, 17.6, 48][k % 3], step: ends === ENDLESS ? STEP * 2 : STEP });
        }
    }
}
// A line that goes straight down or up has no side: what gets away goes to the right
const straight = Array.from({ length: 200 }, (_, n) => "@s" + n).map((id) => [id, banks.find(([x, y, f]) => A.castFrom("1", x, y, f, id)?.[0] === x + 0.5)]).find(([, bank]) => bank);
check("somebody's line is straight", !!straight);
both("act", "Act", { id: straight[0], do: "fish", key: "rod", map: "1", x: straight[1][0], y: straight[1][1], f: straight[1][2] }); pass(900); both("endAct", "EndAct", straight[0], {});
for (let t = 0; t < 700; t += STEP) { look("a straight line gets away " + t, 32); pass(STEP); }
{ const [x, y] = sides[3][0]; play("fish without looking anywhere", { do: "fish", key: "rod", x, y }, { ends: 700, got: { worm: 1 } }); play("throw without looking anywhere", { do: "throw", key: "basketball" }, { step: 13 }); }
play("fish where there is no water", { do: "fish", key: "rod", x: -50, y: -50 }, { ends: 700, got: { "fish.raw": 1 } });
play("fish on a map without any", { do: "fish", key: "rod", map: "2" }, { ends: 700, got: {} });
// An end that comes for what ends by itself, and for nobody
both("act", "Act", { id: "@me", do: "eat", key: "apple", map: "1", x: 1, y: 1 }); both("endAct", "EndAct", "@me", null); both("doing", "Doing", "@me");
both("endAct", "EndAct", "@nobody", {}); for (const got of [0, "", false, undefined]) { both("act", "Act", { id: "@me", do: "fish", map: "1", x: 1, y: 1 }); both("endAct", "EndAct", "@me", got); both("doing", "Doing", "@me"); }

// Each once more, around every ten ms: the moments where one thing follows another are all among them
for (const [hand, said, how] of [["apple", { do: "eat", key: "apple", got: { rope: 1 } }], ["coffee", { do: "eat", key: "coffee" }], ["apple", { do: "shrink", key: "mushrooms.red" }], ["shovel", { do: "dig", to: [near(1, 0.5)], got: { rope: 1 } }], ["flower.pink", { do: "plant", key: "flower.pink", to: [near(-1, 0)], got: { rope: 1 } }],
    ["bucket.full", { do: "water", to: [near(1, 0), near(1, 1)] }], ["bucket", { do: "fill", piece: PIECES[1], got: { "bucket.full": 1 } }], ["key", { do: "open", key: "key", piece: PIECES[2], got: { "cap.red": 1 } }], ["stick", { do: "make", key: "rod", got: { rod: 1 } }], ["book", { do: "read", key: "book" }], ["basketball", { do: "throw", to: [near(3, 1)] }],
    ["fish.raw", { do: "grill", key: "fish.raw", piece: PIECES[1] }, { ends: 3000, got: { "fish.grilled": 1 } }], ["fish.raw", { do: "grill", key: "fish.raw", piece: PIECES[1] }, { ends: 200, got: {} }],
    ...[[0, 3300], [1, 4300]].flatMap(([n, ends]) => { const [x, y, f] = sides[n][3]; return [["rod", { do: "fish", key: "rod", x, y, f }, { ends, got: n ? { "fish.raw": 1 } : {}, most: 8000 }], ["rod", { do: "fish", key: "rod", x, y, f }, { ends: 750, got: n ? {} : { worm: 1 } }]]; })]) {
    hold(hand); play(`${said.do}, every ten ms`, said, { edges: true, ...how });
}

// --- flowers that bloom, and who got better ---

A.stopAll(); T.StopAll();
for (const key of [...KEYS.filter((one) => /flower/.test(one)), "apple", null]) {
    both("bloom", "Bloom", "1", key, 21.25, 13); pass(200); both("bloom", "Bloom", 1, key, 25, 13); both("bloom", "Bloom", "2", key, 25, 13);
    for (let t = 0; t < 1000; t += STEP) { look(`${key} blooms ${t}`, 32); pass(STEP); }
}
const rose = (js, cs) => same("what rose", js, cs);
for (const what of [null, { do: "dig", key: "shovel", to: [near(1, 0)] }, { do: "fish", key: "rod" }, { do: "grill", key: "fish.raw" }, { do: "make", key: "rod" }]) for (const ends of [null, 200]) {
    A.stopAll(); T.StopAll();
    if (what) both("act", "Act", { id: "@me", map: "1", x: 20, y: 12, ...what });
    if (ends !== null) { pass(ends); both("endAct", "EndAct", "@me", { worm: 1 }); }
    both("rise", "Rise", "@me", "Digging level 3");
    for (let t = 0; t < 7000; t += 53) {
        rose(A.roseOf("@me"), T.RoseOf("@me")); rose(A.roseOf("@nobody"), T.RoseOf("@nobody"));
        if (A.roseOf("@me")) meet("rose");
        // Drawn over them, with what they do
        sameDrawing(`rises ${t}`, (ctx) => { I.drawWorn(ctx, "@me", 32, 200, 150, "#fff"); I.drawRisen(ctx); }, (ctx) => { V.Items.DrawWorn(ctx, "@me", 32, 200, 150, "#fff"); V.Items.DrawRisen(ctx); });
        pass(53);
    }
}
// At moments that are given, not the clock's
both("act", "Act", { id: 7, do: "dig", map: 1, x: 1, y: 1, got: { worm: 1 } }, 500000);
for (let at = 499900; at < 502500; at += 90) { both("doing", "Doing", 7, at); both("untilShown", "UntilShown", 7, at); }
both("rise", "Rise", 7, "Up", 600000); for (let at = 600000; at < 604200; at += 90) { both("roseOf", "RoseOf", 7, at); both("roseOf", "RoseOf", "7", at); }
both("rise", "Rise", 8, "Up", 650000); for (const at of [651399, 651399.5, 651400, 651400.5, 651401, 653799, 653799.5, 653800, 653800.5]) both("roseOf", "RoseOf", 8, at);
for (const [what, last] of [["eat", 1000], ["shrink", 1000], ["dig", 0]]) { both("act", "Act", { id: "@me", do: what, map: "1", x: 1, y: 1 }, 700000); for (const at of [699000, 700000, 700000 + last - 1, 700000 + last, 701249, 701250]) both("untilEaten", "UntilEaten", "@me", at); }

// --- several at once, by lot ---

A.stopAll(); T.StopAll();
const WHO = ["@me", "@b", "@c", "@d"], ALL = ["eat", "shrink", "dig", "plant", "water", "fill", "open", "make", "read", "throw", "fish", "fish", "grill"];
for (let n = 0; n < 5000 * FEW; n++) {
    const id = lot.of(WHO), [x, y, f] = lot.of(banks), around = () => [x + lot.quarter(-2, 2), y + lot.quarter(-2, 2)];
    if (lot.is(0.5)) both("act", "Act", { id, do: lot.of(ALL), key: lot.of(KEYS), map: lot.is(0.9) ? "1" : "2", x, y, f, to: Array.from({ length: lot.below(4) }, around), got: lot.of([null, {}, { [lot.of(KEYS)]: 1 }]), piece: lot.is(0.5) ? { x: x + lot.quarter(-3, 3), y: y + lot.quarter(-3, 3), width: 1 + lot.below(3), height: 1 + lot.below(3) } : null });
    if (lot.is(0.3)) both("endAct", "EndAct", id, lot.of([null, {}, { [lot.of(KEYS)]: 1 }]));
    if (lot.is(0.1)) both("bloom", "Bloom", "1", lot.of(KEYS), x, y);
    if (lot.is(0.1)) both("rise", "Rise", id, "Fishing level " + n);
    if (lot.is(0.1)) both("shrink", "Shrink", id, lot.below(3));
    if (lot.is(0.03)) both("onlyActing", "OnlyActing", WHO.filter(() => lot.is(0.6)));
    if (lot.is(0.3)) { const on = { hand: lot.of([undefined, ...KEYS]) }; both("dress", "Dress", id, on); }
    const px = lot.of([16, 32, 57.6]);
    sameLaid(`by lot ${n}`, (all, ctx) => A.drawOnMap(all, ctx, "1", px, 300, 200, { draw: I.drawThing, sizeOf: I.sizeOf }), (all, ctx) => T.DrawOnMap(all, ctx, "1", px, 300, 200));
    sameDrawing(`by lot ${n}, them`, (ctx) => { for (const who of WHO) I.drawWorn(ctx, who, px, 200, 150, "#5a8dee"); I.drawRisen(ctx); }, (ctx) => { for (const who of WHO) V.Items.DrawWorn(ctx, who, px, 200, 150, "#5a8dee"); V.Items.DrawRisen(ctx); });
    for (const who of WHO) { both("doing", "Doing", who); both("untilShown", "UntilShown", who); both("roseOf", "RoseOf", who); }
    pass(lot.of([5, 16, 33, 120, 400, 900]));
}

wanted(20 * FEW, ...ALL, "rose"); wanted(2000 * FEW, "on the map", "on them");
console.log([...met].map(([what, many]) => what + " " + many).join(", "));
done("acts");
