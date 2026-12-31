// rooms.js (line, bubble, watchRoom) against its C#.
import { ADA, both, canon, cs, follow, js, rolls } from "./net.mjs";
import { check, done } from "../village.mjs";

const ROOM = "!room/é:gocosmos.org", ME = ADA.userId;
const flat = (v) => (v === undefined ? "null" : canon(v).replaceAll("undefined", "null"));

// --- what an event says ---
const WORDS = ["Hello", "", " ", "\n", "see https://a.example/x.", "https://tenor.example/view/a b", "> <@a:b> quoted\n> more\n\nthe answer", "> only quoted\n", ">no space\nx", "cat.gif", "a\u202eb", "😀".repeat(410), "x".repeat(399) + " https://a.example/long/one", "[x](https://a.example)", "https://" + "u:p" + "@a.example", "> a\nb\n> c", "x\n> not quoted\ny", null, 5, {}, undefined];
const ODD = [undefined, null, 0, 1, -1, 1.5, "1", "", true, false, [], {}, NaN, 1e6, 100000, 100001];
const TYPES = ["m.text", "m.notice", "m.emote", "m.image", "m.video", "m.audio", "m.file", "m.location", "toString", "__proto__", undefined, null, 5, ["m.image"], ["m.text"], {}];
const RELATIONS = [undefined, null, {}, [], "m.replace", { rel_type: "m.replace" }, { rel_type: "m.thread" }, { "m.in_reply_to": { event_id: "$1" } }, { "m.in_reply_to": null }, { rel_type: "m.replace", "m.in_reply_to": {} }];
const r = rolls(5);
let ids = 0;
function info(d) {
    if (d.chance(0.15)) return d.pick(ODD);
    const out = {};
    if (d.chance(0.8)) { out.w = d.chance(0.7) ? d.below(3000) + 1 : d.pick(ODD); out.h = d.chance(0.7) ? d.below(3000) + 1 : d.pick(ODD); }
    if (d.chance(0.5)) out.mimetype = d.pick(["image/gif", "image/png", "IMAGE/GIF", 5]);
    if (d.chance(0.3)) out["fi.mau.gif"] = d.pick([true, true, "true", 1, false]);
    if (d.chance(0.2)) out.is_animated = d.pick([true, false, 1]);
    if (d.chance(0.2)) out["org.matrix.msc4230.is_animated"] = d.pick([true, false, "yes"]);
    return out;
}
function event(d, sure = false) {
    if (!sure && d.chance(0.05)) return d.pick(ODD);
    const content = { msgtype: sure || d.chance(0.5) ? d.pick(TYPES.slice(0, 7)) : d.pick(TYPES), body: sure ? d.pick(WORDS.slice(4, 9)) : d.pick(WORDS) };
    if (d.chance(0.5)) { content.url = d.chance(0.8) ? "mxc://a.example/p" + d.below(9) : d.pick(ODD); content.info = info(d); }
    if (d.chance(0.3)) content.filename = d.pick(["cat.gif", content.body, "a\nb.png", "", 5, null]);
    if (d.chance(0.4)) content["m.relates_to"] = d.pick(RELATIONS);
    if (d.chance(0.1)) { content.file = { url: "mxc://a/b" }; delete content.url; }
    const made = { type: "m.room.message", event_id: "$" + (sure ? ++ids : d.below(400)), sender: d.pick([ME, "@bob:gocosmos.org", "@eve:other.example", "@" + d.below(30) + ":x"]), origin_server_ts: d.pick([1798650000000, 5, "7", null, undefined, "x", {}]), content };
    if (!sure && d.chance(0.12)) made[d.pick(["type", "event_id", "sender", "content"])] = d.pick(ODD);
    return made;
}
for (let n = 0; n < 12000; n++) {
    const one = event(r);
    const a = flat(js.line(one)), b = flat(cs.line(one));
    check("line " + n + " " + canon(one).slice(0, 300), a === b, `js ${a}\n     c# ${b}`);
}
let shown = 0;
for (const msgtype of TYPES) for (const body of WORDS) for (const relation of RELATIONS) for (const url of [undefined, "mxc://a/b"]) {
    const one = { type: "m.room.message", event_id: "$1", sender: "@a:b", origin_server_ts: 1, content: { msgtype, body, url, "m.relates_to": relation, info: { w: 10, h: 20, "fi.mau.gif": msgtype === "m.video" } } };
    const a = flat(js.line(one)), b = flat(cs.line(one));
    if (a !== "null") shown++;
    check("line of " + canon(one), a === b, `js ${a}\n     c# ${b}`);
}
check("many lines are shown", shown > 900, String(shown));
for (const text of WORDS.concat(["x".repeat(119), "x".repeat(120), "x".repeat(121), "é ".repeat(100)])) check("bubble " + canon(text), flat(js.bubble(text)) === flat(cs.bubble(text)));

// --- a room, watched ---
const said = (world, extra = {}) => ({ lines: (list, fresh) => { world.say("lines", fresh, canon(list)); extra.lines?.(); }, state: (name) => { world.say("state", name); extra.state?.(name); }, title: (name) => { world.say("title", name); extra.title?.(); } });
const message = (id, sender, body, more = {}) => ({ type: "m.room.message", event_id: id, sender, origin_server_ts: 1798650000000, content: { msgtype: "m.text", body, ...more } });
const member = (id, displayname) => ({ type: "m.room.member", state_key: id, content: { displayname } });
const history = { start: "s0", state: [member("@bob:gocosmos.org", "Bob \u202eX"), member("@eve:other.example", null), member(5, "x"), null, member("@z:z", { a: 1 })], chunk: [message("$3", "@bob:gocosmos.org", "third"), message("$2", ME, "second"), message("$1", "@eve:other.example", "first")] };
const isRoom = (url) => url.includes("/v3/rooms/");
const home = (more = {}) => ({ url, method, count }) => {
    if (method === "PUT") return more.put ?? { status: 200, body: { event_id: "$sent" + count } };
    if (url.includes("/v3/join/")) return more.join ?? { status: 200, body: {} };
    if (url.includes("m.room.name")) return more.name ?? { status: 200, body: { name: " The \n Commons " } };
    if (url.includes("dir=f")) return more.news ?? { status: 200, body: { end: "s1", chunk: [message("$4", "@eve:other.example", "fourth")] } };
    return more.history ?? { status: 200, body: history };
};
await both("a visit", async (side, world) => {
    world.server = home();
    const it = side.watch(side.session(ADA), ROOM, { on: said(world), known: [[ME, "Ada L"]] });
    world.say("at once", it.state);
    await world.pass(100);
    follow(world, "empty", it.send(" \n"));
    follow(world, "nothing", it.send(undefined));
    await world.pass(1);
    follow(world, "sent", it.send("  Hello https://a.example/x \n"));
    await world.pass(1);
    follow(world, "long", it.send("é".repeat(2500)));
    await world.pass(1);
    for (const picture of [{ mxc: "mxc://a.example/n", type: "image/png", size: 12, width: 30, height: 40, name: "a.png" }, { mxc: "mxc://a.example/n", type: "image/png", size: 12, width: 30, height: 0, name: "a.png" }, { mxc: "mxc://a.example/n", type: "image/gif", size: 0, width: null, height: null, name: "" }])
        for (const words of ["", " look ", undefined, null]) { follow(world, "picture", it.sendPicture(picture, words)); await world.pass(1); }
    await world.pass(9000);
    it.poke(); it.poke();
    await world.pass(20000);
    it.stop();
    it.poke();
    follow(world, "after", it.send("too late"));
    follow(world, "join after", it.join());
    await world.pass(60000);
    world.say("in the end", it.state);
});
for (const status of [200, 201, 400, 401, 403, 404, 429, 500, 503, 0]) for (const what of ["history", "news", "put", "join", "name"]) for (const body of [{}, null, [], { start: "", chunk: [message("$8", ME, "x")] }, { start: 5, chunk: "x", state: "y" }, { event_id: 5, name: 5 }, { name: "\u200b", end: "", chunk: {} }]) await both(`${what} answers ${status} ${canon(body).slice(0, 40)}`, async (side, world) => {
    world.server = home({ [what]: status ? { status, body } : { fails: true } });
    const it = side.watch(side.session(ADA), ROOM, { on: said(world) });
    await world.pass(5000);
    follow(world, "sent", it.send("Hello"));
    await world.pass(1000);
    follow(world, "joined", it.join());
    await world.pass(40000);
    it.poke();
    await world.pass(20000);
    world.say("in the end", it.state);
});
for (const visible of [true, false]) for (const awake of [true, false, undefined]) for (const [every, away] of [[undefined, undefined], [100, 900]]) await both(`shown ${visible} awake ${awake} every ${every}`, async (side, world) => {
    world.server = home();
    let now = visible;
    const it = side.watch(side.session(ADA), ROOM, { on: said(world), every, away, visible: () => { world.say("visible?"); return now; }, awake: awake === undefined ? undefined : () => { world.say("awake?"); return awake; } });
    await world.pass(15000);
    it.poke();
    await world.pass(15000);
    now = !now;
    await world.pass(15000);
});
await both("nobody listens", async (side, world) => { world.server = home(); const it = side.watch(side.session(ADA), ROOM); await world.pass(20000); world.say("in the end", it.state); });
await both("two hundred lines and more", async (side, world) => {
    let turn = 0;
    world.server = ({ url }) => (url.includes("dir=b") ? { status: 200, body: history } : { status: 200, body: { end: "s", chunk: Array.from({ length: 50 }, (_, i) => message("$" + ((turn * 25 + i) % 260), "@bob:gocosmos.org", "line " + i)).concat(turn++ % 3 ? [] : [message("$1", ME, "again")]) } });
    side.watch(side.session(ADA), ROOM, { on: said(world) });
    await world.pass(80000);
});
for (const between of [198, 199, 200, 201]) await both(`the first line again, ${between} later`, async (side, world) => {
    let asked = 0;
    const many = Array.from({ length: between }, (_, i) => message("$n" + i, "@bob:gocosmos.org", "line " + i));
    world.server = ({ url }) => ({ status: 200, body: url.includes("dir=b") ? { start: "s", chunk: [message("$first", ME, "first")] } : url.includes("m.room.name") ? {} : { end: "s", chunk: asked++ === 0 ? many : [message("$first", ME, "first"), message("$n0", ME, "0"), message("$n1", ME, "1")] } });
    side.watch(side.session(ADA), ROOM, { on: said(world) });
    await world.pass(9000);
});

// --- and at random ---
let lines = 0;
for (let seed = 0; seed < 260; seed++) await both("at random " + seed, async (side, world) => {
    const d = rolls(seed + 1), w = rolls(seed + 5000);
    ids = 0;
    // Each answer at an hour of its own
    const late = (count) => 1 + w.below(w.chance(0.1) ? 12000 : 900) + count / 1000;
    world.server = ({ url, method, count }) => {
        const delay = late(count);
        if (w.chance(0.06)) return w.pick([{ fails: true, delay }, { never: true }, { status: 200, broken: true, delay }, { status: 200, text: "<", delay }, { status: 200, stuck: true, delay }]);
        if (w.chance(0.1)) return { status: w.pick([400, 403, 404, 429, 500]), body: {}, delay };
        if (method === "PUT") return { status: 200, body: { event_id: w.chance(0.9) ? "$w" + count : 5 }, delay };
        if (!isRoom(url)) return { status: 200, body: {}, delay };
        if (url.includes("m.room.name")) return { status: 200, body: { name: w.pick(["Commons", "x".repeat(70), " ", null]) }, delay };
        const chunk = Array.from({ length: w.below(6) }, () => event(w, w.chance(0.5)));
        const state = Array.from({ length: w.below(3) }, () => member(w.pick(["@bob:gocosmos.org", ME, "@" + w.below(30) + ":x", 4]), w.pick(["Bob", "", null, "Z\u0000y", 3])));
        return { status: 200, body: { start: w.pick(["s" + count, "", "a/b&c", null]), end: w.pick(["e" + count, "e" + count, null, ""]), chunk: w.chance(0.95) ? chunk : w.pick(ODD), state: w.chance(0.9) ? state : w.pick(ODD) }, delay };
    };
    let visible = true, awake = false;
    const boom = () => { if (w.chance(0.02)) throw new Error("boom"); };
    const it = side.watch(side.session(ADA), ROOM, { on: said(world, { lines: boom, state: boom, title: boom }), known: [[ME, "Ada"]], visible: () => visible, awake: () => awake });
    for (let n = 0; n < 40; n++) {
        const what = d.below(12);
        if (what < 5) await world.pass(d.pick([5, 500, 4000, 16000]) + d.below(300));
        else if (what === 5) visible = !visible;
        else if (what === 6) awake = !awake;
        else if (what === 7) it.poke();
        else if (what === 8) follow(world, "sent " + n, it.send(d.pick(WORDS)));
        else if (what === 9) follow(world, "picture " + n, it.sendPicture({ mxc: "mxc://a/b", type: "image/png", size: 5, width: d.below(3), height: d.below(3), name: "n.png" }, d.pick(WORDS)));
        else if (what === 10) follow(world, "joined " + n, it.join());
        else if (n > 34) it.stop();
        await world.settle();
        world.say("state is", it.state);
    }
    await world.pass(50000);
}, { seed: seed + 1, look: (side, world) => { lines += world.log.filter((l) => / lines /.test(l)).length; } });
check("rooms were heard", lines > 2000, String(lines));

done("rooms");
