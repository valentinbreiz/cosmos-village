// login.browser.mjs JS_DIR CS_DIR: both pages to sign in, in a browser, under the policy of the
// site, against one invented homeserver: what is shown, asked and kept after each thing done.
import { browse, serve } from "../bench/browser.mjs";
const FAKE = `(() => {
    if (!location.pathname.endsWith("/login.html")) return;
    const world = globalThis.world = { asked: [], check: { ok: true }, login: [200, { user_id: "@ada:gocosmos.org", access_token: "not-a-token", home_server: "gocosmos.org" }], logout: [200, {}], home: "https://home.example", refused: [] };
    document.addEventListener("securitypolicyviolation", (e) => world.refused.push(e.violatedDirective + " " + e.blockedURI));
    const say = (status, body) => new Response(typeof body === "string" ? body : JSON.stringify(body), { status, headers: { "content-type": "application/json" } });
    globalThis.fetch = async (address, options = {}) => {
        const url = new URL(address, location.href);
        world.asked.push([options.method ?? "GET", url.href.replace(location.origin, ""), JSON.stringify(options.headers instanceof Headers ? [...options.headers] : options.headers ?? {}), options.body ?? "", options.cache, options.credentials, options.redirect, options.referrerPolicy].join(" | "));
        await new Promise((then) => setTimeout(then, 20));
        if (world.down) throw new TypeError("Failed to fetch");
        if (url.pathname.endsWith("/homeserver")) return say(world.home ? 200 : 502, world.home ?? "");
        if (url.pathname === "/join/check") return say(200, world.check);
        if (url.pathname.endsWith("/login")) return say(...world.login);
        if (url.pathname.endsWith("/logout")) return say(...world.logout);
        return say(404, {});
    };
})();`;
// A browser each: of two tabs in one, that behind has its timers held back
const sides = [];
let same = 0, different = 0;
for (const dir of process.argv.slice(2, 4)) { const site = await serve(dir, { policy: true }); const browser = await browse({ gpu: false }); sides.push({ site, browser, page: await browser.page(FAKE) }); }
const run = (code) => Promise.all(sides.map(({ page }) => page.run(code)));
const STATE = `(() => { const body = document.body.cloneNode(true); for (const s of body.querySelectorAll("script")) s.remove(); return JSON.stringify({ at: location.pathname, body: body.outerHTML, fields: [...document.querySelectorAll("input, button")].map((o) => [o.id, o.value, o.disabled].join("|")), kept: { ...localStorage }, asked: globalThis.world?.asked, refused: globalThis.world?.refused }); })()`;
async function check(label, wait = 250) {
    await new Promise((r) => setTimeout(r, wait));
    const [a, b] = await run(STATE);
    if (a === b) { same++; return a; }
    different++;
    let at = 0; while (a[at] === b[at]) at++;
    console.log(`DIFFERENT ${label}\n  js …${a.slice(Math.max(0, at - 100), at + 160)}\n  cs …${b.slice(Math.max(0, at - 100), at + 160)}`);
    return a;
}
/** One of its two halves is shown once its script ran. Now and then the browser never runs it, on either side: the page is asked for again. */
async function load({ site, page }) {
    for (let n = 0; n < 5; n++) {
        await page.go(site.url + "login.html");
        for (const end = Date.now() + 3000; Date.now() < end; await new Promise((r) => setTimeout(r, 50))) {
            if (await page.run(`location.pathname.endsWith("/login.html") && !!globalThis.world && !!document.querySelector("#form:not([hidden]), #signed-in:not([hidden])")`).catch(() => false)) return;
        }
        console.log("asked for again: " + site.url);
    }
    throw new Error("the page to sign in never came");
}
const open = async (label) => { await Promise.all(sides.map(load)); return check(label, 900); };
const type = (id, words) => run(`(() => { const o = document.getElementById("${id}"); o.value = ${JSON.stringify(words)}; o.dispatchEvent(new Event("input", { bubbles: true })); })()`);
const send = () => run(`document.getElementById("form").requestSubmit()`);
const solve = () => run(`(() => { const o = Object.assign(document.createElement("input"), { type: "hidden", name: "altcha", value: "solved" }); document.getElementById("form").append(o); })()`);
const world = (code) => run(`void (${code})`);
let ended = "";
try {
    await open("the form");
    for (const name of ["ada", "@ada:gocosmos.org", "@ada:other.org", "Ada L", "  bob ", ""]) { await type("username", name); await check("types " + name, 20); }
    await type("password", "wrong horse");
    await type("username", "@ada:other.org"); await send(); await check("another server");
    await type("username", "ada"); await send(); await check("no captcha");
    await solve();
    await world(`world.check = { error: "Too old: solve it again." }`); await send(); await check("captcha refused");
    await world(`world.check = { ok: true }, world.home = null`); await send(); await check("no homeserver");
    await world(`world.home = "http://plain.example"`); await send(); await check("a homeserver without TLS");
    await world(`world.home = "https://home.example", world.login = [403, { errcode: "M_FORBIDDEN" }]`); await send(); await check("wrong password");
    for (const ms of [400, 45000, 61000]) { await world(`world.login = [429, { errcode: "M_LIMIT_EXCEEDED", retry_after_ms: ${ms} }]`); await send(); await check("slow down " + ms); }
    await world(`world.login = [500, "oops"]`); await send(); await check("broken");
    await world(`world.login = [200, { user_id: "@eve:other.org", access_token: "not-a-token" }]`); await send(); await check("somebody else", 1500); await run("localStorage.clear()"); await open("the form again"); await type("username", "ada"); await type("password", "right"); await solve();
    await world(`world.down = true`); await send(); await check("offline");
    await world(`world.down = false, world.login = [200, { user_id: "@ada:gocosmos.org", access_token: "not-a-token" }]`); await send(); await check("while it signs in", 5);
    ended = await check("signed in, and gone to the village", 1500);
    const [a] = ended.match(/"at":"[^"]*"/) ?? []; console.log("after signing in:", a, "| kept:", Object.keys(JSON.parse(ended).kept).join());
    await open("already signed in");
    await world(`world.logout = [500, {}]`); await run(`document.getElementById("sign-out").click()`); await check("not signed out");
    await world(`world.logout = [200, {}]`); await run(`document.getElementById("sign-out").click()`); console.log("after signing out, kept:", Object.keys(JSON.parse(await check("signed out", 1500)).kept).join() || "nothing");
    for (const [n, { page }] of sides.entries()) if (page.errors.length) console.log(["js", "cs"][n], "errors:", [...new Set(page.errors.map((e) => e.split("\n")[0].slice(0, 160)))]);
} finally { for (const { browser, site } of sides) { await browser.close(); site.close(); } }
console.log(`login: ${same} the same, ${different} different`);
process.exitCode = different ? 1 : 0;
