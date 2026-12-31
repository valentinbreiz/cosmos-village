// What the tests of the club and of the cinema share: canvases off the page, people of both kinds, maps.
import { borrow, clock, dice, pass, pen, port, same, sameDrawing, scene, site, surface } from "../village.mjs";
export * from "../village.mjs";

/**
 * What was drawn on a canvas since it was made, as two sums that go on: the hall is drawn on hundreds of times,
 * and to add up the whole of its lines at each would take minutes. A line more, less or other changes both.
 */
class Digest {
    a = 2166136261; b = 5381; many = 0;
    say(line) {
        for (let i = 0; i < line.length; i++) { const c = line.charCodeAt(i); this.a = Math.imul(this.a ^ c, 16777619); this.b = (Math.imul(this.b, 33) + c) | 0; }
        this.a = Math.imul(this.a ^ 10, 16777619); this.b = (Math.imul(this.b, 33) + 10) | 0; this.many++;
    }
    get lines() { return [`${this.many} ${this.a >>> 0} ${this.b >>> 0}`]; }
}
/** An ImageData whose pixels are added up four bytes at a time, each of them. */
const pixels = (width, height) => {
    const data = new Uint8ClampedArray(width * height * 4), whole = new Uint32Array(data.buffer);
    return { width, height, data, get log() { let a = 2166136261, b = 5381; for (let i = 0; i < whole.length; i++) { a = Math.imul(a ^ whole[i], 16777619); b = (Math.imul(b, 33) + whole[i]) | 0; } return { lines: [`${a} ${b}`] }; } };
};
function canvas(width, height) {
    const made = surface(width, height);
    made.log = new Digest();
    const ctx = pen(made), wrapped = new Proxy(ctx, { get: (target, name) => (name === "createImageData" ? pixels : target[name]), set(target, name, value) { target[name] = value; return true; } });
    made.getContext = () => wrapped;
    return made;
}
/** The canvas off the page of a browser, that writes down what is drawn on it. */
globalThis.OffscreenCanvas = function (width, height) { return canvas(width, height); };
/** And the one of the page, for a browser that has no other: its size is given after it is made. */
export const elementCanvas = () => canvas(300, 150);

/** The same people for each side: { userId, renderX, renderY } and Person. */
export function people(V, list) {
    return [list.map(([userId, renderX, renderY]) => ({ userId, renderX, renderY })),
        list.map(([UserId, RenderX, RenderY]) => Object.assign(new V.Person(), { UserId, RenderX, RenderY }))];
}

/** Views of a map as the engine has them: how large a tile is, where the camera is, how large the window. */
export const VIEWS = [
    [48, 0, 0, 1280, 800], [31.2, -211.4, -96.7, 1280, 800], [48, 130.25, 77.5, 390, 844], [32, -340, -200, 1920, 1080], [19.5, 10.1, -33.3, 844, 390], [96, 512.5, 300.25, 1366, 768],
];
