// What the tests of the network's part share: one false world (fetch, WebSocket,
// localStorage, timers, page, window) that both versions run in, one after the
// other, and that writes down each thing asked of it, with the hour. A scenario is
// written once; the two journals are then compared line by line, as they are.
import { pathToFileURL } from "node:url";
import { SITE, borrow, check, clock, dice, pass, port, scene, site } from "../village.mjs";

const real = { setImmediate: globalThis.setImmediate };
/** What Node has of its own, before the false world takes its place. */
export const OWN = { AbortSignal: globalThis.AbortSignal };
/** The invented secrets of the tests. None may be seen where it has nothing to do. */
export const TOKEN = "syt_invented_SECRETofADA_000000", OPEN = "openid.invented-0000", PASSWORD = "invented password é";
export const ADA = { userId: "@ada:gocosmos.org", accessToken: TOKEN, homeserver: "https://matrix.example" };

/** Dice of the tests' own: Math.random is for what is tested. */
export function rolls(seed) {
    let state = (seed * 2654435761 >>> 0) || 1;
    const roll = () => { state ^= state << 13; state >>>= 0; state ^= state >>> 17; state ^= state << 5; state >>>= 0; return state / 4294967296; };
    for (let i = 0; i < 8; i++) roll();
    const below = (n) => Math.floor(roll() * n);
    return { roll, below, pick: (list) => list[below(list.length)], chance: (p) => roll() < p };
}

/** A value written down whole: undefined is not null, 1 is not "1". */
export function canon(v, deep = 0) {
    if (v === undefined) return "undefined";
    if (typeof v === "number" && !Number.isFinite(v)) return String(v);
    if (v === null || typeof v !== "object") return typeof v === "function" ? "function" : JSON.stringify(v);
    if (deep > 12) return "...";
    if (v instanceof ArrayBuffer) return "buffer " + [...new Uint8Array(v)];
    if (v instanceof Error) return "error";
    if (v.blobbed) return `blob ${v.blobbed}`;
    if (Array.isArray(v)) return "[" + v.map((x) => canon(x, deep + 1)) + "]";
    return "{" + Object.keys(v).sort().map((k) => k + ":" + canon(v[k], deep + 1)) + "}";
}

/** A file or an answer's bytes: only what is read of one. */
export const blob = (type, size, name) => ({ type, size, name, blobbed: `${type} ${size} ${name ?? ""}` });

class Signal {
    aborted = false;
    listeners = [];
    constructor(words) { this.words = words; }
    abort() { if (this.aborted) return; this.aborted = true; for (const f of this.listeners.splice(0)) f(); }
    onAbort(f) { if (this.aborted) f(); else this.listeners.push(f); }
}

export class World {
    log = [];
    timers = new Map();
    ids = 0;
    turns = 0;
    signals = 0;
    sockets = [];
    asked = [];
    pictures = 0;
    held = new Map();
    listeners = [];
    functions = new Map();
    /** What a request is answered: { status, body, text, delay, type, size, length }, { fails }, { throws }, { never }. */
    server = () => ({ status: 200, body: {} });
    storage = new Map();
    storageBreaks = "";
    socketBreaks = false;
    shown = "visible";
    frames = true;
    browser = { userAgent: "Mozilla/5.0 (X11; Linux x86_64)" };
    elements = new Map();
    typed = {};

    constructor(seed = 1) {
        clock.now = 1000;
        clock.date = 1798650000000;
        dice(seed);
        this.began = clock.now;
        this.install();
    }

    say(what, ...more) { this.log.push(`${Math.round((clock.now - this.began) * 1000) / 1000} ${what}${more.length ? " " + more.join(" ") : ""}`); }

    // --- time ---

    timer(fn, ms, args = [], id = null, every = null) {
        const key = ++this.turns;
        this.timers.set(key, { due: clock.now + Math.max(0, Number(ms) || 0), key, fn, args, id, every });
        return key;
    }
    async settle() { for (let i = 0; i < 2; i++) await new Promise((r) => real.setImmediate(r)); }
    guard(fn, ...args) { try { return fn(...args); } catch (e) { this.say("uncaught", String(e?.message ?? e)); } }
    async pass(ms) {
        await this.settle();
        const until = clock.now + ms;
        for (;;) {
            let next = null;
            for (const one of this.timers.values()) if (one.due <= until && (!next || one.due < next.due || (one.due === next.due && one.key < next.key))) next = one;
            if (!next) break;
            pass(Math.max(0, next.due - clock.now));
            this.timers.delete(next.key);
            if (next.every !== null) { next.due = clock.now + next.every; next.key = ++this.turns; this.timers.set(next.key, next); }
            this.guard(next.fn, ...next.args);
            await this.settle();
        }
        pass(until - clock.now);
        await this.settle();
    }

    // --- the network ---

    signal(words) { return new Signal(`${words}#${++this.signals}`); }
    describe(options) {
        if (options === undefined) return "nothing";
        return "{" + Object.keys(options).sort().map((key) => {
            const v = options[key];
            return key + ":" + (v instanceof Signal ? v.words : typeof v === "string" ? JSON.stringify(v) : canon(v));
        }).join(" ") + "}";
    }
    fetch(address, options) {
        const url = typeof address === "string" ? address : String(address);
        this.say("fetch", typeof address, url, this.describe(options));
        const request = { url, method: options?.method ?? "GET", headers: options?.headers ?? {}, body: options?.body, options, count: this.asked.length };
        this.asked.push(request);
        const plan = this.server(request) ?? { fails: true };
        if (plan.throws) throw new TypeError("fetch threw");
        return new Promise((resolve, reject) => {
            const signal = options?.signal;
            const stop = () => reject(new Error("aborted"));
            if (signal instanceof Signal) signal.onAbort(stop);
            if (plan.never) return;
            const give = () => (plan.fails ? reject(new TypeError("fetch failed")) : resolve(this.answer(plan, signal)));
            // An answer of the network is a turn of its own, however fast it is: never a part of the one that asked
            this.timer(give, plan.delay ?? 0);
        });
    }
    answer(plan, signal) {
        const text = plan.text ?? JSON.stringify(plan.body);
        const read = (make) => () => new Promise((resolve, reject) => {
            if (signal instanceof Signal) signal.onAbort(() => reject(new Error("aborted")));
            if (plan.stuck) return;
            if (plan.broken) return reject(new TypeError("the body broke"));
            const go = () => { try { resolve(make()); } catch (e) { reject(e); } };
            if (plan.slow) this.timer(go, plan.slow); else go();
        });
        return {
            ok: plan.status >= 200 && plan.status < 300, status: plan.status,
            headers: { get: (name) => (name.toLowerCase() === "content-length" ? plan.length ?? null : null) },
            json: read(() => JSON.parse(text)), text: read(() => text ?? ""), blob: read(() => blob(plan.type ?? "", plan.size ?? 0)),
        };
    }

    // --- the live server ---

    get socket() { return this.sockets.at(-1); }
    open(socket = this.socket) { if (!socket || socket.readyState !== 0) return; socket.readyState = 1; this.guard(() => socket.onopen?.({})); }
    tell(message, socket = this.socket) {
        if (!socket || socket.readyState !== 1) return;
        const data = message instanceof ArrayBuffer || typeof message === "string" ? message : message?.raw !== undefined ? message.raw : JSON.stringify(message);
        this.guard(() => socket.onmessage?.({ data }));
    }
    drop(socket = this.socket) { if (!socket || socket.readyState === 3) return; socket.readyState = 3; this.guard(() => socket.onclose?.({})); }
    /** The number of the last thing sent that had one. */
    lastNumber(kind = null) {
        for (const text of [...(this.socket?.sent ?? [])].reverse()) { const said = JSON.parse(text); if (said.n !== undefined && (!kind || kind.includes(said.t))) return said.n; }
        return 0;
    }

    // --- the page ---

    known(fn) { if (!this.functions.has(fn)) this.functions.set(fn, this.functions.size + 1); return this.functions.get(fn); }
    listen(where, type, fn) { this.say("listen", where, type, this.known(fn)); this.listeners.push({ where, type, fn }); }
    unlisten(where, type, fn) {
        const at = this.listeners.findIndex((one) => one.where === where && one.type === type && one.fn === fn);
        this.say("unlisten", where, type, at < 0 ? "nothing" : this.known(fn));
        if (at >= 0) this.listeners.splice(at, 1);
    }
    async happen(where, type, event = {}) {
        for (const one of [...this.listeners]) if (one.where === where && one.type === type) this.guard(one.fn, event);
        await this.settle();
    }
    element(id) {
        if (this.elements.has(id)) return this.elements.get(id);
        const kept = { textContent: "", value: "", hidden: false, disabled: false };
        const made = new Proxy({
            addEventListener: (type, fn) => this.listen("#" + id, type, fn),
            dispatchEvent: (event) => { this.say("dispatch", id, event.type); return true; },
        }, {
            get: (own, name) => (name in own ? own[name] : kept[name]),
            set: (own, name, value) => { this.say("set", id, String(name), canon(value)); kept[name] = value; return true; },
        });
        this.elements.set(id, made);
        return made;
    }

    install() {
        const world = this;
        const put = (name, value) => Object.defineProperty(globalThis, name, { value, configurable: true, writable: true });
        put("setTimeout", (fn, ms, ...args) => { const id = ++world.ids; world.say("timer", id, ms); world.timer(fn, ms, args, id); return id; });
        put("setInterval", (fn, ms, ...args) => { const id = ++world.ids; world.say("interval", id, ms); world.timer(fn, ms, args, id, ms); return id; });
        put("clearTimeout", (id) => { for (const [key, one] of world.timers) if (one.id !== null && one.id === id) { world.say("forget", id); world.timers.delete(key); } });
        put("clearInterval", globalThis.clearTimeout);
        put("requestAnimationFrame", world.frames ? (fn) => { world.say("frame"); world.timer(fn, 16, [clock.now]); return 1; } : undefined);
        put("fetch", (...args) => world.fetch(...args));
        put("AbortSignal", { timeout: (ms) => { const s = world.signal(`timeout(${ms})`); world.timer(() => s.abort(), ms); return s; },
            any: (list) => { const s = world.signal(`any(${list.map((one) => one.words)})`); for (const one of list) one.onAbort(() => s.abort()); return s; } });
        put("WebSocket", class {
            readyState = 0; sent = [];
            constructor(address) { if (world.socketBreaks) { world.say("socket refused"); throw new SyntaxError("no socket"); } this.at = world.sockets.push(this); world.say("socket", this.at, address); }
            set binaryType(kind) { world.say("binary", this.at, kind); }
            send(text) { world.say("send", this.at, text); this.sent.push(text); if (this.readyState !== 1) throw new Error("not open"); }
            close() { world.say("close", this.at); if (this.readyState >= 2) return; this.readyState = 2; world.timer(() => { if (this.readyState === 2) { this.readyState = 3; this.onclose?.({}); } }, 5); }
        });
        put("addEventListener", (type, fn) => world.listen("window", type, fn));
        put("removeEventListener", (type, fn) => world.unlisten("window", type, fn));
        put("document", {
            get visibilityState() { return world.shown; }, baseURI: pathToFileURL(SITE + "/").href,
            addEventListener: (type, fn) => world.listen("page", type, fn), removeEventListener: (type, fn) => world.unlisten("page", type, fn),
            getElementById: (id) => world.element(id),
        });
        put("location", { replace: (address) => world.say("go to", address) });
        put("navigator", this.browser);
        put("FormData", class { constructor(form) { this.form = form; } get(name) { world.say("typed", name); return world.typed[name] ?? null; } });
        URL.createObjectURL = (of) => { const address = "blob:" + ++world.pictures; world.held.set(address, canon(of)); world.say("made", address, canon(of)); return address; };
        URL.revokeObjectURL = (address) => { world.say("let go", address, world.held.delete(address)); };
        const store = {
            getItem(key) { world.say("read", key); if (world.storageBreaks.includes("read")) throw new Error("no storage"); return world.storage.get(key) ?? null; },
            setItem(key, value) { world.say("keep", key, value); if (world.storageBreaks.includes("keep")) throw new Error("full"); if (!world.storageBreaks.includes("lose")) world.storage.set(key, String(value)); },
            removeItem(key) { world.say("drop", key); if (world.storageBreaks.includes("drop")) throw new Error("no storage"); world.storage.delete(key); },
        };
        Object.defineProperty(globalThis, "localStorage", { configurable: true, get() { if (world.storageBreaks.includes("gone")) throw new Error("storage is off"); return store; } });
        for (const way of ["log", "warn", "error", "info", "debug"]) if (!quiet[way]) { quiet[way] = console[way]; console[way] = (...words) => (now ? now.say("console", way, words.map(String).join(" ")) : quiet[way].apply(console, words)); }
        now = this;
    }
}
const quiet = {};
let now = null;
process.on("unhandledRejection", (e) => { if (now) now.say("unhandled", String(e?.message ?? e?.Message ?? e)); else throw e; });

// --- the two versions, under the same words ---

const V = port();
export { V };
export const A = await site("account.js"), LIVE = await site("live.js"), ROOMS = await site("rooms.js"), LINKS = await site("links.js"), UPDATE = await site("update.js"), CLIP = await site("clipboard.js");
const ITEMS = await site("items.js"), BASES = await site("bases.js");
ITEMS.knowThings(scene().items);
borrow(V.Items, { OnOf: ITEMS.onOf });
borrow(V.Bases, { IsPlace: BASES.isPlace });
/** Things one may wear, for the messages: [slot, key]. */
export const THINGS = scene().items.kinds.map((kind) => [kind.slot, kind.key]);

const P = (task) => globalThis.Transpose.toPromise(task);
const some = (from, keys) => { const out = {}; for (const key of keys) { const v = from[key[0].toUpperCase() + key.slice(1)]; if (v !== null && v !== undefined) out[key] = v; } return out; };
const sessionOf = (s) => s && { userId: s.UserId, accessToken: s.AccessToken, homeserver: s.Homeserver, ...(s.Own ? { own: true } : {}) };
const mapped = (task, f) => P(task).then((v) => v && f(v));
const LINE_KEYS = ["id", "sender", "text", "at", "emote", "links"];
export const lineOf = (l) => l && { ...some(l, LINE_KEYS), picture: l.Picture && { mxc: l.Picture.Mxc, width: l.Picture.Width ?? null, height: l.Picture.Height ?? null, name: l.Picture.Name, words: l.Picture.Words, moves: l.Picture.Moves, film: l.Picture.Film } };

export const js = {
    name: "js",
    session: (s) => ({ ...s }),
    homeserver: A.homeserver, sessionFrom: A.sessionFrom, accountNamed: A.accountNamed, shownName: A.shownName, oneLine: A.oneLine, chatOpens: A.chatOpens, original: A.original,
    ownSession: () => A.ownSession(), readSession: () => A.readSession(), keepSession: (s) => A.keepSession(s), forgetSession: () => A.forgetSession(),
    thumbnail: (server, mxc, o) => (o ? A.thumbnail(server, mxc, o) : A.thumbnail(server, mxc)),
    sentPicture: (s, mxc, o) => (o ? A.sentPicture(s, mxc, o) : A.sentPicture(s, mxc)),
    identify: (s, o) => A.identify(s, o), profile: (s, id) => A.profile(s, id), openId: A.openId, signOut: A.signOut,
    call: (s, path, o) => A.call(s, path, o), upload: (s, b, name, signal) => A.upload(s, b, name, signal ? { signal } : {}),
    signIn: (...a) => A.signIn(...a),
    links: LINKS.links, target: LINKS.target, pieces: LINKS.pieces, pasted: CLIP.pasted, line: ROOMS.line, bubble: ROOMS.bubble,
    watchBuild: UPDATE.watchBuild,
    loginPage: (n) => import(pathToFileURL(SITE + "/login.js").href + "?" + n),
    live(session, address, start, on) { return LIVE.goLive(session, { address, start, on }); },
    watch(session, room, o) { return ROOMS.watchRoom(session, room, o); },
};

const upper = (key) => key[0].toUpperCase() + key.slice(1);
export const cs = {
    name: "c#",
    session: (s) => new V.Session(s.userId, s.accessToken, s.homeserver, !!s.own),
    homeserver: V.Account.Homeserver, sessionFrom: (t) => sessionOf(V.Account.SessionFrom(t)), accountNamed: V.Account.AccountNamed, shownName: V.Account.ShownName, oneLine: V.Account.OneLine,
    chatOpens: (b) => V.Account.ChatOpens(b), original: V.Account.Original,
    ownSession: () => sessionOf(V.Account.OwnSession()), readSession: () => sessionOf(V.Account.ReadSession()), keepSession: (s) => V.Account.KeepSession(s), forgetSession: () => V.Account.ForgetSession(),
    thumbnail: (server, mxc, o) => (o ? V.Account.Thumbnail(server, mxc, o.width, o.height, o.method) : V.Account.Thumbnail(server, mxc)),
    sentPicture: (s, mxc, o = {}) => P(V.Account.SentPicture(s, mxc, !!o.whole, !!o.moving, !!o.film)),
    identify: (s, o = {}) => mapped(V.Account.Identify(s, o.answer, o.pictureWait), (w) => ({ ...some(w, ["state", "userId", "name"]), ...(w.Avatar ? { avatar: P(w.Avatar) } : {}) })),
    profile: (s, id) => mapped(V.Account.Profile(s, id), (w) => ({ name: w.Name, avatar: P(w.Avatar) })),
    openId: (s) => P(V.Account.OpenId(s)), signOut: (s) => P(V.Account.SignOut(s)),
    call: (s, path, o = {}) => mapped(V.Account.Call(s, path, o.method, o.body, o.wait), (a) => ({ status: a.Status, body: a.Body })),
    upload: (s, b, name, signal) => mapped(V.Account.Upload(s, b, name, signal), (u) => some(u, ["mxc", "why", "most"])),
    signIn: (...a) => mapped(V.Account.SignIn(...a), (d) => ({ ...some(d, ["why", "seconds"]), ...(d.Session ? { session: sessionOf(d.Session) } : {}) })),
    links: V.Links.In, target: V.Links.Target, pieces: V.Links.Pieces, line: (e) => lineOf(V.Rooms.Line(e)), bubble: V.Rooms.Bubble,
    pasted: (data) => { const p = V.Clipboard.Pasted(data); return p && (p.Why ? { why: p.Why } : { file: p.File, name: p.Name, others: p.Others }); },
    watchBuild: V.Update.WatchBuild,
    loginPage: async () => V.LoginPage.Start(),
    live(session, address, start, on) {
        const handlers = new V.LiveHandlers();
        for (const key in on) { if (!(upper(key) in handlers)) throw new Error("no handler " + key); handlers[upper(key)] = on[key]; }
        const it = new V.Live(session, address, start, handlers);
        const out = { get state() { return it.State; }, get info() { return it.Info; }, get people() { return it.People; }, at: (...a) => it.At(...a), rest: () => it.Rest(), wake: () => it.Wake(), stop: () => it.Stop(), has: (id) => it.Has(id), name: (id) => it.Name(id) };
        for (const key of ["said", "use", "lasts", "filmLasts"]) out[key] = (...a) => it[upper(key)](...a);
        for (const key of ["speak", "choices", "link", "furnish", "claim", "free", "build", "raze", "paint", "sit", "video", "music", "film", "item", "animal", "face", "called"]) out[key] = (...a) => P(it[upper(key)](...a));
        return out;
    },
    watch(session, room, o = {}) {
        const options = new V.RoomWatchOptions();
        for (const key of ["visible", "awake", "known", "every", "away"]) if (o[key] !== undefined) options[upper(key)] = o[key];
        if (o.on?.lines) options.Lines = (list, fresh) => o.on.lines(list.map((l) => ({ ...lineOf(l), name: l.Name, mine: l.Mine })), fresh);
        if (o.on?.state) options.State = o.on.state;
        if (o.on?.title) options.Title = o.on.title;
        const it = new V.RoomWatch(session, room, options), sent = (r) => ({ ok: r.Ok, ...some(r, ["id", "why"]) });
        return { get state() { return it.State; }, send: (t) => mapped(it.Send(t), sent), join: () => P(it.Join()), poke: () => it.Poke(), stop: () => it.Stop(),
            sendPicture: (p, t) => mapped(it.SendPicture(new V.HandedPicture(p.mxc, p.type, p.size, p.width, p.height, p.name), t), sent) };
    },
};

/** What a promise came to, in the journal, whenever it does. */
export function follow(world, name, promise) {
    Promise.resolve(promise).then((v) => world.say("got", name, canon(v)), (e) => world.say("failed", name, String(e?.message ?? e?.Message ?? e)));
}

/** Runs a scenario once for each version and compares the two journals, line by line. Returns the first one's. */
export async function both(name, scenario, { seed = 1, look } = {}) {
    const logs = [];
    for (const side of [js, cs]) {
        const world = new World(seed);
        try { await scenario(side, world); } catch (e) { world.say("scenario threw", String(e?.message ?? e)); }
        await world.settle();
        now = null;
        logs.push(world.log);
        secrets(name, side, world);
        look?.(side, world);
    }
    const [one, two] = logs;
    // SHOW=words prints the journal of the scenarios of that name
    if (process.env.SHOW && name.includes(process.env.SHOW)) quiet.log.call(console, `--- ${name}\n${one.join("\n")}`);
    check(name + ": the scenario itself holds", !one.some((line) => line.includes("scenario threw")), one.at(-1));
    let bad = false;
    for (let i = 0; i < Math.max(one.length, two.length); i++) {
        const ok = one[i] === two[i];
        if (bad && !ok) continue;       // one difference moves all that follows
        bad ||= !ok;
        check(`${name}, line ${i}`, ok, `js ${one.slice(Math.max(0, i - 2), i + 2).join("\n        ")}\n     c# ${two.slice(Math.max(0, i - 2), i + 2).join("\n        ")}`);
    }
    return one;
}

/** Neither the token nor the password is anywhere but where it goes. */
function secrets(name, side, world) {
    for (const { url, headers, body, options } of world.asked) {
        const at = `${name}, ${side.name}, ${url}`;
        check(at + ": no secret in the address", ![TOKEN, OPEN, PASSWORD, encodeURIComponent(PASSWORD)].some((s) => url.includes(s)));
        const bearing = Object.values(headers).some((v) => String(v).includes(TOKEN));
        check(at + ": the token goes to its homeserver alone, in its header", !bearing || (url.startsWith(ADA.homeserver + "/_matrix/") && headers.Authorization === "Bearer " + TOKEN && options.redirect === "error" && options.credentials === "omit" && options.referrerPolicy === "no-referrer"));
        check(at + ": no token in a body", typeof body !== "string" || !body.includes(TOKEN));
        check(at + ": the password goes to sign in alone", typeof body !== "string" || !body.includes(PASSWORD) || (url.endsWith("/_matrix/client/v3/login") && options.redirect === "error"));
    }
    for (const line of world.log) {
        if (/^\S+ (send|set|console|go to|socket|made|unhandled|uncaught)\b/.test(line)) check(`${name}, ${side.name}: no token in "${line.slice(0, 40)}"`, !line.includes(TOKEN) && !line.includes(PASSWORD));
        if (/^\S+ console\b/.test(line)) check(`${name}, ${side.name}: nothing in the console`, false, line);
    }
}
