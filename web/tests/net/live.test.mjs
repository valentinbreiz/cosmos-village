// live.js (goLive) against its C#: the exact words sent, and all that the page is told.
import { ADA, OPEN, THINGS, TOKEN, both, canon, follow, rolls } from "./net.mjs";
import { check, clock, done } from "../village.mjs";

const ADDRESS = "wss://village.example/live", START = { map: "1", x: 10, y: 11.25, f: 2 };
const HANDLERS = ["welcome", "people", "here", "said", "rooms", "manager", "furniture", "parcels", "houses", "painted", "stand", "used", "says", "music", "film", "lying", "soil", "buried", "thrown", "did", "done", "tells", "animals", "tended", "bag", "body", "level", "state"];
/** Every handler, each writing down what it is told. */
const told = (world, then = () => {}, but = []) => Object.fromEntries(HANDLERS.filter((name) => !but.includes(name)).map((name) => [name, (...args) => { world.say("on " + name, ...args.map((a) => canon(a))); then(name, args); }]));
/** The homeserver: a token to prove one's name, and profiles. */
const home = (more = {}) => (request) => {
    const { url } = request;
    if (url.includes("/openid/")) return more.token?.(request) ?? { status: 200, body: { access_token: OPEN } };
    if (url.includes("/profile/")) { const id = decodeURIComponent(url.split("/profile/")[1]); return more.profile?.(id, request) ?? { status: 200, body: { displayname: id.startsWith("@n") ? undefined : "The " + id.slice(1, 5), avatar_url: id.startsWith("@e") ? null : "mxc://a.example/" + id.slice(1).split(":")[0] } }; }
    return more.picture?.(request) ?? { status: 200, type: "image/png", size: 100 };
};
const WELCOME = { t: "welcome", you: ADA.userId, rooms: { 1: { room: "!a:x", name: "Commons" } }, speech: true, furniture: { 1: {} }, parcels: { p1: ADA.userId }, houses: {}, paint: {}, music: { now: null }, film: { now: null }, items: { bag: {}, on: {} }, body: { food: 3 }, animals: { now: 1 } };
const bob = (more = {}) => ({ id: "@bob:gocosmos.org", x: 3, y: 4.5, f: 1, ...more });

/** Connects, as far as `here`. */
async function arrive(side, world, { on, players = [bob()], welcome = WELCOME, start = START } = {}) {
    const it = side.live(side.session(ADA), ADDRESS, { ...start }, on ?? told(world));
    world.say("at once", it.state, canon(it.info));
    await world.pass(1);
    world.open();
    world.tell(welcome);
    world.tell({ t: "here", map: start.map, n: world.lastNumber(["hello", "map"]), players });
    await world.pass(200);
    world.say("arrived", it.state, canon(it.people));
    return it;
}

await both("a visit", async (side, world) => {
    world.server = home();
    const it = await arrive(side, world);
    check("the server is shown a token of the other kind", JSON.parse(world.socket.sent[0]).token === OPEN && !world.socket.sent.join().includes(TOKEN));
    for (const [x, y] of [[10.25, 11.25], [10.5, 11.5], [12, 12]]) it.at("1", x, y, 1);
    it.at("1", 12, 12.25);
    it.at("2", 4, 4, 3);
    it.at("2", 4.25, 4, 3); it.at("2", 4.5, 4, 3);
    world.tell({ t: "here", map: "2", n: world.lastNumber(["map"]), players: [] });
    await world.pass(200);
    world.say("in the end", it.state, canon(it.info), canon(it.people), it.has("@bob:gocosmos.org"), canon(it.name("@bob:gocosmos.org")), canon(it.name("@nobody:x")));
    it.stop();
    await world.pass(60000);
    world.say("stopped", it.state);
});

// --- everything one asks ---
const ASKS = [["choices"], ["link", "4", "!r:x"], ["link", "4", null], ["furnish", { map: "1", do: "place", x: 1, y: 2, key: "bed" }], ["furnish", { t: "other", n: 9, do: "x" }], ["claim", "p1"], ["free", "p1"], ["build", { look: "a", x: 1, y: 2 }], ["build", { look: "a", x: 1, y: 2, clear: true }], ["raze", "p1"], ["paint", { map: "1", do: "ground", key: null, at: [1, 2, 3] }],
    ["sit", "1", "s1", 0], ["sit", "1", null, null], ["video", "abcdefghijk"], ["music", { do: "add", id: "x" }], ["film", { do: "next" }], ["item", { map: "1", do: "take", id: "h1" }], ["animal", { map: "1", id: "a", do: "pet" }], ["speak", ADA.userId, "Hello"], ["speak", ADA.userId, "é".repeat(300)], ["speak", null, "x"], ["speak", "@a:b", undefined], ["speak", 5, "x"]];
const TELLS = [["said"], ["use", "1", "p1"], ["lasts", 4, 200], ["lasts", "k", 0], ["filmLasts", 4, 200]];
for (const when of ["before", "live", "unanswered", "dropped", "left", "no speech", "stopped"]) for (const [name, ...args] of [...ASKS, ...TELLS]) await both(`${name} ${canon(args).slice(0, 50)}, ${when}`, async (side, world) => {
    world.server = home();
    let it;
    if (when === "before") { it = side.live(side.session(ADA), ADDRESS, START, told(world)); await world.pass(1); } else it = await arrive(side, world, { players: [], welcome: when === "no speech" ? { ...WELCOME, speech: 0 } : WELCOME });
    if (when === "stopped") it.stop();
    const given = it[name](...args);
    if (TELLS.some(([one]) => one === name)) world.say("gives", canon(given)); else follow(world, name, given);
    await world.settle();
    const n = world.lastNumber();
    if (when === "live") {
        world.tell({ t: name, n: n + 1, ok: "not mine" });
        world.tell({ t: name, n: String(n) }); world.tell({ t: name, n: null }); world.tell({ t: name });
        if (name === "speak") { const wav = new Uint8Array([0, 0, 0, n, 7, 8, 9]).buffer; world.tell(new Uint8Array([0, 0, 0, n]).buffer); world.tell(new Uint8Array([]).buffer); world.tell(new Uint8Array([1, 0, 0, n, 1]).buffer); world.tell(wav); world.tell(wav); }
        world.tell({ t: name, n, got: { apple: 2 }, music: { now: 1 }, film: null });
        world.tell({ t: name, n, error: "twice" });
    }
    if (when === "no speech") world.tell({ t: "spoken", n });
    if (when === "dropped") { await world.pass(100); world.drop(); }
    if (when === "left") await world.happen("window", "pagehide");
    await world.pass(45000);
});
await both("a line that will not be said", async (side, world) => { world.server = home(); const it = await arrive(side, world); follow(world, "one", it.speak("@a:b", "x")); follow(world, "two", it.speak("@a:b", "y")); await world.settle(); world.tell({ t: "spoken", n: 1, why: "slow" }); world.tell({ t: "spoken", n: "2" }); await world.pass(19999); world.say("-"); await world.pass(5); });

// --- everything the server says, as it should be and as it should not ---
const ODD = [undefined, null, 0, 1, -1, 2.5, "", "x", "5", true, false, [], ["x"], {}, { a: 1 }];
const worn = Object.fromEntries(THINGS.filter(([slot]) => slot).slice(0, 40));
const GOOD = [
    WELCOME, bob({ t: "join" }), bob({ t: "join", s: ["p1", 0], w: worn, z: 12, g: true }), bob({ t: "move", x: 3.25 }), { t: "leave", id: "@bob:gocosmos.org" }, { t: "indoors", indoors: { 4: ["@ivy:x", ADA.userId], 5: ["@joe:x", "@bob:gocosmos.org"] } },
    { t: "said", id: "@bob:gocosmos.org" }, { t: "stand" }, { t: "used", id: "@bob:gocosmos.org", piece: "p1" }, { t: "says", map: "1", piece: "p1", text: "Hm.", who: "@a:b" }, { t: "manager" }, { t: "rooms", rooms: { 1: { room: "!z:x" } } },
    { t: "furniture", map: "1", put: [], gone: [] }, { t: "parcels", parcels: { p2: "" } }, { t: "houses", houses: { p1: ["a", 1, 2] } }, { t: "painted", map: "1", ground: [], walls: [] }, { t: "music", music: { map: "3", now: null, next: [] } }, { t: "film", film: { map: "6", asked: [1, 2] } },
    { t: "lying", map: "1", put: [], gone: ["h1"], by: "@bob:gocosmos.org" }, { t: "bag", bag: {}, on: {} }, { t: "body", food: 1, hearts: 2, done: {} }, { t: "level", id: "@bob:gocosmos.org", skill: "fish", level: 2 }, { t: "animals", map: "1", now: 5, acts: {}, fed: {} }, { t: "tended", id: "@bob:gocosmos.org", animal: "cat", do: "pet", key: null },
    { t: "soil", map: "1", put: [], gone: [] }, { t: "buried", at: [["1", 2, 3]] }, { t: "thrown", map: "1", key: "ball", from: [1, 2], to: [3, 4], ms: 300 }, { t: "did", id: "@bob:gocosmos.org", do: "eat", key: "apple" }, { t: "done", id: "@bob:gocosmos.org", got: { fish: 1 } }, { t: "tells", id: "@bob:gocosmos.org", text: "Once" },
    { t: "small", id: "@bob:gocosmos.org", for: 30 }, { t: "ghost", id: "@bob:gocosmos.org", is: true }, { t: "wears", id: "@bob:gocosmos.org", on: worn }, { t: "lost" }, { t: "lost", n: 1 }, { t: "lost", n: null }, { t: "bye", why: "replaced" }, { t: "bye", why: "refused" }, { t: "bye", why: "restart" }, { t: "spoken", n: 1 }, { t: "here", n: 1, map: "1", players: [bob(), bob({ id: "@eve:x" })] },
];
const heard = async (side, world, messages, options) => {
    world.server = home();
    const it = await arrive(side, world, options);
    for (const message of messages) { world.tell(message); await world.settle(); world.say("is", it.state, canon(it.people), canon(it.info)); }
    await world.pass(300);
    it.at("1", 10, 11.5, 1); it.at("1", 10, 11.75, 1);
    await world.pass(40000);
    world.say("in the end", it.state, canon(it.info));
};
for (const message of GOOD) {
    await both("says " + canon(message).slice(0, 60), (side, world) => heard(side, world, [message]));
    await both("says to nobody " + canon(message).slice(0, 60), (side, world) => heard(side, world, [message], { on: {} }));
    // A part of it missing, or of another kind
    for (const key of Object.keys(message)) if (key !== "t" || message.t === "join") {
        await both(`${message.t} without ${key}`, (side, world) => heard(side, world, ODD.map((odd) => ({ ...message, [key]: odd }))));
    }
}
const PLAYERS = [null, undefined, 5, "x", [], {}, ...["id", "x", "y", "f", "s", "w", "z", "g", "t"].flatMap((key) => ODD.concat([["p1", 0], ["p1", 0, 1], ["p1"], [1, 1], ["p1", "1"], 1e9, -3, 0.25, 0.3, { hand: THINGS[0][1] }, "move"]).map((odd) => bob({ [key]: odd })))];
await both("odd players", (side, world) => heard(side, world, PLAYERS.map((player) => ({ t: "here", n: 1, map: "1", players: [player, bob({ id: "@zoe:x" })] })).concat(PLAYERS.map((player) => (player && typeof player === "object" && !Array.isArray(player) ? { t: "join", ...player } : { t: "join" })), { t: "here", n: 1, map: "1", players: {} }, { t: "here", n: 1 })));
const RAW = ["", "{", "null", "5", "\"x\"", "[]", "[1]", "{}", "{\"t\":null}", "{\"t\":5}", "{\"t\":\"constructor\"}", "{\"t\":\"toString\"}", "{\"t\":\"__proto__\"}", "{\"t\":\"welcome\"}", "{\"__proto__\":{\"t\":\"bye\",\"why\":\"refused\"}}", "x".repeat(5000)];
await both("what is no message", (side, world) => heard(side, world, RAW.map((raw) => ({ raw })).concat([{ raw: { a: 1 } }, { raw: 5 }, { raw: null }])));
await both("before the welcome", async (side, world) => { world.server = home(); const it = side.live(side.session(ADA), ADDRESS, START, told(world)); await world.pass(1); world.open(); for (const message of GOOD.slice(1, 32)) { world.tell(message); await world.settle(); world.say("is", it.state, canon(it.people)); } it.at("1", 1, 1); await world.pass(100); });

// --- where one is, while the server is told ---
for (const steps of [0, 1, 47, 48, 49, 60]) for (const last of [null, ["1", 40, 40], ["2", 1, 1]]) for (const answer of ["here", "lost", "old", "none", "lost then here"]) await both(`${steps} steps, then ${last}, ${answer}`, async (side, world) => {
    world.server = home();
    const it = await arrive(side, world);
    it.at("3", 5, 5, 0);
    const n = world.lastNumber(["map"]);
    for (let i = 1; i <= steps; i++) it.at("3", 5 + i / 4, 5, i % 4);
    if (last) it.at(...last);
    if (answer.startsWith("lost")) world.tell({ t: "lost", n });
    if (answer.endsWith("here")) world.tell({ t: "here", map: "3", n, players: [bob()] });
    if (answer === "old") world.tell({ t: "here", map: "3", n: n - 1, players: [] });
    await world.pass(200);
    it.at("3", 6, 5, 1);
    world.tell({ t: "lost" });
    it.at("3", 6, 5.25);
    await world.pass(100);
});
await both("a step while the answer is told", async (side, world) => { world.server = home(); let it = null; const on = told(world, (name) => { if (name === "here" && it) { it.at("1", 10.25, 11.25, 1); it.at("9", 1, 1, 1); } }); it = side.live(side.session(ADA), ADDRESS, START, on); await world.pass(1); world.open(); world.tell(WELCOME); for (let i = 0; i < 4; i++) { world.tell({ t: "here", map: "1", n: world.lastNumber(["map", "hello"]), players: [] }); await world.settle(); } await world.pass(100); });

// --- names and pictures ---
await both("many people", async (side, world) => {
    const late = { status: 200, body: { displayname: "Slow", avatar_url: "mxc://a.example/slow" }, delay: 700 };
    world.server = home({ profile: (id) => (id.startsWith("@slow") ? late : id.startsWith("@bad") ? { fails: true } : id.startsWith("@odd") ? { status: 200, body: { displayname: 5, avatar_url: "https://evil.example/a.png" } } : null), picture: ({ url }) => (url.includes("p7?") ? { status: 404 } : null) });
    const crowd = (from, many) => Array.from({ length: many }, (_, i) => bob({ id: `@${["p", "slow", "bad", "odd", "e", "n"][(from + i) % 7] ?? "q"}${from + i}:x`, x: i % 30 }));
    const it = await arrive(side, world, { players: crowd(0, 9) });
    for (const id of ["@p0:x", "@slow1:x", "@far:x", "@bad2:x"]) { follow(world, "face of " + id, it.face(id)); follow(world, "called " + id, it.called(id)); }
    await world.pass(50);
    world.say("names", canon(["@p0:x", "@slow1:x", "@far:x", "@never:x"].map(it.name)));
    // More than are kept: those who left are forgotten, some while they are being asked for
    it.at("2", 1, 1);
    world.tell({ t: "here", map: "2", n: world.lastNumber(["map"]), players: crowd(100, 420) });
    await world.pass(300);
    world.tell({ t: "indoors", indoors: { 4: ["@p0:x", "@in1:x", "@p100:x"] } });
    follow(world, "face late", it.face("@last:x"));
    it.at("3", 1, 1);
    world.tell({ t: "here", map: "3", n: world.lastNumber(["map"]), players: crowd(300, 5) });
    await world.pass(30000);
    world.say("held", world.held.size);
    world.say("in the end", canon(it.people));
});
for (const [shown, frames] of [["visible", true], ["hidden", true], ["visible", false]]) await both(`handed over, ${shown} ${frames}`, async (side, world) => { world.shown = shown; world.frames = frames; world.install(); await heard(side, world, [bob({ t: "move", x: 5 }), bob({ t: "move", x: 5.25 }), { t: "leave", id: "@bob:gocosmos.org" }]); });

// --- cuts, and coming back ---
for (const way of ["drop", "pagehide", "rest", "stop", "bye", "socket", "token", "slow token", "bfcache"]) await both("cut by " + way, async (side, world) => {
    let good = true;
    world.server = home({ token: () => (good ? (way === "slow token" ? { status: 200, body: { access_token: OPEN }, delay: 900 } : null) : { status: 401, body: {} }) });
    const it = await arrive(side, world);
    if (way === "slow token") { it.rest(); it.wake(); await world.pass(100); it.rest(); await world.pass(2000); it.wake(); it.wake(); await world.pass(100); it.stop(); await world.pass(3000); return; }
    good = way !== "token";
    world.socketBreaks = way === "socket";
    if (way === "pagehide" || way === "bfcache") await world.happen("window", "pagehide");
    else if (way === "rest") it.rest();
    else if (way === "stop") it.stop();
    else { if (way === "bye") world.tell({ t: "bye", why: "replaced" }); world.drop(); }
    world.say("then", it.state, canon(it.info), canon(it.people));
    await world.pass(way === "bfcache" ? 3 : 100000);
    for (const persisted of [false, undefined, true, true]) await world.happen("window", "pageshow", { persisted });
    await world.pass(10);
    await world.happen("page", "visibilitychange");
    good = true; world.socketBreaks = false;
    await world.happen("page", "visibilitychange");
    it.at("5", 1, 1, 1);
    it.wake();
    await world.pass(40000);
    world.open();
    world.tell(WELCOME);
    world.tell({ t: "here", map: "5", n: world.lastNumber(), players: [] });
    await world.pass(1000);
    world.say("at last", it.state);
    world.drop();
    await world.pass(1600);
});
// As the JavaScript does it: the page left while the token is asked for connects all the same
await both("left before the token came", async (side, world) => {
    world.server = home({ token: () => ({ status: 200, body: { access_token: OPEN }, delay: 500 }) });
    const it = side.live(side.session(ADA), ADDRESS, START, told(world));
    await world.pass(100);
    await world.happen("window", "pagehide");
    await world.pass(1000);
    world.say("in the end", it.state, world.sockets.length);
});
await both("an old connection still speaks", async (side, world) => {
    world.server = home();
    const it = await arrive(side, world), old = world.socket;
    await world.happen("window", "pagehide");
    for (const message of [WELCOME, { t: "here", map: "1", n: 1, players: [bob()] }, { t: "bye", why: "refused" }]) { old.onmessage({ data: JSON.stringify(message) }); await world.settle(); world.say("is", it.state, canon(it.info), canon(it.people)); }
    await world.happen("window", "pageshow", { persisted: true });
    await world.pass(1);
    old.onmessage({ data: JSON.stringify({ t: "bye", why: "refused" }) });
    old.onclose({});
    old.onopen({});
    world.open();
    world.tell(WELCOME);
    await world.pass(2000);
    world.say("in the end", it.state, canon(it.info));
});

// --- and at random ---
let words = 0, sent = 0;
for (let seed = 0; seed < 420; seed++) await both("at random " + seed, async (side, world) => {
    const d = rolls(seed + 1), w = rolls(seed + 7000);
    const late = (count) => w.below(w.chance(0.1) ? 12000 : 400) + count / 1000;
    world.server = (request) => {
        const delay = late(request.count);
        if (w.chance(0.08)) return w.pick([{ fails: true, delay }, { never: true }, { status: 500, body: {}, delay }, { status: 200, text: "<", delay }, { status: 200, stuck: true, delay }]);
        return { ...home()(request), delay };
    };
    const boom = seed % 4 === 0 ? () => { if (w.chance(0.01)) throw new Error("boom"); } : undefined;
    const it = side.live(side.session(ADA), ADDRESS, { ...START }, told(world, boom, seed % 5 === 0 ? [d.pick(HANDLERS), d.pick(HANDLERS)] : []));
    const ids = ["@bob:gocosmos.org", "@eve:x", "@ivy:x", "@joe:x", ADA.userId];
    let x = 10, y = 11.25, map = "1", asked = 0;
    for (let n = 0; n < 70; n++) {
        const what = d.below(20);
        if (world.socket?.readyState === 0 && d.chance(0.6)) { world.open(); if (d.chance(0.95)) world.tell(WELCOME); }
        if (what < 3) await world.pass(d.pick([1, 20, 200, 3000, 31000]) + d.below(50));
        else if (what < 8) { for (let k = d.below(6); k >= 0; k--) { if (d.chance(0.08)) { map = d.pick(["1", "2", "3"]); x = d.below(20); } else { x += d.pick([-0.25, 0, 0.25]); y += d.pick([-0.25, 0, 0.25]); } world.guard(() => it.at(map, x, y, d.below(4))); } }
        else if (what < 11) { const last = world.lastNumber(["hello", "map"]); world.tell({ t: d.pick(["here", "here", "here", "lost"]), map, n: d.chance(0.9) ? last : last - 1, players: ids.filter(() => d.chance(0.5)).map((id) => bob({ id, x: d.below(80) / 4, s: d.chance(0.2) ? ["p" + d.below(3), d.below(3)] : undefined, z: d.below(3) * 5, g: d.chance(0.1) })) }); }
        else if (what < 15) { for (let k = d.below(5); k >= 0; k--) { const message = { ...d.pick(GOOD) }; if (message.t === "bye" && d.chance(0.8)) continue; if ("id" in message) message.id = d.pick(ids); if ("n" in message && d.chance(0.7)) message.n = d.below(12); if (d.chance(0.12)) message[d.pick(Object.keys(message))] = d.pick(ODD); world.tell(message); } }
        else if (what === 15) { const [name, ...args] = d.pick(ASKS); follow(world, `${name} ${++asked}`, it[name](...args)); await world.settle(); if (d.chance(0.6)) world.tell(name === "speak" ? new Uint8Array([0, 0, 0, d.below(6), 1, 2]).buffer : { t: name, n: world.lastNumber([name]), error: d.pick([undefined, "refused"]) }); }
        else if (what === 16) { const [name, ...args] = d.pick(TELLS); world.say("gives", canon(it[name](...args))); }
        else if (what === 17) { const way = d.below(6); if (way < 2) world.drop(); else if (way === 2) await world.happen("window", "pagehide"); else if (way === 3) world.guard(() => it.rest()); else if (way === 4) world.socketBreaks = !world.socketBreaks; else if (n > 60) world.guard(() => it.stop()); }
        else if (what === 18) { const way = d.below(4); if (way === 0) await world.happen("window", "pageshow", { persisted: d.chance(0.8) }); else if (way === 1) world.guard(() => it.wake()); else { world.shown = d.chance(0.6) ? "visible" : "hidden"; await world.happen("page", "visibilitychange"); } }
        else { const id = d.pick(ids.concat("@x" + d.below(9) + ":x")); follow(world, "face", it.face(id)); follow(world, "called", it.called(id)); world.say("knows", it.has(id), canon(it.name(id))); }
        await world.settle();
        world.say("is", it.state, canon(it.people), canon(it.info?.music));
    }
    await world.pass(70000);
    world.say("in the end", it.state, world.held.size, canon(it.info));
}, { seed: seed + 1, look: (side, world) => { words += world.log.filter((l) => / on /.test(l)).length; sent += world.log.filter((l) => / send /.test(l)).length; } });
check("much was told, and sent", words > 10000 && sent > 10000, `${words} ${sent}`);

done("live");
