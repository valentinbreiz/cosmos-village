// What the tests of things share: the two sides, items.js with acts.js and
// Items with Acts, under the same names, and what is drawn of each compared.
import { check, port, same, sameDrawing, scene, site } from "../village.mjs";

export const V = port();
export const I = await site("items.js"), A = await site("acts.js"), sky = await site("sky.js");
export const WORLD = scene(), BOOK = WORLD.items, KEYS = BOOK.kinds.map((kind) => kind.key);
/** FEW=1: a part of what is drawn by lot, for mutants.mjs. */
export const FEW = process.env.FEW ? 0.12 : 1;

/** The same drawn number for both sides, apart from Math.random. */
export class Lot {
    constructor(seed) { this.at = seed; }
    next() { this.at = (this.at * 48271) % 2147483647; return this.at / 2147483647; }
    below(many) { return Math.floor(this.next() * many); }
    of(list) { return list[this.below(list.length)]; }
    from(low, high) { return low + this.next() * (high - low); }
    /** By quarters of a tile, as all places are. */
    quarter(low, high) { return low + this.below((high - low) * 4 + 1) / 4; }
    is(chance) { return this.next() < chance; }
}

/** A heap of either side as the same list. */
export const heap = (one) => one && ("Id" in one ? [one.Id, one.Key, one.Many, one.X, one.Y, one.Slide ? [one.Slide.FromX, one.Slide.FromY, one.Slide.Since, one.Slide.Ms] : null]
    : [one.id, one.key, one.many, one.x, one.y, one.slide ? [...one.slide.from, one.slide.since, one.slide.ms] : null]);
/** What the engine gives of the player. */
export const player = (x, y, moving = false) => [{ renderX: x, renderY: y, moving }, Object.assign(new V.Person(), { RenderX: x, RenderY: y, Moving: moving })];

/** Copies, so that neither side holds what the other changes. */
const own = (value) => (value === undefined ? undefined : structuredClone(value));
/** Calls the one function on both sides, each with its own copy of what is given, and compares what it says. */
export function both(js, cs, ...given) {
    const a = I[js] ?? A[js], b = V.Items[cs] ?? V.Acts[cs];
    if (!a || !b) throw new Error(`no ${js} or no ${cs}`);
    return same(`${js}(${JSON.stringify(given)?.slice(0, 140)})`, a(...given.map(own)), b(...given.map(own)));
}

/** Draws what a side adds to what stands on the map, in its order, each with its depth. */
function run(ctx, lay, sort, draw) {
    const all = [];
    lay(all, ctx);
    for (const one of all) { ctx.depth(one[sort]); one[draw](); }
    return all.length;
}
/** The same things laid on the map: `js(drawables, ctx)`, `cs(drawables, ctx)`. */
export const sameLaid = (name, js, cs) => sameDrawing(name, (ctx) => run(ctx, js, "sort", "draw"), (ctx) => run(ctx, cs, "Sort", "Draw"));

/** What was seen so often, for a test to say what it wants to have met. */
export const met = new Map();
export const meet = (what) => met.set(what, (met.get(what) ?? 0) + 1);
export function wanted(least, ...all) { for (const what of all) check(`too little of: ${what} (${met.get(what) ?? 0})`, (met.get(what) ?? 0) >= least); }

/** Both sides know the things of the scene, and the picture they are cut from or none. */
export const ATLAS = { name: "the atlas", width: 1536, height: 1600 };
export function know(book = BOOK, picture = ATLAS) {
    I.knowThings(own(book)); V.Items.Know(own(book));
    I.showThings(picture); V.Items.ShowThings(picture);
    A.knowWater(WORLD.maps); V.Acts.KnowWater(WORLD.maps);
}
