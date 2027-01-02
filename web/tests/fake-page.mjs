// A page for the panels, without a browser: the elements of the site's own
// index.html, listeners that capture and bubble, timers and frames that only
// run when told, and a log of all that leaves the page. Each side, the
// JavaScript and the C#, has a page of its own, made from the same file.
import fs from "node:fs";
import path from "node:path";
import { check, clock, pen, plain, SITE } from "./village.mjs";

const later = globalThis.setImmediate;
/** Lets every promise of both sides go as far as it can. */
export async function settle() {
    for (let i = 0; i < 6; i++) await new Promise((resolve) => later(resolve));
}
const hash = (text) => {
    let h = 2166136261;
    for (let i = 0; i < text.length; i++) h = Math.imul(h ^ text.charCodeAt(i), 16777619);
    return (h >>> 0).toString(16);
};

// --- events and elements ---

class FakeEvent {
    constructor(type, init = {}) { Object.assign(this, { type, detail: 0, bubbles: true }, init); this.stopped = false; }
    stopPropagation() { this.stopped = true; }
    preventDefault() { this.prevented = true; }
}
class FakeTarget {
    listeners = [];
    addEventListener(type, then, options) {
        const capture = options === true || !!options?.capture;
        if (!this.listeners.some((one) => one.type === type && one.then === then && one.capture === capture)) this.listeners.push({ type, then, capture });
    }
    removeEventListener(type, then) { this.listeners = this.listeners.filter((one) => one.type !== type || one.then !== then); }
    fire(event, capture) {
        for (const one of [...this.listeners]) if (one.type === event.type && (capture === null || one.capture === capture)) one.then.call(this, event);
    }
}

const REFLECTED = ["title", "type", "placeholder", "id"];
class FakeElement extends FakeTarget {
    constructor(page, tag) {
        super();
        Object.assign(this, { page, tagName: tag.toUpperCase(), attributes: new Map(), childNodes: [], parentElement: null, style: {}, scrollTop: 0 });
        const own = this;
        this.dataset = new Proxy({}, {
            get: (_, name) => (typeof name === "string" ? own.attributes.get("data-" + name) : undefined),
            set: (_, name, value) => { own.attributes.set("data-" + name, String(value)); return true; },
        });
    }
    get children() { return this.childNodes.filter((node) => node instanceof FakeElement); }
    get textContent() { return this.childNodes.map((node) => (typeof node === "string" ? node : node.textContent)).join(""); }
    set textContent(text) { this.replaceChildren(...(text === null || text === "" ? [] : [String(text)])); }
    get className() { return this.attributes.get("class") ?? ""; }
    set className(value) { this.attributes.set("class", String(value)); }
    get hidden() { return this.attributes.has("hidden"); }
    set hidden(on) { this.toggleAttribute("hidden", !!on); }
    get disabled() { return this.attributes.has("disabled"); }
    set disabled(on) { this.toggleAttribute("disabled", !!on); }
    getAttribute(name) { return this.attributes.get(name) ?? null; }
    setAttribute(name, value) { this.attributes.set(name, String(value)); }
    removeAttribute(name) { this.attributes.delete(name); }
    hasAttribute(name) { return this.attributes.has(name); }
    toggleAttribute(name, on = !this.attributes.has(name)) {
        if (typeof on !== "boolean") this.page.say("toggleAttribute with " + typeof on);
        if (!on) this.attributes.delete(name);
        else if (!this.attributes.has(name)) this.attributes.set(name, "");
        return !!on;
    }
    append(...nodes) {
        for (const node of nodes) {
            if (node instanceof FakeElement) { node.remove(); node.parentElement = this; }
            this.childNodes.push(node);
        }
    }
    appendChild(node) { this.append(node); return node; }
    remove() {
        if (!this.parentElement) return;
        this.parentElement.childNodes = this.parentElement.childNodes.filter((node) => node !== this);
        this.parentElement = null;
    }
    replaceChildren(...nodes) {
        for (const node of this.children) node.parentElement = null;
        this.childNodes = [];
        this.append(...nodes);
    }
    matches(selectors) {
        return selectors.split(",").some((one) => {
            const found = /^(\w+)?(?:#([\w-]+))?(?:\.([\w-]+))?(?:\[([\w-]+)(?:=([\w"-]+))?\])?$/.exec(one.trim());
            if (!found) throw new Error("the fake page does not read " + one);
            const [, tag, id, name, attribute, value] = found;
            return (!tag || this.tagName === tag.toUpperCase()) && (!id || this.attributes.get("id") === id) && (!name || this.className.split(/\s+/).includes(name))
                && (!attribute || (this.attributes.has(attribute) && (value === undefined || this.attributes.get(attribute) === value.replaceAll('"', ""))));
        });
    }
    closest(selectors) {
        for (let at = this; at; at = at.parentElement) if (at.matches(selectors)) return at;
        return null;
    }
    *all() { for (const child of this.children) { yield child; yield* child.all(); } }
    querySelectorAll(selector) {
        const words = selector.trim().split(/\s+/), last = words.pop();
        return [...this.all()].filter((one) => one.matches(last) && (!words.length || one.parentElement?.closest(words.join(" "))));
    }
    focus(options) { this.page.say(`focus ${this.name} ${JSON.stringify(options)}`); this.page.document.activeElement = this; }
    get name() { return this.attributes.get("id") ?? this.tagName.toLowerCase(); }
    size(which) { return (this.page.sizes[this.name] ?? {})[which] ?? 0; }
    get offsetWidth() { return this.size("offsetWidth"); }
    get offsetHeight() { return this.size("offsetHeight"); }
    get clientWidth() { return this.size("clientWidth"); }
    get clientHeight() { return this.size("clientHeight"); }
    getBoundingClientRect() { return { left: 0, top: 0, width: this.size("width"), height: this.size("height") }; }
    dispatchEvent(event) {
        event.target = this;
        const { window, document } = this.page, way = [];
        for (let at = this; at; at = at.parentElement) way.push(at);
        way.push(document, window);
        for (const at of [...way].reverse()) if (at !== this && !event.stopped) at.fire(event, true);
        if (!event.stopped) this.fire(event, null);
        if (event.bubbles) for (const at of way.slice(1)) if (!event.stopped) at.fire(event, false);
        return !event.prevented;
    }
}
for (const name of REFLECTED) {
    Object.defineProperty(FakeElement.prototype, name, {
        get() { return this.attributes.get(name) ?? ""; },
        set(value) { this.attributes.set(name, String(value)); },
    });
}
class FakeInput extends FakeElement {
    value = "";
}
class FakeOption extends FakeElement {
    get value() { return this.attributes.get("value") ?? this.textContent; }
    set value(text) { this.attributes.set("value", String(text)); }
}
/** One of its options, or none: a value no option has chooses none. */
class FakeSelect extends FakeElement {
    chosen = null;
    replaceChildren(...nodes) { super.replaceChildren(...nodes); this.chosen = this.children[0] ?? null; }
    get value() { return this.chosen?.value ?? ""; }
    set value(text) { this.chosen = this.children.find((one) => one.value === String(text)) ?? null; }
}
class FakeDialog extends FakeElement {
    open = false;
    showModal() {
        if (this.open) throw new Error("the dialog is open already");
        this.page.say("showModal " + this.name);
        this.open = true;
    }
    close() {
        if (!this.open) return;
        this.page.say("close " + this.name);
        this.open = false;
        // The browser says so a moment later
        this.page.tasks.push(() => this.dispatchEvent(new FakeEvent("close", { bubbles: false })));
    }
}
/** What was written on a canvas. Its two sizes are set in any order before the first line: nothing shows of it. */
function written(lines) {
    const first = lines.findIndex((line) => !/^(width|height) /.test(line)), sizes = lines.slice(0, first < 0 ? lines.length : first);
    return [...sizes.sort(), ...lines.slice(sizes.length)];
}
/** A canvas whose size is in its log too: a size set empties it. */
class FakeCanvas extends FakeElement {
    #width = 300;
    #height = 150;
    #pen = null;
    get log() { this.getContext("2d"); return this.written; }
    set log(log) { this.written = log; }
    get width() { return this.#width; }
    set width(value) { this.#width = value; this.log.say("width " + value); }
    get height() { return this.#height; }
    set height(value) { this.#height = value; this.log.say("height " + value); }
    getContext(kind) {
        if (kind !== "2d") throw new Error("no such pen: " + kind);
        if (!this.#pen) {
            const own = { width: 0, height: 0 };
            this.#pen = pen(own);
            this.written = own.log;
        }
        return this.#pen;
    }
}
const KINDS = { input: FakeInput, select: FakeSelect, option: FakeOption, dialog: FakeDialog, canvas: FakeCanvas };

// --- the page ---

const VOID = new Set(["meta", "link", "img", "input", "br", "hr"]);
const HTML = fs.readFileSync(path.join(SITE, "index.html"), "utf8").replace(/<!--[^]*?-->/g, "").replace(/<!doctype[^>]*>/i, "");

export class Page {
    constructor(name) {
        Object.assign(this, { name, lines: [], timers: [], frames: [], tasks: [], ids: 1, sizes: {}, innerWidth: 1280, devicePixelRatio: 1, visible: "visible", kept: new Map(), keeps: true, media: undefined, images: () => ({ width: 1536, height: 1600 }), audios: 0 });
        this.window = new FakeTarget();
        this.document = new FakeTarget();
        const page = this;
        Object.assign(this.document, {
            activeElement: null,
            baseURI: "https://a.page/village/",
            createElement: (tag) => page.make(tag),
            getElementById: (id) => { for (const one of page.root.all()) if (one.attributes.get("id") === id) return one; return null; },
            querySelectorAll: (selector) => page.root.querySelectorAll(selector),
        });
        Object.defineProperty(this.document, "visibilityState", { get: () => page.visible });
        this.root = this.make("root");
        let at = this.root;
        for (const [, close, tag, rest, text] of HTML.matchAll(/<(\/?)([\w-]+)((?:\s+[\w-]+(?:="[^"]*")?)*)\s*\/?>|([^<]+)/g)) {
            if (text !== undefined) { if (text.trim()) at.append(text.replace(/\s+/g, " ")); continue; }
            if (close) { at = at.closest(tag).parentElement; continue; }
            const one = this.make(tag);
            for (const [, name, value] of rest.matchAll(/([\w-]+)(?:="([^"]*)")?/g)) one.attributes.set(name, value ?? "");
            at.append(one);
            if (!VOID.has(tag)) at = one;
        }
    }
    make(tag) { return new (KINDS[tag] ?? FakeElement)(this, tag); }
    say(line) { if (!this.unsaid?.test(line)) this.lines.push(line); }
    $(id) { const found = this.document.getElementById(id); if (!found) throw new Error("no " + id); return found; }
    /** Presses it, as a pointer does (detail 1) or a key (0). A browser says nothing of a button that is disabled. */
    click(element, detail = 1) { if (!element.disabled) element.dispatchEvent(new FakeEvent("click", { detail })); }
    fire(element, type, init) { const event = new FakeEvent(type, init); element.dispatchEvent(event); return event; }
    key(key, target = this.document.getElementById("village-canvas")) { return this.fire(target, "keydown", { key }); }
    /** What only the window gets. */
    tell(type, init) { this.window.fire(new FakeEvent(type, init), null); }
    see(state) { this.visible = state; this.document.fire(new FakeEvent("visibilitychange"), null); }
    task() { const now = this.tasks; this.tasks = []; for (const one of now) one(); }
    frame() { const now = this.frames; this.frames = []; for (const { then } of now) then(clock.now); }
    /** Lets that much time pass, each timer at its own instant. */
    async pass(ms) {
        const end = clock.now + ms;
        for (;;) {
            const next = this.timers.filter((one) => one.at <= end).sort((a, b) => a.at - b.at || a.id - b.id)[0];
            if (!next) break;
            this.timers = this.timers.filter((one) => one !== next);
            clock.now = Math.max(clock.now, next.at);
            next.then();
            await settle();
        }
        clock.now = end;
    }
    /** The page as text, a line for each element: what it is, has on, shows. */
    tree(from = this.root) {
        const lines = [], page = this;
        (function down(one, deep) {
            // What one side has of its own is tested by itself
            if (page.own?.includes(one.attributes.get("id"))) { lines.push(" ".repeat(deep) + one.attributes.get("id")); return; }
            // What a side draws its own way is compared by what it says
            if (page.apart?.includes(one.attributes.get("id"))) { lines.push(" ".repeat(deep) + one.attributes.get("id") + (one.hidden ? " hidden" : "")); return; }
            const has = [...one.attributes].map(([name, value]) => name + "=" + value).sort(), style = Object.entries(one.style).map(([name, value]) => name + ":" + value).sort();
            let line = " ".repeat(deep) + one.tagName + " " + has.join(" ");
            if (style.length) line += " {" + style + "}";
            if (one instanceof FakeInput || one instanceof FakeSelect) line += " value " + one.value;
            if (one instanceof FakeDialog) line += " open " + one.open;
            if (one instanceof FakeCanvas) line += ` ${one.width}x${one.height} ${one.log.lines.length} lines ${hash(written(one.log.lines).join("\n"))}`;
            if (one.scrollTop) line += " scrolled " + one.scrollTop;
            if (page.document.activeElement === one) line += " focus";
            const words = one.childNodes.filter((node) => typeof node === "string").join("");
            lines.push(words ? line + " | " + words : line);
            for (const child of one.children) down(child, deep + 1);
        })(from, 0);
        return lines;
    }
}

// --- the globals both sides read ---

let now = null;
const put = (name, value) => Object.defineProperty(globalThis, name, { configurable: true, enumerable: true, ...value });
const own = (name, get) => put(name, { get, set() { throw new Error("nobody sets " + name); } });
own("document", () => now.document);
own("innerWidth", () => now.innerWidth);
own("devicePixelRatio", () => now.devicePixelRatio);
own("navigator", () => ({ userAgent: "a fake page", mediaSession: now.media }));
own("localStorage", () => {
    const page = now;
    if (!page.keeps) throw new Error("this browser keeps nothing");
    return {
        getItem: (key) => page.kept.get(key) ?? null,
        setItem(key, value) { page.say(`keep ${key} = ${value}`); page.kept.set(key, String(value)); },
        removeItem(key) { page.say("forget " + key); page.kept.delete(key); },
    };
});
put("addEventListener", { value: (...all) => now.window.addEventListener(...all) });
put("removeEventListener", { value: (...all) => now.window.removeEventListener(...all) });
put("setTimeout", { value: (then, ms = 0) => { now.timers.push({ id: now.ids, then, at: clock.now + ms }); now.say("timer " + ms); return now.ids++; } });
put("clearTimeout", { value: (id) => { if (id === null || id === undefined) return; if (now.timers.some((one) => one.id === id)) now.say("no timer"); now.timers = now.timers.filter((one) => one.id !== id); } });
put("requestAnimationFrame", { value: (then) => { now.frames.push({ id: now.ids, then }); now.say("frame"); return now.ids++; } });
put("cancelAnimationFrame", { value: (id) => { now.frames = now.frames.filter((one) => one.id !== id); } });
put("Element", { value: FakeElement });
put("Event", { value: FakeEvent });
put("PointerEvent", { value: class PointerEvent extends FakeEvent { constructor(type, init) { super(type, init); now.say(`PointerEvent ${type} ${JSON.stringify(init)}`); } } });
put("Image", { value: class Image {
    constructor() { this.page = now; }
    set src(address) { this.address = address; this.page.say("image " + address); Object.assign(this, this.page.images(address)); }
    get src() { return this.address; }
    async decode() { if (this.broken) throw new Error("no picture"); }
} });
put("URL", { value: class extends URL { static createObjectURL(blob) { now.say(`blob ${blob.type} ${blob.size}`); return "blob:" + blob.size; } } });
globalThis.fetch = async (address) => { const file = path.join(SITE, String(address).split("?")[0]); return { ok: true, status: 200, arrayBuffer: async () => { const bytes = fs.readFileSync(file); return bytes.buffer.slice(bytes.byteOffset, bytes.byteOffset + bytes.length); } }; };

/** That page is the one the scripts see from now on. */
export function enter(page) { now = page; }

/** Two pages that live side by side: whatever is done is done on the one, then on the other, at the same instant. */
export class Both {
    /** Makes the two, one after the other, each with its promises let go before the next: `make(name)` gives a side, { page, read() }. */
    static async of(title, make) {
        const both = new Both();
        both.steps = 0;
        for (const [side, name] of [["js", "js"], ["cs", "c#"]]) {
            both[side] = make(name);
            await settle();
        }
        both.compare(title + ", made");
        return both;
    }
    /** Does it on each side, lets the promises go, then compares the page, the log and what `read` says. */
    async do(name, act) {
        const began = { now: clock.now, date: clock.date };
        let ends = clock.now;
        for (const side of [this.js, this.cs]) {
            clock.now = began.now;
            clock.date = began.date;
            enter(side.page);
            try {
                await act(side);
            } catch (error) {
                // The same error, though not from the same line of the same file
                side.page.say(`threw ${error?.name}: ${error?.message ?? error}`);
            }
            await settle();
            side.page.task();
            await settle();
            ends = clock.now;
        }
        clock.date += ends - began.now;
        this.steps++;
        return this.compare(name);
    }
    compare(name) {
        const found = [this.js, this.cs].map((side) => { enter(side.page); return { log: side.page.lines, tree: side.page.tree(), read: [JSON.stringify(plain(side.read?.() ?? null))], waiting: [side.page.timers.map((one) => one.at) + " | " + side.page.frames.length] }; });
        let fine = true;
        for (const part of Object.keys(found[0])) {
            const [a, b] = [found[0][part], found[1][part]];
            let i = 0;
            while (i < a.length && a[i] === b[i]) i++;
            fine = check(`${name}: ${part}`, i === a.length && i === b.length, `line ${i} of ${a.length} and ${b.length}\n     js ${a.slice(Math.max(0, i - 1), i + 2).join("\n        ").slice(0, 900)}\n     c# ${b.slice(Math.max(0, i - 1), i + 2).join("\n        ").slice(0, 900)}`) && fine;
        }
        this.said = this.js.page.lines.length;
        this.last = this.js.page.lines;
        this.js.page.lines = [];
        this.cs.page.lines = [];
        return fine;
    }
}

/** Numbers that are the same each time, apart from Math.random. */
export function chance(seed) {
    let at = seed;
    const next = () => { at = (at * 48271) % 2147483647; return at / 2147483647; };
    return { next, below: (many) => Math.floor(next() * many), of: (list) => list[Math.floor(next() * list.length)] };
}

/** Answers that come when the test says so: each question waits in line. */
export class Answers {
    waiting = [];
    ask() { return new Promise((resolve) => this.waiting.push(resolve)); }
    give(answer) { this.waiting.shift()?.(answer === undefined ? {} : structuredClone(answer)); }
}
