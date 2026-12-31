// reel.mjs OUT: a long scene of the whole engine and all it draws, as the JavaScript of the site plays it.
// OUT/reel.json: what is done, step by step. OUT/reel.txt: every call to the canvas and to the page after each.
// The .NET side plays the same steps (Desk reel OUT) and must write the same.
//     WHOLE=1 BUNDLE=out.js node consoles/tests/reel.mjs consoles/out
import fs from "node:fs";
import path from "node:path";
import { clock, dice, done, scene, site } from "../../web/work/engine/tests/village.mjs";
import { Both, V, WHOLE } from "../../web/work/engine/tests/both.mjs";
if (!WHOLE) throw new Error("WHOLE=1 and a bundle of every part");
const OUT = path.resolve(process.argv[2]), said = scene(), steps = [], text = [];
fs.mkdirSync(OUT, { recursive: true });
const J = {}, C = { items: V.Items, acts: V.Acts, animals: V.Animals, ghosts: V.Ghosts, seats: V.Seats, voices: V.Voices, cinema: V.Cinema, club: V.Club, sky: V.Sky, bases: V.Bases };
for (const name of Object.keys(C)) J[name] = await site(name + ".js");
J.bases.knowBases(said.buildCatalog); V.Bases.Know(said.buildCatalog); J.items.knowThings(said.items); V.Items.Know(said.items);
J.animals.knowAnimals(said.animals); V.Animals.KnowAnimals(said.animals); await J.animals.loadFauna(); V.Animals.LoadFauna(); J.acts.knowWater(said.maps); V.Acts.KnowWater(said.maps);
const capital = (word) => word[0].toUpperCase() + word.slice(1);
const seatOf = (place) => place && Object.assign(new V.SeatPlace(), { Map: place.map, X: place.x, Y: place.y, Front: place.front, Behind: place.behind });
const config = (own, tool) => own.side === "js" ? tool : tool && Object.assign(new V.BuildConfig(), { Enabled: tool.enabled, Tool: tool.tool, Definition: tool.definition, WallSet: tool.wallSet, Moving: tool.moving, SelectionKey: tool.selectionKey });
const near = (x) => (typeof x === "number" && !Number.isInteger(x) ? +x.toPrecision(12) : x === undefined ? null : x);

let both, lines = [];
async function play(step) {
    steps.push(step);
    lines = [];
    const { do: what } = step;
    if (what === "start") {
        both = await Both.start({ ready: false, mobile: step.mobile });
        const { log } = both.js.pen;
        let own = log.lines;
        Object.defineProperty(log, "lines", { get: () => own, set(value) { lines.push(...own); own = value; } });
    } else if (what === "step") await both.step(step.ms);
    else if (what === "arrive") await both.arrive();
    else if (what === "images") await both.settleImages();
    else if (what === "date") clock.date = step.ms;
    else if (what === "key") await both.key(step.key, step.type, { shiftKey: !!step.shift });
    else if (what === "pointer") await both.pointer(step.type, step.id, step.x, step.y, { shiftKey: !!step.shift });
    else if (what === "engine") await both.on(step.name, (own) => own.engine[step.name](...structuredClone(step.args)));
    else if (what === "build") await both.on("build", (own) => own.engine.setBuildMode(config(own, structuredClone(step.with))));
    else if (what === "whole") await both.on("whole", (own) => own.engine.drawWhole(own.pen, step.map, step.px));
    else if (what === "speak") await both.on("speak", (own) => (own.side === "js" ? J.voices.speak(step.speaker, step.map, () => step.at) : V.Voices.Speak(step.speaker, step.map, () => step.at)));
    else if (what === "seat") await both.on("seat", (own) => (own.side === "js" ? J.seats.seat(step.id, step.place) : V.Seats.Seat(step.id, seatOf(step.place))));
    else if (what === "call") await both.on(step.of + "." + step.name, (own) => { (own.side === "js" ? J[step.of][step.name] : C[step.of][capital(step.name)])(...structuredClone(step.args)); });
    else throw new Error(what);
    if (what === "start") both.said = [];    // drawn before anybody listened
    text.push(`## ${steps.length - 1} ${JSON.stringify(step).slice(0, 160)}`, ...lines);
    for (const [, name, ...args] of both?.said ?? []) if (/^On[A-Z]/.test(name)) text.push("> " + name + " " + JSON.stringify(args.map(near)));
    if (both) both.said = [];
}
const walk = async (frames, ms = 16) => { for (let n = 0; n < frames; n++) await play({ do: "step", ms }); };
const call = (of, name, ...args) => play({ do: "call", of, name, args });
const engine = (name, ...args) => play({ do: "engine", name, args });
const go = async (map, x, y) => { await engine("setMap", map); await play({ do: "images" }); if (x !== undefined) await engine("put", x, y); await walk(2); };

const HOUR = 3600000, DAY = 1798652760000, NIGHT = 1798650000000, RAIN = 1798678880000, STORM = 1798679780000;
dice(20261230);
await play({ do: "date", ms: NIGHT });
await play({ do: "start", mobile: true });
await walk(3); await play({ do: "arrive" }); await walk(2); await play({ do: "images" });
// Every map, at several hours and in every weather, walking through it
const roads = { 1: [[26, 25], [144, 45], [60, 30], [100, 60], [190, 40]], 2: [[11, 12]], 3: [[11, 12]], 4: [[11, 12]], 5: [[11, 12]], 6: [[11, 14]], 7: [[23, 40], [23, 20], [10, 30]] };
for (const date of [DAY, NIGHT, RAIN, STORM, DAY + 5 * HOUR]) for (const map of said.maps) {
    await play({ do: "date", ms: date });
    for (const [x, y] of roads[map.id]) {
        await go(map.id, x, y);
        for (const key of ["d", "s"]) { await play({ do: "key", type: "keydown", key, shift: key === "s" }); await walk(7, 33); await play({ do: "key", type: "keyup", key }); }
    }
}
// People, what they say, wear, do and become
const KEYS = said.items.kinds.map((kind) => kind.key);
await play({ do: "date", ms: DAY }); await go("1", 26, 25);
const people = Array.from({ length: 12 }, (_, i) => ({ userId: "@u" + i + ":x", name: ["Ann", "Bob Éclair", "李雷", "a_very_long_name_for_somebody", ""][i % 5], avatarUrl: i % 3 ? "" : `face${i}.png`, buildingId: null, x: 21 + (i % 6) * 2, y: 22 + Math.floor(i / 6) * 4, facing: i % 4 }));
await engine("setPresences", people); await play({ do: "images" }); await walk(3);
await engine("setPresences", people.map((one, i) => ({ ...one, x: one.x + (i % 3) - 1, y: one.y + 0.25 * (i % 5) }))); await walk(6, 33);
for (const [i, words] of ["Hello", "A rather long thing to say, that needs more than one line, and then some more words to be cut at the end of it because nobody reads that much", "* waves", "Ça va ? 🎉", "one", "two"].entries()) await engine("pushBubble", people[i].userId, words, "$" + i);
await engine("pushBubble", "@guest:localhost", "And me", null);
await walk(8, 50);
for (const [i, key] of KEYS.entries()) { const kind = said.items.kinds[i]; await call("items", "dress", people[i % 12].userId, { [kind.slot]: key }); if (i % 4 === 3) await walk(1); }
await call("items", "dress", "@guest:localhost", { hand: "rod", head: "cap.red", face: "glasses" }); await walk(2);
let n = 0;
for (const what of ["fish", "dig", "plant", "water", "eat", "read", "fill", "grill", "throw", "make", "drink", "shrink", "bury"]) {
    const id = people[n % 12].userId, x = people[n % 12].x, y = people[n % 12].y;
    await call("acts", "act", { id, do: what, key: KEYS[(n * 5) % KEYS.length], map: "1", x, y, f: n % 4, to: [[x + 1, y], [x + 1.5, y + 1]], got: n % 2 ? { [KEYS[n]]: 1 } : null, piece: n % 3 ? null : { x: x + 1, y, width: 2, height: 1 } });
    await walk(5, 90);
    if (n % 2) await call("acts", "endAct", id, { [KEYS[n]]: 2 });
    await walk(5, 220);
    n++;
}
await call("acts", "rise", people[1].userId, "Fishing level 3"); await call("items", "shrink", people[2].userId, 20); await walk(6, 130);
// What lies, grows, is buried and flies
const heaps = (from) => KEYS.map((key, i) => ["h" + (from + i), key, 1 + (i % 3), 18 + (i % 9) + 0.25 * (i % 4), 20 + Math.floor(i / 9) * 2]);
await call("items", "lieAll", { 1: heaps(0), 2: [["r1", "apple", 2, 11, 12]] }); await walk(3);
await call("items", "lie", { map: "1", put: [["h3", "stick", 1, 24, 27], ["n1", "donut", 4, 27, 24]], gone: ["h0", "h1"], ms: 300 }, [26, 25]); await walk(6, 60);
await call("items", "growAll", { 1: [["g1", "sunflower", 24, 24, false], ["g2", null, 25, 24, false], ["g3", "flower.red", 28, 26, true]] }); await walk(3, 400);
await call("items", "grow", { map: "1", put: [["g1", "sunflower", 24, 24, true], ["g4", "flower.pink", 29, 26, false]], gone: ["g3"] }); await walk(6, 200);
await call("items", "showBuried", [["1", 22, 24], ["2", 4, 4]]); await walk(2);
await call("items", "fly", { map: "1", id: null, key: "basketball", from: [22, 24], to: [30, 26], ms: 700 }); await call("items", "fly", { map: "1", id: "h5", key: "apple", from: [26, 25], to: [23, 23], ms: 260, high: 0.1 }); await walk(12, 80);
await call("items", "offerThings", "apple"); await call("items", "sayGained", "+1 Apple", 0); await walk(5, 120);
// Ghosts, those who sit, those who read aloud
for (const i of [0, 1, 2]) await call("ghosts", "haunt", "@ghost" + i + ":x", ["Casper", "", "Zoé"][i], "1");
await call("ghosts", "dress", "@ghost1:x", "face0.png"); await engine("pushBubble", "@ghost0:x", "Boo, from the chat", "$g"); await walk(20, 45);
await call("ghosts", "leave", "@ghost0:x"); await call("ghosts", "become", people[4].userId, true, 0); await call("ghosts", "become", "@guest:localhost", true, 200); await walk(10, 60);
await call("ghosts", "become", "@guest:localhost", false); await walk(6, 100);
await play({ do: "seat", id: people[3].userId, place: { map: "1", x: 26.5, y: 24.25, front: 25, behind: false } }); await play({ do: "seat", id: "@guest:localhost", place: { map: "1", x: 27, y: 24, front: 25.5, behind: true } }); await walk(8, 40);
await play({ do: "seat", id: people[3].userId, place: null }); await walk(5, 50);
await call("voices", "recite", people[5].userId, "Once upon a time there was a kernel written in C#."); await engine("pushBubble", people[5].userId, "Once upon a time there was a kernel written in C#.", "$r"); await play({ do: "speak", speaker: "piece x", map: "1", at: { x: 25, y: 23 } }); await engine("pushBubble", "piece x", "The old tree speaks.", "$t"); await walk(8, 90);
// Animals: what the server says of them, and what is done with them
const some = said.animals.animals.filter((one) => one.map === "1"), now = DAY / 1000;
await call("animals", "tellAnimals", { now, acts: Object.fromEntries(some.filter((one) => one.spots.length > 1).slice(0, 30).map((one, i) => { const here = [...one.spots[0].slice(0, 2), 0], there = [...one.spots[1].slice(0, 2), 0]; return [one.id, [["fled", "fed", "came"][i % 3], here, there, now - 2, now + 8, ...(said.animals.kinds[one.kind]?.finds ? [[[here[0] + 1, here[1], 0]], 4] : [])]]; })), fed: { [some[0].id]: now - 100 }, mine: { [some[0].id]: 3 } }); await walk(4, 60);
for (const kind of new Set(some.map((one) => one.kind))) { const one = some.find((animal) => animal.kind === kind), [x, y] = one.spots[0]; await engine("put", Math.max(1, Math.round(x)), Math.max(1, Math.round(y))); await play({ do: "call", of: "animals", name: "tendedAnimal", args: [{ animal: one.id, id: people[0].userId, do: "pet", key: null, got: { apple: 1 }, says: "Miaow" }] }); await walk(12, 110); }
// The club and the cinema
await go("3", 11, 12); await call("club", "light", "3", clock.now - 3000); await engine("setPresences", people.slice(0, 5).map((one, i) => ({ ...one, x: 6 + i * 2, y: 9 + (i % 3) }))); await walk(24, 70); await call("club", "unlight"); await walk(10, 150);
await go("6", 11, 14); await call("cinema", "dim", clock.now); await call("cinema", "announce", "Night of the Living Kernel – Ép. 2", true); await walk(24, 120); await call("cinema", "lighten"); await walk(10, 200); await go("1", 60, 30); await walk(8, 100); await call("cinema", "announce", null, false);
// Zooms, a finger, clicks, a small screen's joystick
for (const zoom of [1, 0.5, 2, 0.65]) { await engine("zoomTo", zoom); await walk(6, 40); }
await call("items", "lookFar", true); await engine("zoomTo", 0.25); await walk(8, 40); await call("items", "lookFar", false); await engine("zoomTo", 0.65); await walk(6, 40);
for (const [x, y] of [[500, 300], [300, 200], [700, 420]]) { await play({ do: "pointer", type: "pointerdown", id: 1, x, y }); await play({ do: "pointer", type: "pointerup", id: 1, x, y }); await walk(1); }
await play({ do: "pointer", type: "pointerdown", id: 1, x: 400, y: 300 }); await play({ do: "pointer", type: "pointermove", id: 1, x: 480, y: 320 }); await walk(8); await play({ do: "pointer", type: "pointerdown", id: 2, x: 600, y: 300 }); await play({ do: "pointer", type: "pointermove", id: 2, x: 700, y: 360 }); await walk(4, 40);
await play({ do: "pointer", type: "pointerup", id: 2, x: 700, y: 360 }); await play({ do: "pointer", type: "pointerup", id: 1, x: 480, y: 320 }); await walk(3);
// The building tools, outdoors and in a room
const piece = said.buildCatalog.find((one) => one.placementLayer === "Furniture"), rug = said.buildCatalog.find((one) => one.placementLayer === "Floor"), wallSet = said.buildWallSets[0], ground = said.paint.grounds[0];
for (const map of ["1", "2", "7"]) {
    await go(map);
    for (const tool of [{ enabled: true, tool: "Furnish", definition: piece, selectionKey: piece.key }, { enabled: true, tool: "Furnish", definition: rug, selectionKey: rug.key }, { enabled: true, tool: "Move" }, { enabled: true, tool: "Erase" },
        { enabled: true, tool: "Paint", definition: { key: ground.tile, footprintWidth: 1, footprintHeight: 1 }, selectionKey: ground.key }, { enabled: true, tool: "Walls", wallSet, selectionKey: wallSet.key }, { enabled: true, tool: "Pan" }, null]) {
        await play({ do: "build", with: tool });
        await play({ do: "pointer", type: "pointermove", id: 5, x: 450, y: 310 }); await play({ do: "pointer", type: "pointerdown", id: 5, x: 450, y: 310 }); await play({ do: "pointer", type: "pointermove", id: 5, x: 560, y: 380 }); await walk(2);
        await play({ do: "pointer", type: "pointerup", id: 5, x: 560, y: 380 }); await walk(2, 400);
    }
    await play({ do: "whole", map, px: 8 });
}
fs.writeFileSync(path.join(OUT, "reel.json"), JSON.stringify(steps));
fs.writeFileSync(path.join(OUT, "reel.txt"), text.join("\n") + "\n");
console.log(steps.length, "steps,", text.length, "lines");
done("the reel, JavaScript against C#");    // code 1 if the C# of the browser and the JavaScript differ anywhere
