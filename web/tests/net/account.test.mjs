// account.js, links.js, clipboard.js, update.js and login.js against their C#.
import { A, ADA, CLIP, LINKS, OPEN, PASSWORD, ROOMS, TOKEN, V, blob, both, canon, cs, follow, js, rolls } from "./net.mjs";
import { check, done } from "../village.mjs";
import { OWN } from "./net.mjs";

/** The same question to both, the answers compared as they are, null and undefined being one. */
const flat = (v) => (v === undefined ? "null" : canon(v).replaceAll("undefined", "null"));
function ask(name, f) {
    const say = (side) => { try { return flat(f(side)); } catch (e) { return "threw"; } };
    const a = say(js), b = say(cs);
    check(name, a === b, `js ${a}\n     c# ${b}`);
    return a;
}

// --- the constants ---
for (const [name, one, two] of [["ACCOUNTS_KEY", A.ACCOUNTS_KEY, V.Account.AccountsKey], ["OWN_KEY", A.OWN_KEY, V.Account.OwnKey], ["CHAT", A.CHAT, V.Account.Chat], ["LOGIN", A.LOGIN, V.Account.Login],
    ["SERVER", A.SERVER, V.Account.Server], ["NAME_LENGTH", A.NAME_LENGTH, V.Account.NameLength], ["PICTURE_TYPES", A.PICTURE_TYPES, V.Account.PictureTypes], ["LABEL_LENGTH", LINKS.LABEL_LENGTH, V.Links.LabelLength],
    ["FILE_NAME_LENGTH", CLIP.FILE_NAME_LENGTH, V.Clipboard.FileNameLength], ["LINE_LENGTH", ROOMS.LINE_LENGTH, V.Rooms.LineLength], ["BUBBLE_LENGTH", ROOMS.BUBBLE_LENGTH, V.Rooms.BubbleLength], ["SENT_LENGTH", ROOMS.SENT_LENGTH, V.Rooms.SentLength]]) check(name, one !== undefined && canon(one) === canon(two), `${one} ${two}`);

// --- texts of all kinds ---
const r = rolls(7);
const BITS = ["a", "Ada", "é", "e\u0301", " ", "  ", "\n", "\t", "\r\n", "\u00a0", "\u3000", "\ufeff", "\u200b", "\u200c", "\u200d", "\u200e", "\u202e", "\u2066", "\u2028", "\u0000", "\u009f", "\u0085", "😀", "👩‍🚀", "\ud83d", "\ude00", "漢字", "ﷺ", ":", "@", "/", ".", ",", ")", "(", "]", "[", "}", "{", "](", "…", "*", "~", "|", "'", "\"", "`", "<", ">", "\\", "?", "!", "#", "%", "%20", "&", "=",
    "http://", "https://", "HTTPS://", "hTtp://", "ftp://", "javascript:", "https://a.example", "https://a.example/b(c)", "https://ada:x@b.example/", "http://localhost:8080/x?y=1#z", "https://[::1]/", "https://é.example/ü", "www.a.example", "https://a", "https://a.example:99999/", "mxc://"];
const text = (most = 14) => { let s = ""; for (let n = r.below(most); n >= 0; n--) s += r.pick(BITS); return s; };
const ODD = [null, undefined, 0, 1, -1, NaN, true, false, {}, [], ["a"], { a: 1 }, "", " ", "null", "undefined", "[object Object]"];

for (let n = 0; n < 6000; n++) {
    const said = text(n % 40 + 1), id = r.pick(["@", ""]) + text(4) + r.pick([":gocosmos.org", ":", ""]);
    ask("shownName " + n, (s) => s.shownName(said, id));
    ask("oneLine " + n, (s) => s.oneLine(said, n % 45));
    const typed = n % 2 ? text(3) : r.pick(["@", ""]) + "ada" + r.pick(["", ":", ":gocosmos.org", ":GOCOSMOS.org ", ":other.example", ":a:b", "@x"]);
    ask("accountNamed " + n, (s) => s.accountNamed(typed));
}
for (const odd of ODD) {
    ask("shownName of " + canon(odd), (s) => s.shownName(odd, "@ada:x"));
    ask("shownName by " + canon(odd), (s) => s.shownName(null, odd));
    ask("oneLine of " + canon(odd), (s) => s.oneLine(odd, 5));
    ask("accountNamed of " + canon(odd), (s) => s.accountNamed(odd));
    ask("homeserver of " + canon(odd), (s) => s.homeserver(odd));
    ask("sessionFrom of " + canon(odd), (s) => s.sessionFrom(odd));
    ask("original of " + canon(odd), (s) => [s.original("https://m", odd), s.thumbnail("https://m", odd)]);
}
for (const length of [31, 32, 33]) for (const letter of ["a", "😀", "é", " a"]) ask(`a name of ${length} ${letter}`, (s) => s.shownName(letter.repeat(length), "@x:y"));
for (const length of [0, 1, 2, Infinity]) ask("oneLine to " + length, (s) => s.oneLine("abc def", length));

// --- the addresses of a homeserver, and of what it stores ---
const SCHEMES = ["https://", "http://", "HTTPS://", "ws://", "file://", "javascript:", "data:", "", "//", "https:", "blob:https://"], HOSTS = ["matrix.example", "localhost", "127.0.0.1", "[::1]", "127.0.0.2", "localhost.evil.example", "MATRIX.example", "a:b@matrix.example", "a@matrix.example", ":@x.example", "é.example", "", "matrix.example:8448", "localhost:8008", "x y"], ENDS = ["", "/", "//", "/path", "/path///", "?q", "#h", "/?", "/#", "/a/../b/", "/%2e%2e/"];
for (const a of SCHEMES) for (const b of HOSTS) for (const c of ENDS) ask("homeserver " + a + b + c, (s) => s.homeserver(a + b + c));
const MXCS = ["mxc://a.example/abc", "mxc://a.example:8448/a_b-C9", "mxc://[::1]/x", "mxc://[::1]:80/x", "mxc://a.example/", "mxc://a.example/a/b", "mxc://a.example/a?b", "mxc://a.example/a#b", "mxc://a.example/../x", "mxc://a/%2e", "MXC://a/b", "https://a/b", "mxc://a b/c", "mxc:///c", "mxc://a:123456/b", " mxc://a/b", "mxc://a/b\n", "mxc://é/b", "", "mxc://a@b/c"];
for (const mxc of MXCS) {
    ask("original " + mxc, (s) => s.original("https://m.example", mxc));
    ask("thumbnail " + mxc, (s) => [s.thumbnail("https://m.example", mxc), s.thumbnail("https://m.example", mxc, { width: 320, height: 240, method: "scale" })]);
}

// --- a session as it is stored ---
const whole = { userId: ADA.userId, accessToken: TOKEN, homeserverUrl: "https://matrix.example/" };
const IDS = [ADA.userId, "ada", "@ada", "@ada:", "@:x", "@a b:x", "@a:b c", "@" + "a".repeat(252) + ":x", "@" + "a".repeat(253) + ":x", "@é:x", "@\ud83d:x", "", null, 3, ["@a:b"], undefined];
const TOKENS = [TOKEN, "", "a b", "é", "a\nb", "~!", "a\u007f", null, 5, undefined, ["x"]];
const SERVERS = ["https://matrix.example/", "http://matrix.example", "http://localhost:8008/", "https://a@x.example", "x", null, 7, undefined, "https://x.example/?a"];
const kept = (session, active = ADA.userId, name = active) => JSON.stringify({ active, accounts: { [name]: { session } } });
for (const id of IDS) for (const token of TOKENS) for (const server of SERVERS) ask(`session ${canon([id, token, server])}`, (s) => s.sessionFrom(kept({ userId: id, accessToken: token, homeserverUrl: server })));
for (const odd of ["", "{", "null", "1", "[]", "{}", "\"x\"", '{"active":1,"accounts":{}}', '{"active":"a"}', '{"active":"a","accounts":[]}', '{"active":"a","accounts":null}', '{"active":"toString","accounts":{}}', '{"active":"__proto__","accounts":{}}', '{"active":"a","accounts":{"a":null}}', '{"active":"a","accounts":{"a":5}}', '{"active":"a","accounts":{"a":{"session":[]}}}',
    kept(whole), kept({ ...whole, more: 1 }), kept(whole, "@other:x"), kept(whole, "@other:x", "a"), kept(whole, "0", "0"), JSON.stringify({ active: "constructor", accounts: { a: {} } })]) {
    ask("stored " + odd.slice(0, 40), (s) => s.sessionFrom(odd));
    for (const key of [A.OWN_KEY, A.ACCOUNTS_KEY]) for (const other of [null, kept(whole), JSON.stringify(whole)]) for (const breaks of ["", "read"]) await both(`storage ${key} ${odd.slice(0, 20)} ${breaks}`, async (side, world) => {
        world.storage.set(key, odd);
        if (other) world.storage.set(key === A.OWN_KEY ? A.ACCOUNTS_KEY : A.OWN_KEY, other);
        world.storageBreaks = breaks;
        world.say("own", canon(side.ownSession()).replace(TOKEN, "T"));
        world.say("read", canon(side.readSession()).replace(TOKEN, "T"));
    });
}
for (const breaks of ["", "keep", "read", "lose", "drop", "gone", "keep drop"]) await both("keep and forget, " + breaks, async (side, world) => {
    world.storageBreaks = breaks;
    for (const session of [ADA, { ...ADA, accessToken: "a b" }, { ...ADA, homeserver: "http://x.example" }, { ...ADA, own: true }]) {
        for (const what of [() => side.keepSession(side.session(session)), () => side.readSession(), () => side.ownSession(), () => side.forgetSession(), () => side.ownSession()]) {
            try { world.say("gives", canon(what()).replace("undefined", "null")); } catch (e) { world.say("throws", e.message); }
        }
    }
});

// --- where the chat opens ---
for (const userAgent of ["Mozilla/5.0 (X11; Linux x86_64)", "Mozilla/5.0 (iPhone; CPU)", "iPod touch", "iPad", "Android 14; Mobile", "Android 14; Tablet", "ANDROID x mobile", "android\nmobile", "", undefined])
    for (const userAgentData of [undefined, null, {}, { mobile: true }, { mobile: false }, { mobile: null }]) {
        ask(`chatOpens ${userAgent} ${canon(userAgentData)}`, (s) => s.chatOpens({ userAgent, userAgentData }));
        await both(`chatOpens of the browser ${userAgent}`, async (side, world) => { Object.assign(world.browser, { userAgent, userAgentData }); world.say("opens", side.chatOpens()); });
    }

// --- the homeserver's answers, good, bad and hostile ---
const PLANS = [];
const BODIES = [{}, null, 5, "x", [], [1], { user_id: ADA.userId, displayname: "Ada \u202eL", avatar_url: "mxc://a.example/abc", access_token: OPEN, content_uri: "mxc://a.example/new", "m.upload.size": 1000, retry_after_ms: 1500 },
    { user_id: "@eve:gocosmos.org", displayname: "", avatar_url: "https://evil.example/x.png", access_token: "a b", content_uri: "https://evil.example", "m.upload.size": "1000", retry_after_ms: "9000" },
    { user_id: ADA.userId, displayname: { a: 1 }, avatar_url: 5, access_token: 5, content_uri: null, "m.upload.size": 0, retry_after_ms: -5 },
    { user_id: [ADA.userId], displayname: "x".repeat(50), avatar_url: "mxc://a.example/../../x", access_token: "x".repeat(513), "m.upload.size": null, retry_after_ms: null }, { user_id: ADA.userId, access_token: "x".repeat(512), retry_after_ms: 1e9 }];
for (const status of [200, 201, 204, 302, 400, 401, 403, 404, 413, 429, 500, 502]) for (const body of BODIES) PLANS.push({ status, body });
for (const status of [200, 403, 500]) PLANS.push({ status, text: "<html>" }, { status, text: "" }, { status, text: '{"a":' }, { status, broken: true }, { status, stuck: true }, { status, body: BODIES[6], slow: 400 }, { status, body: BODIES[6], delay: 9999 });
PLANS.push({ fails: true }, { fails: true, delay: 300 }, { throws: true }, { never: true });
const LONG = 700000;
const ASKS = {
    signIn: (side) => side.signIn("https://matrix.example", "ada", PASSWORD), signOut: (side, me) => side.signOut(me), openId: (side, me) => side.openId(me),
    profile: (side, me) => side.profile(me, "@bob:gocosmos.org/é").then(async (p) => ({ name: p.name, avatar: await p.avatar })),
    call: (side, me) => side.call(me, "v3/a?b=c"), put: (side, me) => side.call(me, "v3/a", { method: "PUT", body: { b: "é", a: null }, wait: 50 }),
    identify: (side, me) => side.identify(me).then(async (w) => ({ ...w, avatar: await w.avatar })), upload: (side, me) => side.upload(me, blob("image/png", 900, "é.png"), "é &?.png"),
};
const covered = (v) => JSON.parse(JSON.stringify(v ?? null).replaceAll(TOKEN, "T"));
for (const plan of PLANS) for (const name in ASKS) await both(`${name}, one answer ${canon(plan).slice(0, 110)}`, async (side, world) => {
    world.server = () => plan;
    follow(world, name, ASKS[name](side, side.session(ADA)).then(covered));
    await world.pass(LONG);
});
// And all at once, answered at once or at hours of their own
for (let seed = 0; seed < 120; seed++) await both("all at once " + seed, async (side, world) => {
    const d = rolls(seed + 99);
    const plans = PLANS.filter((one) => !one.throws);
    world.server = seed % 3 ? () => d.pick(plans) : ({ count }) => ({ ...d.pick(plans), delay: 10 + count * 7 + d.below(5) });
    for (const name in ASKS) follow(world, name, ASKS[name](side, side.session(ADA)).then(covered));
    await world.pass(LONG);
});
// The second answer is another: who am I, then the profile, then the picture; the size it takes, then the picture taken
const seconds = PLANS.filter((_, n) => n % 3 === 0 || !PLANS[n].body);
for (const plan of seconds) for (const first of [{ status: 200, body: BODIES[6] }, { status: 200, body: BODIES[8], delay: 4000 }, { status: 404, body: {} }]) await both("then " + canon(plan).slice(0, 90), async (side, world) => {
    world.server = ({ count }) => (count === 0 ? first : plan);
    const me = side.session(ADA);
    follow(world, "identify", side.identify(me).then(async (w) => ({ ...w, avatar: await w.avatar })));
    await world.pass(LONG);
    world.asked.length = 0;
    follow(world, "upload", side.upload(me, blob("image/gif", 1000), "a.gif"));
    await world.pass(LONG);
});
await both("nobody", async (side, world) => { follow(world, "identify", side.identify(null)); await world.pass(1); });
await both("shorter waits", async (side, world) => {
    world.server = ({ count }) => (count === 0 ? { status: 200, body: BODIES[6] } : count === 1 ? { status: 200, body: BODIES[6], delay: 100 } : { never: true });
    follow(world, "identify", side.identify(side.session(ADA), { answer: 150, pictureWait: 40 }).then(async (w) => ({ ...w, avatar: await w.avatar })));
    await world.pass(1000);
});

// --- pictures: every kind, size and way ---
for (const o of [undefined, {}, { whole: true }, { moving: true }, { film: true }, { whole: true, film: true }, { moving: true, film: true }]) for (const type of ["image/png", "image/gif", " IMAGE/JPEG ; charset=x", "image/svg+xml", "video/mp4", "text/html", ""])
    for (const [size, length] of [[0, null], [5, null], [5, "99999999999"], [5, "x"], [1 << 20, "1048576"], [(1 << 20) + 1, null], [10 << 20, null], [(10 << 20) + 1, null], [32 << 20, String(32 << 20)], [(32 << 20) + 1, null], [5, String((1 << 20) + 1)]])
        await both(`picture ${canon(o)} ${type} ${size} ${length}`, async (side, world) => { world.server = () => ({ status: 200, type, size, length }); follow(world, "picture", side.sentPicture(side.session(ADA), "mxc://a.example/abc", o)); await world.pass(1); });
for (const mxc of [...MXCS, null, undefined, 5]) await both("picture at " + mxc, async (side, world) => { world.server = () => ({ status: 200, type: "image/png", size: 9 }); follow(world, "picture", side.sentPicture(side.session(ADA), mxc, { whole: true })); follow(world, "small", side.sentPicture(side.session(ADA), mxc)); await world.pass(1); });
for (const plan of [{ status: 404, type: "image/png", size: 9 }, { fails: true }, { throws: true }, { never: true }, { status: 200, type: "image/png", size: 9, broken: true }, { status: 200, type: "image/png", size: 9, stuck: true }, { status: 200, type: "image/png", size: 9, delay: 59999 }, { status: 200, type: "image/png", size: 9, delay: 14999 }])
    for (const o of [undefined, { whole: true }, { moving: true }]) await both(`picture fails ${canon(plan)}`, async (side, world) => { world.server = () => plan; follow(world, "picture", side.sentPicture(side.session(ADA), "mxc://a.example/abc", o)); await world.pass(LONG); });

// --- a picture handed over, and stopped ---
for (const at of [null, 0, 10, 100, 300]) for (const plan of [{ status: 200, body: { content_uri: "mxc://a.example/new" }, delay: 200 }, { never: true }, { fails: true, delay: 150 }, { status: 200, stuck: true }]) await both(`upload stopped at ${at} ${canon(plan)}`, async (side, world) => {
    world.server = ({ count }) => (count === 0 ? { status: 200, body: { "m.upload.size": 5000 }, delay: 50 } : plan);
    const signal = world.signal("stop");
    follow(world, "upload", side.upload(side.session(ADA), blob("image/webp", 5000), "x", signal));
    if (at !== null) { await world.pass(at); signal.abort(); }
    await world.pass(LONG);
});

// --- the links of a line, and its pieces ---
for (let n = 0; n < 9000; n++) {
    const said = text(n % 24 + 1), cut = r.below(said.length + 2), short = n % 3 ? said : said.slice(0, cut) + "…";
    ask("links " + n + " " + JSON.stringify(said), (s) => { const found = s.links(said); return [found, s.pieces(short, found), s.pieces(said, found)]; });
    const address = text(3);
    ask("target " + n, (s) => s.target(address));
}
for (const said of ["see https://a.example/" + "x".repeat(80) + " and", "https://a.example/" + "😀".repeat(60), "https://a.example/" + "(".repeat(4000) + ")".repeat(4100), "[https://a.example](https://a.example)", "at https://" + ":pw" + "@a.example/ here", "https:///a.example", "https://?x", "(https://en.example/w/A_(b)).", "xhttps://a.example 1http://b.example _http://c.example", "https://" + "ada:pw" + "@a.example", "https://a.example/**", "https://a.example?x=[1]]", "http://", "HTTP://A.EXAMPLE", "https://a.examplehttps://b.example", "https://a.example,https://b.example"])
    for (const length of [0, 5, 20, 60, 400]) ask("links of " + said.slice(0, 40), (s) => { const found = s.links(said); return [found, s.pieces(s.oneLine(said, length), found)]; });

for (const host of [":pw@a.example", "ada@a.example", "ada:pw@a.example", "@a.example", ":@a.example", "", "a.example:0", "a.example"]) for (const scheme of ["https://", "http://", "ftp://", "https:"]) ask("target " + scheme + host, (s) => s.target(scheme + host));

// --- what is pasted ---
const file = (type, size, name) => blob(type, size, name);
const data = (files, words) => ({ files, getData: (kind) => (kind === "text/plain" ? words : "?") });
const FILES = [[], [file("image/png", 10, "a.png")], [file("image/svg+xml", 10, "a.svg")], [file("image/png", 0, "a.png")], [file("text/plain", 4, "b.txt"), file("image/gif", 9, "é.gif")], [file("image/jpeg", 9, " "), file("image/png", 1, "z")], [file("image/webp", 9, "\ud83dx\u202e.webp")], [file("image/png", 3, "n".repeat(200))], [file("image/png", 3, "e\u0301.png")]];
for (const files of FILES) for (const words of ["", "\n \n", "a.png", "é.png", "e\u0301.png", "é.gif\nb.txt", "https://a.example/x.png", "HTTP://a b", "blob:x", "data:image/png;base64,xx\nfile:///a", "/home/ada/a.png", "/home/a b/c.png", "/a", "//x.y", "Hello", "https://a.example\nHello", "\ta.png\r\n", "z"])
    ask(`pasted ${files.length} ${JSON.stringify(words)}`, (s) => s.pasted(data(files, words)));
for (const odd of [null, undefined, {}, { files: null }]) ask("pasted " + canon(odd), (s) => s.pasted(odd));

// --- a newer village ---
const NAMES = ["0123456789ab", "aaaaaaaaaaaa", "bbbbbbbbbbbb"];
for (const mine of [NAMES[0], "", undefined, null, "0123456789AB", "0123456789abc", 123456789012]) await both("build " + mine, async (side, world) => { side.watchBuild(mine, (newer) => world.say("newer", newer)); await world.pass(125000); });
for (let seed = 0; seed < 60; seed++) await both("builds " + seed, async (side, world) => {
    const d = rolls(seed + 1);
    side.watchBuild(NAMES[0], (newer) => { world.say("newer", newer); if (d.chance(0.05)) throw new Error("boom"); });
    for (let n = 0; n < 25; n++) {
        const plan = d.pick([{ status: 200, text: d.pick(NAMES) + "\n" }, { status: 200, text: " " + NAMES[0] }, { status: 200, text: d.pick(NAMES), delay: 70000 }, { status: 404, text: NAMES[1] }, { status: 200, text: "<html>" }, { fails: true }, { throws: true }, { status: 200, broken: true, text: NAMES[2] }]);
        world.server = () => plan;
        world.shown = d.chance(0.7) ? "visible" : "hidden";
        if (d.chance(0.4)) await world.happen("page", "visibilitychange");
        await world.pass(d.pick([10, 30000, 60000]));
    }
});

// --- the page to sign in, and out ---
const ELEMENTS = { username: "", password: PASSWORD, submit: "Sign in", "sign-out": "Sign out" };
let pages = 0;
async function page(name, prepare, act) {
    await both("login page, " + name, async (side, world) => {
        for (const id of ["username", "password", "form", "submit", "msg", "mxid", "sign-out", "sign-out-msg", "signed-in-as", "signed-in"]) world.element(id);
        world.element("submit").textContent = "Sign in"; world.element("sign-out").textContent = "Sign out"; world.element("password").value = PASSWORD;
        world.log.length = 0;
        world.typed.altcha = "solved";
        prepare(world);
        world.log.length = 0;
        try { await side.loginPage(++pages); } catch (e) { world.say("the page threw", e.message); }
        // The secrets go in no element: what is typed in the password's box was put there above
        await act?.(world);
        await world.pass(LONG);
    });
}
const submit = async (world, name) => {
    world.element("username").value = name;
    world.log.pop();
    await world.happen("#username", "input");
    await world.happen("#form", "submit", { preventDefault: () => world.say("prevented") });
};
const good = { homeserver: { status: 200, text: " https://matrix.example/\n" }, check: { status: 200, body: { ok: true } }, login: { status: 200, body: { user_id: ADA.userId, access_token: TOKEN } }, logout: { status: 200, body: {} } };
const route = (plans) => ({ url }) => (url === "homeserver" ? plans.homeserver : url === "/join/check" ? plans.check : url.endsWith("/login") ? plans.login : plans.logout);
for (const name of ["ada", "@Ada:gocosmos.org ", "@ada:other.example", "", "a b"]) await page("as " + name, (w) => { w.server = route(good); }, (w) => submit(w, name));
for (const altcha of [null, "", "0", "x\"y"]) await page("with captcha " + altcha, (w) => { w.server = route(good); w.typed.altcha = altcha; }, (w) => submit(w, "ada"));
for (const breaks of ["", "keep", "read", "lose", "drop"]) await page("storage " + breaks, (w) => { w.server = route(good); w.storageBreaks = breaks; }, (w) => submit(w, "ada"));
await page("storage gone", (w) => { w.storageBreaks = "gone"; });
const tryPlans = { homeserver: [{ status: 200, text: "http://evil.example" }, { status: 200, text: "" }, { status: 500, text: "https://matrix.example" }, { fails: true }, { throws: true }, { status: 200, broken: true }],
    check: [{ status: 200, body: { ok: false } }, { status: 400, body: { ok: 1, error: "Solved already." } }, { status: 200, body: { error: { a: 1 } } }, { status: 200, body: null }, { status: 200, body: "x" }, { status: 502, text: "<html>" }, { fails: true }, { throws: true }],
    login: [...[1, 1000, 1001, 59000, 59001, 60000, 60001, 120000, 3600000, 0, "x", null].map((ms) => ({ status: 429, body: { retry_after_ms: ms } })), { status: 429, text: "" }, { status: 403, body: {} }, { status: 400, body: {} }, { status: 500, body: {} }, { status: 200, body: {} }, { status: 200, body: { user_id: ADA.userId, access_token: "a b" } }, { fails: true }, { throws: true }, { never: true }] };
for (const key in tryPlans) for (const plan of tryPlans[key]) await page(`${key} ${canon(plan)}`, (w) => { w.server = route({ ...good, [key]: plan }); }, async (w) => { await submit(w, "ada"); await submit(w, "ada"); });
for (const logout of [{ status: 200, body: {} }, { status: 401, body: {} }, { status: 403, body: {} }, { status: 500, text: "x" }, { fails: true }, { never: true }, { status: 200, body: {}, delay: 500 }]) for (const breaks of ["", "drop"]) await page(`signed in, out ${canon(logout)} ${breaks}`, (w) => {
    w.server = route({ ...good, logout });
    w.storage.set(A.OWN_KEY, JSON.stringify(whole));
    w.storageBreaks = breaks;
}, async (w) => { await w.happen("#sign-out", "click"); await w.pass(100); await w.happen("#sign-out", "click"); });
await page("out, when nobody is in", (w) => { w.server = route(good); }, (w) => w.happen("#sign-out", "click"));

// --- with the platform's own Response, Blob and AbortSignal in place of the false ones ---
for (const [name, act] of Object.entries({
    identify: (side, me) => side.identify(me).then(async (w) => ({ ...w, avatar: await w.avatar })), picture: (side, me) => side.sentPicture(me, "mxc://a.example/abc", { whole: true }), upload: (side, me) => side.upload(me, new Blob(["abc"], { type: "image/png" }), "a.png"),
    signIn: (side) => side.signIn("https://matrix.example", "ada", PASSWORD).then(covered), openId: (side, me) => side.openId(me), stopped: (side, me) => { const stop = new AbortController(); stop.abort(); return side.upload(me, new Blob(["abc"]), "a", stop.signal); },
})) await both("for real, " + name, async (side, world) => {
    globalThis.AbortSignal = OWN.AbortSignal;
    globalThis.fetch = async (address, options) => {
        world.say("asked", String(address), Object.keys(options).sort().join(), options.signal instanceof OWN.AbortSignal);
        options.signal.throwIfAborted();
        if (address.includes("/media/download/") || address.includes("/thumbnail/")) return new Response(new Uint8Array(20), { headers: { "Content-Type": "image/png" } });
        return Response.json(BODIES[6]);
    };
    URL.createObjectURL = (of) => { world.say("made", of instanceof Blob, of.type, of.size); return "blob:x"; };
    const given = await act(side, side.session(ADA));
    world.say("gives", canon(given));
    check("for real, something came: " + name, given !== null && given?.state !== "unreachable");
});

done("account, links, clipboard, update, login");
