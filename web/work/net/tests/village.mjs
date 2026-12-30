// What the tests of the port share: the C# bundle and the JavaScript of the
// site in one Node, on one clock that only moves when told, and canvases that
// write down what is drawn on them.
import fs from "node:fs";
import path from "node:path";
import vm from "node:vm";
import { fileURLToPath, pathToFileURL } from "node:url";

const here = path.dirname(fileURLToPath(import.meta.url));
/** The page as it is on the site: its scripts, scene.json, tilesets/. */
export const SITE = process.env.SITE ?? path.resolve(here, find("reference/dist"));
function find(name) {
    let dir = here;
    while (!fs.existsSync(path.join(dir, name))) {
        const up = path.dirname(dir);
        if (up === dir) throw new Error("no " + name + " above " + here);
        dir = up;
    }
    return path.join(dir, name);
}

// --- the clock and the dice ---

export const clock = { now: 1000, date: 1798650000000, seed: 1 };
/** Moves both clocks on. */
export function pass(ms) { clock.now += ms; clock.date += ms; }
Object.defineProperty(globalThis, "performance", { value: { now: () => clock.now, timeOrigin: 0, mark() {}, measure() {} }, configurable: true, writable: true });
Date.now = () => clock.date;
/** The same numbers again after dice(): ask for them before each side. */
export const dice = (seed = 1) => { clock.seed = seed; };
Math.random = () => { clock.seed = (clock.seed * 16807) % 2147483647; return clock.seed / 2147483647; };

// --- canvases that write down what is drawn ---

let sum = (text) => { let h = 2166136261; for (let i = 0; i < text.length; i++) h = Math.imul(h ^ text.charCodeAt(i), 16777619); return (h >>> 0).toString(16); };
const near = (v) => (typeof v === "number" ? (Number.isInteger(v) ? String(v) : String(+v.toPrecision(12))) : v && typeof v === "object" ? picture(v) : String(v));
function picture(v) {
    if (Array.isArray(v)) return "[" + v.map(near) + "]";
    if (v.log) return `canvas ${v.width}x${v.height} ${sum(v.log.lines.join("\n"))}`;
    if (v.data) return `pixels ${v.width}x${v.height} ${sum(Array.from(v.data).join())}`;
    return "picture " + (v.name ?? v.src ?? "?");
}
export class Log {
    lines = [];
    say(line) { this.lines.push(line); }
}
const DEFAULTS = { fillStyle: "#000000", strokeStyle: "#000000", lineWidth: 1, globalAlpha: 1, globalCompositeOperation: "source-over", imageSmoothingEnabled: true, imageSmoothingQuality: "low",
    font: "10px sans-serif", textAlign: "start", textBaseline: "alphabetic", lineJoin: "miter", lineCap: "butt" };
/** A context that writes each call and each change of a setting in its log. `ratio`: what getTransform().a says. */
export function pen(surface = { width: 1280, height: 800 }, ratio = 1) {
    const log = surface.log ??= new Log(), set = { ...DEFAULTS }, kept = [];
    const own = {
        canvas: surface, log,
        save() { kept.push({ ...set }); log.say("save"); },
        restore() { if (kept.length) Object.assign(set, kept.pop()); log.say("restore"); },
        measureText(text) { const size = Number(/([\d.]+)px/.exec(set.font)?.[1] ?? 10); return { width: Array.from(String(text)).length * size * 0.55 }; },
        createImageData(width, height) { return { width, height, data: new Uint8ClampedArray(width * height * 4) }; },
        getTransform: () => ({ a: ratio }),
    };
    return new Proxy(own, {
        get(target, name) {
            if (name in target) return target[name];
            if (name in set) return set[name];
            return (...args) => log.say(`${String(name)}(${args.map(near).join(", ")})`);
        },
        set(target, name, value) {
            // What was so already changes nothing: only what differs is written
            if (set[name] !== value) log.say(`${String(name)} = ${near(value)}`);
            set[name] = value;
            return true;
        },
    });
}
export function surface(width = 300, height = 150) {
    const made = { width, height, style: {}, log: new Log(), getContext() { return this.pen ??= pen(this); }, classList: { add() {}, remove() {}, toggle() {} }, addEventListener() {}, removeEventListener() {} };
    return made;
}

// --- what the two sides ask of a page ---

globalThis.window ??= globalThis;
globalThis.self ??= globalThis;
globalThis.document ??= { createElement: (tag) => (tag === "canvas" ? surface() : { tagName: tag, style: {}, dataset: {}, append() {}, setAttribute() {}, addEventListener() {} }), getElementById: () => null, querySelector: () => null, querySelectorAll: () => [], addEventListener() {}, documentElement: { dataset: {} }, readyState: "loading" };
globalThis.matchMedia ??= () => ({ matches: false, addEventListener() {} });
globalThis.localStorage ??= { kept: new Map(), getItem(k) { return this.kept.get(k) ?? null; }, setItem(k, v) { this.kept.set(k, String(v)); }, removeItem(k) { this.kept.delete(k); } };
if (typeof Image === "undefined") globalThis.Image = class { width = 1536; height = 1600; naturalWidth = 1536; naturalHeight = 1600; };

/** The C# side: the namespace Village of the bundle. Its static classes hold PascalCase functions. */
export function port(bundle = process.env.BUNDLE ?? process.argv[2]) {
    if (!bundle) throw new Error("BUNDLE=<the file build.sh wrote>");
    vm.runInThisContext(fs.readFileSync(bundle, "utf8"), { filename: bundle });
    return globalThis.Village;
}
/** The JavaScript side: a module of the site by its name, "seats.js" or "engine/VillageTileRendering.js". */
export const site = (name) => import(pathToFileURL(path.join(SITE, name)).href);
/** A new copy of scene.json: each side gets its own, since both change it. */
export const scene = () => JSON.parse(fs.readFileSync(path.join(SITE, "scene.json"), "utf8"));
export const manifest = () => JSON.parse(fs.readFileSync(path.join(SITE, "tilesets/exterior-tileset-0.json"), "utf8"));

/** Puts JavaScript of the site in the place of C# that is another's and still throws: borrow(V.Bases, { IsPlace: bases.isPlace }). */
export function borrow(type, functions) { for (const name in functions) { if (typeof type?.[name] !== "function") throw new Error("nothing to replace: " + name); type[name] = functions[name]; } }

// --- comparing ---

let good = 0, bad = 0;
/** undefined and null are one, and numbers are the same to 12 digits. Keys are compared without their capitals. */
export function plain(v, deep = 0) {
    if (v === undefined || v === null) return null;
    if (typeof v === "number") return Number.isFinite(v) && !Number.isInteger(v) ? +v.toPrecision(12) : v;
    if (typeof v !== "object") return typeof v === "function" ? "function" : v;
    if (deep > 12) return "...";
    if (v instanceof Map) return [...v].map(([k, x]) => [plain(k), plain(x, deep + 1)]);
    if (v instanceof Set) return [...v].map((x) => plain(x, deep + 1));
    if (Array.isArray(v) || ArrayBuffer.isView(v)) return Array.from(v, (x) => plain(x, deep + 1));
    const out = {};
    for (const key of Object.keys(v).sort((a, b) => (a.toLowerCase() < b.toLowerCase() ? -1 : 1))) {
        if (key.startsWith("$") || typeof v[key] === "function") continue;
        const x = plain(v[key], deep + 1);
        if (x !== null) out[key.toLowerCase()] = x;
    }
    return out;
}
export function check(name, ok, more = "") {
    if (ok) good++;
    else { bad++; if (bad <= 25) console.log("BAD  " + name + (more ? "\n     " + more : "")); }
    return ok;
}
export function same(name, js, cs) {
    const a = JSON.stringify(plain(js)), b = JSON.stringify(plain(cs));
    let i = 0;
    if (a !== b) while (a && b && a[i] === b[i]) i++;
    return check(name, a === b, `js ...${a?.slice(Math.max(0, i - 60), i + 120)}\n     c# ...${b?.slice(Math.max(0, i - 60), i + 120)}`);
}
/** The same drawings: `draw(ctx)` of each side, each on a pen of its own. */
export function sameDrawing(name, js, cs, ratio = 1) {
    const one = pen(undefined, ratio), two = pen(undefined, ratio), seed = clock.seed;
    const a = js(one);
    clock.seed = seed;
    const b = cs(two), x = one.log.lines, y = two.log.lines;
    let i = 0;
    while (i < x.length && x[i] === y[i]) i++;
    same(name + ", what it gives back", a, b);
    return check(name, i === x.length && i === y.length, `line ${i} of ${x.length} and ${y.length}\n     js ${x.slice(Math.max(0, i - 1), i + 3).join(" | ")}\n     c# ${y.slice(Math.max(0, i - 1), i + 3).join(" | ")}`) && x.length;
}
export function done(name) {
    console.log(`${name}: ${good} the same, ${bad} different`);
    process.exit(bad ? 1 : 0);
}
