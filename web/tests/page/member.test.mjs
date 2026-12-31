// A member, in a browser, with one fake server for both pages: comes in, walks, speaks, hears,
// sends and receives pictures, furnishes, paints, claims, builds, links rooms, carries things,
// meets animals, listens to the club, loses the connection and comes back.
//   node tests/page/member.test.mjs                ONLY=name: that scenario; SHOW=n: so many differences
import fs from "node:fs";
import path from "node:path";
import { begun, compare, DIRS, done, MINE, pair } from "./pair.mjs";

const ONLY = process.env.ONLY ?? "";
export const ME = "@ada:gocosmos.org", BOB = "@bob:gocosmos.org", CY = "@cy:gocosmos.org", DEE = "@dee:gocosmos.org";
const JPEG = "/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDAAgGBgcGBQgHBwcJCQgKDBQNDAsLDBkSEw8UHRofHh0aHBwgJC4nICIsIxwcKDcpLDAxNDQ0Hyc5PTgyPC4zNDL/wAALCAABAAEBAREA/8QAFAABAAAAAAAAAAAAAAAAAAAACf/EABQQAQAAAAAAAAAAAAAAAAAAAAD/2gAIAQEAAD8AVN//2Q==";
export const PLAN = {
    welcome: {
        rooms: { 1: { room: "!square:gocosmos.org", name: "Square" }, 5: { room: "!cafe:gocosmos.org", name: "Cafe" }, 2: { room: "!cafe:gocosmos.org", name: "" }, 6: { room: "!hall:gocosmos.org", name: "Hall" }, 3: { room: "!nowhere:gocosmos.org", name: "Lost" } },
        speech: true, furniture: { 1: { put: [["m1", "commerce.market-stall", 22, 27]], gone: ["533"] } },
        parcels: { 100715: BOB, 100716: CY }, houses: { 100715: ["buildings.house-medium", 67, 13] },
        paint: { 1: { ground: { "dirt-path": [22, 22, 4, 22, 23, 4] }, walls: {} } },
        music: { map: "5", now: { k: 3, id: "dQw4w9WgXcQ", title: "Song", by: BOB, seconds: 600, into: 1000 }, next: [{ k: 4, id: "aqz-KE-bpKQ", title: "Other", by: ME }] },
        film: { map: "6", now: { k: 1, id: "aqz-KE-bpKQ", title: "Film", by: CY, seconds: 900, into: 0 }, next: [], asked: [1, 2] },
        items: { lying: { 1: [["h1", "apple", 3, 27, 26], ["h2", "stick", 1, 24, 27], ["h3", "book", 1, 30, 28]] }, soil: { 1: [["s1", "sunflower", 28, 28, 0]] }, buried: [["1", 40, 26]], bag: { apple: 3, rope: 1, stick: 1, basketball: 1, binoculars: 1, "cap.red": 1, rod: 1, book: 1, worm: 5, "mushrooms.red": 1 }, on: { head: "beanie" } },
        body: { food: 40, hearts: 7, done: { dig: 12, fish: 3 } }, animals: { now: 1798624800, acts: {}, fed: {} },
    },
    people: { 1: [{ id: BOB, x: 28, y: 25, f: 1, w: { hand: "shovel", head: "cap.blue" } }, { id: CY, x: 23, y: 24, f: 2, s: null, z: 40 }], 5: [{ id: CY, x: 12, y: 9, f: 0, g: true }], 6: [] },
    indoors: { 5: [DEE, CY], 6: [BOB] },
    answers: { choices: { rooms: [{ room: "!square:gocosmos.org", name: "Square", under: "Cosmos" }, { room: "!cafe:gocosmos.org", name: "Cafe", under: "Cosmos" }, { room: "!new:gocosmos.org", name: "New", under: "Other" }, { room: "!bare:gocosmos.org", name: "Bare" }] }, video: { title: "A  video\u202e of cats", picture: JPEG } },
};
const js = JSON.stringify;
fs.writeFileSync(path.join(MINE, "plan.json"), js(PLAN));

async function scenario(name, plan, options, play) {
    if (!name.includes(ONLY)) return;
    const both = await pair(DIRS, plan, options);
    const it = {
        ...both, both,
        tell: (message) => both.run(`void line.tell(${js(message)})`),
        write: (room, who, content) => both.run(`void (world.write(${js(room)}, ${js(who)}, ${js(content)}), line.tell({ t: "said", id: ${js(who)} }))`),
        put: async (x, y) => { await both.run(`void cosmosVillage.engine.put(${x}, ${y})`); await both.step(12); },
        go: async (map) => { await both.run(`void Promise.resolve(cosmosVillage.engine.setMap(${js(map)}))`); for (let n = 0; n < 20; n++) { await both.step(1); await both.quiet(); } await both.step(40); await both.quiet(); },
        /** The tile the player is put on, clicked: the middle of the page when no edge of the map is near. */
        at: async (x, y) => { await it.put(x, y); await both.click([640, 400]); await both.step(3); },
        /** Clicks over the canvas until the state says that: indoors the player is not in the middle of the page. Whether it did. */
        async until(said, label) {
            for (let y = 130; y < 640; y += 42) for (let x = 210; x < 960; x += 50) {
                await both.click([x, y]); await both.step(3);
                const [a, b] = await both.run(`!!(${said})`); compare(name + ": found, " + label, { found: a }, { found: b });
                if (a) return true;
            }
            console.log("NOT FOUND:", label);
            return false;
        },
        same: (label, more) => both.same(name + ": " + label, more),
    };
    try {
        await begun(both, options);
        await play(it);
        const [a, b] = both.errors();
        compare(name + " errors", { errors: a }, { errors: b });
        if (b.length) console.log(name, "errors of the C#:", b.slice(0, 5));
        console.log(name, "played" + (both.missed.length ? "; nothing there to click: " + both.missed.join(" ") : ""));
    } finally { await both.close(); }
}
const chat = { session: "chat" };
/** What ran is told before the page starts again: it is forgotten with it. */
const both_cover = (it) => it.cover();

await scenario("room", PLAN, chat, async (it) => {
    await it.same("started", { frames: 20 });
    await it.pictures("member");
    for (const [key, hold] of [["ArrowRight", 30], ["ArrowDown", 30], ["ArrowLeft", 50], ["ArrowUp", 20]]) { await it.key(key, { hold }); await it.same("walks " + key); }
    // The others
    for (const message of [
        { t: "move", id: BOB, x: 28.25, y: 25, f: 2 }, { t: "join", id: DEE, x: 25, y: 27, f: 3, s: ["558", 1] }, { t: "wears", id: BOB, on: { hand: "rod" } }, { t: "small", id: BOB, for: 30 }, { t: "ghost", id: CY, is: true }, { t: "ghost", id: CY, is: false },
        { t: "did", id: BOB, do: "dig", key: "shovel", to: [[29, 26]] }, { t: "did", id: BOB, do: "fish", key: "rod", to: [[29, 26]] }, { t: "done", id: BOB, got: { "fish.raw": 1 } }, { t: "did", id: BOB, do: "eat", key: "apple", got: { worm: 1 } },
        { t: "did", id: "@none:x", do: "eat", key: "apple" }, { t: "did", id: BOB, do: "fill", key: "bucket", piece: "553" }, { t: "thrown", map: "1", id: "h9", key: "basketball", from: [28, 25], to: [31, 27], ms: 700, by: BOB }, { t: "thrown", map: "1", id: "h8", key: "apple", from: [28, 25], to: [26, 27], ms: 300 },
        { t: "lying", map: "1", put: [["h9", "basketball", 1, 31, 27]], gone: [], by: BOB }, { t: "lying", map: "1", put: [], gone: ["h2"], by: null }, { t: "lying", map: "5", put: [["h7", "book", 1, 9, 9]], by: BOB },
        { t: "tells", id: BOB, text: "Once upon a time there was a kernel." }, { t: "tells", id: ME, text: "The end." }, { t: "used", id: BOB, piece: "553" }, { t: "used", id: BOB, piece: "none" }, { t: "used", id: "@none:x", piece: "553" },
        { t: "says", map: "1", piece: "553", text: "Splash." }, { t: "says", map: "1", piece: "553", text: "Hum.", who: BOB }, { t: "says", map: "5", piece: "2263", text: "Not here." }, { t: "says", map: "1", piece: "none", text: "Nothing." },
        { t: "level", id: BOB, skill: "dig", level: 4 }, { t: "level", id: ME, skill: "fish", level: 2 }, { t: "level", id: ME, skill: "none", level: 2 }, { t: "level", id: "@none:x", skill: "dig", level: 2 },
        { t: "tended", id: BOB, animal: "butterfly-2", do: "feed", key: "flower.pink", says: "Flap." }, { t: "tended", id: "@none:x", animal: "butterfly-2", do: "pet" }, { t: "tended", id: BOB, animal: "none", do: "pet", says: "?" },
        { t: "animals", map: "1", now: 1798624900, acts: {}, fed: { "butterfly-1": 1798624890 } }, { t: "soil", map: "1", put: [["s2", null, 27, 28, 0], ["s1", "sunflower", 28, 28, 1]], gone: [] }, { t: "buried", at: [["1", 30, 26]] }, { t: "buried", at: null },
        { t: "body", food: 0, hearts: 3, done: {} }, { t: "body", food: 0, hearts: 0, done: {} }, { t: "body", food: 30, hearts: 1, done: { cook: 2 } },
        { t: "indoors", indoors: { 5: [DEE] } }, { t: "indoors", indoors: {} }, { t: "leave", id: DEE }, { t: "furniture", map: "1", put: [["m2", "furniture.park-bench", 24, 22]] }, { t: "furniture", map: "1", gone: ["m2", "nothing"] }, { t: "furniture", map: "nowhere", put: [] },
        { t: "painted", map: "1", ground: { grass: [22, 22, 2] }, walls: {} }, { t: "painted", map: "none" }, { t: "stand" }, { t: "lost" }, { t: "nothing at all" },
    ]) { await it.tell(message); await it.step(4); await it.same("told " + js(message).slice(0, 70), { frames: 12 }); }
    // The room
    const S = "!square:gocosmos.org";
    await it.write(S, BOB, "Hello there"); await it.same("a line of Bob");
    await it.write(S, DEE, "I am not on the map, https://www.youtube.com/watch?v=dQw4w9WgXcQ&t=1m3s look"); await it.run("test.seen()"); await it.same("a ghost and a video", { frames: 30 });
    await it.write(S, BOB, { msgtype: "m.emote", body: "dances" }); await it.same("an emote");
    await it.write(S, BOB, { msgtype: "m.text", body: "> <@ada> old\n\nan answer <b>not html</b> \u202e\u0007", "m.relates_to": { "m.in_reply_to": { event_id: "$1" } } }); await it.same("an answer with marks");
    await it.write(S, BOB, { msgtype: "m.image", body: "photo.png", url: "mxc://gocosmos.org/photo", info: { w: 640, h: 480, mimetype: "image/png" } }); await it.run("test.seen()"); await it.same("a picture", { frames: 30 });
    await it.write(S, BOB, { msgtype: "m.image", body: "see https://example.org/x this", filename: "cat.gif", url: "mxc://gocosmos.org/gifcat", info: { mimetype: "image/gif" } }); await it.run("test.seen()"); await it.same("a GIF with words", { frames: 30 });
    await it.write(S, DEE, { msgtype: "m.image", body: "gone.png", url: "mxc://gocosmos.org/missing1", info: { w: 10, h: 2000 } }); await it.run("test.seen()"); await it.same("one that does not come", { frames: 20 });
    await it.write(S, DEE, { msgtype: "m.image", body: "words https://example.org/y", filename: "gone2.png", url: "mxc://gocosmos.org/missing2", info: {} }); await it.run("test.seen()"); await it.same("one with words that does not come", { frames: 20 });
    await it.write(S, BOB, { msgtype: "m.video", body: "https://tenor.example/x", url: "mxc://gocosmos.org/film1", info: { w: 100, h: 80, "fi.mau.gif": true, mimetype: "video/mp4" } }); await it.run("test.seen()"); await it.same("a film of the wrong kind", { frames: 20 });
    await it.write(S, BOB, { msgtype: "m.file", body: "notes.txt" }); await it.write(S, CY, "https://youtu.be/aqz-KE-bpKQ and https://youtube.com/shorts/abcdefghijk"); await it.run("test.seen()"); await it.same("a file and a second video", { frames: 20 });
    await it.write(S, BOB, { msgtype: "m.video", body: "https://tenor.example/x", filename: "dance.mp4", url: "mxc://gocosmos.org/film2", info: { w: 480, h: 320, "fi.mau.gif": true, mimetype: "video/mp4" } }); await it.run("test.seen()"); await it.same("a film", { frames: 60 });
    await it.write(S, DEE, { msgtype: "m.image", body: "", filename: "", url: "mxc://gocosmos.org/broken", info: {} }); await it.write(S, BOB, { msgtype: "m.image", body: "broken.png", url: "mxc://gocosmos.org/broken", info: { w: 5, h: 5 } }); await it.run("test.seen()"); await it.same("no picture under its name", { frames: 30 });
    await it.write(S, BOB, { msgtype: "m.video", body: "https://tenor.example/y", filename: "bad.mp4", url: "mxc://gocosmos.org/filmbad", info: { "fi.mau.gif": true, mimetype: "video/mp4" } }); await it.run("test.seen()"); await it.same("no film under its name", { frames: 30 });
    await it.write(S, BOB, "https://youtube.com/shorts/abcdefghijk"); await it.run("test.seen()"); await it.same("a short", { frames: 20 }); await it.run(`void [...document.querySelectorAll(".village-chat-video")].at(-1).click()`); await it.same("a short plays", { frames: 5 }); await it.click(".village-video button"); await it.same("a short closed");
    await it.pictures("member-room");
    const large = async (n) => it.run(`void document.querySelectorAll(".village-chat-picture")[${n}].click()`), last = (await it.run(`document.querySelectorAll(".village-chat-picture").length - 1`))[0];
    await it.write(S, BOB, { msgtype: "m.image", body: "half.png", url: "mxc://gocosmos.org/half", info: { w: 3000, h: 2000 } }); await it.run("test.seen()"); await it.step(30); await it.same("a large one"); await large(last + 1); await it.step(2); await it.same("its small one large"); await it.step(30); await it.same("which does not come whole"); await it.key("ArrowRight", { hold: 5 }); await it.same("a key over it"); await it.key("Escape"); await it.same("closed again");
    for (let n = 0; n <= last; n++) { await large(n); await it.step(2); await it.same("large " + n); if (n % 2) await it.step(30); await it.same("large, later " + n); await it.click([20, 20]); await it.step(40); await it.same("closed " + n); }
    await it.click(".village-chat-picture"); await it.same("a picture large", { frames: 5 });
    await it.key("ArrowRight", { hold: 10 }); await it.same("keys under a large picture"); await it.key("Escape"); await it.same("closed by Escape");
    await it.run(`void document.querySelectorAll(".village-chat-picture")[1]?.scrollIntoView()`); await it.run(`void document.querySelectorAll(".village-chat-picture")[1]?.click()`); await it.same("the GIF large", { frames: 5 }); await it.click([20, 20]); await it.same("closed by a click");
    await it.run(`void document.querySelector(".village-chat-video")?.click()`); await it.same("a video plays", { frames: 5 });
    await it.run(`void [...document.querySelectorAll(".village-chat-video")].at(-1)?.click()`); await it.same("the other one, tall or not", { frames: 5 });
    await it.go("5"); await it.same("another room, the video goes on", { frames: 10 });
    await it.write("!cafe:gocosmos.org", CY, "in the cafe"); await it.same("a line of the cafe");
    await it.click(".village-video button"); await it.same("the video closed", { frames: 5 });
    await it.go("3"); await it.same("a room that cannot be read", { frames: 10 });
    await it.go("4"); await it.same("a map without a room", { frames: 10 });
    await it.run(`void (world.outside = new Set(["!hall:gocosmos.org"]))`); await it.go("6"); await it.same("outside of a room", { frames: 10 });
    await it.click("#village-chat-join"); await it.same("joined", { frames: 10 });
    await it.go("1"); await it.same("back in the square", { frames: 10 });
    // Writing
    await it.key("Enter"); await it.same("Enter starts a line"); await it.type("Hello from Ada"); await it.same("typed"); await it.key("Enter", { text: "\r" }); await it.same("sent", { frames: 10 });
    await it.type("   "); await it.key("Enter", { text: "\r" }); await it.same("nothing but spaces");
    for (const status of [403, 429, 500, 404]) { await it.run(`void (world.sendStatus = ${status}, document.getElementById("village-chat-input").value = "try ${status}")`); await it.click("#village-chat-send"); await it.same("not sent, " + status, { frames: 5 }); }
    await it.run("void (world.sendStatus = 0)"); await it.click("#village-chat-send"); await it.same("sent at last", { frames: 5 });
    // Pictures pasted
    for (const [label, files, words] of [["words", [], "just words"], ["a text file", [["a.txt", "text/plain"]], ""], ["a picture", [["shot.png", "image/png"]], ""], ["two", [["one.png", "image/png"], ["two.jpg", "image/jpeg"]], "https://example.org/one.png"], ["beside words", [["cells.png", "image/png"]], "a\tb of a table"], ["no picture under its name", [["bad.png", "image/png"]], ""], ["another", [["last \u202ename.webp", "image/webp"]], ""]]) {
        const [a, b] = await it.run(`test.paste(${js(files)}, ${js(words)})`); compare("paste taken: " + label, { taken: a }, { taken: b }); await it.quiet(); await it.same("pasted " + label, { frames: 5 });
    }
    await it.click("#village-chat-held-drop"); await it.same("taken off");
    await it.run(`test.paste([["shot.png", "image/png"]])`); await it.quiet(); await it.type("Look at this"); await it.key("Enter", { text: "\r" }); await it.same("a picture sent", { frames: 20 });
    await it.run(`void (world.most = 10)`); await it.run(`test.paste([["big.png", "image/png"]])`); await it.quiet(); await it.click("#village-chat-send"); await it.same("too large", { frames: 10 });
    await it.run(`void (world.most = 5 << 20, world.failing.add("/upload"), world.uploadStatus = 403)`); await it.click("#village-chat-send"); await it.same("refused", { frames: 10 });
    await it.run(`void (world.failing.clear(), world.late = 400)`); await it.click("#village-chat-send"); await it.step(5); await it.same("on its way"); await it.run(`test.paste([["second.png", "image/png"]])`); await it.same("busy"); await it.click("#village-chat-held-drop"); await it.step(80); await it.same("stopped", { frames: 10 });
    await it.run("void (world.late = 0, world.failing.clear(), world.sendStatus = 500)"); await it.run(`test.paste([["twice.png", "image/png"]])`); await it.click("#village-chat-send"); await it.step(30); await it.same("handed over, and the line refused", { frames: 5 }); await it.run("void (world.sendStatus = 0)"); await it.click("#village-chat-send"); await it.step(30); await it.same("not handed over again", { frames: 5 });
    await it.run("void (world.late = 0)");
    await it.write(S, BOB, { msgtype: "m.image", body: "late.png", url: "mxc://gocosmos.org/late", info: { w: 64, h: 64 } }); await it.run("test.seen()"); await it.go("4"); await it.same("left before its picture came", { frames: 30 }); await it.go("1");
    await it.run("document.querySelector('.village-chat-picture')?.click()"); await it.run("document.querySelectorAll('.village-chat-picture')[1]?.click()"); await it.same("a second one while one is large"); await it.key("Escape");
    await it.run(`document.activeElement.blur()`); await it.click("#village-chat-input"); await it.same("in the box"); await it.key("Escape"); await it.same("and out by Escape");
    // Aloud
    await it.click("#village-speech"); await it.same("no longer aloud"); await it.write(S, BOB, "unheard"); await it.same("a line not said"); await it.click("#village-speech"); await it.same("aloud again");
    await it.write(S, BOB, "heard"); await it.step(10); await it.same("a line said");
    await it.run(`void (() => { const wav = new Uint8Array(20); wav[3] = 1; line.tell(wav.buffer); wav[3] = 2; line.tell(wav.buffer); line.tell({ t: "spoken", n: 3 }); })()`); await it.same("its sound", { frames: 40 });
    for (let n = 0; n < 5; n++) await it.run(`void world.write("${S}", "${n % 2 ? BOB : DEE}", "quick ${n}")`); await it.tell({ t: "said", id: BOB }); await it.same("five at once", { frames: 60 });
    for (let n = 0; n < 45; n++) await it.run(`void world.write("${S}", "${BOB}", "many ${n}")`); await it.tell({ t: "said", id: BOB }); await it.same("more than the log keeps", { frames: 20 });
    await it.step(500, 100); await it.same("a while later", { frames: 5 });
});

await scenario("land", PLAN, chat, async (it) => {
    await it.same("started");
    const places = { "Parcel 1, free": [58, 16], "Bob's house": [70, 15], "Parcel 3, of Cy": [82, 16], "a ground of the village": [22, 34] };
    const buttons = ["#village-place-claim", "#village-place-free", "#village-place-raze", "#village-place-keep"];
    for (const [label, [x, y]] of Object.entries(places)) { await it.at(x, y); await it.same("click " + label, { frames: 10 }); }
    await it.run(`void (line.refuses.claim = "taken")`); await it.at(58, 16); await it.click(buttons[0]); await it.same("claim refused", { frames: 5 });
    await it.run(`void (line.refuses.claim = "what")`); await it.click(buttons[0]); await it.same("claim refused otherwise", { frames: 5 });
    await it.run(`void (line.refuses = {}, line.slow = 300)`); await it.click(buttons[0]); await it.step(3); await it.same("asking"); await it.step(30); await it.same("claimed", { frames: 5 }); await it.run("void (line.slow = 20)");
    await it.at(82, 16); await it.same("another while one has one"); await it.at(110, 16); await it.same("a free one while one has one");
    // Building
    await it.put(58, 22); await it.click("#village-build-open"); await it.same("the panel", { frames: 10 }); await it.pictures("member-build");
    for (const tool of ["Pan", "Furnish", "Move", "Erase", "Paint", "Walls"]) { await it.run(`void document.querySelector('#village-build [data-tool="${tool}"]')?.click()`); await it.same("tool " + tool); }
    const kinds = (await it.run(`[...document.getElementById("village-build-kind").options].map((one) => one.value)`))[0];
    for (const kind of kinds) { await it.run(`void (() => { const one = document.getElementById("village-build-kind"); one.value = ${js(kind)}; one.dispatchEvent(new Event("input", { bubbles: true })); one.dispatchEvent(new Event("change", { bubbles: true })); })()`); await it.same("kind " + kind, { frames: 1 }); }
    await it.click('#village-build [data-tool="Pan"]');
    const choose = async (n) => it.run(`void document.querySelectorAll("#village-build-items button")[${n}]?.click()`);
    for (const word of ["bench", "house", "zzz", ""]) { await it.run(`void (() => { const one = document.getElementById("village-build-search"); one.value = ${js(word)}; one.dispatchEvent(new Event("input", { bubbles: true })); })()`); await it.same("search " + word); await choose(0); await it.same("chosen of " + word); await it.click([700, 460]); await it.step(5); await it.same("placed of " + word, { frames: 5 }); }
    for (const why of ["taken", "refused", "way", "unreachable"]) { await it.run(`void (line.refuses.furnish = ${js(why)})`); await it.click([560, 460]); await it.same("not placed, " + why, { frames: 5 }); }
    await it.run("void (line.refuses = {})");
    for (const tool of ["Move", "Erase"]) { await it.run(`void document.querySelector('#village-build [data-tool="${tool}"]')?.click()`); for (const at of [[700, 460], [620, 300], [560, 460]]) { await it.click(at); await it.same(`${tool} at ${at}`, { frames: 4 }); } }
    await it.run("document.activeElement.blur()"); const [refusing, refusedToo] = await it.run(`test.paste([["over.png", "image/png"]])`); compare("a paste while one builds", { taken: refusing }, { taken: refusedToo }); await it.run("document.getElementById('village-build-search').focus()"); await it.run(`test.paste([["over.png", "image/png"]])`); await it.same("pasted in the search");
    await it.put(58, 16);
    for (const tool of ["Paint", "Walls"]) {
        await it.run(`void document.querySelector('#village-build [data-tool="${tool}"]')?.click()`); await choose(1); await it.same(tool + " with the second");
        for (const at of [[600, 500], [660, 500]]) { await it.click(at); await it.same(`${tool} at ${at}`, { frames: 4 }); }
        await Promise.all(it.sides.map(async ({ page }) => { for (const [type, x, y] of [["mousePressed", 560, 520], ["mouseMoved", 620, 540], ["mouseMoved", 700, 560], ["mouseReleased", 700, 560]]) await page.send("Input.dispatchMouseEvent", { type, x, y, button: "left", buttons: 1, clickCount: 1 }); }));
        await it.same(tool + " in a stroke", { frames: 6 });
        await it.tell({ t: "painted", map: "1", ground: { "tall-grass": [56, 24, 3] }, walls: {} }); await it.same(tool + " while somebody paints");
    }
    await it.run(`void document.querySelector('#village-build [data-tool="Erase"]').click()`); for (const at of [[600, 500], [660, 500], [640, 540]]) { await it.click(at); await it.same("a wall taken away at " + at, { frames: 5 }); }
    await it.run(`void (line.refuses.paint = "theirs")`); await it.run(`void document.querySelector('#village-build [data-tool="Paint"]').click()`); await choose(3); await it.click([600, 460]); await it.same("not painted", { frames: 5 }); await it.run("void (line.refuses = {})");
    await it.key("Escape"); await it.key("Escape"); await it.same("Escape in the panel"); await it.click("#village-build-close"); await it.same("the panel closed", { frames: 5 });
    // A house: asked once what stands there may go
    await it.run(`void (line.counts = { count: 3, walls: true })`); await it.put(59, 22); await it.click("#village-build-open");
    await it.run(`void (() => { const one = document.getElementById("village-build-kind"); one.value = [...one.options].find((o) => /ouse/.test(o.textContent))?.value ?? ""; one.dispatchEvent(new Event("input", { bubbles: true })); one.dispatchEvent(new Event("change", { bubbles: true })); })()`); await choose(0); await it.same("a house chosen");
    await it.put(58, 16); await it.click([640, 400]); await it.same("a house asked for", { frames: 5 }); await it.click("#village-build-sure button"); await it.same("and sure", { frames: 5 });
    await it.run("void (line.counts = null)"); await it.click([640, 400]); await it.same("built", { frames: 10 }); await it.click("#village-build-close");
    await it.tell({ t: "houses", houses: { 100714: ["buildings.house-medium", 55, 13], 100715: ["buildings.house-medium.brown", 67, 13] } }); await it.same("both stand", { frames: 10 });
    await it.put(58, 22); await it.at(60, 14); await it.same("one's own house", { frames: 5 }); await it.pictures("member-house");
    await it.click("#village-place-enter"); await it.step(90); await it.same("inside", { frames: 10 }); await it.go("h100714"); await it.same("inside one's own", { frames: 10 });
    await it.click("#village-build-open"); await it.same("furnishing it"); await it.click("#village-build-close");
    await it.go("h100715"); await it.same("inside Bob's", { frames: 10 }); await it.go("h100720"); await it.same("where no house stands", { frames: 10 });
    await it.go("h100714"); await it.tell({ t: "houses", houses: {} }); await it.step(90); await it.same("taken down with one in it", { frames: 10 });
    await it.tell({ t: "houses", houses: { 100714: ["buildings.house-medium", 55, 13] } }); await it.put(58, 22); await it.at(60, 14); await it.same("stands again");
    await it.click("#village-place-free"); await it.same("give back a house that stands?"); await it.click("#village-place-keep"); await it.same("no");
    for (const button of ["#village-place-raze", "#village-place-keep", "#village-place-raze", "#village-place-raze", "#village-place-free", "#village-place-keep", "#village-place-free", "#village-place-free"]) { await it.click(button); await it.same("press " + button, { frames: 5 }); }
    // A manager
    await it.tell({ t: "manager" }); await it.same("a manager"); await it.at(82, 16); await it.same("may free it"); await it.click(buttons[1]); await it.same("sure?"); await it.click(buttons[1]); await it.same("freed", { frames: 5 });
    await it.at(8, 15); await it.same("the Town Hall"); await it.click("#village-place-link"); await it.same("its room", { frames: 5 });
    await it.run(`void (document.getElementById("village-link-room").value = "!new:gocosmos.org")`); await it.click("#village-link-save"); await it.same("linked", { frames: 5 });
    await it.click("#village-place-link"); await it.step(5); await it.run(`void (line.refuses.link = "unknown", document.getElementById("village-link-room").value = "")`); await it.click("#village-link-save"); await it.same("not linked", { frames: 5 });
    await it.run("void (line.refuses = {})"); await it.click("#village-link-save"); await it.same("none linked", { frames: 5 }); await it.click("#village-place-link"); await it.step(5); await it.click("#village-link-cancel"); await it.same("cancelled");
    await it.run(`void (line.refuses.choices = "refused")`); await it.click("#village-place-link"); await it.same("no rooms to choose", { frames: 5 }); await it.run("void document.getElementById('village-link-room').focus()"); await it.key("Escape"); await it.same("left by Escape");
    await it.run("void (line.refuses = {})"); await it.at(44, 15); await it.until("cosmosVillage.view.building === '7'", "the Voice Lounge"); await it.same("the Voice Lounge"); await it.click("#village-place-link"); await it.same("a room that is no longer offered", { frames: 5 }); await it.key("Escape"); await it.same("left by Escape, from the list"); await it.until("cosmosVillage.view.building === '7'", "the Voice Lounge again"); await it.click("#village-place-link"); await it.step(5); await it.click("#village-link-save"); await it.same("the same again: nothing to ask", { frames: 5 });
    await it.click("#village-place-link"); await it.step(5); await it.run("void (line.slow = 300)"); await it.run(`void (document.getElementById("village-link-room").value = "")`); await it.click("#village-link-save"); await it.run("document.getElementById('village-link').requestSubmit()"); await it.same("asked once"); await it.click("#village-link-cancel"); await it.step(30); await it.same("cancelled while asking"); await it.run("void (line.slow = 20)");
    await it.run("void (line.slow = 300)"); await it.click("#village-place-link"); await it.step(3); await it.at(58, 22); await it.step(30); await it.same("another place meanwhile"); await it.run("void (line.slow = 20)");
    await it.tell({ t: "rooms", rooms: { 1: { room: "!cafe:gocosmos.org", name: "Cafe" } } }); await it.same("the square has another room", { frames: 10 });
    await it.tell({ t: "parcels", parcels: { 100715: BOB } }); await it.tell({ t: "houses", houses: { 100715: ["buildings.house-medium", 67, 13], 100717: ["buildings.house-medium", 97, 13] } }); await it.at(100, 15); await it.until("cosmosVillage.view.building === 'house-100717'", "an empty house"); await it.same("an empty house one may claim", { frames: 5 });
    await it.at(70, 15); await it.until("cosmosVillage.view.building === 'house-100715'", "Bob's, for a manager"); await it.click("#village-place-free"); await it.same("free it, with its house?"); await it.click("#village-place-keep"); await it.click("#village-place-raze"); await it.same("take down that of another?");
    await it.tell({ t: "parcels", parcels: { 100714: BOB, 100715: ME, 100725: DEE } }); await it.same("parcels change hands", { frames: 10 });
});

await scenario("things", PLAN, chat, async (it) => {
    await it.same("started");
    await it.key("i"); await it.same("the bag", { frames: 10 }); await it.pictures("member-bag");
    const things = (await it.run(`[...document.querySelectorAll("#village-bag [data-thing]")].map((one) => one.dataset.thing)`))[0] ?? [];
    for (const key of things) {
        await it.click("#village-bag-thing:" + key); await it.same("chosen " + key);
        await it.click("#village-bag-use");
        if (process.env.TRACE === key) {
            await it.quiet(); await it.step(19); await it.quiet();
            const [a, b] = await it.run("test.drawing()"), at = a.findIndex((one, n) => one !== b[n]);
            console.log("calls", a.length, b.length, "first that differs", at); for (let n = 0, told = 0; n < a.length && told < 12; n++) if (a[n] !== b[n]) { told++; console.log(n, a.slice(Math.max(0, n - 2), n).join(" "), "\n   js", a[n], "\n   cs", b[n]); }
            return;
        }
        await it.same("used " + key, { frames: 20 }); await it.click("#village-bag-hold"); await it.same("held " + key, { frames: 20 });
        await it.click("#village-deed"); await it.same("done with " + key, { frames: 40 });
        await it.key("f"); await it.same("by its key", { frames: 60 });
    }
    const first = async (where) => it.click("#village-bag-thing:" + (await it.run(`document.querySelector('${where} [data-thing]')?.dataset.thing`))[0]);
    await first("#village-bag"); await it.click("#village-bag-lay"); await it.same("laid down", { frames: 10 }); await first("#village-bag-things"); await it.click("#village-bag-every"); await it.same("all laid down", { frames: 10 });
    await it.key("Escape"); await it.same("the bag closed");
    for (let n = 0; n < 4; n++) { await it.key("e"); await it.same("picked up " + n, { frames: 40 }); }
    for (const why of ["full", "gone", "what"]) { await it.run(`void (line.refuses.item = ${js(why)})`); await it.put(27, 26.5); await it.key("e"); await it.same("not picked up, " + why, { frames: 10 }); }
    await it.run("void (line.refuses = {})");
    await it.tell({ t: "lying", map: "1", put: [["h5", "donut", 2, 26, 30], ["h6", "key", 1, 32, 30]], gone: [] }); await it.at(26, 30); await it.same("a heap clicked", { frames: 40 });
    await it.put(31, 30.5); await it.step(20); for (const x of [650, 670, 690, 710, 730]) { await it.click([x, 400]); await it.same("beside it " + x, { frames: 30 }); }
    // What one is
    await it.click("#village-you-open"); await it.same("how one is", { frames: 5 }); await it.key("i"); await it.same("one at a time"); await it.click("#village-build-open"); await it.same("and none while one builds"); await it.click("#village-build-close"); await it.same("closed");
    await it.tell({ t: "bag", bag: { apple: 1 }, on: { hand: "binoculars" } }); await it.same("binoculars", { frames: 60 }); await it.go("5"); await it.same("inside with them", { frames: 60 }); await it.go("1"); await it.same("and out", { frames: 60 }); await it.tell({ t: "bag", bag: {}, on: {}, feels: { fast: 30, small: 20 } }); await it.same("put away", { frames: 60 });
    // Pieces
    for (const [label, x, y] of [["bench", 29.5, 24.5], ["fountain", 26, 21], ["planter", 18.5, 25.5], ["stall", 29, 31.5], ["their own tile", 26, 27]]) {
        await it.at(x, y); await it.same("click the " + label, { frames: 5 });
        await it.click("#village-object-use"); await it.same("use the " + label, { frames: 60 }); await it.click("#village-object-move"); await it.same("carry the " + label, { frames: 5 }); await it.click([700, 470]); await it.same("put the " + label, { frames: 10 }); await it.click("#village-hand-cancel"); await it.same("let go of the " + label);
    }
    await it.at(29.5, 24.5); await it.click("#village-object-use"); await it.step(60); await it.same("seated"); await it.tell({ t: "stand" }); await it.same("stood up"); await it.run(`void (line.refuses.sit = "taken")`); await it.at(29.5, 24.5); await it.click("#village-object-use"); await it.same("no seat", { frames: 60 }); await it.run("void (line.refuses = {})");
    await it.at(18.5, 25.5); await it.click("#village-object-delete"); await it.same("removed?", { frames: 5 }); await it.click("#village-object-delete"); await it.same("removed", { frames: 5 });
    // Digging, where one stands, and what came of it over the head
    await it.tell({ t: "bag", bag: {}, on: { hand: "shovel" } }); await it.put(22, 32); await it.key("f"); await it.same("digs", { frames: 60 }); await it.step(120); await it.same("and found a worm", { frames: 20 });
    // Pieces that are not the player's to move
    await it.at(140, 25); await it.until("cosmosVillage.view.object?.piece", "a rooted piece"); await it.same("the signpost of the forest", { frames: 5 });
    await it.go("7"); await it.same("the castle", { frames: 10 }); await it.until("cosmosVillage.view.object?.piece", "a piece of the castle"); await it.same("a piece of the castle"); const stands = (await it.run(`cosmosVillage.scene.maps.find((map) => map.id === "7").decorations.filter((one) => one.blocksMovement === false || one.zIndex === 0).slice(0, 3).map((one) => [one.x + 0.5, one.y + 0.5])`))[0];
    for (const [x, y] of stands) { await it.at(x, y); await it.same(`a piece of the castle at ${x},${y}`, { frames: 5 }); }
    await it.go("1"); for (const [label, x, y] of [["a tree", 3, 5], ["a tree", 8, 5]]) { await it.at(x, y); await it.same(label, { frames: 5 }); for (const at of [[640, 380], [620, 400], [660, 400]]) { await it.click(at); await it.same(label + " " + at); } }
    await it.tell({ t: "furniture", map: "1", put: [["m5", "furniture.park-bench", 70, 17], ["m6", "furniture.park-bench", 82, 16]] }); await it.at(82.5, 16.5); await it.same("a piece on Cy's parcel", { frames: 5 });
    await it.tell({ t: "furniture", map: "h100715", put: [["m7", "furniture.park-bench", 10, 9]] }); await it.go("h100715"); await it.until("cosmosVillage.view.object?.piece", "a piece in Bob's house"); await it.same("a piece in Bob's house", { frames: 5 }); await it.tell({ t: "parcels", parcels: { 100716: CY } }); await it.until("cosmosVillage.view.object?.piece", "a piece in an empty house"); await it.same("in an empty house", { frames: 5 }); await it.go("1");
    // Animals, wherever they are at that hour
    const likes = (await it.run(`[...new Set(Object.values(cosmosVillage.scene.animals.kinds).flatMap((kind) => kind.likes))]`))[0];
    await it.run(`void (line.mine = { bag: ${js(Object.fromEntries(likes.map((key) => [key, 9])))}, on: {} })`); await it.tell({ t: "bag", bag: Object.fromEntries(likes.map((key) => [key, 9])), on: {} });
    await it.tell({ t: "animals", mine: Object.fromEntries((await it.run(`cosmosVillage.scene.animals.animals.map((one) => one.id)`))[0].map((id) => [id, 9])) });
    const animals = (await it.run(`cosmosVillage.scene.animals.animals.filter((one) => one.map === "1").filter((one, n, all) => all.findIndex((other) => other.kind === one.kind) === n).map((one) => one.id)`))[0];
    let refused = false;
    const pressed = [];
    for (const id of animals) {
        const [at, other] = await it.run(`(() => { const A = cosmosVillage.animals, one = (A.animalOf ?? A.AnimalOf)(${js(id)}), seen = one && (A.look ?? A.Look)(one); return seen ? [seen.x ?? seen.X, seen.y ?? seen.Y] : null; })()`);
        compare("where is " + id, { at }, { at: other });
        if (!at) continue;
        // Where a click opens its box: a button of one that is closed is nobody's to press
        const open = async () => (await it.run("!document.getElementById('village-animal').hidden && document.querySelectorAll('#village-animal-do button').length > 0"));
        let spot = null;
        await it.put(at[0] + 0.5, at[1] + 1); await it.same("beside " + id);
        for (const [x, y] of [[640, 400], [625, 385], [625, 370], [640, 380]]) { await it.click([x, y]); await it.same(`click ${x},${y} beside ${id}`, { frames: 3 }); if ((await open())[0]) spot = [x, y]; }
        /** Opens it again and does that, or nothing when it went away meanwhile. */
        const press = async (deed) => { await it.click(spot); await it.step(3); const [a, b] = await it.run(`(() => { const box = document.getElementById("village-animal"), one = box.querySelector("#village-animal-do [data-deed" + ${js(deed ? `="${deed}"` : "")} + "]"); if (box.hidden || !one) return false; one.click(); return true; })()`); compare(`pressed ${deed} of ${id}`, { pressed: a }, { pressed: b }); if (a) pressed.push((deed || "first") + " " + id); };
        if (!spot) continue;
        if (!refused) { refused = true; await it.run(`void (line.refuses.animal = "far")`); await press(""); await it.step(120); await it.same("the animal is too far", { frames: 30 }); await it.run("void (line.refuses = {})"); await it.click([640, 400]); }
        for (const deed of (await it.run("[...document.querySelectorAll('#village-animal-do button')].map((one) => one.dataset.deed)"))[0]) { await press(deed); await it.same(deed + " " + id, { frames: 60 }); await it.step(120); await it.same(deed + " " + id + ", later", { frames: 30 }); }
    }
    console.log("done with animals:", pressed.join(", "));
});

await scenario("line", PLAN, chat, async (it) => {
    await it.same("started");
    await it.put(58, 22); await it.click("#village-build-open"); await it.same("furnishing");
    await it.run("void (line.down = true, line.drop())"); await it.same("lost", { frames: 5 }); await it.pictures("member-lost");
    await it.run("void line.sockets.length"); await it.step(40, 100); await it.same("still lost"); await it.run("void (line.down = false)"); await it.step(200, 100); await it.same("back", { frames: 20 });
    await it.click("#village-build-close"); await it.same("closed");
    // Told things while away, from the start again
    await it.run("void (line.silent.add('claim'))"); await it.at(58, 16); await it.click("#village-place-claim"); await it.same("asked, no answer"); await it.step(350, 100); await it.same("given up", { frames: 5 }); await it.run("void line.silent.clear()");
    await it.run("void (line.silent.add('claim'))"); await it.click("#village-place-claim"); await it.step(5); await it.run("void line.drop()"); await it.same("lost while asking", { frames: 5 }); await it.run("void line.silent.clear()"); await it.step(100, 100); await it.same("back again", { frames: 10 });
    await it.run("void window.dispatchEvent(new PageTransitionEvent('pagehide', { persisted: true }))"); await it.same("the page put away"); await it.run("void window.dispatchEvent(new PageTransitionEvent('pageshow', { persisted: true }))"); await it.step(30); await it.same("and shown again", { frames: 10 });
    await it.run("void (line.lose = new Set(['5']))"); await it.go("5"); await it.same("a place the server lost"); await it.key("ArrowDown", { hold: 30 }); await it.same("said again by a step", { frames: 10 });
    // The club and the cinema
    for (const id of ["#village-music-listen", "#village-music-lights", "#village-music-fold", "#village-music-fold", "#village-music-skip"]) { await it.click(id); await it.same("club " + id, { frames: 20 }); }
    const player = (frame, info, event = "infoDelivery") => it.run(`test.player(${js(frame)}, ${js({ event, info })})`);
    for (const info of [{ videoData: { video_id: "dQw4w9WgXcQ", isLive: false }, duration: 212.4, playerState: 3 }, { playerState: 1, currentTime: 2 }, { playerState: 2 }, { playerState: 1, currentTime: 90 }]) { await player("#village-music-player iframe", info); await it.same("the club's player says " + js(info), { frames: 10 }); }
    await it.run(`void (() => { const one = document.getElementById("village-music-link"); one.value = "youtu.be/dQw4w9WgXcQ"; one.dispatchEvent(new Event("input", { bubbles: true })); })()`); await it.same("a link"); await it.click("#village-music-add"); await it.same("added", { frames: 10 });
    await it.tell({ t: "music", music: { map: "5", now: { k: 4, id: "aqz-KE-bpKQ", title: "Other", by: ME, seconds: 0, into: 0 }, next: [] } }); await it.same("the next one", { frames: 20 }); await it.tell({ t: "music", music: { map: "5", now: null, next: [] } }); await it.same("nothing plays", { frames: 20 });
    await it.go("6"); await it.same("the cinema", { frames: 60 }); await it.pictures("member-cinema");
    // A seat of the hall, and up again
    const SIT = `document.getElementById("village-object-use").checkVisibility() && document.getElementById("village-object-use").textContent === "Sit"`;
    if (await it.until(SIT, "a seat of the cinema")) { await it.same("a seat"); await it.click("#village-object-use"); await it.step(120); await it.same("seated in the cinema", { frames: 60 }); await it.pictures("cinema-seated"); await it.run("void dispatchEvent(new Event('resize'))"); await it.same("another size", { frames: 20 }); await it.key("ArrowUp", { hold: 20 }); await it.same("up again", { frames: 60 }); }
    for (const id of ["#village-film-listen", "#village-film-watch", "#village-film-skip", "#village-film-full"]) { await it.click(id); await it.same("cinema " + id, { frames: 40 }); }
    await it.key("Escape"); await it.same("out of the whole page");
    for (const info of [{ videoData: { video_id: "aqz-KE-bpKQ", isLive: false }, duration: 634, playerState: 1, currentTime: 3 }, { playerState: 2 }]) { await player("#village-film-player iframe", info); await it.same("the cinema's player says " + js(info), { frames: 10 }); }
    await it.write("!hall:gocosmos.org", BOB, "said during the film"); await it.same("a line during the film", { frames: 10 }); await it.tell({ t: "manager" }); await it.same("a manager of the cinema", { frames: 10 });
    await it.tell({ t: "film", film: { map: "6", now: null, next: [], asked: [0, 0] } }); await it.same("no film", { frames: 40 });
    await it.go("1"); await it.same("out", { frames: 40 });
    await it.tell({ t: "bye", why: "replaced" }); await it.run("void line.drop()"); await it.same("open elsewhere", { frames: 20 }); await it.step(300, 100); await it.same("and it stays so", { frames: 5 });
    for (const [x, y] of [[58, 16], [70, 15], [26, 21], [27, 26]]) { await it.at(x, y); await it.same(`click ${x},${y} alone`, { frames: 5 }); }
});

await scenario("phone", PLAN, { ...chat, phone: true, width: 412, height: 860 }, async (it) => {
    await it.same("started", { frames: 20 }); await it.pictures("phone");
    await it.click("#village-stay"); await it.same("does not stay", { frames: 10 }); await it.click("#village-stay"); await it.same("stays", { frames: 10 }); await it.click([206, 430]); await it.step(300, 100); await it.same("a while", { frames: 5 });
    // Another app is in front, and then the village again
    for (const [label, state, ms] of [["hidden", "hidden", 100], ["still hidden", "hidden", 1000], ["shown", "visible", 100]]) {
        await it.run(`void (() => { Object.defineProperty(document, "visibilityState", { configurable: true, get: () => ${js(state)} }); Object.defineProperty(document, "hidden", { configurable: true, get: () => ${state === "hidden"} }); document.dispatchEvent(new Event("visibilitychange")); })()`);
        await it.step(60, ms); await it.same(label, { frames: 5 }); await it.write("!square:gocosmos.org", BOB, "while " + label); await it.step(150, 100); await it.same("a line while " + label, { frames: 5 });
    }
    for (const [label, state] of [["away", "hidden"], ["here", "visible"]]) {
        await it.run(`void (() => { Object.defineProperty(document, "visibilityState", { configurable: true, get: () => ${js(state)} }); document.dispatchEvent(new Event("visibilitychange")); })()`); await it.step(10);
        for (const press of ["pause", "play", "pause"]) { await it.run(`test.press(${js(press)})`); await it.step(30, 100); await it.same(`${label}: ${press} on the phone`, { frames: 5 }); }
    }
    await it.step(60, 100); await it.same("back in the village", { frames: 10 });
    await it.click("#village-stay"); await it.same("no longer stays", { frames: 5 });
    await it.click("#village-chat-input"); await it.same("the line's box", { frames: 5 }); await it.type("from a phone"); await it.click("#village-chat-send"); await it.same("sent", { frames: 5 });
    await it.run(`test.paste([["shot.png", "image/png"]])`); await it.same("a picture held", { frames: 5 }); await it.click("#village-chat-held-drop"); await it.same("taken off");
    for (const at of [[206, 430], [260, 430], [150, 380], [206, 300], [300, 500]]) { await it.click(at); await it.same("tap " + at, { frames: 20 }); }
    for (const id of ["#village-build-open", "#village-build-close", "#village-bag-open", "#village-bag-thing:apple", "#village-bag-use", "#village-bag-thing:stick", "#village-bag-hold", "#village-bag-close", "#village-you-open", "#village-you-close", "#village-minimap-picture", "#village-atlas-close"]) { await it.click(id); await it.same("tap " + id, { frames: 10 }); }
    await it.go("5"); await it.same("the club", { frames: 20 }); await it.click("#village-music-listen"); await it.same("listens", { frames: 20 }); await it.go("6"); await it.same("the cinema", { frames: 40 });
    await it.tell({ t: "bye", why: "replaced" }); await it.run("void line.drop()"); await it.same("open elsewhere", { frames: 10 });
});

// Pieces of the C# and paths the others do not take
await scenario("rest", PLAN, chat, async (it) => {
    await it.same("started");
    // The room's title, a member put out of it, the homeserver that goes
    await it.run(`void (world.names = { "!cafe:gocosmos.org": "The Cafe, renamed" })`); await it.go("2"); await it.same("a room with a name of its own", { frames: 5 });
    await it.run(`void (world.outside = new Set(["!cafe:gocosmos.org"]))`); await it.step(60, 100); await it.same("put out of it", { frames: 5 });
    await it.run(`void world.failing.add("/join/")`); await it.click("#village-chat-join"); await it.same("not let in", { frames: 10 }); await it.run("void (world.failing.clear(), world.outside.clear())");
    await it.click("#village-chat-join"); await it.same("let in", { frames: 10 });
    await it.run(`void world.failing.add("/messages")`); await it.go("1"); await it.same("unreachable", { frames: 5 }); await it.run("void world.failing.clear()"); await it.step(200, 100); await it.same("reached again", { frames: 5 });
    // An arcade cabinet, brought beside the player
    const [cabinet] = (await it.run(`cosmosVillage.scene.buildCatalog.find((one) => /arcade/.test(one.key))?.key ?? null`));
    await it.run("void (world.noGames = true)"); await it.tell({ t: "furniture", map: "1", put: [["m9", cabinet, 26, 27]] }); await it.at(26.5, 28); await it.until("JSON.stringify(cosmosVillage.view.object?.piece ?? '').includes('m9')", "the cabinet"); await it.same("the cabinet"); await it.click("#village-object-use"); await it.same("which does not start", { frames: 60 }); await it.run("void (world.noGames = false)"); await it.at(26.5, 28); await it.same("a cabinet"); await it.until("JSON.stringify(cosmosVillage.view.object?.piece ?? '').includes('m9')", "the cabinet again"); await it.same("clicked"); await it.click("#village-object-use"); await it.same("before it", { frames: 60 }); await it.pictures("arcade");
    await it.click("#village-arcade-quit"); await it.key("Escape"); await it.same("left", { frames: 20 });
    // Where one stood a house is built; one looked at is taken down
    await it.put(56.5, 14); await it.tell({ t: "houses", houses: { 100714: ["buildings.house-medium", 55, 13], 100715: ["buildings.house-medium", 67, 13] } }); await it.same("before its door", { frames: 10 });
    await it.at(70, 15); await it.same("Bob's house"); await it.tell({ t: "houses", houses: {} }); await it.same("which is no more", { frames: 10 });
    // A sign before its parcel
    await it.put(59, 21); for (let x = 560; x <= 720; x += 20) for (const y of [292, 306, 318, 330]) { await it.click([x, y]); await it.same(`near the sign ${x},${y}`, { frames: 1 }); }
    // The keys that are not for the line, and a line that starts
    await it.run(`void document.getElementById("village-build-open").focus()`); await it.key("Enter"); await it.same("Enter on a button"); await it.key("Escape"); await it.click("#village-build-close"); await it.key("Enter"); await it.key("Escape"); await it.same("Escape in the box");
    // An update of the site, and its two buttons
    await it.run(`void (world.build = "0123456789ab")`); await it.step(620, 100); await it.same("the site has a newer one"); await it.click("#village-update-later"); await it.same("later, then"); await it.run(`void (world.build = document.documentElement.dataset.build)`); await it.step(620, 100); await it.same("and this one again");
    await it.run(`void (globalThis.sameAsBefore = true, document.getElementById("village-update").hidden = false)`); await it.click("#village-update-later"); await it.same("later");
    // Closed by the browser in the middle of a video, whose room one left
    await it.write("!square:gocosmos.org", BOB, "https://youtu.be/aqz-KE-bpKQ"); await it.run("test.seen()"); await it.run(`void document.querySelector(".village-chat-video").click()`); await it.go("4"); await it.run(`void document.querySelector(".village-video button").click()`); await it.same("a video of a room left", { frames: 5 });
    await it.run(`void (document.getElementById("village-update").hidden = false)`); await both_cover(it); await it.click("#village-update-reload"); await new Promise((then) => setTimeout(then, 700)); const [a, b] = await it.run("!!globalThis.sameAsBefore"); compare("reload", { stays: a }, { stays: b });
});

await scenario("seat", PLAN, chat, async (it) => {
    // Beside a seat of the hall, then on it: the page looks at the screen, and as before once they are up
    await it.go("6"); await it.put(5, 13); await it.same("beside the seats", { frames: 10 });
    const SIT = `document.getElementById("village-object-use").checkVisibility() && document.getElementById("village-object-use").textContent === "Sit"`;
    if (await it.until(SIT, "a seat")) { await it.click("#village-object-use"); for (let n = 0; n < 8; n++) { await it.step(40); await it.quiet(); } await it.same("seated", { frames: 30 }); }
    const [row, too] = await it.run("cosmosVillage.view.object?.seat ? JSON.stringify([cosmosVillage.view.object.seat, cosmosVillage.view.film?.row, cosmosVillage.view.zoom]) : null"); compare("the seat", { row }, { row: too }); console.log("seat, row and zoom:", row);
    await it.pictures("cinema-seated"); await it.run("void dispatchEvent(new Event('resize'))"); await it.same("another size", { frames: 20 }); await it.key("ArrowUp", { hold: 20 }); await it.same("up again", { frames: 60 });
    // An animal that will not, or is gone by then
    await it.go("1"); await it.run(`void (line.refuses.animal = "asleep")`); await it.tell({ t: "animals", mine: Object.fromEntries((await it.run(`cosmosVillage.scene.animals.animals.map((one) => one.id)`))[0].map((id) => [id, 9])) });
    for (const id of (await it.run(`cosmosVillage.scene.animals.animals.filter((one) => one.map === "1" && Object.keys(cosmosVillage.scene.animals.kinds[one.kind].deeds).some((deed) => deed !== "feed")).map((one) => one.id).slice(0, 6)`))[0]) {
        const [at] = await it.run(`(() => { const A = cosmosVillage.animals, seen = (A.look ?? A.Look)((A.animalOf ?? A.AnimalOf)(${js(id)})); return seen ? [seen.x ?? seen.X, seen.y ?? seen.Y] : null; })()`);
        if (!at) continue;
        await it.put(at[0], at[1] + 1);
        for (const y of [345, 360, 375, 390]) { await it.click([640, y]); await it.step(2); if ((await it.run("document.querySelectorAll('#village-animal-do button').length"))[0]) break; }
        const [many] = await it.run("document.querySelectorAll('#village-animal-do button').length"); if (!many) continue;
        await it.run("document.querySelector('#village-animal-do button').click()"); await it.step(60); await it.same("not done with " + id, { frames: 10 });
    }
});
await scenario("untouched", { ...PLAN, people: {}, indoors: undefined }, chat, async (it) => {
    await it.write("!square:gocosmos.org", BOB, { msgtype: "m.video", body: "x", filename: "dance.mp4", url: "mxc://gocosmos.org/film3", info: { w: 48, h: 32, "fi.mau.gif": true, mimetype: "video/mp4" } }); await it.run("test.seen()"); await it.same("a film nobody touched", { frames: 30 });
    await it.run(`void dispatchEvent(new KeyboardEvent("keydown", { key: "x" }))`); await it.same("a key of no hand"); await it.run("document.querySelectorAll('video').forEach((one) => one.pause())"); await it.click([640, 300]); await it.same("the first click", { frames: 5 });
    const [a, b] = await it.run("[...document.querySelectorAll('.village-chat-picture video')].map((one) => one.paused).join()"); compare("the film plays", { paused: a }, { paused: b }); if (a !== "false") console.log("the film does not play:", a);
});
for (const [name, plan] of [["guest among parcels", { furniture: { maps: {}, taken: ["100715", "100716"], houses: { 100715: ["buildings.house-medium", 67, 13], 100714: ["buildings.house-medium.blue", 55, 13] }, paint: {}, lying: { 1: [["h1", "apple", 3, 27, 26]] } }, plays: "lost" }], ["guest where nothing is told", { furniture: {} }]]) await scenario(name, plan, {}, async (it) => {
    await it.same("started"); for (const [label, x, y] of [["Parcel 1", 58, 16], ["Parcel 2", 70, 15], ["Parcel 3", 82, 16], ["Parcel 5", 112, 16], ["the Town Hall", 8, 15], ["an apple", 27, 26], ["a bench", 29.5, 24.5]]) { await it.at(x, y); await it.same("click " + label, { frames: 5 }); }
    await it.at(8, 15); await it.click("#village-place-enter"); await it.step(120); await it.same("inside", { frames: 10 }); await it.go("5"); await it.same("the club", { frames: 30 }); await it.step(80, 100); await it.same("a while there"); await it.go("6"); await it.same("the cinema", { frames: 30 }); await it.go("h100714"); await it.same("a house", { frames: 10 }); await it.go("1"); await it.same("out", { frames: 10 });
});

// Who the player is, one page each
const small = { ...PLAN, people: {}, indoors: undefined };
for (const [name, plan, options] of [
    ["refused by the chat", { ...small, whoami: 401 }, chat], ["refused, signed in here", { ...small, whoami: 403 }, { session: "own", own: true }], ["signed in here", small, { session: "own", own: true }], ["no answer", { ...small, whoami: 500 }, chat], ["slow homeserver", { ...small, late: 900 }, chat],
    ["not known to the live server", { ...small, refused: true }, chat], ["a live server with nothing", { welcome: { rooms: {} } }, chat], ["a manager from the start", { ...small, manager: true }, chat],
    ["no world", { scene: 404 }, {}], ["no network", { scene: "lost" }, {}],
]) {
    await scenario("who: " + name, plan, { ...options, frames: 400 }, async (it) => {
        await it.same("started"); await it.step(120, 50); await it.same("later");
        const [there, too] = await it.run("!!globalThis.cosmosVillage"); compare(name + ": a village", { there }, { there: too });
        await it.key("ArrowRight", { hold: 20 }); await it.same("walks");
        if (there && too) { await it.at(27, 26); await it.same("clicks"); await it.at(58, 16); await it.same("a free parcel"); }
        // The chat signs out in another tab, or somebody else signs in: the page starts again
        for (const [label, does] of [["another key", `localStorage.setItem("other", "1"); dispatchEvent(new StorageEvent("storage", { key: "other" }))`], ["signed in as before", `dispatchEvent(new StorageEvent("storage", { key: "wizardchat.accounts" }))`], ["the page is shown again", `dispatchEvent(new PageTransitionEvent("pageshow", { persisted: true }))`], ["out", `localStorage.clear(); ${name.length % 2 ? "dispatchEvent(new PageTransitionEvent('pageshow', { persisted: true }));" : ""} dispatchEvent(new StorageEvent("storage", { key: null }))`]]) {
            await both_cover(it); await it.run(`void (globalThis.sameAsBefore = true)`); await it.run(`void (() => { ${does} })()`); await new Promise((then) => setTimeout(then, 700));
            const [a, b] = await it.run("!!globalThis.sameAsBefore"); compare(name + ": " + label + ", the page stays", { stays: a }, { stays: b });
            if (!a || !b) break;
        }
    });
}
done("member");
