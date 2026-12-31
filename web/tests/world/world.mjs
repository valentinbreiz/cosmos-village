// What the tests of the world share, over village.mjs: canvases whose log is
// one number, kept as it goes (the sheets of the sky are drawn on for
// thousands of pictures), a page that asks for less movement when told, exact
// numbers, and the pictures of the tileset for both sides.
import { check, manifest, surface } from "../village.mjs";

/** The log of a canvas, as one sum of all its lines in their order: any call that differs changes it for good. */
class Sum {
    length = 0;
    a = 2166136261;
    b = 5381;
    push(line) {
        for (let i = 0; i < line.length; i++) {
            const c = line.charCodeAt(i);
            this.a = Math.imul(this.a ^ c, 16777619);
            this.b = (Math.imul(this.b, 33) + c) | 0;
        }
        this.a = Math.imul(this.a ^ 10, 16777619);
        this.length++;
    }
    join() { return `${this.length} ${this.a >>> 0} ${this.b >>> 0}`; }
}
/** How many canvases were made, by size: both sides must make as many. */
export const made = [];
export function summed(width = 300, height = 150) {
    const one = surface(width, height);
    one.log.lines = new Sum();
    made.push(one);
    return one;
}
const other = document.createElement;
document.createElement = (tag) => (tag === "canvas" ? summed() : other(tag));

/** One object for both sides: `still.matches = true` and both hold still. */
export const still = { matches: false, addEventListener() {} };
globalThis.matchMedia = () => still;

/** Compares numbers bit for bit, not to 12 digits. */
export function exact(name, js, cs) {
    let i = 0;
    while (i < js.length && (Object.is(js[i], cs[i]) || (js[i] === 0 && cs[i] === 0))) i++;
    return check(name, i === js.length && js.length === cs.length, `number ${i}: js ${js[i]} c# ${cs[i]}`);
}

export const sheet = manifest();
export const atlas = { name: "atlas", width: 2048, height: 3136 };
const definitions = new Map(sheet.definitions.map((one) => [one.Key, one]));
/** Where a picture is on the atlas, as resolveSprite of the engine gives it: { js, cs } with the same numbers. */
export function sprites(V, key, image = atlas) {
    const one = definitions.get(key);
    if (!one) return null;
    const wide = Math.max(1, one.Width), high = Math.max(1, one.Height), n = [one.X * 16, one.Y * 16, wide * 16, high * 16, wide, high];
    return { js: { image, sx: n[0], sy: n[1], sw: n[2], sh: n[3], tilesWide: wide, tilesHigh: high }, cs: new V.Sprite(image, ...n) };
}
/** Numbers of no pattern, the same each time. */
export function numbers(seed) {
    let at = seed;
    return (from = 0, to = 1) => { at = (at * 48271) % 2147483647; return from + at / 2147483647 * (to - from); };
}
/** People for both sides, at the same places. */
export function people(V, places) {
    return { js: places.map(([x, y]) => ({ renderX: x, renderY: y })), cs: places.map(([x, y]) => Object.assign(new V.Person(), { RenderX: x, RenderY: y })) };
}
