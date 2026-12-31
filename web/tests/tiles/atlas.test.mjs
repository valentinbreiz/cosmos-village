// Atlas.cs and ChatBubbles.cs against engine/VillageAtlasProtection.js and engine/VillageChatBubbles.js
import fs from "node:fs";
import path from "node:path";
import { createHash } from "node:crypto";
import { check, clock, done, manifest, pass, port, same, site, SITE } from "../village.mjs";
const V = port(), A = V.Atlas, S = await site("engine/VillageAtlasProtection.js"), B = await site("engine/VillageChatBubbles.js");
const file = new Uint8Array(fs.readFileSync(path.join(SITE, "media/library-atlas.vtex.bin")));

// --- the atlas of the site, byte by byte ---
const png = S.decodeVillageAtlas(file), mine = A.DecodeVillageAtlas(file);
check("a Uint8Array", mine instanceof Uint8Array && mine.length === png.length && png.length === file.length - 20, `${mine.length} ${png.length}`);
let wrong = 0;
for (let i = 0; i < png.length; i++) if (png[i] !== mine[i]) wrong++;
check(`all ${png.length} bytes`, wrong === 0, wrong + " differ");
const sum = (bytes) => createHash("sha256").update(bytes).digest("hex");
same("sha256", sum(png), sum(mine));
check("what the manifest says of it", manifest().imageSha256 === sum(mine), manifest().imageSha256 + " " + sum(mine));
check("a PNG as large as the manifest says", Buffer.from(mine).readUInt32BE(16) === manifest().atlas.width && Buffer.from(mine).readUInt32BE(20) === manifest().atlas.height);
// Not at the start of its buffer
const shifted = new Uint8Array(file.length + 7);
shifted.set(file, 7);
same("a part of a buffer", sum(png), sum(A.DecodeVillageAtlas(shifted.subarray(7))));

// --- small ones, right or damaged: the same picture or the same words ---
function pack(body, { seed = 12345, length = body.length, sum = null, magic = "VLTEX001" } = {}) {
    const out = new Uint8Array(20 + body.length), view = new DataView(out.buffer);
    let state = seed, checksum = 2166136261;
    out.set(Buffer.from(magic));
    for (let i = 0; i < body.length; i++) {
        state ^= state << 13; state ^= state >>> 17; state ^= state << 5;
        out[20 + i] = body[i] ^ (state & 255);
        checksum = Math.imul(checksum ^ body[i], 16777619) >>> 0;
    }
    view.setUint32(8, length, true); view.setUint32(12, sum ?? checksum, true); view.setUint32(16, seed, true);
    return out;
}
const SIGNATURE = [137, 80, 78, 71, 13, 10, 26, 10], body = (n) => Uint8Array.from({ length: n }, (_, i) => SIGNATURE[i] ?? (i * 31 + n) & 255);
const words = (decode, bytes) => { try { return [...decode(bytes)]; } catch (error) { return "threw " + (error.message ?? error.Message); } };
let threw = new Set(), went = 0;
const both = (name, bytes) => {
    const js = words(S.decodeVillageAtlas, bytes);
    if (typeof js === "string") threw.add(js); else went++;
    same(name, js, words(A.DecodeVillageAtlas, bytes));
};
for (const n of [24, 25, 100, 4097]) for (const seed of [0, 1, 12345, 0x7fffffff, 0x80000000, 0xffffffff]) both(`pack ${n} ${seed}`, pack(body(n), { seed }));
for (const n of [0, 8, 23]) both("short " + n, pack(body(n)));
both("empty", new Uint8Array(0));
both("another file", pack(body(40), { magic: "VLTEX002" }));
for (const length of [0, 23, 39, 41, 2 ** 31, 2 ** 32 - 1]) both("length " + length, pack(body(40), { length }));
both("sum", pack(body(40), { sum: 1 }));
both("no PNG", pack(Uint8Array.from({ length: 40 }, () => 7)));
for (let i = 0; i < 60; i++) { const bytes = pack(body(40)); bytes[i] ^= 1; both("flipped " + i, bytes); }
check("each refusal was seen", threw.size === 3 && went > 20, [...threw].join(" | ") + " " + went);
// Too large, and right otherwise: a length that is that of the file
const huge = new Uint8Array(16 * 1024 * 1024 + 21);
huge.set(Buffer.from("VLTEX001"));
new DataView(huge.buffer).setUint32(8, huge.length - 20, true);
both("too large", huge);
// As large as it may be: refused for what it holds, not for its size
new DataView(huge.buffer).setUint32(8, huge.length - 21, true);
both("as large as may be", huge.subarray(0, huge.length - 1));

for (const url of ["a.vtex.bin", "a.vtex.bin?v=1", "a.vtex.bin#x", "a.vtex.bin?x.png", "a.png?a.vtex.bin", "a.vtex.binx", "a.VTEX.BIN", "", "?", null, undefined, "https://x/y.vtex.bin?a=1#b"]) same("packed " + url, S.isProtectedVillageAtlas(url), A.IsProtectedVillageAtlas(url));

// --- fetching it: the same questions, once each, the same addresses ---
const good = pack(body(64)), bad = pack(body(64), { sum: 2 });
async function fetches(one, some) {
    const said = [], blobs = [];
    const answers = { "ok.vtex.bin": () => ({ ok: true, status: 200, arrayBuffer: async () => good.buffer }), "bad.vtex.bin": () => ({ ok: true, status: 200, arrayBuffer: async () => bad.buffer }), "gone.vtex.bin": () => ({ ok: false, status: 404 }) };
    globalThis.fetch = async (...asked) => { said.push("fetch " + asked.join()); const key = asked[0].split("?")[0]; if (!answers[key]) throw new Error("no network"); return answers[key](); };
    globalThis.Blob = class { constructor(parts, options) { this.parts = parts; this.options = options; } };
    URL.createObjectURL = (blob) => { blobs.push(blob); return "blob:" + blobs.length; };
    const ask = async (name, what) => { try { const got = await what(); said.push([name, got instanceof Map ? Object.fromEntries(got) : got]); } catch (error) { said.push([name, "threw " + (error.message ?? error.Message)]); } };
    const get = (url) => () => { const task = one(url); return task.then ? task : globalThis.Transpose.toPromise(task); };
    const many = (urls) => () => { const task = some(urls); return task.then ? task : globalThis.Transpose.toPromise(task); };
    await ask("plain", get("a.png"));
    await Promise.all([ask("twice", get("ok.vtex.bin")), ask("at once", get("ok.vtex.bin"))]);
    await ask("again", get("ok.vtex.bin"));
    for (const url of ["gone.vtex.bin", "gone.vtex.bin", "bad.vtex.bin", "bad.vtex.bin", "far.vtex.bin", "far.vtex.bin"]) await ask(url, get(url));
    await ask("some", many(["b.png", "ok.vtex.bin", null, "b.png", "", undefined, "ok.vtex.bin?v=2", "c.png"]));
    await ask("none", many([]));
    await ask("one of them fails", many(["b.png", "gone.vtex.bin", "ok.vtex.bin"]));
    said.push(blobs.map((blob) => [blob.options, blob.parts.length, sum(blob.parts[0])]));
    return said;
}
const js = await fetches(S.resolveVillageImageUrl, S.resolveVillagePreviewImages), cs = await fetches(A.ResolveImageUrl, A.ResolvePreviewImages);
check("as many", js.length === cs.length && js.filter((line) => String(line).startsWith("fetch")).length === 9, js.map(String).join(" | "));
js.forEach((line, i) => same("fetching " + i, line, cs[i]));

// --- what is said over a head ---
const C = V.ChatBubbles, one = new Map(), two = new Map();
same("constants", [B.VILLAGE_BUBBLE_HOLD_MS, B.VILLAGE_BUBBLE_FADE_MS, B.VILLAGE_BUBBLE_STACK_LIMIT], [C.HoldMs, C.FadeMs, C.StackLimit]);
for (let n = 0; n < 3000; n++) {
    const who = "@" + (n % 700 < 200 ? n % 2 : n % 7), text = n % 97 === 0 ? undefined : n % 89 === 0 ? null : "words " + (n % 13), id = [undefined, "", "$" + (n % 6), "$" + n, null, "$" + ((n * 5) % 8)][n % 6];
    const a = B.enqueueVillageBubble(one, who, text, clock.now, id), b = C.Enqueue(two, who, text, clock.now, id);
    same("queue " + n, a, b);
    check("the queue that is kept", two.get(who) === b || (b.length === 0 && !two.has(who)));
    if (n % 50 === 0) { same("all " + n, one, two); one.delete("@3"); two.delete("@3"); }
    pass(11);
}
same("all of them", one, two);
for (const [first, again] of [["$1", "$1"], ["$1", "$2"], ["", ""], [undefined, undefined], [null, null]]) {
    const js = new Map(), cs = new Map();
    for (const id of [first, again, again]) same(`twice ${first} ${again}`, B.enqueueVillageBubble(js, "@a", "x", 1, id), C.Enqueue(cs, "@a", "x", 1, id));
    check("once for a message", js.get("@a").length === (first === "$1" ? (again === "$1" ? 1 : 2) : 3));
}
for (let age = -500; age < 9500; age += 7) same("alpha " + age, B.getVillageBubbleAlpha(age), C.Alpha(age));
for (const age of [7000, 7000.001, 8199.999, 8200, 8200.001, Infinity]) same("alpha " + age, B.getVillageBubbleAlpha(age), C.Alpha(age));
done("atlas, chat bubbles");
