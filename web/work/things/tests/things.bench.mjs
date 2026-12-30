// How long things take at each picture of the screen, the JavaScript and its C#: `BUNDLE=out.js node things.bench.mjs`
import { V, A, BOOK, I, KEYS, know, WORLD } from "./sides.mjs";

const hr = () => Number(process.hrtime.bigint()) / 1e6;
know();
const T = V.Items, C = V.Acts;
const ctx = { drawn: 0, save() {}, restore() {}, translate() {}, rotate() {}, scale() {}, beginPath() {}, rect() {}, clip() {}, moveTo() {}, lineTo() {}, closePath() {}, stroke() {}, ellipse() {}, arc() {}, fill() {}, fillRect() { this.drawn++; }, drawImage() { this.drawn++; }, strokeText() {}, fillText() { this.drawn++; }, measureText: () => ({ width: 40 }) };
let page = 1000;
performance.now = () => page;
const both = (js, cs, ...all) => { (I[js] ?? A[js])(...structuredClone(all)); (T[cs] ?? C[cs])(...structuredClone(all)); };

// The commons on a busy evening: eighty heaps, a garden, a ball in the air, twenty members
const heaps = Array.from({ length: 80 }, (_, n) => ["h" + n, KEYS[n % KEYS.length], 1 + n % 3, 10 + n % 20, 10 + Math.floor(n / 20) * 3]);
both("lieAll", "LieAll", { 1: heaps });
both("growAll", "GrowAll", { 1: Array.from({ length: 30 }, (_, n) => ["g" + n, n % 5 ? "flower.pink" : null, 12 + n % 15, 24 + Math.floor(n / 15), n % 2]) });
both("showBuried", "ShowBuried", [["1", 90, 60], ["1", 80, 60]]); both("offerThings", "OfferThings", "E");
const WHO = Array.from({ length: 20 }, (_, n) => "@m" + n), me = { renderX: 15, renderY: 12, moving: false }, mine = Object.assign(new V.Person(), { RenderX: 15, RenderY: 12, Moving: false });
for (const [n, who] of WHO.entries()) both("dress", "Dress", who, { hand: KEYS[n], ...(n % 2 ? { head: "cap.red" } : {}) });

/** So many pictures: `lay` everything on the map, draw it, then the members. */
function frames(many, side, acting) {
    page = 1000;
    const { items, acts, layThings, drawWorn, drawRisen, act, endAct, person, draw } = side, since = hr();
    for (let n = 0; n < many; n++) {
        page += 16;
        if (acting && n % 60 === 0) acting(act, endAct, n / 60);
        const all = [];
        layThings(all, ctx, "1", 32, 0, 0, 1920, 1080, person, true);
        for (let i = 0; i < all.length; i++) all[i][draw]();
        for (let i = 0; i < WHO.length; i++) drawWorn(ctx, WHO[i], 32, 100 + i * 40, 200, "#5a8dee");
        drawRisen(ctx);
    }
    return hr() - since;
}
const js = { layThings: I.layThings, drawWorn: I.drawWorn, drawRisen: I.drawRisen, act: A.act, endAct: A.endAct, person: me, draw: "draw" };
const cs = { layThings: T.LayThings, drawWorn: T.DrawWorn, drawRisen: T.DrawRisen, act: C.Act, endAct: C.EndAct, person: mine, draw: "Draw" };
const DEEDS = ["eat", "dig", "plant", "water", "fill", "open", "make", "read", "throw", "fish", "grill"];
/** Eleven of them do something all the time, one thing after another. */
const acting = (act, endAct, n) => { for (const [i, what] of DEEDS.entries()) act({ id: WHO[i], do: what, key: what === "eat" ? "apple" : "rod", map: "1", x: 62, y: 57, f: i % 4, to: [[63, 57], [62, 58]], got: n % 2 ? { worm: 1 } : null, piece: { x: 60, y: 55, width: 2, height: 1 } }, page); };
const median = (list) => list.sort((x, y) => x - y)[list.length >> 1];
for (const [name, does] of [["nobody does a thing", null], ["eleven do", acting]]) {
    const MANY = 600, times = [[], []];
    for (let n = 0; n < 9; n++) { times[0].push(frames(MANY, js, does)); A.stopAll(); times[1].push(frames(MANY, cs, does)); C.StopAll(); }
    const [a, b] = times.map((some) => median(some.slice(2)) / MANY);
    console.log(`${name}: JavaScript ${a.toFixed(4)} ms a picture, C# ${b.toFixed(4)} ms, x${(b / a).toFixed(2)}`);
}
