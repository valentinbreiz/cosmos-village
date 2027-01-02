// How one is as the game draws it (YouPanel), for a version met with a stick: the page has its own, so what is right is said here.
//     BUNDLE=out.js node you.test.mjs
import { check, done, pen, port, same } from "../village.mjs";
import fs from "node:fs";
import path from "node:path";
import { SITE } from "../village.mjs";
globalThis.document.baseURI = "https://a.page/village/";
globalThis.Image = class { set src(_) {} };
const V = port(), RULES = JSON.parse(fs.readFileSync(path.join(SITE, "scene.json"), "utf8")).body;
V.Body.Know(RULES);
const as = (type, one, names) => { for (const name of names) Object.defineProperty(one, `Village$${type}$${name}`, { get: () => (typeof one[name] === "function" ? one[name].bind(one) : one[name]) }); return one; };

/** The panel on a screen that large, with the keeper it is of. */
function you(wide, high) {
    const it = { shown: 0, open: null, told: [] };
    const stage = as("IPanelStage", { Stick: new V.Stick(), Show(panel) { it.shown++; it.open = panel; panel.Fit(it.ctx, wide, high, false); }, Hide(panel) { if (it.open === panel) it.open = null; } }, ["Stick", "Show", "Hide"]);
    it.ctx = pen();
    const tabs = it.tabs = new V.Tabs();
    it.panel = new V.YouPanel(stage, new V.Skin(() => {}), tabs);
    it.panel.Draw();
    it.keeper = new V.BodyKeeper(Object.assign(new V.BodyEvents(), { Change: () => it.panel.Draw() }), as("IBodyView", { Serve() {}, Draw() {} }, ["Serve", "Draw"]));
    it.panel.Serve(it.keeper);
    for (const name of ["Bag", "Build", "Chat"]) tabs.Add(name.toLowerCase(), name, () => true, () => it.told.push(name));
    tabs.Add("you", "You", () => it.keeper.Shown != null, () => it.keeper.Open());
    it.keeper.Offer(true);
    return Object.assign(it, { tell: (food, hearts, done = {}) => it.keeper.Tell({ food, hearts, done }), one: (key) => it.panel.State.find((part) => part.key === key)?.words, part: (key) => it.panel._sheet.Parts.find((part) => part.Key === key), draw: () => { it.ctx.log.lines.length = 0; it.panel.DrawOn(it.ctx); return it.ctx.log.lines; } });
}
const TOLD = [[100, 10], [80, 7], [60, 3], [20, 3], [0, 3], [0, 0], [1, 1]], DONE = [{}, { dig: 12, fish: 31, cook: 9, gather: 449 }, { dig: 999, fish: 999, cook: 999, gather: 999 }];

for (const [name, [wide, high]] of Object.entries({ "a 3DS": [396, 236], "a Vita": [476, 268], "a Switch": [636, 356] })) {
    const it = you(wide, high);
    it.keeper.Open();
    check(`${name}: not before it is known how one is`, it.open === null && it.tabs.Opens !== "you");
    it.tell(80, 7);
    check(`${name}: nor by itself`, it.open === null && it.shown === 0);
    it.keeper.Open();
    check(`${name}: it opens`, it.open === it.panel && it.one("tab:you") === "You" && it.tabs.Opens === "you");
    for (const [food, hearts] of TOLD) for (const made of DONE) {
        it.tell(food, hearts, made);
        const what = `${name}, ${food} ${hearts} ${JSON.stringify(made)}`, panel = it.panel, sizes = panel._sizes, parts = panel._sheet.Parts, all = V.Body.SkillsOf(made);
        same(`${what}: what it says`, [it.one("level"), it.one("being"), it.one("note")], ["You, level " + all.Level, V.Body.CountOf(food, hearts), V.Body.WordsOf(food, hearts)]);
        same(`${what}: each skill`, panel.State.filter((part) => part.key.startsWith("skill:")).map((part) => part.words), all.Skills.map((skill) => `${skill.Name}, level ${skill.Level}. ${skill.Says}`));
        // All of it at once: with a stick there is nothing on it one could go down to
        const inside = panel.Height - sizes.Top - sizes.Bottom, across = panel.Width - 2 * sizes.Side;
        check(`${what}: all of it is seen`, panel.Height <= high && panel.Width <= wide && !panel.IsRolling && parts.every((part) => part.X >= 0 && part.Y >= 0 && part.X + part.Width <= across && part.Y + part.Height <= inside), `${panel.Width} x ${panel.Height}: ` + parts.map((part) => `${part.Key} ${part.X},${part.Y} ${part.Width}x${part.Height}`).join("; "));
        for (const [n, a] of parts.entries()) for (const b of parts.slice(n + 1)) check(`${what}: ${a.Key} and ${b.Key} apart`, a.X + a.Width <= b.X || b.X + b.Width <= a.X || a.Y + a.Height <= b.Y || b.Y + b.Height <= a.Y);
        const being = it.part("being"); same(`${what}: the food is beside the hearts where there is the room`, being.Height, being.Width >= 204 ? 18 : 40);
        it.draw();
    }
    // Empty, it is said as something wrong
    const colour = (food, hearts) => { it.tell(food, hearts); return it.part("note")._colour; };
    same(`${name}: in which colour`, [colour(0, 3), colour(0, 0), colour(1, 3), colour(100, 10)], [V.Skin.Wrong, V.Skin.Wrong, V.Skin.Dim, V.Skin.Dim]);
    it.panel.Begin();
    same(`${name}: one begins on its own name`, it.panel.WordsOn, "You");
    it.panel.Yes(); check(`${name}: where yes does nothing`, it.open === it.panel && it.told.length === 0);
    it.panel.Turn(1); it.panel.Turn(-1); same(`${name}: and goes to the others`, it.told, ["Bag", "Chat"]);
    const shown = it.shown; it.keeper.Tell(null);
    check(`${name}: where nobody is hungry it is gone`, it.open === null && it.shown === shown && it.tabs.Opens === "bag");
    it.tell(50, 5); check(`${name}: and does not come back by itself`, it.open === null);
    it.keeper.Open(); it.panel.Close(); check(`${name}: it closes`, it.open === null && !it.keeper.IsOpen);
    it.keeper.Open(); it.keeper.Offer(false); check(`${name}: and with the connection`, it.open === null);
}

// --- the hearts and the food, on any canvas ---

{
    /** The pixels of it, by where they are. */
    const pixels = (draw) => { const at = new Map(), ctx = new Proxy({}, { get: (own, name) => (name === "fillRect" ? (x, y, wide, high) => { check("a pixel", wide === 1 && high === 1); at.set(x + "," + y, own.fillStyle); } : own[name]), set: (own, name, value) => { own[name] = value; return true; } }); draw(ctx); return at; };
    const moved = (at, x, y) => new Map([...at].map(([key, ink]) => { const [left, top] = key.split(",").map(Number); return [left + x + "," + (top + y), ink]; }));
    const EMPTY = "#6b6478", lost = (at) => [...at.values()].filter((ink) => ink === EMPTY).length, flat = (at) => JSON.stringify([...at]);
    let before = -1;
    for (let hearts = 10; hearts >= 0; hearts--) {
        const at = pixels((ctx) => V.BodyArt.DrawHearts(ctx, hearts, 0, 0));
        same(`${hearts} halves of a heart, elsewhere`, flat(pixels((ctx) => V.BodyArt.DrawHearts(ctx, hearts, 7, 11))), flat(moved(at, 7, 11)));
        check(`${hearts} halves are fewer`, lost(at) > before || hearts === 10, `${lost(at)}, ${before}`); before = lost(at);
    }
    before = -1;
    for (let food = 100; food >= 0; food -= 10) { const at = pixels((ctx) => V.BodyArt.DrawFood(ctx, food, 0, 0)); check(`${food} of food is less`, lost(at) > before || food === 100); before = lost(at); }
    const full = pixels((ctx) => V.BodyArt.DrawHearts(ctx, 10, 0, 0)), xs = [...full.keys()].map((key) => Number(key.split(",")[0])), ys = [...full.keys()].map((key) => Number(key.split(",")[1]));
    check("as large as it says", Math.min(...xs) === 0 && Math.max(...xs) === V.BodyArt.Across - 1 && Math.max(...ys) < V.BodyArt.High);
    same("one alone is the first of them", flat(pixels((ctx) => V.BodyArt.DrawHeart(ctx, 0, 0))), flat(new Map([...full].filter(([key]) => Number(key.split(",")[0]) < 9))));
    check("none is missing", lost(full) === 0 && lost(pixels((ctx) => V.BodyArt.DrawFood(ctx, 1, 0, 0))) > 0);
}
done("you");
