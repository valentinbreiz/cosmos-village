// A small page for the tests of the panels and of the arcade: the elements of the site's own index.html, their
// listeners, frames, timers, storage and network, all fake. Each side gets a world of its own, and everything it
// does to it is written down in order: the two lists are compared, line by line, then the two trees.
import fs from "node:fs";
import path from "node:path";
import { check, clock, pen, SITE, surface } from "../village.mjs";

const soon = setImmediate;
const HTML = fs.readFileSync(path.join(SITE, "index.html"), "utf8");
const VOID = new Set(["meta", "link", "input", "img", "br", "hr"]);
const TEXTS = { id: "id", title: "title", type: "type", src: "src", href: "href", alt: "alt", allow: "allow", referrerPolicy: "referrerpolicy", loading: "loading", className: "class", sandbox: "sandbox" };
const SWITCHES = { hidden: "hidden", disabled: "disabled" };

/** What an element is, by its type, its class, its id: enough of CSS for what the site asks. */
function fits(element, simple) {
    return simple.match(/[.#:]?[\w*-]+/g).every((part) => {
        if (part === "*") return true;
        if (part === ":hover") return element.world.hovered === element;
        if (part[0] === ".") return (element.attrs.get("class") ?? "").split(/\s+/).includes(part.slice(1));
        if (part[0] === "#") return element.attrs.get("id") === part.slice(1);
        return element.tag === part;
    });
}
function matches(element, selector) {
    return selector.split(",").some((one) => {
        const parts = one.trim().split(/\s+/);
        const from = (at, n) => {
            if (!at.tag || !fits(at, parts[n])) return false;
            if (n === 0) return true;
            if (parts[n - 1] === ">") return !!at.parent && from(at.parent, n - 2);
            for (let up = at.parent; up; up = up.parent) if (from(up, n - 1)) return true;
            return false;
        };
        return from(element, parts.length - 1);
    });
}

class Words { constructor(words) { this.words = String(words); } get text() { return this.words; } show() { return JSON.stringify(this.words); } }

class Element {
    first = undefined;      // the one word the site keeps on a frame of its own
    parent = null;
    constructor(world, tag) {
        Object.assign(this, { world, tag, attrs: new Map(), kids: [], heard: [], set: "", scrolled: 0, opened: false, name: tag + "*" + ++world.made });
        const styles = {};
        this.style = new Proxy(styles, { set: (_, side, value) => { world.say(`${this} style ${String(side)} = ${value}`); styles[side] = String(value); return true; } });
        this.styles = styles;
        if (tag === "canvas") {
            this.size = [300, 150];
            // What is drawn on it goes in the list of the world
            const drawn = { width: 300, height: 150 }, ctx = pen(drawn);
            this.ctx = ctx;
            drawn.log.say = (line) => world.say("canvas " + line);
        }
        Object.preventExtensions(this);
    }
    toString() { return this.attrs.get("id") || this.name; }
    // --- what it holds ---
    get text() { return this.kids.map((kid) => kid.text).join(""); }
    get textContent() { return this.text; }
    set textContent(value) { this.world.say(`${this} says ${JSON.stringify(value)}`); this.drop(); this.kids = value === "" || value == null ? [] : [new Words(value)]; }
    set innerHTML(value) { throw new Error("innerHTML of " + this); }
    drop() { for (const kid of this.kids) if (kid.tag) { kid.parent = null; } }
    get childElementCount() { return this.kids.filter((kid) => kid.tag).length; }
    take(nodes) { for (const node of nodes) { if (node.parent) node.parent.kids = node.parent.kids.filter((kid) => kid !== node); this.kids.push(node); if (node.tag) node.parent = this; } }
    append(...nodes) { this.world.say(`${this} gets ${nodes.map(String)}`); this.take(nodes); }
    replaceChildren(...nodes) { this.world.say(`${this} is made of ${nodes.map(String)}`); this.drop(); this.kids = []; this.take(nodes); }
    remove() { this.world.say(`${this} goes`); if (this.parent) { this.parent.kids = this.parent.kids.filter((kid) => kid !== this); this.parent = null; } }
    cloneNode(deep) { const copy = new Element(this.world, this.tag); for (const [k, v] of this.attrs) copy.attrs.set(k, v); if (deep) copy.take(this.kids.map((kid) => (kid.tag ? kid.cloneNode(true) : new Words(kid.words)))); return copy; }
    get isConnected() { for (let at = this; at; at = at.parent) if (at === this.world.root) return true; return false; }
    // --- what is said of it ---
    getAttribute(name) { return this.attrs.get(name) ?? null; }
    setAttribute(name, value) { this.world.say(`${this} [${name}] = ${value}`); this.attrs.set(name, String(value)); }
    removeAttribute(name) { this.world.say(`${this} [${name}] goes`); this.attrs.delete(name); }
    toggleAttribute(name, on) { if (typeof on !== "boolean") throw new Error("toggleAttribute " + name + " " + on); this.world.say(`${this} [${name}] ${on}`); if (on) this.attrs.set(name, ""); else this.attrs.delete(name); }
    get value() { return this.set; }
    set value(value) { this.world.say(`${this} value = ${value}`); this.set = String(value); }
    get draggable() { return this.attrs.get("draggable") !== "false"; }
    set draggable(value) { this.setAttribute("draggable", value); }
    matches(selector) { return matches(this, selector); }
    closest(selector) { for (let at = this; at; at = at.parent) if (matches(at, selector)) return at; return null; }
    // --- where it is ---
    getBoundingClientRect() { return this.world.rects[this] ?? this.world.rects[this.attrs.get("class")] ?? { left: 0, top: 0, right: 0, bottom: 0, width: 0, height: 0 }; }
    get place() { return this.parent.kids.filter((kid) => kid.tag && !kid.attrs.has("hidden")).indexOf(this); }
    get offsetTop() { return Math.floor(Math.max(0, this.place) / this.world.columns) * 61; }
    get offsetHeight() { return 57; }
    get clientWidth() { return this.world.sizes[this]?.[0] ?? 150; }
    get clientHeight() { return this.world.sizes[this]?.[1] ?? 200; }
    get scrollWidth() { return this.text.length * 9; }
    get scrollTop() { return this.scrolled; }
    set scrollTop(value) { this.world.say(`${this} scrolls to ${value}`); this.scrolled = value; }
    // --- what one does with it ---
    addEventListener(type, then, capture = false) { this.world.say(`${this} hears ${type}${capture ? " first" : ""}`); this.heard.push([type, then]); }
    focus(how) { this.world.say(`${this} has the keys ${JSON.stringify(how) ?? ""}`); if (this.isConnected) this.world.active = this; }
    blur() { this.world.say(`${this} leaves the keys`); if (this.world.active === this) this.world.active = this.world.body; }
    requestFullscreen() { this.world.say(`${this} fills the screen`); return this.world.fills ? Promise.resolve() : Promise.reject(new Error("no")); }
    get open() { return this.opened; }
    showModal() { this.world.say(`${this} opens`); if (this.opened) throw new Error("open already"); this.opened = true; }
    close() { this.world.say(`${this} closes`); if (this.opened) { this.opened = false; this.world.tasks.push(() => this.world.tell(this, "close", {}, false)); } }
    get contentWindow() { return this.tag === "iframe" && this.isConnected ? (this.world.windows.get(this) ?? this.world.windows.set(this, { postMessage: (data, to) => this.world.say(`to ${this} at ${to}: ${data}`) }).get(this)) : null; }
    getContext() { return this.ctx; }
    get width() { return this.size[0]; }
    set width(value) { this.world.say(`${this} width ${value}`); this.size[0] = value; }
    get height() { return this.size[1]; }
    set height(value) { this.world.say(`${this} height ${value}`); this.size[1] = value; }
    /** All of it, as one would write it. */
    show() {
        const said = [...this.attrs].sort(([a], [b]) => (a < b ? -1 : 1)).map(([k, v]) => ` ${k}=${JSON.stringify(v)}`).join(""), style = Object.entries(this.styles).map(([k, v]) => ` ${k}:${v}`).join("");
        return `<${this.tag}${said}${style ? " style" + style : ""}${this.set ? " value " + this.set : ""}${this.opened ? " open" : ""}>${this.kids.map((kid) => kid.show()).join("")}</>`;
    }
}
for (const [key, name] of Object.entries(TEXTS)) Object.defineProperty(Element.prototype, key, { get() { return this.attrs.get(name) ?? ""; }, set(value) { this.world.say(`${this} ${key} = ${value}`); this.attrs.set(name, String(value)); } });
for (const [key, name] of Object.entries(SWITCHES)) Object.defineProperty(Element.prototype, key, {
    get() { return this.attrs.has(name); }, set(value) { if (typeof value !== "boolean") throw new Error(`${this}.${key} = ${value}`); this.world.say(`${this} ${key} = ${value}`); if (value) this.attrs.set(name, ""); else this.attrs.delete(name); },
});

function read(world) {
    const root = new Element(world, "root");
    let at = root;
    for (const [, close, tag, said, words] of HTML.matchAll(/<!--[^]*?-->|<!DOCTYPE[^>]*>|<(\/?)([\w-]+)((?:\s+[\w-]+(?:="[^"]*")?)*)\s*\/?>|([^<]+)/gi)) {
        if (words?.trim()) at.kids.push(new Words(words));
        if (!tag) continue;
        if (close) { if (at.tag !== tag) throw new Error(`</${tag}> in <${at.tag}>`); at = at.parent; continue; }
        const element = new Element(world, tag);
        for (const [, name, value] of said.matchAll(/([\w-]+)(?:="([^"]*)")?/g)) element.attrs.set(name, value ?? "");
        element.parent = at;
        at.kids.push(element);
        if (!VOID.has(tag)) at = element;
    }
    if (at !== root) throw new Error("index.html ends in <" + at.tag + ">");
    return root;
}

/** What a page is in, for one side. `set`: width, height, ratio, touch, still (less movement), kept (what the browser keeps, or null when it keeps nothing). */
export class World {
    lines = []; made = 0; heard = []; timers = []; count = 0; tasks = []; asked = []; windows = new Map(); hovered = null; rects = {}; sizes = {}; columns = 3; fills = true;
    constructor({ width = 1280, height = 800, ratio = 1, touch = false, still = false, kept = {} } = {}) {
        Object.assign(this, { width, height, ratio, touch, still });
        this.kept = kept && new Map(Object.entries(kept));
        this.root = read(this);
        this.lines.length = 0;
        this.body = this.first("body");
        this.active = this.body;
    }
    say(line) { this.lines.push(line); }
    all(at = this.root) { return at.kids.filter((kid) => kid.tag).flatMap((kid) => [kid, ...this.all(kid)]); }
    first(selector) { return this.all().find((one) => matches(one, selector)) ?? null; }
    id(id) { return this.all().find((one) => one.attrs.get("id") === id) ?? null; }
    /** The names a script finds in this page rather than in another. */
    enter() {
        const world = this, media = (query) => ({ get matches() { return query.includes("max-width") ? world.width <= Number(/(\d+)px/.exec(query)[1]) : query.includes("reduced-motion") ? world.still : world.touch; }, addEventListener() {} });
        const keep = () => { if (!world.kept) throw new Error("this browser keeps nothing"); return world.kept; };
        const later = (then, ms, every) => { world.timers.push({ id: ++world.count, then, at: clock.now + ms, every }); world.say(`${every ? "every" : "in"} ${ms} ms`); return world.count; };
        const stop = (id) => { world.timers = world.timers.filter((timer) => timer.id !== id); };
        const here = {
            document: {
                getElementById: (id) => world.id(id), querySelector: (selector) => world.first(selector), createElement: (tag) => new Element(world, tag),
                get activeElement() { return world.active?.isConnected ? world.active : world.body; }, get fullscreenEnabled() { return world.fills; }, baseURI: new URL("file://" + SITE + "/index.html").href,
            },
            localStorage: { getItem: (key) => keep().get(key) ?? null, setItem(key, value) { world.say(`keeps ${key} ${value}`); keep().set(key, String(value)); } },
            location: { origin: "https://chat.example:8443", href: "https://chat.example:8443/village/" }, matchMedia: media, innerWidth: world.width, innerHeight: world.height, devicePixelRatio: world.ratio,
            addEventListener(type, then, capture = false) { world.say(`the window hears ${type}${capture ? " first" : ""}`); world.heard.push([type, then, capture]); },
            setTimeout: (then, ms) => later(then, ms, 0), setInterval: (then, ms) => later(then, ms, ms), clearTimeout: stop, clearInterval: stop,
            getComputedStyle: (element) => ({ gridTemplateColumns: Array(world.columns).fill("80px").join(" "), of: element }),
            fetch: (address, how) => { world.say(`asks ${address} ${JSON.stringify(how) ?? ""}`); return world.promise("fetch"); },
        };
        for (const name in here) Object.defineProperty(globalThis, name, { value: here[name], configurable: true, writable: true });
    }
    /** A promise the test settles when it wants to: `settle` gives the oldest of that name its answer. */
    promise(name) { let how; const promise = new Promise((good, bad) => { how = { name, good, bad }; }); this.asked.push(how); return promise; }
    waits(name) { return this.asked.filter((one) => one.name === name).length; }
    settle(name, answer, bad = false) { const at = this.asked.findIndex((one) => one.name === name); if (at >= 0) this.asked.splice(at, 1)[0][bad ? "bad" : "good"](answer); }
    /** An event on an element, or on the window with null: whoever listens on the window first, the element, those it is in, then the window. */
    tell(target, type, more = {}, bubbles = true) {
        let stopped = false, prevented = false;
        const event = { type, target, preventDefault() { prevented = true; }, stopPropagation() { stopped = true; }, key: "", repeat: false, isComposing: false, ctrlKey: false, altKey: false, metaKey: false, shiftKey: false, ...more };
        const run = (list, first) => { for (const [kind, then, capture] of [...list]) if (kind === type && !!capture === first) then(event); };
        if (target && bubbles) run(this.heard, true);
        for (let at = target; at && !stopped; at = bubbles ? at.parent : null) run(at.heard, false);
        if (!stopped && (bubbles || !target)) { if (!target) run(this.heard, true); run(this.heard, false); }
        this.say(`${type} on ${target}${prevented ? " prevented" : ""}${stopped ? " stopped" : ""}`);
        return event;
    }
    /** Runs what is due by now. */
    due() {
        for (;;) {
            const next = this.timers.filter((timer) => timer.at <= clock.now).sort((a, b) => a.at - b.at || a.id - b.id)[0];
            if (!next) return;
            if (next.every) next.at += next.every; else this.timers = this.timers.filter((timer) => timer !== next);
            next.then();
        }
    }
    async settled() {
        for (let i = 0; i < 3; i++) {
            await new Promise((good) => soon(good));
            for (const task of this.tasks.splice(0)) task();
        }
    }
}

/** What goes wrong nobody catches counts: the two sides must be as quiet. */
const lost = [];
process.on("unhandledRejection", (why) => lost.push(String(why?.message ?? why)));

/**
 * The same thing done to each side, `act(world, one)`, then what they did compared: every line in its order, and now
 * and then the whole tree. `one` is what `make(world, port)` gave for that side.
 */
export async function pair(make, set, listen) {
    const sides = [];
    for (const port of [false, true]) {
        const world = new World(set);
        world.enter();
        const one = await make(world, port);
        await world.settled();
        sides.push({ world, one, port });
    }
    let steps = 0;
    async function both(name, act) {
        const seen = [];
        for (const { world, one, port } of sides) {
            world.enter();
            let gave;
            try { gave = await act?.(world, one, port); } catch (error) { gave = "threw " + error.constructor.name; world.threw = error; }
            world.due();
            await world.settled();
            world.enter();
            seen.push([gave, world.lines.splice(0)]);
        }
        const [[a, x], [b, y]] = seen;
        listen?.(x);
        let i = 0;
        while (i < x.length && x[i] === y[i]) i++;
        const good = check(name, i === x.length && i === y.length, `line ${i} of ${x.length} and ${y.length}\n     js ${x.slice(Math.max(0, i - 2), i + 4).join(" | ")}\n     c# ${y.slice(Math.max(0, i - 2), i + 4).join(" | ")}`);
        check(name + ", what it gives", JSON.stringify(a) === JSON.stringify(b), `js ${JSON.stringify(a)}\n     c# ${JSON.stringify(b)} ${sides[1].world.threw?.stack ?? ""}`);
        if (++steps % 7 === 0 || !good) {
            const [p, q] = sides.map(({ world }) => world.root.show());
            let n = 0;
            if (p !== q) while (p[n] === q[n]) n++;
            check(name + ", the page", p === q, `js ...${p.slice(Math.max(0, n - 80), n + 100)}\n     c# ...${q.slice(Math.max(0, n - 80), n + 100)}`);
            check(name + ", what is still to come", JSON.stringify(sides[0].world.timers.map((t) => [t.at, t.every])) === JSON.stringify(sides[1].world.timers.map((t) => [t.at, t.every])));
            check(name + ", who has the keys", String(sides[0].world.active) === String(sides[1].world.active), `${sides[0].world.active} ${sides[1].world.active}`);
        }
        return x.length;
    }
    return { both, sides };
}
export const quiet = () => check("nothing was lost on the way", lost.length === 0, lost.slice(0, 4).join(" | "));

/** Dice of the tests alone: the same for both sides, since one throws them once for the two. */
export function dice(seed) {
    let at = seed;
    const roll = (n) => { at = (at * 48271) % 2147483647; return at % n; };
    return { roll, pick: (list) => list[roll(list.length)], chance: (n) => roll(n) === 0 };
}
export { surface };
