// What one has at hand on the page (HandBar.cs, BuildBar.cs, Pockets.cs): the JavaScript of the site has none of it, so what is
// right is said here. The pockets, by what they hold as things come and go; the bar of a mouse, by its buttons and its keys;
// the large button of a finger, by what lies there. What is asked of the server is what a member would have asked from the bag.
//
//     BUNDLE=out.js node tests/things/hand.test.mjs
import { check, done, pen } from "../village.mjs";
import { Answers, enter, Page, settle } from "../fake-page.mjs";
enter(new Page("loading"));
const { BOOK, know, Lot, V, WORLD } = await import("./sides.mjs");
know();
const KEPT = "village.pockets", T = V.Items, kindOf = (key) => BOOK.kinds.find((kind) => kind.key === key), holds = (key) => kindOf(key)?.slot === "hand";
const same = (name, is, be) => check(name, JSON.stringify(is) === JSON.stringify(be), `${JSON.stringify(is)} and not ${JSON.stringify(be)}`);

/** A page with a bag on it, as Game makes it. `kept`: what the browser remembers of the pockets. */
async function open({ finger = false, kept = null, keeps = true, may = true } = {}) {
    T.LieAll({}); V.Acts.StopAll();
    const page = new Page("c#"), it = { page, answers: new Answers(), asked: [], said: [], free: true, clear: true, x: 5, y: 6, opened: 0 };
    page.keeps = keeps; page.sizes["village-bag"] = page.sizes["village-build"] = { clientWidth: 764, clientHeight: 236 };
    if (kept !== null) page.kept.set(KEPT, kept);
    enter(page);
    const canvas = page.$("village-canvas"), none = () => {}, skin = new V.Skin(none), stage = new V.PagePanels(canvas);
    it.bag = new V.BagKeeper(Object.assign(new V.BagOptions(), {
        Room: 20, Ask: (what) => { it.asked.push(JSON.parse(JSON.stringify(what))); return it.answers.ask(); }, Walk: none, Say: (words) => it.said.push(words), Pieces: () => [],
        Free: () => it.free && !it.builder?.IsOpen, Clear: () => it.clear, Where: () => ({ map: "1", x: it.x, y: it.y, f: 0 }), OnOpen: () => it.builder?.Close(),
    }), new V.BagPanel(stage, skin), new V.HandBar(canvas, finger));
    const scene = { ...WORLD, buildCatalog: WORLD.buildCatalog.slice(0, 3) };
    it.builder = new V.Builder(Object.assign(new V.BuilderOptions(), {
        Engine: { setBuildMode: none }, Scene: scene, Finger: finger, Has: () => false, Houses: () => [], IsHouse: () => false, Where: () => ({ id: "1", mapKind: "Outdoor" }), Server: () => null,
        Grounds: [], Wall: () => null, MayPaint: () => false, Clear: () => it.clear, Change: () => { if (it.builder?.IsOpen) it.bag.Close(); },
    }), new V.BuildPanel(stage, skin, new V.BuildArt(scene, none, none)), new V.BuildBar(canvas));
    if (may) { it.bag.Offer(true); it.builder.Offer(true); }
    it.know = (bag, hand = null) => { enter(page); it.bag.Know({ bag, on: hand ? { hand } : {} }); };
    it.pockets = () => page.$("village-pockets").children;
    it.held = () => Array.from({ length: 5 }, (_, n) => it.bag.Pockets.At(n) ?? "");
    it.deed = page.$("village-deed");
    it.key = (key, more = {}, target = canvas) => { enter(page); page.fire(target, "keydown", { key, ...more }); };
    it.press = (one) => { enter(page); page.click(one); };
    /** A finger on it: the browser makes a click of the first one alone. A disabled button hears nothing. */
    it.touch = (one, { second = false, button = 0 } = {}) => {
        enter(page);
        if (one.disabled) return;
        for (const type of ["pointerdown", "pointerup"]) page.fire(one, type, { pointerType: "touch", isPrimary: !second, button });
        if (!second && button === 0) page.click(one);
    };
    it.answer = async (what = {}) => { enter(page); it.answers.give(what); await settle(); };
    /** A frame of the map: what lies at hand is told as it is drawn. */
    it.frame = (moving = false) => { enter(page); T.LayThings([], pen(), "1", 32, 0, 0, 900, 900, Object.assign(new V.Person(), { RenderX: it.x, RenderY: it.y, Moving: moving })); };
    return it;
}

// --- what has which place ---

{
    const it = await open();
    it.know({ worm: 4, apple: 3, "cap.red": 1, rod: 1, basketball: 1, shovel: 1 });
    same("what is of use comes first, then the rest, and never what is worn", it.held(), ["apple", "rod", "basketball", "shovel", "worm"]);
    same("the browser remembers them", it.page.kept.get(KEPT), "apple,rod,basketball,shovel,worm");
    it.know({ worm: 4, apple: 2, rod: 1, basketball: 1 }, "shovel");
    same("one that goes in the hand keeps its place", it.held(), ["apple", "rod", "basketball", "shovel", "worm"]);
    it.know({ worm: 4, rod: 1, basketball: 1 }, "shovel");
    same("the last one eaten leaves its own, and nothing moves", it.held(), ["", "rod", "basketball", "shovel", "worm"]);
    it.know({ worm: 4, rod: 1, basketball: 1, bread: 1 }, "shovel");
    same("the next thing has it", it.held(), ["bread", "rod", "basketball", "shovel", "worm"]);
    it.know({ worm: 4, rod: 1, basketball: 1, bread: 1, shovel: 1 }, "book");
    same("with no place left, what is in the hand has the last one", it.held(), ["bread", "rod", "basketball", "shovel", "book"]);
    it.know({ worm: 4, rod: 1, basketball: 1, bread: 1, shovel: 1, book: 1 });
    same("and keeps it once it is put away", it.held(), ["bread", "rod", "basketball", "shovel", "book"]);
    it.know({});
    same("nothing is carried any more", [it.held(), it.page.kept.get(KEPT)], [["", "", "", "", ""], ",,,,"]);
    for (const place of [-1, 5, 99]) same("no such place: " + place, it.bag.Pockets.At(place) ?? null, null);
}
for (const [kept, then] of [["rod,,apple", ["rod", "shovel", "apple", "", ""]], ["nothing,cap.red,apple,apple,shovel,rod", ["rod", "", "apple", "", "shovel"]], ["", ["apple", "rod", "shovel", "", ""]], ["<b>,,,,,,,,,,,,", ["apple", "rod", "shovel", "", ""]]]) {
    const it = await open({ kept });
    it.know({ apple: 1, rod: 1, shovel: 1 });
    same("as the browser remembers it: " + kept, it.held(), then);
}
{
    const it = await open({ keeps: false });
    it.know({ apple: 1 }); it.know({ rod: 1, apple: 1 });
    same("a browser that keeps nothing", it.held(), ["apple", "rod", "", "", ""]);
}
// By lot: each thing once, only what is carried and held, whatever is carried has a place while there is one, and none moves
for (let n = 0; n < 300; n++) {
    const lot = new Lot(900 + n), it = n % 50 ? globalThis.last : await open(), all = BOOK.kinds.map((kind) => kind.key), before = it.held();
    globalThis.last = it;
    const bag = Object.fromEntries(all.filter(() => lot.is(0.12)).map((key) => [key, 1 + lot.below(4)])), hand = lot.is(0.6) ? lot.of(all.filter(holds)) : null, has = (key) => key === hand || key in bag;
    it.know(bag, hand);
    const now = it.held(), full = now.filter(Boolean), could = [...new Set([...Object.keys(bag), hand].filter((key) => key && holds(key)))];
    check(`lot ${n}: each once`, new Set(full).size === full.length);
    check(`lot ${n}: carried, and held`, full.every((key) => has(key) && holds(key)), full.join());
    same(`lot ${n}: as many as there can be`, full.length, Math.min(5, could.length));
    check(`lot ${n}: what is in the hand is one of them`, !hand || now.includes(hand));
    check(`lot ${n}: none moves`, before.every((key, place) => !key || !has(key) || now[place] === key || (place === 4 && now[4] === hand)), `${before} then ${now}`);
}

// --- the bar ---

{
    const it = await open({ may: false }), way = it.page.$("village-bag-open"), build = it.page.$("village-build-open"), row = it.page.$("village-pockets");
    same("a guest has none of it", [way.hidden, build.hidden, row.hidden, it.deed.hidden], [true, true, true, true]);
    for (const key of ["b", "c", "1", "f"]) it.key(key);
    same("nor by its keys", [it.bag.IsOpen, it.builder.IsOpen, it.asked.length], [false, false, 0]);
    it.bag.Offer(true); it.builder.Offer(true); it.know({ apple: 3, rod: 1 });
    same("a member has it", [way.hidden, build.hidden, row.hidden], [false, false, false]);
    check("the page is not one of a finger", !it.page.$("village-canvas").parentElement.hasAttribute("data-finger"));
    const look = () => it.pockets().map((one) => [one.children[0].textContent, one.children.filter((part) => part.tagName === "CANVAS").length, one.children.find((part) => part.tagName === "B")?.textContent ?? "", one.getAttribute("aria-label"), one.getAttribute("aria-pressed"), one.disabled]);
    same("five places, each with its figure", look(), [["1", 1, "3", "Apple, 3 of them", "false", false], ["2", 1, "", kindOf("rod").name, "false", false], ["3", 0, "", "Empty", "false", true], ["4", 0, "", "Empty", "false", true], ["5", 0, "", "Empty", "false", true]]);
    same("its name has its key", it.pockets()[1].title, kindOf("rod").name + " (2)");

    it.press(it.pockets()[0]); await settle();
    same("pressed: it goes in the hand", it.asked, [{ map: "1", do: "wear", key: "apple" }]);
    it.press(it.pockets()[1]); it.press(it.pockets()[0]);
    same("one thing at a time", it.asked.length, 1);
    it.know({ apple: 2, rod: 1 }, "apple"); await it.answer();
    same("and what one went past is not asked for", it.asked.length, 1);
    same("the one in the hand counts", look()[0], ["1", 1, "3", "Apple, 3 of them", "true", false]);
    same("what the hand does, with its key beside it", [it.deed.hidden, it.deed.children[0].tagName, it.deed.textContent], [false, "KBD", "FEat"]);
    it.press(it.pockets()[0]); await settle();
    same("pressed again: it is used", it.asked.at(-1), { map: "1", do: "use", key: "apple" });
    await it.answer({ error: "gone" });
    same("what went wrong is said", it.said.length, 1);
    it.press(it.pockets()[1]); await it.answer({ error: "full" });
    same("so it is of a thing one cannot take", it.said.length, 2);
    it.press(it.deed); await settle();
    same("the words are a button too", it.asked.at(-1), { map: "1", do: "use", key: "apple" });
    await it.answer();

    // The keys, by where they are or by what they write
    for (const [n, [key, more, place]] of [["&", { code: "Digit1" }, 0], ["é", { code: "Digit2" }, 1], ["2", { code: "Numpad2" }, 1], ["1", {}, 0], ["2", { code: "Digit2" }, 1]].entries()) {
        it.know({ apple: 2, rod: 1, bread: 1 }, "bread"); const before = it.asked.length;
        it.key(key, more); await settle();
        same(`key ${n}: ${key} ${more.code}`, it.asked.slice(before), [{ map: "1", do: "wear", key: ["apple", "rod"][place] }]);
        await it.answer();
    }
    const before = it.asked.length;
    for (const [key, more] of [["6", { code: "Digit6" }], ["0", { code: "Digit0" }], ["1", { repeat: true }], ["1", { ctrlKey: true }], ["1", { altKey: true }], ["1", { metaKey: true }], ["5", { code: "Digit5" }]]) it.key(key, more);
    it.key("1", { code: "Digit1" }, it.page.$("village-chat-input"));
    T.Lie({ map: "1", put: [["h0", "apple", 1, 5, 6]], gone: [] });
    it.free = false; for (const key of ["1", "e", "f"]) it.key(key); it.free = true;
    await settle();
    same("and no other, nor while one writes, or looks at a picture", it.asked.length, before);
}

// --- from one to the next, as the two buttons of a console do ---

{
    const it = await open(), next = async (way) => { enter(it.page); it.bag.TakeNext(way); await settle(); }, wears = (from) => it.asked.slice(from).map((what) => what.do + " " + what.key);
    await next(1); same("nothing to go to", it.asked.length, 0);
    it.know({ apple: 1, rod: 1, shovel: 1 });
    await next(1); same("from an empty hand, the first", [wears(0), it.bag.Held], [["wear apple"], "apple"]);
    it.know({ rod: 1, shovel: 1 }, "apple"); await it.answer();
    await next(-1); same("back from the first, the last there is", [wears(1), it.bag.Held], [["wear shovel"], "shovel"]);
    it.know({ apple: 1, rod: 1 }, "shovel"); await it.answer();
    await next(1); same("on from the last, the first", wears(2), ["wear apple"]);

    // Faster than the server answers
    await next(1); await next(1);
    same("one is asked for, and the one wanted is known", [it.asked.length, it.bag.Held], [3, "shovel"]);
    it.know({ rod: 1, shovel: 1 }, "apple"); await it.answer();
    same("then the last one, not the one between", [wears(3), it.bag.Held], [["wear shovel"], "shovel"]);
    it.know({ apple: 1, rod: 1 }, "shovel"); await it.answer();
    same("and no more", [it.asked.length, it.bag.Held], [4, "shovel"]);

    // While something else is asked
    enter(it.page); it.bag.UseHand(); await settle(); const before = it.asked.length;
    await next(-1); same("not before the answer", [it.asked.length, it.bag.Held], [before, "rod"]);
    await it.answer(); same("right after it", wears(before), ["wear rod"]);
    await next(1); await it.answer({ error: "full" });
    same("refused: said once, and the hand is as it was", [it.said.length, it.bag.Held, it.asked.length], [1, "shovel", before + 1]);
    await next(-1); same("and it can be tried again", wears(before + 1), ["wear rod"]);
    it.know({ apple: 1, shovel: 1 }, "rod"); await it.answer();
    it.free = false; await next(1); it.free = true; same("not under a panel", it.asked.length, before + 2);
    it.know({}, "rod"); await next(1); await next(-1); same("nor to itself", it.asked.length, before + 2);
    it.know({ apple: 1 }); enter(it.page); it.bag.Offer(false); await next(1); same("nor for a guest", it.asked.length, before + 2);
}
{
    const it = await open();
    it.know({ apple: 1, rod: 1, shovel: 1, bread: 1, book: 1 });
    const [a, b, c, d, e] = it.held(), P = it.bag.Pockets;
    same("all round, forward", [null, a, b, c, d, e].map((from) => P.Next(from, 1)), [a, b, c, d, e, a]);
    same("and back", [null, a, b, c, d, e].map((from) => P.Next(from, -1)), [e, e, a, b, c, d]);
    it.know({ [a]: 1, [d]: 1 });
    same("over the empty ones", [P.Next(a, 1), P.Next(d, 1), P.Next(a, -1), P.Next("worm", 1), P.Next("worm", -1)], [d, a, d, a, d]);
    it.know({ [a]: 1 });
    same("alone, it has no other", [P.Next(a, 1), P.Next(a, -1), P.Next(null, -1)], [null, null, a]);
}

// --- the two ways in ---

{
    const it = await open(), way = it.page.$("village-bag-open"), build = it.page.$("village-build-open"), is = () => [it.bag.IsOpen, it.builder.IsOpen];
    it.know({ apple: 1 });
    for (const key of ["b", "B", "i"]) { it.key(key); same(key + " opens the bag", is(), [true, false]); it.key(key); same(key + " closes it", is(), [false, false]); }
    it.key("c"); same("c opens build mode", [is(), build.hidden, build.getAttribute("aria-expanded")], [[false, true], false, "true"]);
    it.key("C"); same("and closes it", [is(), build.getAttribute("aria-expanded")], [[false, false], "false"]);
    it.press(build); it.press(build); same("so does its button", is(), [false, false]);
    it.press(build); it.key("b"); same("from the one into the other, by a key", is(), [true, false]);
    it.key("c"); same("and back", is(), [false, true]);
    it.press(way); same("or by a button", is(), [true, false]);
    it.key("Escape"); same("Escape closes the bag", is(), [false, false]);
    it.clear = false; it.key("b"); it.key("c"); same("neither over a large picture, or with a piece in hand", is(), [false, false]);
    it.clear = true;
    for (const more of [{ repeat: true }, { ctrlKey: true }, { metaKey: true }, { altKey: true }]) { it.key("b", more); it.key("c", more); }
    for (const id of ["village-chat-input", "village-link-room"]) { it.key("b", {}, it.page.$(id)); it.key("c", {}, it.page.$(id)); }
    same("nor while one writes, nor with another key", is(), [false, false]);
    it.builder.Offer(false); it.key("c"); it.press(build); same("where one may not build", [is(), build.hidden], [[false, false], true]);
}

// --- with a finger ---

{
    const it = await open({ finger: true }), says = () => [it.deed.hidden, it.deed.disabled, it.deed.children.map((part) => part.tagName + (part.tagName === "CANVAS" ? part.width : ":" + part.textContent)), it.deed.getAttribute("aria-label")];
    check("the page is one of a finger", it.page.$("village-canvas").parentElement.hasAttribute("data-finger"));
    it.know({ apple: 2 });
    same("no pockets", it.pockets().length, 0);
    same("nothing in the hand", says(), [false, true, [], "Nothing in the hand"]);
    it.know({ apple: 2 }, "worm");
    same("something one does nothing with", says(), [false, true, ["CANVAS48"], kindOf("worm").name]);
    it.know({ apple: 2 }, "shovel");
    same("something one does something with", says(), [false, false, ["CANVAS48", "SPAN:Dig"], "Dig: " + kindOf("shovel").name]);
    enter(it.page); it.page.fire(it.deed, "pointerdown", { pointerType: "touch", isPrimary: true, button: 0 }); await settle();
    same("pressed: it is used", it.asked, [{ map: "1", do: "use", key: "shovel" }]);
    await it.answer();
    it.page.fire(it.deed, "pointerup", { pointerType: "touch", isPrimary: true, button: 0 }); it.page.click(it.deed); await settle();
    same("once, when the server answered before the finger is up too", it.asked.length, 1);
    it.touch(it.deed, { second: true }); await settle();
    same("with a second finger, while the first steers", it.asked.slice(1), [{ map: "1", do: "use", key: "shovel" }]);
    await it.answer();
    it.touch(it.deed, { button: 2 }); await settle(); same("not with another button of a mouse", it.asked.length, 2);
    enter(it.page); it.page.click(it.deed, 0); await settle();
    same("with no finger: a key, a screen reader", it.asked.slice(2), [{ map: "1", do: "use", key: "shovel" }]);
    await it.answer();

    T.OfferThings(""); T.Lie({ map: "1", put: [["h1", "apple", 2, 5, 6.25]], gone: [] });
    it.frame(true); same("not told of it while one walks", says()[2], ["CANVAS48", "SPAN:Dig"]);
    it.touch(it.deed, { second: true }); await settle(); same("nor does one pick it up then: the hand does its own", it.asked.at(-1).do, "use"); await it.answer();
    it.frame(); same("one stands by something", says(), [false, false, ["CANVAS48", "SPAN:Pick up"], "Pick up: Apple"]);
    const before = it.asked.length;
    it.touch(it.deed); await settle();
    same("pressed: it is picked up", it.asked.slice(before), [{ map: "1", do: "take", id: "h1" }]);
    await it.answer();
    T.Lie({ map: "1", put: [], gone: ["h1"] }); it.frame();
    same("and the hand is as before", says()[2], ["CANVAS48", "SPAN:Dig"]);
    T.Lie({ map: "1", put: [["h2", "rope", 1, 5, 6]], gone: [] }); it.frame(); it.know({}, null);
    same("with an empty hand too", says(), [false, false, ["CANVAS48", "SPAN:Pick up"], "Pick up: " + kindOf("rope").name]);
    T.OfferThings(null); it.frame(); same("not while one builds", says()[1], true);
    it.bag.Offer(false); same("a guest has no such button", it.deed.hidden, true);
}
done("hand");
