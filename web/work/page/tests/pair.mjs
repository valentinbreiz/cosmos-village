// Two villages side by side, each in a browser of its own without a window: what is done to
// one is done to the other, and all they show, ask and draw is compared after each thing done.
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { browse, serve } from "../../../bench/browser.mjs";

export const MINE = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..");
const WEB = path.resolve(MINE, "../..");

// The bag and the body of the C#, handed over to the stand-ins of in-page.js
const STAND = `
(() => {
    const V = Village, shape = (o) => ({
        canvas: o.Canvas, room: o.Room, finger: o.Finger, ask: (change) => o.Ask(change), say: (words) => o.Say(words), free: () => o.Free(), pieces: () => o.Pieces(), wait: () => o.Wait(),
        where: () => { const at = o.Where(); return { map: at.Map, x: at.X, y: at.Y }; }, walk: (map, find, then) => o.Walk(map, find, then),
        on: { open: () => o.OnOpen?.(), change: () => o.OnChange?.(), feels: (feels) => o.OnFeels?.(feels) },
    });
    const deed = (said) => said && Object.assign(new V.ObjectsDeed(), { Key: said.key, Label: said.label, Hold: said.hold });
        const put = (type, all) => { for (const [name, value] of Object.entries(all)) Object.defineProperty(type, name, { configurable: true, ...value }); };
        const Bag = function (options) { this.its = stand.bag(shape(options)); }, Body = function (on) { this.its = stand.body({ on: { open: () => on.Open?.(), change: () => on.Change?.(), empty: (is) => on.Empty?.(is), ghost: (is) => on.Ghost?.(is) } }); };
        const call = (name, then = (x) => x) => ({ value(...given) { return then(this.its[name](...given)); } }), read = (name) => ({ get() { return this.its[name]; } });
        put(Bag.prototype, { Open: call("open"), Close: call("close"), Draw: call("draw"), Fetch: call("fetch"), Offer: call("offer"), At: call("at", deed), Moved: call("moved"), Tell: call("tell"), Opened: read("opened"), State: read("state") });
        put(Body.prototype, { Open: call("open"), Close: call("close"), Draw: call("draw"), Offer: call("offer"), Tell: call("tell"), Opened: read("opened"), State: read("state") });
        put(V, { BagKeeper: { value: Bag }, BodyKeeper: { value: Body }, Body: { value: { Know: stand.know, SkillName: stand.skill } } });
})();
`;

/** A copy of the original with the stand-ins, and one of the C#. */
export function stands() {
    const js = path.join(MINE, "sides/js"), cs = path.join(MINE, "sides/cs");
    fs.rmSync(path.join(MINE, "sides"), { recursive: true, force: true });
    fs.cpSync(path.join(WEB, "reference/dist"), js, { recursive: true });
    fs.cpSync(path.join(MINE, "dist"), cs, { recursive: true });
    fs.writeFileSync(path.join(js, "bag.js"), "export const makeBag = (options) => stand.bag(options);\n");
    fs.writeFileSync(path.join(js, "body.js"), "export const makeBody = (options) => stand.body(options), knowBody = stand.know, skillName = stand.skill;\n");
    const file = path.join(cs, "village.js");
    // Its Main starts as soon as the bundle is read: they take their place just before
    const bundle = fs.readFileSync(file, "utf8"), main = "new Village.Host().Run();";
    if (bundle.split(main).length !== 2) throw new Error("Main is not where it was");
    fs.writeFileSync(file, bundle.replace(main, () => STAND + main));
    return { js, cs };
}

// The lines of the page itself (Village.Host...) that ran, kept from one test to the next
const COVERED = path.join(MINE, "covered.json");
async function covered(page) {
    const { result } = await page.send("Profiler.takePreciseCoverage").catch(() => ({ result: [] }));
    const all = fs.existsSync(COVERED) ? JSON.parse(fs.readFileSync(COVERED, "utf8")) : {};
    const text = fs.readFileSync(path.join(MINE, "out.js"), "utf8");
    for (const script of result.filter(({ url }) => url.endsWith("/village.js"))) {
        for (const { functionName, ranges } of script.functions) {
            const [{ startOffset: from, endOffset: to, count }] = ranges, key = functionName + " " + from;
            const start = all.start ??= text.indexOf('Transpose.define("Village.Host"'), end = all.end ??= text.indexOf("Transpose.define(", text.indexOf('Transpose.define("Village.HostPage"') > 0 ? start + 20 : start + 20);
            if (from < start || to > (all.last ??= text.indexOf('Transpose.define("Village.Houses"') > start ? text.indexOf('Transpose.define("Village.Houses"') : end)) continue;
            const one = (all.functions ??= {})[key] ??= { from, to, ran: false, holes: null };
            const holes = count ? ranges.slice(1).filter((range) => !range.count).map((range) => [range.startOffset, range.endOffset]) : [[from, to]];
            one.ran ||= count > 0;
            // What no test ran so far: the parts that did not run in any
            const common = [];
            for (const [a, b] of one.holes ?? [[from, to]]) for (const [c, d] of holes) if (Math.max(a, c) < Math.min(b, d)) common.push([Math.max(a, c), Math.min(b, d)]);
            one.holes = common;
        }
    }
    fs.writeFileSync(COVERED, JSON.stringify(all));
}

export const counts = { same: 0, different: 0, parts: {} };
/** Where two texts part, with some of what is around. */
function apart(a = "", b = "") {
    let at = 0;
    while (at < a.length && a[at] === b[at]) at++;
    const from = Math.max(0, at - 160);
    return `\n      js: …${a.slice(from, at + 260)}\n      cs: …${b.slice(from, at + 260)}`;
}
export function compare(label, js, cs) {
    for (const part of new Set([...Object.keys(js ?? {}), ...Object.keys(cs ?? {})])) {
        const [a, b] = [js?.[part], cs?.[part]].map((one) => (typeof one === "string" ? one : JSON.stringify(one)));
        counts.parts[part] ??= [0, 0];
        if (a === b) { counts.same++; counts.parts[part][0]++; continue; }
        counts.different++; counts.parts[part][1]++;
        if (counts.different <= Number(process.env.SHOW ?? 8)) console.log(`DIFFERENT ${label}: ${part}${apart(a, b)}`);
    }
}

/** Opens both with that plan: who is there, and what the servers say. */
export async function pair(dirs, plan = {}, { width = 1280, height = 800, session = null, own = false, phone = false } = {}) {
    const script = fs.readFileSync(path.join(MINE, "tests/in-page.js"), "utf8");
    const film = fs.existsSync(path.join(MINE, "tests/film.txt")) ? fs.readFileSync(path.join(MINE, "tests/film.txt"), "utf8") : "";
    const sides = [];
    for (const name of ["js", "cs"]) {
        // Drawn by the processor: a graphics card gives two windows of the same page pixels that differ by one level
        const site = await serve(dirs[name]), browser = await browse({ width, height, gpu: false });
        const page = await browser.page();
        // The keys are typed, and the page is looked at, though no window has it
        await page.send("Emulation.setFocusEmulationEnabled", { enabled: true });
        if (phone) {
            await page.send("Emulation.setDeviceMetricsOverride", { width, height, deviceScaleFactor: 1, mobile: true });
            await page.send("Emulation.setTouchEmulationEnabled", { enabled: true, maxTouchPoints: 5 });
            await page.send("Emulation.setUserAgentOverride", { userAgent: "Mozilla/5.0 (Linux; Android 14; Pixel 8) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/145.0.0.0 Mobile Safari/537.36", platform: "Linux armv8l", userAgentMetadata: { platform: "Android", platformVersion: "14", architecture: "", model: "Pixel 8", mobile: true } });
        }
        if (process.env.COVER && name === "cs") { await page.send("Profiler.enable"); await page.send("Profiler.startPreciseCoverage", { callCount: true, detailed: true }); }
        const keep = session === null ? "" : own
            ? `localStorage.setItem("village.account", JSON.stringify({ userId: "@ada:gocosmos.org", accessToken: "not-a-token", homeserverUrl: "https://home.example" }));`
            : `localStorage.setItem("wizardchat.accounts", JSON.stringify({ active: "@ada:gocosmos.org", accounts: { "@ada:gocosmos.org": { session: { userId: "@ada:gocosmos.org", accessToken: "not-a-token", homeserverUrl: "https://home.example" } } } }));`;
        await page.send("Page.addScriptToEvaluateOnNewDocument", { source: `if (location.pathname.startsWith("/village/")) { ${keep} globalThis.PLAN = ${JSON.stringify(plan)}; globalThis.FILM = ${JSON.stringify(film)};\n${script} }` });
        await page.go(site.url);
        await page.until("document.readyState === 'complete' && !!globalThis.test");
        sides.push({ name, site, browser, page });
    }
    const both = (does) => Promise.all(sides.map((side) => does(side.page, side)));
    const it = {
        sides, shots: 0, missed: [], cover: () => (process.env.COVER ? covered(sides[1].page) : null),
        /** The same expression in both, and what each gives. */
        run: (expression) => both((page) => page.run(expression)),
        step: (count = 1, ms) => it.run(`test.step(${count}${ms ? ", " + ms : ""})`),
        quiet: () => it.run("test.quiet()"),
        async same(label, { frames = 2, extra } = {}) {
            await it.quiet(); await it.step(frames); await it.quiet();
            const [js, cs] = await it.run("test.state()");
            if (js.secret || cs.secret) { console.log("THE TOKEN IS SEEN at " + label); counts.different++; }
            const before = counts.parts.canvases?.[1] ?? 0;
            compare(label, js, cs);
            if ((counts.parts.canvases?.[1] ?? 0) > before && it.shots++ < 3) await it.pictures("differ-" + label.replace(/\W+/g, "-").slice(0, 60));
            if (extra) { const [a, b] = await it.run(extra); compare(label + " (" + extra.slice(0, 40) + ")", { extra: a }, { extra: b }); }
            return js;
        },
        /** A press of the mouse where that element is, or at that place of the page. */
        async click(where, { count = 1 } = {}) {
            // Brought in sight, and nothing over it: a press that lands elsewhere proves nothing
            const at = typeof where === "string" ? (await it.run(`(() => { const one = document.querySelector(${JSON.stringify(where)}); one?.scrollIntoView({ block: "nearest" }); const box = one?.getBoundingClientRect(); if (!box?.width) return null; const x = box.x + box.width / 2, y = box.y + box.height / 2; return one.contains(document.elementFromPoint(x, y)) ? [x, y] : null; })()`)) : [where, where];
            if (!at[0] || !at[1]) { compare("there to click: " + where, { there: !!at[0] }, { there: !!at[1] }); it.missed.push(where); return false; }
            await Promise.all(sides.map(async ({ page }, n) => {
                const [x, y] = at[n];
                if (phone) {
                    await page.send("Input.dispatchTouchEvent", { type: "touchStart", touchPoints: [{ x, y }] });
                    await page.send("Input.dispatchTouchEvent", { type: "touchEnd", touchPoints: [] });
                    return;
                }
                await page.send("Input.dispatchMouseEvent", { type: "mouseMoved", x, y });
                for (const type of ["mousePressed", "mouseReleased"]) await page.send("Input.dispatchMouseEvent", { type, x, y, button: "left", clickCount: count });
            }));
            return true;
        },
        async key(key, { code = key, text, hold = 0 } = {}) {
            const number = { Enter: 13, Escape: 27, " ": 32, ArrowLeft: 37, ArrowUp: 38, ArrowRight: 39, ArrowDown: 40 }[key] ?? key.toUpperCase().charCodeAt(0);
            await both((page) => page.send("Input.dispatchKeyEvent", { type: text ? "keyDown" : "rawKeyDown", key, code, text, windowsVirtualKeyCode: number }));
            if (hold) await it.step(hold);
            await both((page) => page.send("Input.dispatchKeyEvent", { type: "keyUp", key, code, windowsVirtualKeyCode: number }));
        },
        type: (text) => both((page) => page.send("Input.insertText", { text })),
        async pictures(name) { for (const side of sides) await side.page.picture(path.join(MINE, "shots", `${name}.${side.name}.png`)); },
        errors: () => sides.map((side) => { if (side.page.errors.some((error) => error.includes("not-a-token"))) { console.log("THE TOKEN IS IN AN ERROR of " + side.name); counts.different++; } return side; }).map((side) => side.page.errors.map((error) => error.replaceAll(side.site.url, "/").split("\n")[0])),
        async close() { if (process.env.COVER) await covered(sides[1].page); for (const side of sides) { await side.browser.close(); side.site.close(); } },
    };
    return it;
}

/** The two started, one frame at a time, each at the same hour. */
export async function begun(both, { frames = 160 } = {}) {
    // A frame at a time at first, and what the browser reads in its own time awaited after each
    for (let n = 0; n < 40; n++) { await both.step(1); await both.quiet(); }
    for (let n = 0; n < 8; n++) { await both.step(Math.ceil(frames / 8)); await both.quiet(); }
    // Whatever each did with its dice while its files came, they start from the same here
    await both.run("void (test.clock.now = 100000, test.clock.seed = 7)");
    // The small map is a picture of one moment, the one its files came at: taken again now, for both at once
    await both.run(`void (() => { const small = globalThis.cosmosVillage?.minimap; (small?.changed ?? small?.Changed)?.call(small, cosmosVillage.view.mapId); })()`);
    // So is what goes by an hour, which each page set its own clock by when it was told: told again, at once
    await both.run(`void (() => {
        const page = globalThis.cosmosVillage, said = test.PLAN.welcome ?? {}, animals = { now: Date.now() / 1000 };
        if (!page) return;
        (page.animals.tellAnimals ?? page.animals.TellAnimals)(animals);
        if (line.last?.readyState === 1) for (const t of ["music", "film"]) if (said[t]) line.tell({ t, [t]: said[t] });
    })()`);
    await both.step(200); await both.quiet();
}
export function done(name) {
    console.log(`${name}: ${counts.same + counts.different} comparisons, ${counts.different} different`);
    console.log(Object.entries(counts.parts).map(([part, [same, different]]) => `${part} ${same + different}${different ? ` (${different} DIFFERENT)` : ""}`).join(", "));
    process.exitCode = counts.different ? 1 : 0;
}
