// items.js against Things/Items*.cs: every thing of the real book, drawn, worn
// and held; what lies, flies, grows and is buried; what one does with a thing
// at each piece of the real furniture; then a long life of all of it by lot.
//
//     BUNDLE=out.js node items.test.mjs            FEW=1: a part of it, for mutants.mjs
import { check, clock, done, pass, same, sameDrawing } from "../village.mjs";
import { A, ATLAS, both, BOOK, FEW, heap, I, KEYS, know, Lot, meet, player, sameLaid, sky, V, wanted, WORLD } from "./sides.mjs";

const T = V.Items, lot = new Lot(20261230);

// --- before anything is known ---

const drawThing = (name, ...given) => sameDrawing(name, (ctx) => I.drawThing(ctx, ...given), (ctx) => T.DrawThing(ctx, ...given));
both("kindOf", "KindOf", "apple"); both("leastZoom", "LeastZoom");
for (const what of ["dig", "read", "make", "eat", "plant", "water"]) {
    both("act", "Act", { id: "me", do: what, key: "apple", map: "1", x: 1, y: 1 }); both("rise", "Rise", "me", "Up");
    for (const wait of [80, 300, 2100, 700, 4000]) { sameDrawing(`${what} before there is a book`, (ctx) => { I.drawWorn(ctx, "me", 40, 100, 90, "#123"); I.drawRisen(ctx); }, (ctx) => { T.DrawWorn(ctx, "me", 40, 100, 90, "#123"); T.DrawRisen(ctx); }); pass(wait); }
}
drawThing("a thing nobody knows", "apple", 10, 20, 32);
for (const book of [undefined, {}, { tile: 32 }, { hand: [1, 2], kinds: [] }, { kinds: [{ key: "apple", name: "Apple", slot: "hand", right: 1, low: 2 }] }]) {
    know(book);
    both("kindOf", "KindOf", "apple");
    both("onOf", "OnOf", { hand: "apple" });
    both("madeOf", "MadeOf", "stick", new Map([["stick", 1], ["rope", 1]]));
    drawThing("a small book", "apple", 10.4, 20.5, 32);
    I.dress("me", { hand: "apple" }); T.Dress("me", { hand: "apple" });
    sameDrawing("a small book, worn", (ctx) => I.drawWorn(ctx, "me", 32, 100, 90, "#123456"), (ctx) => T.DrawWorn(ctx, "me", 32, 100, 90, "#123456"));
}
I.dress("me", null); T.Dress("me", null);

// --- every thing there is ---

same("the slots", new Map(Object.entries(I.SLOTS)), T.Slots);
same("the reach", I.REACH, T.Reach);
for (const picture of [null, ATLAS]) {
    know(BOOK, picture);
    for (const key of [...KEYS, "nothing", "", "é🍎", null, undefined]) {
        both("kindOf", "KindOf", key);
        if (typeof key === "string") for (const [left, bottom, size] of [[0, 32, 32], [10.4, 20.5, 16], [-3.5, 7.49, 47.25], [100.5, 100.5, 33]]) drawThing(`${key} ${left} ${size}`, key, left, bottom, size);
    }
    // Worn and held, each in its place, over tokens of several sizes
    for (const key of [...KEYS, "nothing"]) for (const slot of ["face", "head", "hand"]) for (const [px, x, y] of [[32, 100, 90], [17.6, 33.3, 41.7], [64, 640.5, 400.25]]) {
        I.dress("me", { [slot]: key }); T.Dress("me", { [slot]: key });
        same(`${key} at the ${slot}`, I.wornBy("me"), T.WornBy("me"));
        const drawn = sameDrawing(`${key} at the ${slot}, drawn`, (ctx) => I.drawWorn(ctx, "me", px, x, y, "#ff9a2e"), (ctx) => T.DrawWorn(ctx, "me", px, x, y, "#ff9a2e"));
        meet(drawn ? "worn " + slot : "not worn there");
    }
    const all = { face: "glasses", head: "hat.chef", hand: "rod" };
    I.dress("me", all); T.Dress("me", all);
    sameDrawing("all three at once", (ctx) => I.drawWorn(ctx, "me", 40, 50, 60, "#fff"), (ctx) => T.DrawWorn(ctx, "me", 40, 50, 60, "#fff"));
}
wanted(6, "worn face"); wanted(30, "worn head"); wanted(100, "worn hand", "not worn there");

// --- what one has on ---

for (const said of [undefined, null, 5, "hand", [], ["rod"], {}, { hand: "rod" }, { head: "rod" }, { hand: "cap.red", head: "cap.red" }, { face: "glasses", head: "beanie", hand: "apple", foot: "apple" }, { hand: null, head: 3 }, { hand: ["rod"] }]) {
    both("onOf", "OnOf", said);
    same("the order of what one has on", JSON.stringify(I.onOf(said)), JSON.stringify(T.OnOf(said)));
    both("dress", "Dress", "@a", said); both("wornBy", "WornBy", "@a");
}
for (const id of ["@a", "@b", "7", undefined, null]) { both("dress", "Dress", id, { hand: "apple" }); both("wornBy", "WornBy", id); }
both("wornBy", "WornBy", "undefined");
I.wornBy("@a").hand = "changed"; T.WornBy("@a").hand = "changed";
both("wornBy", "WornBy", "@a");
for (const kept of [["@a", 7, undefined], ["@a"], []]) {
    both("onlyDressed", "OnlyDressed", kept);
    for (const id of ["@a", "@b", "7", undefined, null]) both("wornBy", "WornBy", id);
}

// --- what one makes and does ---

const PIECES = new Map(), named = (piece) => piece.definitionKey;
for (const map of WORLD.maps) for (const piece of [...(map.decorations ?? []), ...(map.groundTiles ?? [])]) {
    const key = named(piece) + !!piece.rooted;
    if (!PIECES.has(key)) PIECES.set(key, piece);
}
for (const [n, item] of WORLD.buildCatalog.entries()) if (![...PIECES.values()].some((piece) => named(piece) === item.key)) {
    PIECES.set(item.key + "-", { id: "c" + n, definitionKey: item.key, x: n % 9, y: n % 7, width: item.footprintWidth ?? 1, height: item.footprintHeight ?? 1 });
}
for (const rooted of [true, false, undefined]) PIECES.set("forest.fishing" + rooted + "+", { id: "f" + rooted, definitionKey: "forest.fishing.rods", x: 3, y: 4, width: 2, height: 1, rooted });
const pieces = [...PIECES.values()], MEANT = ["decor.stone-fountain", "civic.stone-fountain", "bathroom.sink", "bathroom.vanity", "forest.fishing", "forest.house.mushroom", "forest.campfire"];
const doable = pieces.filter((piece) => MEANT.some((start) => named(piece).startsWith(start)));
check("some pieces to do something at", doable.length > 5, String(doable.length));
/** What it says of the deed, of either side. */
const deed = (one) => one && { key: one.key ?? one.Key, not: one.not ?? one.Not, label: one.label ?? one.Label, hold: !!(one.hold ?? one.Hold), piece: (one.piece ?? one.Piece)?.id };
const bags = [[], ["stick"], ["rope"], ["stick", "rope"], ["bucket"], ["fish.raw"], ["key", "rod"], ["rod", "bucket", "fish.raw", "key"], ["bucket.full", "apple"]];
for (const keys of bags) for (const many of [1, 2]) {
    const bag = new Map(keys.map((key) => [key, many]));
    for (const hand of [undefined, ...KEYS]) for (const head of [undefined, "hat.chef", "helmet"]) {
        const on = { ...(hand ? { hand } : {}), ...(head ? { head } : {}) };
        if (!head) for (const part of ["stick", "rope", "rod", "apple"]) same(`${part} of ${keys} and ${hand}`, I.madeOf(part, bag, on), T.MadeOf(part, bag, on));
        for (const piece of head ? doable : pieces) {
            const js = deed(I.deedAt(piece, bag, on)), cs = deed(T.DeedAt(piece, bag, on));
            same(`at ${named(piece)} with ${hand} and ${keys}`, js, cs);
            if (js) meet(js.not ? "not done" : js.label);
        }
    }
}
same("made of what is in the bag alone", I.madeOf("stick", new Map([["stick", 1], ["rope", 2]])), T.MadeOf("stick", new Map([["stick", 1], ["rope", 2]]), null));
for (let n = 0; n < 9000 * FEW; n++) {
    const bag = new Map(KEYS.filter(() => lot.is(0.1)).map((key) => [key, lot.below(4)])), on = { hand: lot.is(0.8) ? lot.of(["bucket", "rod", "fish.raw", "key"]) : lot.of(KEYS), head: lot.of([undefined, "hat.chef", "cap.red"]) };
    const around = Array.from({ length: 1 + lot.below(6) }, () => ({ ...lot.of(lot.is(0.8) ? doable : pieces), x: lot.quarter(0, 6), y: lot.quarter(0, 6), rooted: lot.of([true, false, undefined]) })).map((piece, i) => ({ ...piece, id: "p" + i }));
    const x = lot.quarter(0, 7), y = lot.quarter(0, 7);
    const js = deed(I.deedInHand(bag, on, around, x, y));
    same(`in the hand ${n}: ${on.hand}`, js, deed(T.DeedInHand(bag, on, around, x, y)));
    if (js) meet(js.piece ? "from the hand at a piece" : "from the hand");
}
wanted(20, "not done", "Fish", "Fill", "Grill a fish", "Grill two fish", "Unlock the door", "from the hand");
wanted(700 * FEW, "from the hand at a piece");

// --- how far one sees ---

for (const [far, wide] of [[false, false], [true, false], [false, true], [true, true], [false, false]]) {
    both("lookFar", "LookFar", far); both("lookWide", "LookWide", wide);
    both("leastZoom", "LeastZoom");
}

// --- how small one is ---

for (const seconds of [0, 1, 60, -1, 0.05]) {
    both("shrink", "Shrink", "@s", seconds);
    for (let t = 0; t < 2600; t += 37) { pass(37); both("sizeOf", "SizeOf", "@s"); }
}
both("shrink", "Shrink", "@t", 5, 100); for (const at of [90, 100, 250, 400, 5099, 5100, 5250, 5400, 5401, 200]) both("sizeOf", "SizeOf", "@t", at);
both("shrink", "Shrink", "@u", 5, 100); both("shrink", "Shrink", "@u", 5, 5100); for (const at of [5100, 5200, 5400, 10100, 10250]) both("sizeOf", "SizeOf", "@u", at);
// The size of one who has just eaten changes once they have
both("act", "Act", { id: "@e", do: "shrink", key: "mushrooms.red", map: "1", x: 1, y: 1 });
pass(300); both("shrink", "Shrink", "@e", 2); pass(400); both("shrink", "Shrink", "@e", 2);
for (let t = 0; t < 4000; t += 61) { pass(61); both("sizeOf", "SizeOf", "@e"); }
both("shrink", "Shrink", undefined, 3); pass(500); both("sizeOf", "SizeOf", undefined); both("sizeOf", "SizeOf", "undefined");

// --- all that lies, grows and flies, by lot ---

const LAND = ["gone", "put", "map", "ms"], MAPS = ["1", "2"], WHO = ["@a", "@b", "@c", "me"], IDS = Array.from({ length: 14 }, (_, n) => "h" + n), SPROUTS = ["g0", "g1", "g2", "g3", "g4"];
const place = () => lot.is(0.04) ? lot.of([1.1, "3", null, undefined, NaN, Infinity]) : lot.quarter(0, 12);
const heapSaid = () => (lot.is(0.03) ? lot.of([null, 5, [], ["h1"], "h1"]) : [lot.is(0.03) ? 7 : lot.of(IDS), lot.is(0.03) ? "nothing" : lot.of(KEYS), lot.is(0.06) ? lot.of([0, -1, 1.5, "2", null]) : 1 + lot.below(lot.is(0.5) ? 1 : 40), place(), place()]);
const soilSaid = () => (lot.is(0.03) ? lot.of([null, 5, [], ["g1"]]) : [lot.is(0.03) ? 7 : lot.of(SPROUTS), lot.of([null, "flower.pink", "sunflower", "flower.red", lot.is(0.2) ? "nothing" : "flower.white"]), place(), place(), lot.of([0, 1, true, false, null, "yes"])]);
const several = (most, make) => Array.from({ length: lot.below(most + 1) }, make);
const spots = (map) => Object.fromEntries(several(3, () => [lot.of(MAPS), map()]));

const DOES = {
    lie() {
        const change = { map: lot.is(0.02) ? lot.of([undefined, 5, null]) : lot.of(MAPS), put: lot.is(0.03) ? "no" : several(4, heapSaid), gone: lot.is(0.03) ? 3 : several(2, () => lot.of(IDS)) };
        if (lot.is(0.4)) change.ms = lot.of([900, 300, 4999, 5000, 0, 0.5, 1, -5, "700", null]);
        for (const key of LAND) if (lot.is(0.04)) delete change[key];
        const who = lot.is(0.5) ? [lot.quarter(0, 12), lot.is(0.05) ? 0.1 : lot.quarter(0, 12)] : lot.of([null, undefined]);
        const now = lot.is(0.1) ? [clock.now - lot.below(200)] : [];
        both("lie", "Lie", change, who, ...now);
    },
    lieAll() { const all = lot.of([undefined, null, {}, spots(() => several(9, heapSaid)), spots(() => several(9, heapSaid)), { 1: "no", 2: null }]); both("lieAll", "LieAll", all); },
    grow() {
        const change = { map: lot.is(0.02) ? 5 : lot.of(MAPS), put: lot.is(0.03) ? {} : several(3, soilSaid), gone: lot.is(0.03) ? null : several(1, () => lot.of(SPROUTS)) };
        for (const key of LAND) if (lot.is(0.04)) delete change[key];
        both("grow", "Grow", change, ...(lot.is(0.1) ? [clock.now - lot.below(900)] : []));
    },
    growAll() { both("growAll", "GrowAll", lot.of([undefined, {}, spots(() => several(4, soilSaid))])); },
    fly() {
        const flight = { map: lot.of(MAPS), id: lot.is(0.6) ? lot.of(IDS) : null, key: lot.of(["basketball", "basketball", lot.of(KEYS), lot.is(0.1) ? "nothing" : "apple"]), from: lot.is(0.03) ? lot.of([null, "no", [], [1]]) : [place(), place()], to: lot.is(0.03) ? undefined : [place(), place()], ms: lot.of([260, 600, 1400, lot.is(0.2) ? 0 : 800, lot.of([0.5, 1, 800]), lot.is(0.2) ? 5000 : 450]) };
        if (lot.is(0.2)) flight.high = lot.of([0.1, 1, null, undefined, 0]);
        both("fly", "Fly", flight, ...(lot.is(0.1) ? [clock.now + lot.below(300)] : []));
    },
    fling() { if (lot.is(0.1)) both("fly", "Fly", undefined); },
    buried() { both("showBuried", "ShowBuried", lot.of([undefined, null, "no", [], several(4, () => (lot.is(0.05) ? lot.of([null, 3, []]) : [lot.of(MAPS), place(), place()])), [["1", 60, 50], ["2", 30.25, 1], ["1", 40, 3], ["1", 45, 3]]])); },
    offer() { both("offerThings", "OfferThings", lot.of(["E", "E", "", null])); },
    gained() { both("sayGained", "SayGained", lot.of(["+1 Apple", "Nothing here", "+2 Raw fish, +1 Rope"]), ...lot.of([[], [lot.below(900)], [lot.below(300), true], [0, true]])); },
    dress() { both("dress", "Dress", lot.of(WHO), { face: lot.of([undefined, "glasses"]), head: lot.of([undefined, "cap.red", "hat.chef"]), hand: lot.of([undefined, ...KEYS]) }); },
    shrink() { both("shrink", "Shrink", lot.of(WHO), lot.of([0, 0.4, 2, 5])); },
    act() {
        const what = lot.of(["eat", "shrink", "dig", "plant", "water", "fill", "open", "make", "read", "throw", "fish", "grill", "dance"]), at = () => [lot.quarter(0, 12), lot.quarter(0, 12)];
        const said = { id: lot.of(WHO), do: what, key: lot.of([null, "coffee", lot.of(KEYS)]) ?? "apple", map: lot.of(MAPS), x: lot.quarter(0, 12), y: lot.quarter(0, 12), f: lot.below(4), to: several(3, at), got: lot.of([null, {}, { rope: 1 }, { "fish.raw": 2, worm: 1 }]), piece: lot.of([null, { x: 4, y: 5, width: 2, height: 2 }]) };
        both("act", "Act", said);
    },
    end() { both("endAct", "EndAct", lot.of(WHO), lot.of([null, {}, { "fish.raw": 1 }, { "fish.grilled": 2 }])); },
    rise() { both("rise", "Rise", lot.of(WHO), lot.of(["Fishing level 3", "Digging level 2"])); },
    sky() { const held = lot.of([null, { weather: 2, hour: 12, side: 1 }, { weather: 2, hour: 1, side: -1 }]); sky.pretend(held); V.Sky.Pretend(held); },
};
const OFTEN = ["lie", "lie", "lie", "lie", "grow", "grow", "fly", "fly", "gained", "act", "act", "dress", ...Object.keys(DOES)];
const spin = { x: 5, y: 5 };
for (let n = 0; n < Math.round(16000 * FEW); n++) {
    DOES[lot.of(OFTEN)]();
    if (lot.is(0.7)) pass(lot.of([0, 16, 16, 33, 90, 240, 420, lot.below(2500)]));
    const map = lot.of(["1", "1", "1", "2", "3"]), id = lot.of([...IDS, "none"]), x = lot.from(-1, 14), y = lot.from(-1, 14);
    const lie = I.heapsOf(map);
    same(`${n}: what lies on ${map}`, lie.map(heap), T.HeapsOf(map).map(heap));
    same(`${n}: ${id}`, heap(I.heapOf(map, id)), heap(T.HeapOf(map, id)));
    same(`${n}: at hand`, heap(I.heapNear(map, x, y)), heap(T.HeapNear(map, x, y)));
    same(`${n}: at hand, farther`, heap(I.heapNear(map, x, y, 4)), heap(T.HeapNear(map, x, y, 4)));
    if (lie.length) {
        // On a heap, or at the very edge of it
        const one = lot.of(lie), px = one.x + lot.of([0, 1, 0.5, lot.next()]), py = one.y - 0.15 + lot.of([0, 1, 0.3, lot.next()]);
        same(`${n}: clicked`, heap(I.heapAt(map, px, py)), heap(T.HeapAt(map, px, py)));
        if (I.heapAt(map, px, py)) meet("clicked");
        const qx = one.x + lot.of([1.25, -1.25, 1, 0]), qy = one.y + lot.of([0, 0.25]);
        same(`${n}: just at hand`, heap(I.heapNear(map, qx, qy)), heap(T.HeapNear(map, qx, qy)));
    }
    same(`${n}: the ground`, I.groundOf(map), T.GroundOf(map));
    const far = lot.is(0.3), px = lot.of([16, 24, 32, 32, 48, 57.6, 64]), cameraX = far ? lot.from(-200, 500) : -40, cameraY = far ? lot.from(-200, 500) : -40;
    const width = far ? lot.below(900) : 1280, height = far ? lot.below(700) : 1000, outside = lot.is(0.5);
    if (lot.is(0.5)) Object.assign(spin, { x: lot.quarter(0, 12), y: lot.quarter(0, 12) });
    const [one, two] = lot.is(0.05) ? [null, null] : player(spin.x, spin.y, lot.is(0.2));
    const drawn = sameLaid(`${n}: laid on ${map}`, (all, ctx) => I.layThings(all, ctx, map, px, cameraX, cameraY, width, height, one, outside), (all, ctx) => T.LayThings(all, ctx, map, px, cameraX, cameraY, width, height, two, outside));
    if (drawn) meet("something laid");
    // Two maps are drawn while one goes through a door: what is told goes with the ctx it was drawn on
    sameDrawing(`${n}: members`, (ctx) => { for (const [i, who] of WHO.entries()) I.drawWorn(ctx, who, px, 100 + 90 * i, 80.4, "#5a8dee"); I.drawRisen({}); if (n % 3) I.drawRisen(ctx); }, (ctx) => { for (const [i, who] of WHO.entries()) T.DrawWorn(ctx, who, px, 100 + 90 * i, 80.4, "#5a8dee"); T.DrawRisen({}); if (n % 3) T.DrawRisen(ctx); });
    sameDrawing(`${n}: what rose`, (ctx) => { I.drawWorn(ctx, "@a", px, 300, 80, "#5a8dee"); I.drawRisen(ctx); I.drawRisen(ctx); }, (ctx) => { T.DrawWorn(ctx, "@a", px, 300, 80, "#5a8dee"); T.DrawRisen(ctx); T.DrawRisen(ctx); });
}
wanted(5000 * FEW, "something laid"); wanted(500 * FEW, "clicked");

// A map that is no text is no map, and nothing is kept of it
for (const map of [5, null, undefined]) { both("grow", "Grow", { map, put: [["g9", null, 1, 1, 0]] }); both("lie", "Lie", { map, put: [["h9", "apple", 1, 1, 1]] }); both("groundOf", "GroundOf", map); same("no heap there", I.heapsOf(map).length, T.HeapsOf(map).length); }

// --- each of them alone, at each instant ---

const empty = () => { I.lieAll({}); T.LieAll({}); I.growAll({}); T.GrowAll({}); I.showBuried([]); T.ShowBuried([]); I.offerThings(null); T.OfferThings(null); A.stopAll(); V.Acts.StopAll(); pass(9000); I.fly(undefined); T.Fly(undefined); sky.pretend(null); V.Sky.Pretend(null); };
const lay = (name, { map = "1", px = 32, cameraX = 0, cameraY = 0, width = 1280, height = 800, who = null, outside = false } = {}) => {
    const [one, two] = who ? player(...who) : [null, null];
    return sameLaid(name, (all, ctx) => I.layThings(all, ctx, map, px, cameraX, cameraY, width, height, one, outside), (all, ctx) => T.LayThings(all, ctx, map, px, cameraX, cameraY, width, height, two, outside));
};
for (const picture of [ATLAS, null]) {
    I.showThings(picture); T.ShowThings(picture);
    // Every thing thrown to the left and to the right, laid down, picked up
    for (const key of picture ? KEYS : ["basketball", "apple"]) {
        empty();
        both("fly", "Fly", { map: "1", id: "h1", key, from: [3, 3], to: [8, 4], ms: 900 }); both("fly", "Fly", { map: "1", id: null, key, from: [9, 6], to: [2, 5], ms: 700 });
        both("lie", "Lie", { map: "1", put: [["h1", key, 1, 8, 4]] });
        for (let t = 0; t <= 1500; t += 50) { check(`${key} is seen`, lay(`${key} flies ${t}`) || t >= 1500); pass(50); }
        both("lie", "Lie", { map: "1", put: [["h2", key, 3, 5, 5]] }, [4, 5]); for (let t = 0; t < 800; t += 40) { lay(`${key} is laid down ${t}`); pass(40); }
        both("lie", "Lie", { map: "1", put: [["h2", key, 2, 5, 5]] }, [4, 5]); for (let t = 0; t < 300; t += 40) { lay(`one ${key} is taken ${t}`); pass(40); }
        both("lie", "Lie", { map: "1", gone: ["h2"] }, [6, 5]); for (let t = 0; t < 300; t += 40) { lay(`${key} is picked up ${t}`); pass(40); }
    }
    // A storm blows them about, and pushes each
    empty();
    both("lie", "Lie", { map: "1", put: KEYS.slice(0, 12).map((key, n) => ["s" + n, key, 1 + n % 2, 2 + n, 3 + n % 5]) });
    for (const side of [1, -1]) {
        const held = { weather: 2, hour: 12, side }; sky.pretend(held); V.Sky.Pretend(held);
        both("lie", "Lie", { map: "1", put: KEYS.slice(0, 12).map((key, n) => ["s" + n, key, 1 + n % 2, 4 + n * side / 4, 5 + n % 3]), ms: 1500 });
        let least = 0, most = 0;
        for (let t = 0; t < 12000; t += t < 1700 ? 50 : 400) {
            same(`at hand in the storm ${side} ${t}`, heap(I.heapNear("1", 4, 5)), heap(T.HeapNear("1", 4, 5))); same(`the storm ${side} ${t}`, I.heapsOf("1").map(heap), T.HeapsOf("1").map(heap));
            lay(`the storm ${side} ${t}, laid`, { outside: true, px: 48 });
            lay(`the storm ${side} ${t}, indoors`, { outside: false, px: 48 });
            // Indoors when nobody says
            sameLaid(`the storm ${side} ${t}, wherever`, (all, ctx) => I.layThings(all, ctx, "1", 32, 0, 0, 1280, 800, null), (all, ctx) => T.LayThings(all, ctx, "1", 32, 0, 0, 1280, 800, null));
            const shoved = V.Wind.Shoved(clock.now, 4, 5); least = Math.min(least, shoved); most = Math.max(most, shoved);
            pass(t < 1700 ? 50 : 400);
        }
        check("the storm shoved them " + side, side > 0 ? most > 0 : least < 0, `${least} ${most}`);
    }
    // Holes and flowers at each age, dry, watered at once or later
    empty();
    both("grow", "Grow", { map: "1", put: [["g1", null, 4, 4, 0], ["g2", "flower.pink", 6, 4, 0], ["g3", "sunflower", 8, 4, 1]] });
    for (let t = 0; t < 1400; t += 10) { lay("they grow " + t); pass(10); }
    // Holes and flowers at the very edge of what is seen, and just out of it
    for (const [cameraX, cameraY, width, height] of [[0, 0, 128, 128], [0, 0, 127, 128], [0, 0, 128, 127], [0, 0, 128, 123.2], [0, 0, 128, 123], [160, 0, 500, 500], [161, 0, 500, 500], [0, 160, 500, 500], [0, 161, 500, 500], [0, 155.2, 500, 500], [0, 155, 500, 500], [0, 156, 500, 500]]) lay(`the edge ${cameraX} ${cameraY} ${width} ${height}`, { cameraX, cameraY, width, height });
    both("grow", "Grow", { map: "1", put: [["g2", "flower.pink", 6, 4, 1]] });
    for (let t = 0; t < 1200; t += 10) { lay("one drinks " + t); pass(10); }
    both("grow", "Grow", { map: "1", put: [["g2", "flower.red", 6, 4, 1]], gone: ["g3", "g1"] });
    for (let t = 0; t < 1000; t += 10) { lay("another blooms " + t); pass(10); }
    both("growAll", "GrowAll", { 1: [["g1", null, 4, 4, 0], ["g2", "flower.pink", 6, 4, 1], ["g3", "flower.pink", 7, 4, 0]] }); lay("all grown at once");
    // What is buried: on the ground when it is in sight, and else the way to it
    empty();
    both("showBuried", "ShowBuried", [["1", 30, 20], ["1", 2, 2], ["2", 5, 5], ["1", 70, 3]]);
    for (const [cameraX, cameraY] of [[0, 0], [100, 100], [900, 600], [-1300, 0], [2200, 0], [64, 0], [96, 0], [97, 0], [0, 96], [0, 97]]) for (const who of [[4, 4], [60, 10], [31.25, 5]]) for (const px of [16, 32, 57.6]) lay(`buried ${cameraX} ${who} ${px}`, { cameraX, cameraY, who, px, width: 640, height: 400 });
    both("showBuried", "ShowBuried", [["1", 2, 2], ["1", 6, 2]]); lay("buried, two as near", { cameraX: 900, who: [4, 2] });
    // What is told, on each side of the thing, with a key or none, and as one walks
    empty();
    for (const [n, key] of KEYS.entries()) both("lie", "Lie", { map: "1", put: [["t" + n, key, 1 + n % 3, 2 + (n % 8) * 3, 2 + Math.floor(n / 8) * 3]] });
    for (const told of ["E", "", null]) {
        both("offerThings", "OfferThings", told);
        for (const n of KEYS.keys()) for (const [dx, dy] of [[0, 0], [0.5, 0.25], [0, -0.75], [0, 1], [1.5, 0]]) lay(`${KEYS[n]} is told ${told} ${dx} ${dy}`, { who: [2 + (n % 8) * 3 + dx, 2 + Math.floor(n / 8) * 3 + dy, false] });
        lay("nothing while they walk", { who: [2, 2, true] });
    }
    for (const [wait, over] of [[0, false], [0, true], [350, true]]) {
        both("sayGained", "SayGained", "+1 Apple", wait, over);
        for (let t = 0; t < 1900; t += 20) { lay(`gained ${wait} ${over} ${t}`, { who: [5, 5] }); pass(20); }
    }
}

done("items");
