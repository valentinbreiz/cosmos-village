// What the tests of the people share: pictures of all sizes, texts of all
// kinds, a canvas off the page, and a comparison that forgives no bit.
import fs from "node:fs";
import path from "node:path";
import { check, SITE, surface } from "../village.mjs";

/** The same numbers, texts and nothings, to the last bit. undefined and null are one. */
export function exact(name, js, cs) {
    const a = js.map((v) => v ?? null), b = cs.map((v) => v ?? null);
    const at = a.findIndex((v, i) => !Object.is(v, b[i]));
    return check(name, at < 0 && a.length === b.length, `at ${at}: js ${a[at]} c# ${b[at]}`);
}

/** Pictures one may be handed: square, wide, high, a strip, a dot, nothing. */
export const SIZES = [[128, 128], [96, 64], [64, 96], [1, 1], [2, 500], [900, 3], [4000, 3000], [13, 17], [333, 100], [0, 0], [16, 16], [48, 512], [1920, 1080]];
export const picture = ([width, height], n = 0) => ({ name: `${width}x${height} ${n}`, width, height, naturalWidth: width, naturalHeight: height });

export const TEXTS = [
    "", " ", "hello", "Hello there, how are you?", "a", "two  spaces   and a tail ", " starts with one",
    "https://en.wikipedia.org/wiki/Tanenbaum%E2%80%93Torvalds_debate_with_a_very_long_address_that_no_bubble_can_hold_in_a_single_row_of_letters",
    "look https://example.org/" + "x".repeat(200) + " nice", "w".repeat(400),
    "\u{1F600}", "\u{1F600}\u{1F47B}\u{1F468}\u200D\u{1F469}\u200D\u{1F467} family", "\u{1F47B}".repeat(120), "\u{1F1EB}\u{1F1F7} caf\u00e9 na\u00efve \u00c9T\u00c9 \u0153uvre",
    "\ud83d broken \ude00 halves", "\u65e5\u672c\u8a9e\u306e\u6587\u7ae0\u306f\u7a7a\u767d\u304c\u306a\u3044\u306e\u3067\u3068\u3066\u3082\u9577\u3044\u884c\u306b\u306a\u308a\u307e\u3059", "line\nbreaks\tand\ttabs", "\u0627\u0644\u0633\u0644\u0627\u0645 \u0639\u0644\u064a\u0643\u0645",
    "one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen sixteen seventeen eighteen nineteen twenty",
    "undefined", "null", "0", "<b>not a tag</b> & \"quotes\"",
];

/** The engine's own way of cutting words into lines: village.js keeps it to itself. */
const engine = fs.readFileSync(path.join(SITE, "engine/village.js"), "utf8");
export const wrapBubbleText = new Function(/function wrapBubbleText[\s\S]*?\n}\n/.exec(engine)[0] + "return wrapBubbleText;")();
/** What the pieces answer, as the live server has it. */
export const sayings = JSON.parse(fs.readFileSync(path.join(SITE, "walk.json"), "utf8")).sayings;

/** A browser that has canvases off the page, or not. Says how many were made since. */
export const offscreen = {
    made: 0,
    on() { globalThis.OffscreenCanvas = function (width, height) { offscreen.made++; return surface(width, height); }; },
    off() { delete globalThis.OffscreenCanvas; },
};

/** A generator of its own, for what the test itself picks: the dice of the page are compared. */
export function picker(seed) {
    let at = seed;
    const next = () => { at = (at * 48271) % 2147483647; return at / 2147483647; };
    return { next, among: (list) => list[Math.floor(next() * list.length)], between: (a, b) => a + next() * (b - a) };
}

/** A pen whose letters are all as wide: a text may be exactly as wide as the room there is. */
export const even = (ctx, wide) => new Proxy(ctx, {
    get: (to, name) => name === "measureText" ? (text) => ({ width: Array.from(text).length * wide }) : to[name],
    set: (to, name, value) => { to[name] = value; return true; },
});
