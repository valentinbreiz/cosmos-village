// arcade.js against Arcade.cs: how the cabinet is laid out and drawn, how games are found, and whole visits to it on
// a page of each side's own (page.mjs), with the site's own games.json.
import fs from "node:fs";
import path from "node:path";
import { check, done, pass, port, same, sameDrawing, SITE, site } from "../village.mjs";
import { dice, pair, quiet } from "./page.mjs";
const V = port(), A = await site("arcade.js"), P = V.Arcade;
const GAMES = JSON.parse(fs.readFileSync(path.join(SITE, "games.json"), "utf8")).games;

// --- the games ---

same("ordered", A.ordered(GAMES), P.Ordered(GAMES));
const ODD = [["a", "'zebra", "x"], ["b", "Àpple", "y"], ["c", "apple", "z"], ["d", "...", ""], ["e", "Zebra", "É"], ["f", "10", "9"], ["g", "9", "10"], ["h", "apple", "again"], ["i/j?#&", "千と", "Ω ß ﬁ"]];
same("ordered, odd ones", A.ordered(ODD), P.Ordered(ODD));
const before = JSON.stringify(ODD);
P.Ordered(ODD);
check("the list given stays as it is", JSON.stringify(ODD) === before);
let found = 0;
for (const game of [...GAMES, ...ODD]) {
    same("addresses of " + game[0], [A.playerOf(game), A.pictureOf(game), A.pageOf(game)], [P.PlayerOf(game), P.PictureOf(game), P.PageOf(game)]);
    for (const typed of ["", " ", "a", "game", "GAME of", game[1], game[2], game[1].slice(1, 5) + " " + game[2].slice(0, 3), "joao", "João!", "zz zz", "É", "'", "it's", "\t", "fi", "SS", "9"]) {
        const js = A.meant(game, typed);
        found += js;
        same(`${game[1]} for ${typed}`, js, P.Meant(game, typed));
    }
}
check("some were found", found > 300);
for (const key of ["ArrowLeft", "ArrowRight", "ArrowUp", "ArrowDown", "ArrowUpLeft", "Enter"]) for (let count = 0; count < 12; count++) for (let columns = 1; columns < 6; columns++) for (let at = 0; at < Math.max(1, count); at++)
    same(`step ${key} from ${at} of ${count} by ${columns}`, A.step(at, key, count, columns), P.Step(at, key, count, columns));

// --- the cabinet, in windows of every size and for screens of every kind ---

const LOOKS = [["red", P.s_red], ["green", P.s_green]].map(([, look]) => [{ stripes: look.Stripes, ball: look.Ball, button: look.Button }, look]);
const pen = (ctx) => { const canvas = { getContext: () => ctx }; for (const side of ["width", "height"]) Object.defineProperty(canvas, side, { set: (value) => ctx[side + "Is"](value) }); return canvas; };
let shrunk = 0;
for (const touch of [false, true]) for (const ratio of [1, 2, 3, 1.25, 1.5, 2.625, 0.9, undefined]) for (let n = 0; n < 160; n++) {
    const width = 200 + (n * 97) % 2100, height = 180 + (n * 61) % 1300, js = A.fit(width, height, touch, ratio), cs = P.Fit(width, height, touch, ratio);
    same(`fit ${width}x${height} ${touch} ${ratio}`, js, cs);
    shrunk += js.shrink < 1;
    const [a, b] = LOOKS[n % 2];
    if (n % 2 === 0 || ratio === 1) sameDrawing(`drawn ${width}x${height} ${touch} ${ratio}`, (ctx) => A.draw(pen(ctx), js, a), (ctx) => P.Draw(pen(ctx), cs, b));
}
check("some frames were made smaller", shrunk > 50, String(shrunk));

// --- visits ---

const SEEN = { "asks file:": 30, "allow-scripts allow-same-origin": 100, "opens": 60, "closes": 60, "Nothing to see": 20, "Loading": 100, "aria-selected": 1000, "The machine does not start": 8, "village-arcade-search has the keys": 50, "village-arcade-games has the keys": 20,
    "style transform = scale": 5, "canvas has the keys": 20, "leaves the keys": 1, "cancel on village-arcade prevented": 10, "mousedown on": 40, "keydown on village-arcade-search prevented stopped": 200, "scrolls to": 500, "\"game\":\"": 200, "data-small": 200, "data-touch": 100 };
const seen = Object.fromEntries(Object.keys(SEEN).map((key) => [key, 0]));
const listen = (lines) => { const all = lines.join("\n") + "\n"; for (const key in seen) seen[key] += all.split(key).length - 1; };

const make = (world, isPort) => {
    let arcade = null;
    const map = world.first("canvas"), state = () => arcade && (arcade.state === undefined ? arcade.State : arcade.state);
    Object.assign(world.sizes, { "village-arcade-room": [world.width, world.height], "village-arcade-games": [260, 150], "village-arcade-name": [130, 20] });
    const say = (words) => { world.say("said over the map: " + words); }, change = () => { world.say("change " + JSON.stringify(state() ?? null)); };
    arcade = isPort ? new P(map, say, change) : A.makeArcade({ canvas: map, say, on: { change } });
    const piece = (key) => (isPort ? { definitionKey: key } : { definitionKey: key });
    return { is: (key) => (isPort ? arcade.Is(piece(key)) : arcade.is(piece(key))), play: (key) => { isPort ? arcade.Play(piece(key)) : arcade.play(piece(key)); }, open: () => (isPort ? arcade.Open : arcade.open), state: () => state() ?? null };
};
const SETS = [{}, { width: 390, height: 844, touch: true, ratio: 3 }, { width: 844, height: 390, touch: true, ratio: 2 }, { width: 1920, height: 1080, ratio: 1.25 }, { width: 300, height: 420, touch: true }];
const answer = (body, ok = true) => ({ ok, json: () => (body instanceof Error ? Promise.reject(body) : Promise.resolve(structuredClone(body))) });
const SAID = [["the games", () => answer({ games: GAMES })], ["not found", () => answer({}, false)], ["no JSON", () => answer(new SyntaxError("no"))], ["no games in it", () => answer({})], ["nothing", () => answer(null)], ["one game", () => answer({ games: [GAMES[3]] })], ["no game", () => answer({ games: [] })]];

const only = Number(process.env.SEED);
for (let seed = 1; seed <= 36; seed++) {
    if (only && seed !== only) continue;
    const { roll, pick, chance } = dice(seed * 6271), { both } = await pair(make, SETS[seed % SETS.length], listen);
    const id = (name) => "village-arcade" + name;
    const frame = (world) => world.id(id("-screen")).kids.find((kid) => kid.tag === "iframe") ?? null;
    /** An element the hand is on: down, up. */
    const press = (find, elsewhere) => (world) => { const at = find(world), from = elsewhere ? elsewhere(world) : at; if (!at || !from) return; world.tell(from, "mousedown"); if (from.isConnected && at.isConnected) world.tell(at, "click"); };
    const key = (key, more = {}, on = null) => (world) => { world.tell(on ? world.id(on) : world.active, "keydown", { key, ...more }); };
    const MORE = [
        ["plays", 8, () => { const piece = pick(["recreation.arcade.red", "recreation.arcade.green", "recreation.arcade.blue", "recreation.arcade."]); return (_, one) => one.play(piece); }],
        ["plays twice", 1, () => (_, one) => { one.play("recreation.arcade.red"); one.play("recreation.arcade.green"); }],
        ["games.json comes", 7, () => { const [, made] = seed % 3 === 0 && chance(2) ? pick(SAID) : SAID[0]; return (world) => world.settle("fetch", made()); }],
        ["games.json does not", 1, () => (world) => world.settle("fetch", new TypeError("no network"), true)],
        ["clicks a game", 7, () => { const n = roll(GAMES.length); return press((world) => { const list = world.id(id("-games")).kids.filter((kid) => !kid.hidden); return list[n % Math.max(1, list.length)]?.kids[n % 3] ?? null; }); }],
        ["types", 7, () => { const typed = pick(["", "a", "o", "game", "the", "zzzz", "Bart", "it's", "joao gab", "2048"]); return (world) => { const search = world.id(id("-search")); if (!world.id(id("")).open) return; search.set = typed; world.tell(search, "input"); }; }],
        ["an arrow", 16, () => key(pick(["ArrowLeft", "ArrowRight", "ArrowDown", "ArrowUp", "ArrowDown", "ArrowRight"]), {}, id("-search"))],
        ["Enter", 5, () => key("Enter", {}, pick([id("-search"), id("-search"), id("-games"), id("-back"), id("-page")]))],
        ["a key for nobody", 3, () => key(pick(["Enter", "ArrowDown", "Escape", "x"]), pick([{ repeat: true }, { ctrlKey: true }, { altKey: true }, { metaKey: true }, { shiftKey: true }, { isComposing: true }, {}]), id("-search"))],
        ["a key on the map", 2, () => (world) => { world.tell(world.first("canvas"), "keydown", { key: pick2 }); }],
        ["Escape", 4, () => (world) => { const box = world.id(id("")); if (box.open && !world.tell(box, "cancel", {}, false).defaultPrevented && world.lines.at(-1) === "cancel on village-arcade") box.close(); }],
        ["the games again", 4, () => press((world) => world.id(id("-back")))],
        ["quits", 3, () => press((world) => world.id(id("-quit")))],
        ["beside the cabinet", 3, () => { const at = pick([id(""), id("-room")]), other = chance(3) ? id("-games") : null; return press((world) => world.id(at), other && ((world) => world.id(other))); }],
        ["on the cabinet", 4, () => { const at = pick([id("-sign"), id("-panel"), id("-page"), id("-cabinet"), id("-note")]); return press((world) => world.id(at)); }],
        ["the game is there", 6, () => (world) => { const at = frame(world); if (at) world.tell(at, "load", {}, false); }],
        ["a button of the panel has the keys", 2, () => (world) => { world.active = world.id(id("-back")); }],
        ["time goes", 6, () => { pass(pick([100, 1499, 1500, 4000])); return () => {}; }],
        ["the window changes", 4, () => { const width = 200 + roll(1700), height = 200 + roll(1000), touch = seed % 5 === 0 ? chance(2) : null; return (world) => {
            Object.assign(world, { width, height, columns: 1 + (width >> 7) % 5, ...(touch === null ? {} : { touch }) });
            world.sizes["village-arcade-room"] = [width, height];
            world.enter();
            world.tell(null, "resize");
        }; }],
    ];
    const pick2 = pick(["ArrowUp", "Enter", "a"]);
    const bag = MORE.flatMap((one) => Array(one[1]).fill(one));
    await both(`visit ${seed}, to begin with`, (_, one) => ["recreation.arcade.red", "recreation.arcade", "music.speaker", "recreation.arcade.x.green"].map(one.is));
    await both(`visit ${seed}, the first`, (_, one) => one.play("recreation.arcade.red"));
    for (let n = 0; n < 260; n++) {
        const [what, , made] = pick(bag), act = made();
        await both(`visit ${seed}, ${n}, ${what}`, (world, one) => { act(world, one); return null; });
        if (what === "the game is there" && chance(2)) for (const ms of [1499, 1]) { pass(ms); await both(`visit ${seed}, ${n}, there since ${ms} ms`); }
        await both(`visit ${seed}, ${n}, after ${what}`, (world, one) => [one.open(), one.state(), !!frame(world), world.id(id("-games")).kids.length]);
    }
}
if (!only) for (const what in SEEN) check("seen: " + what, seen[what] >= SEEN[what], `${seen[what]} times`);
if (process.env.SAY) console.log(JSON.stringify(seen));
quiet();
done("arcade");
