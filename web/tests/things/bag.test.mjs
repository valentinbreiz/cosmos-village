// bag.js against BagKeeper.cs, with BagPanel.cs and HandBar.cs, each on a page of
// its own made of the site's index.html. The panel is a canvas in the C#: it is
// pressed where its parts are, and what it says is compared with the elements of
// the JavaScript. It has every thing there is, each button, each key, what
// the server says no to, what one does at a piece, what takes a while, what
// one feels; then all of it by lot. What is asked, said, waited for, drawn and
// told over the player's head is compared after each step.
//
//     BUNDLE=out.js node bag.test.mjs            FEW=1: a part of it, for mutants.mjs
import { check, clock, done, pen } from "../village.mjs";
import { Answers, Both, enter, Page } from "../fake-page.mjs";
import { handByBar, handByPage, shownByPage, shownByPanel } from "../shown.mjs";
enter(new Page("loading"));
const { A, BOOK, FEW, I, KEYS, know, Lot, meet, met, V, wanted, WORLD } = await import("./sides.mjs"), { site } = await import("../village.mjs");
const B = await site("bag.js"), T = V.Items;
know();

// A promise nobody caught is told by the browser: here it is written down
let current = null;
process.on("unhandledRejection", (error) => current.say("nobody caught " + String(error?.message ?? error).includes("the line is cut")));

const FIRE = WORLD.maps[0].decorations.find((piece) => piece.definitionKey.startsWith("forest.campfire")), POND = WORLD.maps[0].decorations.find((piece) => piece.definitionKey.startsWith("forest.fishing") && piece.rooted);
const piece = (id, definitionKey, x, y, more = {}) => ({ id, definitionKey, x, y, width: 2, height: 1, ...more });
const PIECES = [{ ...FIRE, id: "fire", x: 4, y: 4 }, { ...POND, id: "pond", x: 10, y: 4 }, piece("rack", "forest.fishing.rods", 16, 4), piece("fountain", "decor.stone-fountain", 4, 12), piece("door", "forest.house.mushroom", 10, 12), piece("bench", "forest.log.bench.long", 16, 12)];

/** A press of the pointer on a part of the panel, where it is. False when there is none. */
function pressPart(side, key) {
    const at = side.opened() ? side.panel.PlaceOf(key) : null, sheet = side.page.document.getElementById("village-bag-sheet");
    if (!at || !side.panel.State.find((part) => part.key === key).press) return false;
    // As a mouse does it, or a finger, which leaves before its click comes
    for (const type of side.finger ? ["pointerdown", "pointerup", "pointerleave", "click"] : ["pointermove", "pointerdown", "pointerup", "click"]) side.page.fire(sheet, type, { button: 0, pointerType: side.finger ? "touch" : "mouse", offsetX: at[0], offsetY: at[1] });
    return true;
}

function sides(title, { finger = false, bare = false, room = BOOK.room } = {}) {
    // Each pair of pages starts with nothing on the ground and nothing said
    for (const [items, acts, lie, stop, say] of [[I, A, "lieAll", "stopAll", "sayGained"], [T, V.Acts, "LieAll", "StopAll", "SayGained"]]) { items[lie]({}); acts[stop](); items[say]("", -5000); }
    return Both.of(title, (name) => {
        const page = new Page(name);
        // What the hand does is one button of another look, and the pockets are the C#'s alone (hand.test.mjs)
        page.apart = ["village-bag"]; page.own = ["village-pockets", "village-deed"]; page.unsaid = /^image .*\/gui\/|^keep village\.pockets /; page.sizes["village-bag"] = { clientWidth: 292, clientHeight: 700 };
        const side = { page, js: name === "js", answers: new Answers(), map: "1", x: 5, y: 6, free: true, pieces: structuredClone(PIECES), walks: [], wait: 0 };
        enter(page); current = page;
        const canvas = page.$("village-canvas"), items = side.js ? I : T;
        // The style sheet asks which of the two it is, and the JavaScript does not say it
        if (side.js) canvas.parentElement.toggleAttribute("data-finger", finger);
        const ask = (what) => { page.say("ask " + JSON.stringify(what)); return side.answers.ask(); };
        const walk = (map, find, then) => { page.say("walk " + map); side.walks.push({ find, then }); };
        const say = (words) => page.say("say " + words), free = () => side.free, pieces = () => side.pieces, wait = () => side.wait;
        const open = () => page.say("on open"), feels = (what) => page.say("on feels " + JSON.stringify(what)), change = () => page.say("on change " + JSON.stringify(side.bag ? side.state() : null));
        if (side.js) {
            side.bag = B.makeBag({ canvas, room, ask, walk, say, free, finger, pieces, where: () => ({ map: side.map, x: side.x, y: side.y }), ...(bare ? {} : { wait, on: { open, change, feels } }) });
            side.state = () => side.bag.state; side.opened = () => side.bag.opened;
            side.do = side.bag;
        } else {
            const walkTo = (map, find, reach, then) => { page.say("walk " + map); let there; side.walks.push({ find: () => { there = find(); return there && V.Items.HeapAt(map, there.x, there.y); }, then: () => then(there) }); };
            side.bag = new V.BagKeeper(Object.assign(new V.BagOptions(), {
                Room: room, Ask: ask, Walk: walkTo, Say: say, Free: free, Pieces: pieces, Where: () => ({ map: side.map, x: side.x, y: side.y, f: 0 }), ...(bare ? {} : { Wait: wait, OnOpen: open, OnChange: change, OnFeels: feels }),
            }), side.panel = Object.assign(side, { finger }) && new V.BagPanel(new V.PagePanels(canvas), new V.Skin(() => {})), new V.HandBar(canvas, finger));
            side.state = () => side.bag.State; side.opened = () => side.bag.IsOpen;
            side.do = Object.fromEntries(["open", "close", "fetch", "draw", "offer", "at", "moved", "tell"].map((what) => [what, (...all) => side.bag[what === "tell" ? "Know" : what[0].toUpperCase() + what.slice(1)](...all)]));
        }
        side.lie = (change) => (side.js ? items.lie(change) : items.Lie(change));
        // What is said over the player's head, and when it is
        side.read = () => {
            const ctx = pen(), all = [];
            if (side.js) I.layThings(all, ctx, "9", 32, 0, 0, 900, 900, { renderX: 5, renderY: 5, moving: true }); else T.LayThings(all, ctx, "9", 32, 0, 0, 900, 900, Object.assign(new V.Person(), { RenderX: 5, RenderY: 5, Moving: true }));
            for (const one of all) (one.draw ?? one.Draw)();
            return { state: JSON.stringify(side.state()), opened: side.opened(), told: ctx.log.lines, hand: side.js ? handByPage((id) => page.$(id)) : handByBar((id) => page.$(id)), shown: side.opened() ? (side.js ? shownByPage((id) => page.$(id)) : shownByPanel(side.panel)) : null };
        };
        return side;
    });
}
/** As Both.do, with the page that hears what nobody caught. */
const step = async (both, name, act) => {
    await both.do(name, (side) => { current = side.page; return act(side); });
    for (const line of both.last) meet(/^(say|ask) /.test(line) ? line : line.split(" ").slice(0, 2).join(" "));
    for (const line of both.js.read().told) if (line.startsWith("fillText")) meet("told");
};
/** A button that does not show is nobody's to press. */
const press = (side, what) => {
    if (what === "open") return void side.page.click(side.page.$("village-bag-open"));
    if (!side.js) return pressPart(side, what);
    const button = side.page.$("village-bag-" + what);
    if (!side.opened() || button.hidden) return;
    side.page.click(button);
    // host.js, of every button of the page
    side.page.$("village-canvas").focus({ preventScroll: true });
};
/** As a finger does it too: it lands first, which is when the C# listens, and its click comes after. */
const deed = (side) => {
    const one = side.page.$("village-deed");
    if (!one.disabled) side.page.fire(one, "pointerdown", { button: 0, pointerType: "touch", isPrimary: true });
    side.page.click(one);
};
const choose = (side, key, where = "things") => {
    let found = false;
    if (side.js) { const one = side.opened() && side.page.$("village-bag-" + where).children.find((one) => one.dataset.thing === key); if (one) side.page.click(one); found = !!one; }
    else { const slot = BOOK.kinds.find((kind) => kind.key === key).slot; found = (where === "things" || side.state().on[slot] === key) && pressPart(side, where === "things" ? "thing:" + key : "on:" + slot); }
    if (!found) side.page.say("no such place");
};
const answer = (side, what) => { while (side.answers.waiting.length) side.answers.give(what); };
/** There, as the page walks them: what is found is a piece with all that the heap has. */
/** What one does at that piece with what one carries, done there, if there is something. */
const doAt = (side, n) => { const does = side.do.at(side.pieces[n]); if (does) (does.run ?? does.Run)(side.pieces[n]); };
const arrive = (side) => { for (const { find, then } of side.walks.splice(0)) { const heap = find(); side.page.say("found " + (heap?.id ?? heap?.Id)); if (heap) then(side.js ? { ...heap, width: 1, height: 1 } : heap); } };

// --- before anything is said, and for a guest ---

const first = await sides("first");
await step(first, "a guest opens it", (side) => side.do.open());
for (const key of ["i", "e", "f", "Escape"]) await step(first, "a guest presses " + key, (side) => side.page.key(key));
await step(first, "offered", (side) => side.do.offer(true));
await step(first, "opened, empty", (side) => side.do.open());
await step(first, "opened again", (side) => side.do.open());
for (const what of ["use", "hold", "lay", "every", "close", "close", "open"]) await step(first, "nothing chosen, " + what, (side) => press(side, what));
await step(first, "drawn", (side) => side.do.draw());
await step(first, "taken away", (side) => side.do.offer(false));
for (const said of [undefined, null, {}, { bag: null, on: null, feels: null }, { bag: { apple: 0, stick: -1, rope: 1.5, nothing: 3, worm: "2", rod: 2, coffee: null, bread: 1 }, on: { hand: "rod", head: "rod", face: "glasses" }, feels: { fast: -1, small: 0, other: 7 } }, { bag: [], on: [] }, { bag: { apple: 1 } }, { on: { head: "beanie" } }]) {
    await step(first, "told " + JSON.stringify(said), (side) => side.do.tell(structuredClone(said)));
    await step(first, "offered, open", (side) => { side.do.offer(true); side.do.open(); });
    await step(first, "closed", (side) => side.do.close());
}

// --- every thing there is, in the bag and on them ---

const ERRORS = [undefined, "gone", "far", "full", "stack", "laid", "crowded", "unknown", "refused", "lost", "hand", "place", "hard", "theirs", "taken", "tired", "dry", "weak", "slow down", "not kept", "unreachable", "moved", "whatever", "", null];
const every = await sides("every");
await step(every, "ready", (side) => { side.do.offer(true); side.do.open(); });
for (const [n, key] of KEYS.entries()) {
    const slot = BOOK.kinds[n].slot, many = [1, 2, 99][n % 3], said = (bag, on = {}) => (side) => side.do.tell({ bag, on }), ok = [{}, { got: {} }, { got: { [key]: 1, nothing: 2 } }][n % 3];
    await step(every, key + " is there", said({ [key]: many, apple: 5 }));
    await step(every, key + " is chosen", (side) => choose(side, key));
    for (const what of ["use", "hold", "lay", "every"]) {
        await step(every, `${key}: ${what}`, (side) => press(side, what));
        await step(every, `${key}: ${what}, while another is asked for`, (side) => { press(side, "lay"); side.do.draw(); });
        await step(every, `${key}: ${what}, answered`, (side) => answer(side, ok));
    }
    await step(every, key + " is put on", said({ apple: 5 }, { [slot]: key }));
    await step(every, key + " is chosen there", (side) => choose(side, key, "on"));
    for (const what of ["use", "hold", "lay", "every"]) {
        await step(every, `${key} on them: ${what}`, (side) => press(side, what));
        await step(every, `${key} on them: ${what}, answered`, (side) => answer(side, { error: ERRORS[n % ERRORS.length] }));
    }
    await step(every, key + " stays while it is chosen", said({ [key]: 1 }, { [slot]: key }));
    await step(every, key + " is gone", said({}, {}));
}
await step(every, "a full bag", (side) => side.do.tell({ bag: Object.fromEntries(KEYS.map((key, i) => [key, i + 1])), on: { hand: "rod", head: "hat.chef", face: "glasses" } }));
for (const part of ["stick", "rope", "apple"]) { await step(every, part + " in a full bag", (side) => choose(side, part)); await step(every, part + ", used", (side) => press(side, "use")); await step(every, part + ", answered", (side) => answer(side, {})); }
await step(every, "a stick, and a rope in the hand", (side) => { side.do.tell({ bag: { stick: 1 }, on: { hand: "rope" } }); choose(side, "stick"); });
await step(every, "the rope", (side) => choose(side, "rope", "on"));
await step(every, "they are made one", (side) => press(side, "use"));
await step(every, "the line is cut", (side) => side.answers.waiting.shift()(Promise.reject(new Error("the line is cut"))));
await step(every, "nothing more is asked for", (side) => { choose(side, "stick"); press(side, "lay"); });

// --- each error, wherever it may come ---

const no = await sides("no"), WHERE = { apple: [30, 30], rod: [10, 5], "fish.raw": [5, 5], shovel: [30, 30], bucket: [5, 11] };
await step(no, "ready", (side) => side.do.offer(true));
for (const error of ERRORS) for (const got of [undefined, { "fish.raw": 2, worm: 1 }, {}]) {
    const said = { ...(error === undefined ? {} : { error }), ...(got ? { got } : {}) }, title = JSON.stringify(said) + ", ";
    for (const hand of Object.keys(WHERE)) {
        await step(no, title + hand, (side) => { [side.x, side.y] = WHERE[hand]; side.wait = got ? 250 : 0; side.do.tell({ bag: { apple: 1, "fish.raw": 1 }, on: { hand } }); side.do.moved(); });
        await step(no, title + hand + " is used", (side) => (got ? deed(side) : side.page.key("f")));
        await step(no, title + hand + " is used twice", (side) => { deed(side); doAt(side, 0); });
        await step(no, title + hand + ", in the bag meanwhile", (side) => { side.do.open(); choose(side, "apple"); press(side, "lay"); });
        await step(no, title + hand + ", one answer", (side) => side.answers.give(said));
        await step(no, title + hand + ", the other", (side) => { answer(side, said); side.do.close(); });
        await step(no, title + hand + ", a while", (side) => side.page.pass(300));
    }
    await step(no, title + "a heap", (side) => { side.x = 30; side.y = 30; side.lie({ map: "1", put: [["h1", "rope", 2, 30, 30.25]] }); side.page.key("E"); });
    await step(no, title + "is in the bag", (side) => side.do.tell({ bag: { apple: 1, ...(error ? {} : { rope: 3 }) }, on: {} }));
    await step(no, title + "the heap is answered", (side) => answer(side, said));
    await step(no, title + "a heap far away", (side) => { const heap = side.js ? I.heapOf("1", "h1") : T.HeapOf("1", "h1"); side.do.fetch("1", heap); });
    await step(no, title + "once there", arrive);
    await step(no, title + "the far heap is answered", (side) => { if (!error) side.do.tell({ bag: { rope: 3 + (got ? 2 : 0) }, on: {} }); answer(side, said); });
}
await step(no, "a heap that goes", (side) => { side.do.fetch("1", side.js ? I.heapOf("1", "h1") : T.HeapOf("1", "h1")); side.lie({ map: "1", gone: ["h1"] }); arrive(side); });
await step(no, "nothing at hand", (side) => side.page.key("e"));

// --- at a piece ---

const at = await sides("at");
await step(at, "not offered", (side) => { side.do.tell({ bag: { rod: 1 }, on: {} }); side.page.say(String(side.do.at(side.pieces[1]))); side.do.offer(true); });
for (const [bag, on] of [[{}, {}], [{ rod: 1 }, {}], [{ "fish.raw": 1 }, {}], [{ "fish.raw": 1 }, { hand: "fish.raw", head: "hat.chef" }], [{ bucket: 1 }, {}], [{}, { hand: "bucket" }], [{ key: 1, rod: 1 }, { hand: "rod" }], [{ key: 1 }, { hand: "apple" }]]) for (const [n, one] of PIECES.entries()) for (const [held, used] of [[{}, {}], [{ error: "gone" }, {}], [{}, { error: "far" }], [{}, { got: { "fish.raw": 1 } }], [{}, { error: "moved" }]]) {
    const title = `${JSON.stringify([bag, on, held, used])} at ${one.id}, `;
    await step(at, title + "asked", (side) => { side.do.tell({ bag, on }); const does = side.do.at(side.pieces[n]); side.does = does && (does.run ?? does.Run); side.page.say("deed " + (does ? does.label ?? does.Label : "none")); });
    if (!at.js.does !== !at.cs.does) { check(title + "both or none", false); continue; }
    if (!at.js.does) continue;
    await step(at, title + "done", (side) => { side.does(side.pieces[n]); });
    await step(at, title + "held", (side) => side.answers.give(held));
    await step(at, title + "used", (side) => side.answers.give(used));
    await step(at, title + "over", (side) => answer(side, {}));
}
await step(at, "asked while another waits", (side) => { side.do.tell({ bag: { rod: 1, apple: 1 }, on: {} }); side.do.open(); choose(side, "apple"); press(side, "lay"); doAt(side, 1); });
await step(at, "and answered", (side) => answer(side, {}));

// --- the keys ---

const keys = await sides("keys"), KEYS_OF = ["i", "I", "e", "E", "f", "F", "Escape", "escape", "x", "Enter"];
await step(keys, "ready", (side) => { side.do.offer(true); side.do.tell({ bag: { apple: 2 }, on: { hand: "shovel" } }); side.lie({ map: "1", put: [["k1", "rope", 1, 5, 6.25]] }); });
for (const key of KEYS_OF) for (const how of [{}, { repeat: true }, { ctrlKey: true }, { metaKey: true }, { altKey: true }, { shiftKey: true }]) {
    await step(keys, `${key} ${JSON.stringify(how)}`, (side) => side.page.fire(side.page.$("village-canvas"), "keydown", { key, ...how }));
    await step(keys, `${key} ${JSON.stringify(how)}, answered`, (side) => answer(side, {}));
}
for (const key of ["Escape", "ESCAPE", "i"]) await step(keys, key + " closes it", (side) => { side.do.close(); side.do.open(); side.page.key(key); });
for (const id of ["village-chat-input", "village-build-kind", "village-bag-open", "village-bag"]) for (const key of KEYS_OF) await step(keys, `${key} in ${id}`, (side) => { side.page.key(key, side.page.$(id)); answer(side, {}); });
// Whoever hears it first may keep it to themselves
await step(keys, "a key somebody keeps", (side) => { const place = side.page.$("village-bag-open"); place.addEventListener("keydown", (event) => event.stopPropagation()); side.page.key("i", place); });
await step(keys, "a key of the window alone", (side) => side.page.tell("keydown", { key: "i", target: {} }));
for (const key of KEYS_OF) await step(keys, key + " while they build", (side) => { side.free = false; side.page.key(key); side.do.draw(); side.free = true; });

// --- what one feels, second by second ---

for (const bare of [false, true]) {
    const feels = await sides("feels", { bare, finger: bare });
    for (const said of [{ fast: 3 }, { small: 1.2 }, { fast: 2.3, small: 4 }, { fast: "2", small: null }, { fast: 60 }, { small: 59.03 }, undefined, {}]) {
        await step(feels, "feels " + JSON.stringify(said), (side) => { side.do.offer(true); side.do.tell({ bag: { apple: 1 }, on: { hand: "apple" }, feels: said }); });
        for (let t = 0; t < 12; t++) await step(feels, `feels ${JSON.stringify(said)} ${t}`, (side) => side.page.pass(431));
        await step(feels, "drawn " + JSON.stringify(said), (side) => { side.do.draw(); side.do.open(); choose(side, "apple"); press(side, "use"); });
        await step(feels, "eaten " + JSON.stringify(said), (side) => answer(side, { got: { worm: 1 } }));
        await step(feels, "feels it to the end " + JSON.stringify(said), (side) => side.page.pass(5000));
    }
}

// --- in any order ---

const THINGS = ["apple", "rod", "fish.raw", "stick", "rope", "bucket", "bucket.full", "shovel", "key", "book", "cap.red", "glasses", "basketball"];
for (let n = 0; n < Math.max(4, 60 * FEW); n++) {
    const lot = new Lot(4000 + n), both = await sides("lot " + n, { finger: n % 3 === 1, bare: n % 7 === 6, room: n % 5 === 4 ? 3 : 20 });
    await step(both, "lot, offered", (side) => side.do.offer(true));
    for (let k = 0; k < 110; k++) {
        const key = lot.of(THINGS), error = lot.of([undefined, undefined, undefined, ...ERRORS]), got = lot.of([undefined, {}, { [key]: lot.below(3) }, null]), one = lot.below(PIECES.length);
        const said = { bag: Object.fromEntries(THINGS.filter(() => lot.is(0.4)).map((thing) => [thing, 1 + lot.below(3)])), on: { ...(lot.is(0.7) ? { hand: lot.of(THINGS) } : {}), ...(lot.is(0.3) ? { head: "hat.chef" } : {}) }, ...(lot.is(0.3) ? { feels: { fast: lot.below(4), small: lot.below(3) } } : {}) };
        const reply = { ...(error === undefined ? {} : { error }), ...(got === undefined ? {} : { got }) }, place = [lot.quarter(2, 18), lot.quarter(2, 14)], where = lot.of(["things", "things", "on"]), what = lot.of(["use", "hold", "lay", "every"]), ms = lot.of([16, 400, 1600]);
        const [name, act] = lot.of([
            ["told", (side) => side.do.tell(structuredClone(said))], ["told", (side) => side.do.tell(structuredClone(said))],
            ["chosen " + key, (side) => { side.do.open(); choose(side, key, where); }], ["chosen " + key, (side) => { side.do.open(); choose(side, key, where); }],
            [what, (side) => press(side, what)], [what, (side) => press(side, what)],
            ["answer " + JSON.stringify(reply), (side) => side.answers.give(reply)], ["answer " + JSON.stringify(reply), (side) => side.answers.give(reply)], ["answer " + JSON.stringify(reply), (side) => side.answers.give(reply)],
            ["key", (side) => side.page.key("efi"[one % 3])], ["the deed", deed], ["the bag", (side) => press(side, "open")],
            ["moved", (side) => { [side.x, side.y] = place; side.do.moved(); }], ["at the fire", (side) => { side.x = 5; side.y = 5; side.do.moved(); }],
            ["at a piece", (side) => doAt(side, one)],
            ["a heap", (side) => { side.lie({ map: "1", put: [["l" + one, key, 1 + one, side.x, side.y]] }); side.page.key("e"); }],
            ["a while", (side) => side.page.pass(ms)], ["busy with something else", (side) => { side.free = !side.free; side.do.draw(); }], ["offered", (side) => side.do.offer(one > 0)],
        ]);
        await step(both, `lot ${n} ${k}, ${name}`, act);
    }
}

wanted(20, "on open", "on change", "on feels", "told", "focus village-canvas", "walk 1", "found h1"); wanted(1, "nobody caught");
// The twenty reasons of the server, and why one does not fish: no rod, no pond
const said = [...met.keys()].filter((line) => line.startsWith("say ")).length;
check("each reason is said", said === 22, said + " of them");
done("bag");
