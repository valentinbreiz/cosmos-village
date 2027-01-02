// Put in both pages before anything of theirs: a clock, timers and dice moved by hand, and
// one server for all that is asked (fetch, WebSocket, sound). Nothing here goes to the network
// but the files of the village itself, on 127.0.0.1. `globalThis.PLAN` says who is there.
(() => {
    const PLAN = globalThis.PLAN ?? {};
    // The style sheet asks whether the page is steered with a finger. The C# says so, the JavaScript never did
    if (globalThis.STEERED) addEventListener("DOMContentLoaded", () => document.querySelector(".village-window").toggleAttribute("data-finger", true));
    // The bag of the JavaScript is as high as it was: it stays at the right, where there is room for it, and that of the C# opens over the bar
    addEventListener("DOMContentLoaded", () => {
        if (!document.querySelector('script[src="host.js"]')) return;
        document.head.append(Object.assign(document.createElement("style"), { textContent: "@media (min-width: 761px) { .village-window:not([data-finger]) .village-bag { top: 76px; right: 12px; bottom: auto; left: auto; width: 292px; max-height: calc(100% - 92px); transform: none; } }" }));
    });
    const real = {
        frame: window.requestAnimationFrame.bind(window), later: window.setTimeout.bind(window), fetch: window.fetch.bind(window),
        Date: window.Date, decode: HTMLImageElement.prototype.decode,
    };
    const log = [];
    const note = (what, ...rest) => log.push([what, ...rest]);
    const plain = (value) => { try { return JSON.parse(JSON.stringify(value ?? null)); } catch { return "?"; } };

    // --- the clock ---
    const START = real.Date.UTC(2026, 11, 30, 10, 0, 0);
    const clock = { now: 1000, seed: 7 };
    const timers = new Map(), frames = new Map();
    let ids = 1, busy = 0;
    performance.now = () => clock.now;
    window.Date = class extends real.Date {
        constructor(...given) { given.length ? super(...given) : super(START + clock.now); }
        static now() { return Math.floor(START + clock.now); }
    };
    Object.defineProperty(document.timeline, "currentTime", { get: () => clock.now });
    Math.random = () => { clock.seed = (clock.seed * 16807) % 2147483647; return clock.seed / 2147483647; };
    window.setTimeout = (then, ms = 0, ...given) => { timers.set(ids, { at: clock.now + Math.max(0, Number(ms) || 0), n: ids, then, given }); return ids++; };
    window.setInterval = (then, ms = 0, ...given) => { const every = Math.max(1, Number(ms) || 0); timers.set(ids, { at: clock.now + every, n: ids, then, given, every }); return ids++; };
    window.clearTimeout = window.clearInterval = (id) => { timers.delete(id); };
    window.requestAnimationFrame = (then) => { frames.set(ids, then); return ids++; };
    window.cancelAnimationFrame = (id) => { frames.delete(id); };
    const turn = () => new Promise((then) => { const { port1, port2 } = new MessageChannel(); port1.onmessage = () => { port1.close(); then(); }; port2.postMessage(0); });
    const wait = (ms) => new Promise((then) => real.later(then, ms));
    const run = (then, ...given) => { try { then(...given); } catch (error) { reportError(error); } };
    async function due() {
        for (let guard = 0; guard < 500; guard++) {
            const next = [...timers].filter(([, timer]) => timer.at <= clock.now).sort(([, a], [, b]) => a.at - b.at || a.n - b.n)[0];
            if (!next) return;
            const [id, timer] = next;
            if (timer.every) timer.at += timer.every; else timers.delete(id);
            run(timer.then, ...timer.given);
            await turn();
        }
    }
    /** `count` frames of `ms`, each with the timers due before it. */
    async function step(count = 1, ms = 1000 / 60) {
        for (let n = 0; n < count; n++) {
            clock.now += ms;
            await due();
            const all = [...frames.values()];
            frames.clear();
            for (const then of all) run(then, clock.now);
            await turn();
        }
    }
    /** What the browser itself does in its own time, pictures read and files fetched, is done. */
    async function quiet() {
        for (let calm = 0, guard = 0; calm < 3 && guard < 600; guard++) { await new Promise((then) => real.frame(then)); await wait(8); calm = busy ? 0 : calm + 1; }
        for (let n = 0; n < 6; n++) { await due(); await turn(); }
    }
    const held = (promise) => { busy++; return promise.finally(() => real.later(() => busy--, 0)); };
    HTMLImageElement.prototype.decode = function () { return held(real.decode.call(this)); };
    // All else the browser does beside the page, for a file it unpacks
    for (const [on, names] of [[SubtleCrypto.prototype, ["digest"]], [Response.prototype, ["json", "text", "blob", "arrayBuffer"]], [Blob.prototype, ["arrayBuffer", "text"]], [window, ["createImageBitmap"]], [OffscreenCanvas.prototype, ["convertToBlob"]]]) {
        for (const name of names) { const was = on[name]; on[name] = function (...given) { return held(was.apply(this, given)); }; }
    }
    // A film is read when it says so
    const source = Object.getOwnPropertyDescriptor(HTMLMediaElement.prototype, "src");
    Object.defineProperty(HTMLMediaElement.prototype, "src", { ...source, set(address) {
        busy++;
        let read = false;
        const over = () => { if (!read) { read = true; real.later(() => busy--, 0); } };
        this.addEventListener("loadeddata", over, { once: true }); this.addEventListener("error", over, { once: true }); real.later(over, 3000);
        source.set.call(this, address);
    } });
    const presses = {}, handler = MediaSession.prototype.setActionHandler;
    MediaSession.prototype.setActionHandler = function (name, then) { presses[name] = then; return handler.call(this, name, then); };
    const toBlob = HTMLCanvasElement.prototype.toBlob;
    HTMLCanvasElement.prototype.toBlob = function (then, ...given) { busy++; toBlob.call(this, (blob) => { real.later(() => busy--, 0); then(blob); }, ...given); };

    // --- names of what the page keeps, the same on both sides ---
    const made = new Map();
    const create = URL.createObjectURL.bind(URL), revoke = URL.revokeObjectURL.bind(URL);
    URL.createObjectURL = (blob) => { const address = create(blob); made.set(address, "blob:" + (made.size + 1)); note("keeps", made.get(address), blob.type, blob.size); return address; };
    URL.revokeObjectURL = (address) => { note("lets go", made.get(address) ?? String(address)); revoke(address); };

    // --- the homeserver, and what the live server says without a connection ---
    const HOME = "https://home.example", ME = "@ada:gocosmos.org";
    const world = globalThis.world = {
        failing: new Set(), rooms: new Map(), sent: 0, lines: 0, whoami: PLAN.whoami ?? 200, late: PLAN.late ?? 0,
        profiles: { [ME]: { displayname: "Ada L.", avatar_url: "mxc://gocosmos.org/ada" }, "@bob:gocosmos.org": { displayname: "Bob  \u202eBuilder", avatar_url: "mxc://gocosmos.org/bob" }, "@cy:gocosmos.org": {}, "@dee:gocosmos.org": { displayname: "Dee" } },
        /** Somebody writes in a room, from the chat. */
        write(room, sender, content) { const kept = this.rooms.get(room); kept.push({ type: "m.room.message", event_id: "$" + (++this.lines), sender, origin_server_ts: START + clock.now, content: typeof content === "string" ? { msgtype: "m.text", body: content } : content }); },
    };
    for (const [id, words] of [["!square:gocosmos.org", 34], ["!cafe:gocosmos.org", 3], ["!hall:gocosmos.org", 0]]) {
        world.rooms.set(id, []);
        for (let n = 0; n < words; n++) world.write(id, n % 3 ? "@bob:gocosmos.org" : ME, n % 7 === 3 ? { msgtype: "m.emote", body: "waves " + n } : "line " + n + (n % 5 === 0 ? " see https://example.org/a?b=" + n + " there" : ""));
    }
    const paper = document.createElement("canvas");
    async function drawn(name, type = "image/png") {
        paper.width = name.length * 7 % 40 + 24; paper.height = name.length * 5 % 30 + 20;
        const pen = paper.getContext("2d");
        for (let n = 0; n < 6; n++) { pen.fillStyle = `hsl(${(name.charCodeAt(n % name.length) * 37 + n * 60) % 360} 70% 50%)`; pen.fillRect(n * 7, n * 4, 20, 14); }
        return new Promise((then) => paper.toBlob(then, type));
    }
    // One GIF of two pictures, 2 x 2
    const GIF = Uint8Array.from(atob("R0lGODlhAgACAIAAAP8AAAAA/yH/C05FVFNDQVBFMi4wAwEAAAAh+QQACgAAACwAAAAAAgACAAACAoRRACH5BAAKAAAALAAAAAACAAIAAAICjFMAOw=="), (letter) => letter.charCodeAt(0));
    const json = (value, status = 200) => new Response(JSON.stringify(value), { status, headers: { "content-type": "application/json" } });
    async function home(path, options) {
        const url = new URL(path, HOME), at = url.pathname, body = typeof options.body === "string" ? JSON.parse(options.body) : null;
        for (const some of world.failing) if (at.includes(some)) return some === "/upload" ? json({}, world.uploadStatus ?? 500) : json({}, 500);
        if (at.endsWith("/account/whoami")) { if (world.whoami !== 200) return json({}, world.whoami); return json({ user_id: ME }); }
        if (at.includes("/profile/")) { const who = world.profiles[decodeURIComponent(at.split("/profile/")[1])]; return who ? json(who) : json({}, 404); }
        if (at.endsWith("/openid/request_token")) return json({ access_token: "proof-" + (++world.sent), expires_in: 3600 });
        if (at.includes("/media/config")) return json({ "m.upload.size": world.most ?? 50 << 20 });
        if (at.includes("/media/v3/upload")) { world.uploads = (world.uploads ?? 0) + 1; return json({ content_uri: "mxc://gocosmos.org/up" + world.uploads }); }
        if (at.includes("/media/thumbnail/") || at.includes("/media/download/")) {
            const id = at.split("/").at(-1);
            // In the time of the test, not in the browser's: always after what was asked before it
            await new Promise((then) => setTimeout(then, 250));
            if (id.startsWith("missing")) return json({}, 404);
            if (id.startsWith("filmbad")) return new Response(new Blob(["no film at all"], { type: "video/mp4" }));
            if (id.startsWith("film")) return new Response(new Blob([Uint8Array.from(atob(globalThis.FILM), (letter) => letter.charCodeAt(0))], { type: "video/mp4" }));
            if (id.startsWith("broken")) return new Response(new Blob(["no picture at all"], { type: "image/png" }));
            if (id.startsWith("half") && at.includes("/download/")) return json({}, 404);
            if (id.startsWith("gif") && at.includes("/download/")) return new Response(new Blob([GIF], { type: "image/gif" }));
            return new Response(await drawn(id + (at.includes("/download/") ? "-whole" : "")));
        }
        const room = /\/rooms\/([^/]+)\/(.*)$/.exec(at);
        if (at.includes("/join/")) { world.outside?.delete(decodeURIComponent(at.split("/join/")[1])); return json({}); }
        if (room) {
            const id = decodeURIComponent(room[1]), lines = world.rooms.get(id);
            if (world.outside?.has(id)) return json({}, 403);
            if (!lines) return json({}, 404);
            if (room[2] === "state/m.room.name") return json(world.names?.[id] ? { name: world.names[id] } : {}, world.names?.[id] ? 200 : 404);
            if (room[2].startsWith("send/")) {
                if (world.sendStatus) return json({}, world.sendStatus);
                world.write(id, ME, body);
                return json({ event_id: lines.at(-1).event_id });
            }
            const state = [{ type: "m.room.member", state_key: "@bob:gocosmos.org", content: { displayname: "Bob here" } }];
            if (url.searchParams.get("dir") === "b") return json({ start: "t" + lines.length, chunk: [...lines].reverse().slice(0, Number(url.searchParams.get("limit"))), state });
            const from = Number(url.searchParams.get("from").slice(1));
            return json({ start: "t" + from, end: "t" + lines.length, chunk: lines.slice(from), state });
        }
        return json({}, 404);
    }
    window.fetch = (address, options = {}) => {
        const url = new URL(String(address?.url ?? address), document.baseURI), name = url.pathname.split("/").at(-1);
        const headers = Object.fromEntries(new Headers(options.headers ?? {}));
        // The token is a word of this test, and is seen only in the header it belongs in
        if (headers.authorization) headers.authorization = headers.authorization === "Bearer not-a-token" ? "the token" : "ANOTHER TOKEN";
        note("asks", options.method ?? "GET", url.href.replace(location.origin, "").replace(/village\.[0-9a-z]+\.[0-9a-z]+/, "village.once"), headers,
            typeof options.body === "string" ? options.body : options.body ? [options.body.type, options.body.size] : null,
            [options.cache, options.credentials, options.redirect, options.referrerPolicy, !!options.signal].map(plain));
        const answer = async () => {
            if (url.origin === HOME) { if (world.late) await new Promise((then) => setTimeout(then, world.late)); if (options.signal?.aborted) throw options.signal.reason; return home(url.href, options); }
            if (url.origin !== location.origin) throw new TypeError("Failed to fetch");
            if (name === "live" && url.search === "?furniture") return PLAN.furniture === undefined ? new Response("", { status: 404 }) : new Response(JSON.stringify(dated(PLAN.furniture)), { headers: { date: new real.Date(START).toUTCString() } });
            if (name === "live" && PLAN.plays === "lost") throw new TypeError("Failed to fetch");
            if (name === "live") return PLAN.plays ? json(PLAN.plays) : json({}, 404);
            if (name === "build.txt" && world.build) return new Response(world.build + "\n");
            if (name === "games.json" && world.noGames) throw new TypeError("Failed to fetch");
            if (name === "scene.json" && PLAN.scene) { if (PLAN.scene === "lost") throw new TypeError("Failed to fetch"); return new Response("", { status: PLAN.scene }); }
            return real.fetch(address, options);
        };
        return url.origin === HOME ? answer() : held(answer());
    };

    // --- the live server ---
    /** What it says of the animals has its hour in it: the page's own, to the last digit. */
    const dated = (said) => (said?.animals ? { ...said, animals: { ...said.animals, now: Date.now() / 1000 } } : said);
    const line = globalThis.line = { sockets: [], here: { n: 0, map: null }, refuses: {}, silent: new Set(), last: null };
    line.tell = (message) => line.last?.onmessage?.({ data: message instanceof ArrayBuffer ? message : JSON.stringify(message) });
    line.drop = () => { const was = line.last; line.last = null; was.readyState = 3; was.onclose?.({}); };
    line.answer = (said) => {
        if (said.t === "hello") line.tell(PLAN.refused ? { t: "bye", why: "refused" } : { t: "welcome", you: ME, ...dated(PLAN.welcome), ...(PLAN.welcome?.parcels ? { parcels: line.parcels } : {}), ...(PLAN.welcome?.houses ? { houses: line.houses } : {}), ...(line.rooms ? { rooms: line.rooms } : {}) });
        if (PLAN.refused) return;
        if (said.t === "hello" || said.t === "map") {
            if (line.lose?.delete(said.map)) return line.tell({ t: "lost", n: said.n });
            line.tell({ t: "here", n: said.n, map: said.map, players: PLAN.people?.[said.map] ?? [] });
            if (said.t === "hello" && PLAN.manager) line.tell({ t: "manager" });
            if (PLAN.indoors) line.tell({ t: "indoors", indoors: said.map === "1" ? PLAN.indoors : {} });
        }
        if (said.n === undefined || ["hello", "map"].includes(said.t) || line.silent.has(said.t)) return;
        if (line.refuses[said.t]) return line.tell({ t: said.t, n: said.n, error: line.refuses[said.t] });
        const { t, n, ...change } = said;
        const more = { ...PLAN.answers?.[t] }, all = [];
        // What it then tells everyone, as live.py does
        const pieceKey = (id) => cosmosVillage.scene.maps.flatMap((map) => map.decorations).find((piece) => piece.id === id)?.definitionKey ?? line.placed.get(id);
        if (t === "furnish" && change.do === "place") { line.placed.set("m" + n, change.key); all.push({ t: "furniture", map: change.map, put: [["m" + n, change.key, change.x, change.y]] }); }
        if (t === "furnish" && change.do === "move") all.push({ t: "furniture", map: change.map, put: [[change.id, pieceKey(change.id), change.x, change.y]] });
        if (t === "furnish" && change.do === "erase") all.push({ t: "furniture", map: change.map, gone: [change.id] });
        if (t === "claim") all.push({ t: "parcels", parcels: line.parcels = { ...line.parcels, [change.id]: ME } });
        if (t === "free") all.push({ t: "parcels", parcels: line.parcels = Object.fromEntries(Object.entries(line.parcels).filter(([id]) => id !== change.id)) });
        if (t === "raze") all.push({ t: "houses", houses: line.houses = Object.fromEntries(Object.entries(line.houses).filter(([id]) => id !== change.id)) });
        if (t === "build") {
            if (line.counts && !change.clear) Object.assign(more, { error: "pieces", ...line.counts });
            else all.push({ t: "houses", houses: line.houses = { ...line.houses, [Object.entries(line.parcels).find(([, who]) => who === ME)?.[0]]: [change.look, change.x, change.y] } });
        }
        if (t === "paint") all.push({ t: "painted", map: change.map, [change.do]: { [change.key ?? ""]: change.at } });
        if (t === "link") all.push({ t: "rooms", rooms: line.rooms = { ...line.rooms, [change.map]: change.room ? { room: change.room, name: "Linked" } : undefined } });
        if (t === "use") return;
        if (t === "item") {
            const { bag, on } = line.mine, slotOf = (key) => cosmosVillage.scene.items.kinds.find((kind) => kind.key === key)?.slot;
            const more1 = (key, many) => { bag[key] = (bag[key] ?? 0) + many; if (bag[key] <= 0) delete bag[key]; };
            const lay = (key, many) => { const id = "heap" + n; line.heaps.set(id, key); all.push({ t: "lying", map: change.map, put: [[id, key, many, line.at.x, line.at.y]], gone: [], by: ME }); };
            if (change.do === "take") { const key = line.heaps.get(change.id) ?? "apple"; more1(key, 2); all.push({ t: "lying", map: change.map, put: [], gone: [change.id], by: ME }); }
            if (change.do === "lay") { const key = change.key ?? on[change.slot]; if (change.slot) delete on[change.slot]; else more1(key, -change.many); lay(key, change.many ?? 1); }
            if (change.do === "wear") { const slot = slotOf(change.key); if (on[slot]) more1(on[slot], 1); on[slot] = change.key; more1(change.key, -1); }
            if (change.do === "bare") { more1(on[change.slot], 1); delete on[change.slot]; }
            if (change.do === "make") { more1("stick", -1); more1("rope", -1); more1("rod", 1); }
            if (change.do === "use") {
                const does = cosmosVillage.scene.items.kinds.find((kind) => kind.key === change.key)?.use?.do;
                all.push({ t: "did", id: ME, do: does, key: change.key, to: [[line.at.x + 1, line.at.y]], piece: change.id });
                if (does === "fish" || does === "grill") { more.got = { "fish.raw": 1 }; all.push({ t: "done", id: ME, got: { "fish.raw": 1 } }); }
                if (does === "dig") more.got = { worm: 1 };
                if (does === "eat") { more.got = {}; all.push({ t: "body", food: 90, hearts: 9, done: { gather: 12 } }); }
            }
            all.push({ t: "bag", bag: { ...bag }, on: { ...on }, ...(change.key === "mushrooms.red" ? { feels: { small: 60 } } : change.key === "apple" ? { feels: { fast: 60 } } : {}) });
        }
        if (t === "animal") { Object.assign(more, { got: { worm: 1 }, mine: { [change.id]: 3 } }); all.push({ t: "tended", id: ME, animal: change.id, do: change.do, key: "worm", got: { worm: 1 }, says: "Quack." }); }
        // As live.py: everyone is told, then whoever asked
        for (const one of all) line.tell(one);
        line.tell({ t, n, ...more });
    };
    line.placed = new Map(); line.at = { x: 26, y: 25 }; line.rooms = PLAN.welcome?.rooms ?? {};
    line.mine = { bag: { ...PLAN.welcome?.items?.bag }, on: { ...PLAN.welcome?.items?.on } };
    line.heaps = new Map(Object.values(PLAN.welcome?.items?.lying ?? {}).flat().map(([id, key]) => [id, key]));
    line.parcels = PLAN.welcome?.parcels ?? {}; line.houses = PLAN.welcome?.houses ?? {};
    window.WebSocket = class {
        static OPEN = 1;
        constructor(address) {
            note("connects", String(address).replace(location.host, "HOST"));
            this.readyState = 0;
            line.last = this;
            line.sockets.push(this);
            setTimeout(() => { if (this.readyState || line.down) { this.readyState = 3; this.onclose?.({}); return; } this.readyState = 1; this.onopen?.({}); }, 30);
        }
        send(text) { note("tells", text); const said = JSON.parse(text); if (["hello", "map", "move"].includes(said.t)) line.at = { x: said.x, y: said.y }; setTimeout(() => { if (line.last === this && this.readyState === 1) line.answer(said); }, line.slow ?? 20); }
        close() { note("closes"); this.readyState = 3; if (line.last === this) line.last = null; }
    };

    // --- sound ---
    const knob = () => ({ value: 0, setValueAtTime() { return this; }, linearRampToValueAtTime() { return this; }, exponentialRampToValueAtTime() { return this; }, setTargetAtTime() { return this; }, cancelScheduledValues() { return this; } });
    const node = (kind, more = {}) => ({ kind, gain: knob(), frequency: knob(), detune: knob(), playbackRate: knob(), pan: knob(), Q: knob(), connect(to) { return to; }, disconnect() {}, start(at) { note("sounds", kind, plain(at)); }, stop() { note("silent", kind); this.onended?.({}); }, addEventListener() {}, ...more });
    window.AudioContext = window.webkitAudioContext = class {
        state = "running"; destination = node("out"); sampleRate = 48000;
        get currentTime() { return clock.now / 1000; }
        resume() { return Promise.resolve(); } suspend() { return Promise.resolve(); } close() { return Promise.resolve(); }
        addEventListener() {}
        createGain() { return node("gain"); } createOscillator() { return node("tone"); } createBufferSource() { return node("wav"); } createBiquadFilter() { return node("filter"); } createStereoPanner() { return node("side"); }
        createMediaStreamDestination() { return node("stream", { stream: new MediaStream() }); }
        createBuffer(channels, length, rate) { return { duration: length / rate, getChannelData: () => new Float32Array(length) }; }
        decodeAudioData(wav) { note("hears", wav.byteLength); return Promise.resolve({ duration: 0.4 }); }
    };

    // --- what is compared ---
    const NAMES = /blob:http[^"')\s]+/g;
    const named = (text) => text.replace(NAMES, (address) => made.get(address) ?? "blob:?").replaceAll(location.origin, "").replaceAll(encodeURIComponent(location.origin), "");
    const sum = (canvas) => {
        if (!canvas?.width || !canvas.height) return "none";
        const { data } = canvas.getContext("2d").getImageData(0, 0, canvas.width, canvas.height);
        let h = 2166136261;
        for (let i = 0; i < data.length; i++) h = Math.imul(h ^ data[i], 16777619);
        return (h >>> 0).toString(16);
    };
    const sorted = (value) => (Array.isArray(value) ? value.map(sorted) : value && typeof value === "object" ? Object.fromEntries(Object.entries(value).sort(([a], [b]) => (a < b ? -1 : 1)).map(([key, one]) => [key, sorted(one)])) : value);
    globalThis.test = {
        clock, log, step, quiet, wait, PLAN, timers: () => timers.size,
        /** A button of the phone's own: pause, play. */
        press: (name) => { note("pressed", name, !!presses[name]); presses[name]?.({ action: name }); },
        /** What YouTube's player says to the page. */
        player(frame, message) {
            const one = document.querySelector(frame);
            note("player there", !!one);
            if (one) dispatchEvent(new MessageEvent("message", { origin: "https://www.youtube-nocookie.com", source: one.contentWindow, data: JSON.stringify(message) }));
        },
        /** All that is asked of the large canvas in the next frame, with its numbers whole. */
        async drawing() {
            const pen = CanvasRenderingContext2D.prototype, was = {}, all = [];
            const tell = (value) => (typeof value === "number" || typeof value === "string" ? String(value) : value?.width ? `[${value.width}x${value.height}]` : typeof value);
            for (const [name, own] of Object.entries(Object.getOwnPropertyDescriptors(pen))) {
                if (name === "canvas" || name === "constructor") continue;
                was[name] = own;
                if (own.set) Object.defineProperty(pen, name, { ...own, set(value) { all.push(name + "=" + tell(value)); own.set.call(this, value); } });
                else if (typeof own.value === "function") Object.defineProperty(pen, name, { ...own, value(...given) { all.push(name + "(" + given.map(tell).join() + ")"); return own.value.apply(this, given); } });
            }
            await step(1);
            for (const [name, own] of Object.entries(was)) Object.defineProperty(pen, name, own);
            return all;
        },
        /** The next picture of the browser: what comes into sight is told then. */
        async seen() { for (let n = 0; n < 3; n++) { await new Promise((then) => real.frame(then)); await wait(5); } await quiet(); },
        /** Where a button of a panel is that the C# has a canvas for: "bag" or "build", then its name there, or a thing in the bag ("thing:" and its key). Null when it does not show. */
        inPanel(name, what) {
            const panel = document.getElementById("village-" + name), sheet = document.getElementById(`village-${name}-sheet`), key = what.replace("thing:", "");
            if (panel.hidden) return null;
            if (!sheet) {
                const box = panel.querySelector(what.startsWith("tool:") ? `[data-tool="${what.slice(5)}"]` : key === what ? `#village-${name}-${what}` : `[data-thing="${key}"]`)?.getBoundingClientRect();
                return box?.width ? [box.x + box.width / 2, box.y + box.height / 2] : null;
            }
            const slot = key === what ? null : ["hand", "head", "face"].find((slot) => sheet.panel.PlaceOf("on:" + slot) && cosmosVillage.scene.items.kinds.find((kind) => kind.key === key).name + ", on you" === sheet.panel.State.find((part) => part.key === "on:" + slot).words);
            const at = sheet.panel.PlaceOf(slot ? "on:" + slot : what), box = sheet.getBoundingClientRect();
            return at && [box.x + at[0], box.y + at[1]];
        },
        /** Build mode, by its panel: "tool:Walls", "kind:Nature", or the how manieth of what is listed. False when there is none. */
        build(what) {
            const sheet = document.getElementById("village-build-sheet"), panel = sheet?.panel;
            if (document.getElementById("village-build").hidden) return false;
            if (!sheet) {
                if (typeof what === "string" && what.startsWith("kind:")) { const one = document.getElementById("village-build-kind"); one.value = what.slice(5); one.dispatchEvent(new Event("change", { bubbles: true })); return true; }
                const one = typeof what === "number" ? document.querySelectorAll("#village-build-items button")[what] : document.querySelector(`#village-build [data-tool="${what.slice(5)}"]`);
                one?.click();
                return !!one;
            }
            const press = (key) => {
                if (!panel.PlaceOf(key)) return false;
                panel.Scroll(panel.PlaceOf(key)[1] - panel.Height + 70);
                const at = panel.PlaceOf(key), box = sheet.getBoundingClientRect();
                for (const type of ["pointermove", "pointerdown", "pointerup", "click"]) sheet.dispatchEvent(new PointerEvent(type, { clientX: box.x + at[0], clientY: box.y + at[1], button: 0, pointerType: "mouse", bubbles: true }));
                return true;
            };
            if (typeof what === "number") return press(panel.State.filter((part) => part.key.startsWith("item:"))[what]?.key ?? "");
            return what.startsWith("kind:") ? press("kind") && press(what) : press(what);
        },
        search(words) { const one = document.getElementById("village-build-search"); one.value = words; one.dispatchEvent(new Event("input", { bubbles: true })); },
        /** The pixels of each wall one chooses from. */
        walls() {
            const panel = document.getElementById("village-build-sheet")?.panel;
            if (!panel) return [...document.querySelectorAll("#village-build-items canvas")].map(sum);
            return panel._builder.Choices().map(({ Wall }) => sum(panel._art.WallOf(Wall, panel._art._atlases.get(Wall.imageUrl))));
        },
        kinds() { const panel = document.getElementById("village-build-sheet")?.panel; return panel ? panel._builder.Kinds() : [...document.getElementById("village-build-kind").options].map((one) => one.value); },
        state() {
            const page = globalThis.cosmosVillage, body = document.body.cloneNode(true), apart = [...["bag", "build"].map((name) => document.getElementById("village-" + name)), document.querySelector(".village-reach")].filter(Boolean);
            const find = (id) => document.getElementById(id), said = (name, byPage, byPanel) => { const sheet = find(`village-${name}-sheet`), panel = find("village-" + name); return !panel || panel.hidden ? "" : JSON.stringify(sheet ? byPanel(sheet.panel) : byPage(find)); };
            for (const script of body.querySelectorAll("script")) script.remove();
            // Compared by what it shows, not by what it is made of
            for (const panel of body.querySelectorAll("#village-bag, #village-build")) { panel.replaceChildren(); panel.removeAttribute("style"); }
            // So is what one has at hand: the pockets are the C#'s alone, and things/hand.test.mjs is theirs
            const reach = body.querySelector(".village-reach"), isPage = !!document.querySelector('script[src="host.js"]'), way = find("village-bag-open");
            reach?.replaceChildren();
            const kept = { ...localStorage };
            delete kept["village.pockets"];
            const isHere = (one) => !apart.some((panel) => panel.contains(one));
            const fields = [...document.querySelectorAll("input, select, textarea, button")].filter(isHere).map((one) => [one.id || one.className, one.value, one.disabled].join("|"));
            const active = document.activeElement;
            const canvases = [...document.querySelectorAll("canvas")].filter(isHere).map((one) => [one.id || one.className, one.width, one.height, sum(one)].join(" "));
            const view = page ? { ...page.view, calls: page.view.calls.join() } : null;
            const media = navigator.mediaSession.metadata;
            // The word that stands for the member's token: only their storage and one header may have it
            const secret = [document.documentElement.outerHTML, JSON.stringify(view), JSON.stringify(log), location.href].some((text) => /not-a-token|ANOTHER TOKEN/.test(text));
            return {
                secret: secret ? "THE TOKEN IS SEEN" : "",
                bag: said("bag", shownByPage, shownByPanel), build: said("build", builtByPage, builtByPanel),
                hand: reach ? JSON.stringify([!way.hidden, way.getAttribute("aria-expanded"), buildWay(find, isPage), (isPage ? handByPage : handByBar)(find)]) : "",
                media: media ? named([media.title, media.artist, media.artwork.map(({ src, sizes, type }) => [src, sizes, type].join()).join()].join("|")) : "",
                view: JSON.stringify(sorted(view)), keys: view && Object.keys(view).join(), page: named(body.outerHTML.replace(/<canvas height="(\d+)" width="(\d+)"/g, '<canvas width="$2" height="$1"')), fields: fields.join("\n"),
                focus: (active?.id || active?.tagName) + "", canvases: canvases.join("\n"), log: named(JSON.stringify(log.splice(0))),
                kept: JSON.stringify(sorted(kept)), world: page ? named([Object.keys(page).sort().join(), page.scene.localMemberId, JSON.stringify(sorted(page.scene.characters))].join(" ")) : "",
                maps: page ? page.scene.maps.map((map) => [map.id, map.canEdit, map.paintable, map.buildings?.length, map.decorations.length, map.groundTiles.length, JSON.stringify(sorted((map.plots ?? []).map(({ id, forSale, kept, ownerName }) => [id, forSale, kept, ownerName])))].join(" ")).join("\n") : "",
                clock: [clock.now, clock.seed].join(),
            };
        },
        /** A paste of files and words, as the browser gives one. */
        async paste(files, words = "") {
            const data = new DataTransfer();
            for (const [name, type] of files) data.items.add(new File([type.startsWith("image/") && !name.startsWith("bad") ? await drawn(name, "image/png") : new Blob(["not a picture"])], name, { type }));
            if (words) data.setData("text/plain", words);
            const event = new ClipboardEvent("paste", { clipboardData: data, bubbles: true, cancelable: true });
            document.activeElement.dispatchEvent(event);
            return event.defaultPrevented;
        },
    };
})();
