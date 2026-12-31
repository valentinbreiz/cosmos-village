// music.js and film.js against MusicPanel.cs, MusicPlayer.cs and Film.cs: both sides live the same evenings on a page
// of their own (page.mjs), told the same things by the live server, by YouTube's player and by whoever is there.
import { borrow, check, clock, done, pass, pen, people, port, same, scene, site } from "./lights.mjs";
import { dice, pair, quiet } from "./page.mjs";
const V = port(), M = await site("music.js"), F = await site("film.js"), C = await site("club.js"), H = await site("cinema.js"), I = await site("items.js");

// Items.cs is another's: what the film tells it is kept here, and compared with what items.js was told
I.lookWide(true); const WIDE = I.leastZoom(); I.lookWide(false); const NEAR = I.leastZoom();
let wide = false;
borrow(V.Items, { LookWide: (on) => { wide = on; } });
check("one sees that one looks wide", WIDE !== NEAR);

const YOUTUBE = "https://www.youtube-nocookie.com", STUDIO = "5", HALL = "6";
const IDS = ["dQw4w9WgXcQ", "aaaaaaaaaaa", "bbbbbbbbbb-", "c_cccccccc1"];
const maps = scene().maps, studio = maps.find((map) => map.id === STUDIO), hall = maps.find((map) => map.id === HALL);

/** What the page gives a panel, and what the test changes of it. `film`: with what the cinema has besides. */
function maker(film, given) {
    return (world, isPort) => {
        const at = { map: "1", me: null, may: true, manager: false, zoom: 0.75, noName: false, ...given };
        let panel = null;
        const state = () => { if (panel) world.say("state " + JSON.stringify(plainState(panel.state ?? panel.State))); };
        const page = {
            where: () => at.map, me: () => at.me, may: () => at.may,
            ask: (change) => { world.say("the server is asked " + JSON.stringify(change)); return world.promise("ask"); },
            lasts: (k, seconds) => { world.say(`lasts ${k} ${seconds}`); },
            look: () => { world.say("a guest looks"); return world.promise("look"); },
            called: (id) => { world.say("who is " + id); return at.noName ? undefined : world.promise("called"); },
            back: () => world.say("the keys go back"),
            change: () => { world.say("change"); state(); },
        };
        const zoom = () => { world.say("how near"); return at.zoom; }, zoomTo = (to) => { world.say("nearer " + to); at.zoom = to; }, scale = () => (world.width < 760 ? 32 : 48);
        if (film) for (const [id, box] of [["village-film", [980, 60]], ["village-film-fold", [8, 48]]]) world.rects[id] = { left: box[0], top: 8, bottom: box[1], right: box[0] + 280, width: 280, height: box[1] - 8 };
        if (isPort) {
            // The page in C# gives Tasks, another script promises: both are taken
            const task = given.tasks ? (ask) => (what) => { const promise = ask(what); return promise && System.Threading.Tasks.Task.fromPromise(promise, 0); } : (ask) => ask;
            const its = new V.PanelPage(page.where, page.me, page.may, task(page.ask), page.lasts, task(page.look), task(page.called), page.back, page.change);
            panel = film ? new V.Film(its, HALL, () => at.manager, zoom, zoomTo, scale) : V.Music.MakeMusic(its);
            return { at, panel, tell: (news) => panel.Tell(news), moved: () => panel.Moved(), begin: () => panel.Begin(), leave: () => panel.Leave(), draw: () => panel.Draw(), turn: () => panel.Turn(), state: () => plainState(panel.State), hush: () => panel.Hush };
        }
        panel = film ? F.makeFilm({ ...page, hall: HALL, manager: () => at.manager, zoom: (to) => (to === undefined ? zoom() : zoomTo(to)), scale }) : M.makeMusic(page);
        return { at, panel, tell: (news) => panel.tell(news), moved: () => panel.moved(), begin: () => panel.begin(), leave: () => panel.leave(), draw: () => panel.draw(), turn: () => panel.turn(), state: () => plainState(panel.state), hush: () => panel.hush };
    };
}
/** The state with its keys in one order, and numbers to 12 digits. */
function plainState(state) {
    return Object.fromEntries(Object.keys(state).sort().map((key) => [key, typeof state[key] === "number" ? (Number.isFinite(state[key]) ? +state[key].toPrecision(12) : String(state[key])) : state[key] ?? null]));
}

let plays = 0, sat = 0;
const heardOf = {};
/** What is to be seen at least that many times over all the evenings, or the test does not test much. */
const SEEN = { "loadVideoById": 60, "seekTo": 100, "listening": 300, "addEventListener": 100, "\"unMute\"": 100, "\"mute\"": 5, "Trying again": 20, "In some browsers": 3, "Not started": 10, "Paused for you": 40, "does not play this one here": 20,
    "\"do\":\"add\"": 100, "\"do\":\"drop\"": 40, "\"do\":\"skip\"": 100, "lasts": 50, "a guest looks": 40, "keeps village": 40, "The list is full": 3, "That is not the link": 20, "\"trouble\":\"broken\"": 3, "Skip 1/3": 10, "fills the screen": 5,
    "style visibility = hidden": 5, "style visibility = \n": 20, "nearer": 50, "has the keys": 0, "added by Bo": 10, "Sign in to the chat": 20, "Sit down first": 1, "in 60000 ms": 5, "in 5000 ms": 20, "iframe": 100 };
const seen = Object.fromEntries(Object.keys(SEEN).map((key) => [key, 0]));
const listen = (lines) => { const all = lines.join("\n") + "\n"; for (const key in seen) seen[key] += all.split(key).length - 1; };

async function evening(film, seed, given, set, many) {
    const name = film ? "film" : "music", box = film ? "village-film" : "village-music", place = film ? HALL : STUDIO, { roll, pick, chance } = dice(seed);
    const { both, sides } = await pair(maker(film, given), set, listen);
    const click = (id) => (world) => { world.tell(world.id(`${box}-${id}`), "click"); };
    let k = 1;
    const track = () => ({ k: k++, id: pick(IDS), title: pick(["Song", "", null, "千と千尋 — a film", "<img src=x onerror=alert(1)>", "A very long title that goes on and on, until the canopy moves"]), by: pick(["@me", "@bo", "@cy", null, ""]), seconds: pick([0, 60, 215, null, 7200]) });
    let now = null, next = [], began = 0;
    /** What the live server says by now, a copy for each side. */
    const news = () => JSON.stringify({ map: place, now: now && { ...now, into: clock.now - began + roll(5) * 300 - 600 }, next, ...(film && !chance(3) ? { asked: [roll(3), 3] } : {}) });
    const player = (world) => world.id(`${box}-player`).kids.find((kid) => kid.tag === "iframe") ?? null;
    const say = (made, how = {}) => (world) => {
        const frame = player(world), data = typeof made === "function" ? made(world) : made;
        world.tell(null, "message", { origin: how.origin ?? YOUTUBE, source: how.source === undefined ? (frame?.contentWindow ?? { stranger: true }) : how.source, data: how.raw ? data : JSON.stringify(data) }, false);
    };
    const info = (more) => ({ event: "infoDelivery", info: more });
    const BAD = ["", "{", "null", "5", "\"x\"", "[]", "{}", "{\"info\":5}", "{\"info\":null}", "{\"info\":{}}", "{\"event\":\"onReady\"}", "{\"info\":{\"videoData\":5}}", "{\"info\":{\"videoData\":{\"video_id\":7}}}", "{\"info\":{\"playerState\":\"1\",\"duration\":\"9\",\"currentTime\":null}}", "{\"info\":{\"playerState\":1.5}}", "undefined"];
    const MORE = [
        ["what plays changes", 9, () => { now = chance(6) ? null : next.shift() ?? track(); began = clock.now - pick([0, 0, 1500, 30000, 65000.5]); const said = news(); return (_, one) => one.tell(JSON.parse(said)); }],
        ["one more waits", 6, () => { if (next.length < 6) next.push(track()); const said = news(); return (_, one) => one.tell(JSON.parse(said)); }],
        ["one waits no more", 2, () => { next.splice(roll(3), 1); const said = news(); return (_, one) => one.tell(JSON.parse(said)); }],
        ["told again", 4, () => { const said = news(); return (_, one) => one.tell(JSON.parse(said)); }],
        ["told anything", 2, () => { const said = pick([null, undefined, 5, "x", {}, { map: 5 }, { map: place }, { map: place, next: 5, asked: 3 }, { map: "1", now: null, next: [] }, [], { map: place, now: { ...track(), into: undefined }, next: [], asked: [] }]); return (_, one) => one.tell(said && structuredClone(said)); }],
        ["walks", 5, () => { const to = pick([place, place, place, place, "1", "7", null]); return (_, one) => { one.at.map = to; one.moved(); }; }],
        ["is somebody", 2, () => { const me = pick(["@me", "@me", "@me", "@bo", null]); return (_, one) => { one.at.me = me; one.draw(); }; }],
        ["begins", 2, () => (_, one) => one.begin()],
        ["leaves", 1, () => (_, one) => one.leave()],
        ["may or not", 2, () => { const may = !chance(3), manager = chance(2), noName = chance(3); return (_, one) => { Object.assign(one.at, { may, manager, noName }); one.draw(); }; }],
        ["draws", 1, () => (_, one) => one.draw()],
        ["listens or stops", 4, () => (chance(2) ? click("listen") : (_, one) => one.turn())],
        ["skips", 3, () => click("skip")],
        ["folds", 2, () => click("fold")],
        ["the lights", film ? 0 : 2, () => click("lights")],
        ["how loud", 2, () => { const to = String(roll(21) * 5), last = chance(2); return (world) => { const range = world.id(box + "-volume"); range.set = to; world.tell(range, "input"); if (last) world.tell(range, "change"); }; }],
        ["takes one off", 3, () => { const n = roll(3); return (world) => { const cross = world.id(box + "-next").kids[n]?.kids.find((kid) => kid.tag === "button"); if (cross && !cross.disabled) world.tell(cross, "click"); }; }],
        ["writes a link", 5, () => { const text = pick(["https://youtu.be/" + pick(IDS), "youtube.com/watch?v=" + pick(IDS), "  ", "", "hello", "https://evil.example/" + IDS[0]]); return (world) => { const link = world.id(box + "-link"); link.set = text; world.tell(link, "input"); }; }],
        ["adds it", 6, () => (world) => { world.tell(world.id(box + "-form"), "submit"); }],
        ["the server answers", 9, () => { const answer = pick([{}, {}, {}, { error: "gone" }, { error: "full" }, { error: "unknown" }, { error: "slow down" }, { error: "refused" }, { error: "lost" }, { error: "off" }, { error: "stands" }, { error: "theirs" }, { error: "what is this" }, { error: "unreachable" }]); return (world) => world.settle("ask", { ...answer }); }],
        ["a name comes", 4, () => { const who = pick(["Bo", "Cy <b>", null, undefined, ""]); return (world) => world.settle("called", who); }],
        ["what a guest reads comes", 4, () => { const said = chance(4) ? "null" : news(); return (world) => world.settle("look", JSON.parse(said)); }],
        ["Escape", 1, () => { const key = pick(["Escape", "a"]); return (world) => { world.tell(world.id(box + "-link"), "keydown", { key }); }; }],
        ["the player takes the keys", 2, () => { const over = !chance(3), it = !chance(3); return (world) => { const frame = player(world); world.hovered = over ? world.id(box + "-player") : null; if (frame && it) world.active = frame; world.tell(null, "blur"); }; }],
        ["the player is there", 6, () => say(pick([{ event: "onReady" }, { event: "initialDelivery", info: {} }, info(null)]))],
        ["the player says all", 14, () => { const id = chance(8) ? pick(IDS) : now?.id ?? IDS[0], state = pick([1, 1, 1, 1, 3, -1, 2, 5]), away = pick([0, 0, 0.4, 1.6, -3, 40]), duration = pick([0, 60, 215.4, 215.4, 3000]), isLive = chance(6), into = Math.max(0, (clock.now - began) / 1000 + away); plays += state === 1; return say(info({ videoData: { video_id: id, isLive, title: "x" }, playerState: state, currentTime: into, duration })); }],
        ["the player goes on", 9, () => { const away = pick([0, 0, 0, 2, -8]), into = Math.max(0, (clock.now - began) / 1000 + away); return say(info({ currentTime: into })); }],
        ["the player's state", 6, () => { const state = pick([1, 1, 2, 3, 0, -1]); return say(info({ playerState: state })); }],
        ["the player fails", 3, () => { const code = pick([5, 5, 5, 150, 101, 2, "5", null, undefined, { code: 5 }]); return say({ event: "onError", info: code }); }],
        ["the player says nothing one knows", 2, () => say(pick(BAD), { raw: true })],
        ["another says it", 2, () => { const how = pick([{ origin: "https://www.youtube.com" }, { origin: "https://www.youtube-nocookie.com.evil.example" }, { origin: "null" }, { source: { stranger: true } }, { source: null }, { origin: "http://www.youtube-nocookie.com" }]); return say(info({ videoData: { video_id: now?.id, isLive: false }, playerState: 1, currentTime: 5, duration: 60 }), how); }],
        ["time goes", 12, () => { pass(pick([10, 40, 249, 251, 300, 1000, 3000, 3001, 8001, 9001])); return () => {}; }],
        ["a while goes", 2, () => { pass(pick([20000, 60001])); return () => {}; }],
        // --- the cinema alone ---
        ["the engine draws the hall", film ? 12 : 0, () => { const px = pick([31.2, 48]), x = roll(400) - 100, y = roll(300) - 100; return (world, one, isPort) => { if (isPort) V.Cinema.DrawHall(pen(), hall, px, x, y, world.width, world.height, [], clock.now); else H.drawHall(pen(), hall, px, x, y, world.width, world.height, [], clock.now); }; }],
        ["sits or gets up", film ? 6 : 0, () => { const row = pick([11.25, 11.25, 12.5, 14, null]), px = 48; sat += row !== null; return (world, one, isPort) => {
            if (one.at.map !== HALL) return null;
            const camera = { x: 0, y: 0 }, at = { x: 8, y: row ?? 12 }, stands = { x: 8, y: row === null ? 12 : row + 1 };
            if (isPort) V.Cinema.FrameHall(hall, px, camera, world.width, world.height, at, Object.assign(new V.Person(), { RenderX: stands.x, RenderY: stands.y })); else H.frameHall(hall, px, camera, world.width, world.height, at, { renderX: stands.x, renderY: stands.y });
            return [+camera.x.toPrecision(12), +camera.y.toPrecision(12), isPort ? (wide ? WIDE : NEAR) : I.leastZoom()];
        }; }],
        ["the window changes", film ? 2 : 0, () => { const [width, height] = pick([[1280, 800], [390, 844], [760, 500], [761, 420], [1920, 1080]]), low = roll(2) * 40, fills = !chance(3); return (world) => {
            Object.assign(world, { width, height, fills });
            world.rects["village-ways"] = low ? { left: 0, right: 100, top: height - low, bottom: height, width: 100, height: low } : { left: 0, right: 0, top: 0, bottom: 0, width: 0, height: 0 };
            world.rects["village-film"].left = width - 290;
            world.enter();
            world.tell(null, "resize");
        }; }],
        ["watches", film ? 4 : 0, () => click("watch")],
        ["the whole screen", film ? 1 : 0, () => click("full")],
    ];
    const bag = MORE.flatMap((one) => Array(one[1]).fill(one));
    await both(`${name} ${seed}, to begin with`, null);
    if (given.me === undefined) await both(`${name} ${seed}, a guest comes`, (_, one) => one.begin());
    for (let n = 0; n < many; n++) {
        const [what, , make] = pick(bag), act = make();
        heardOf[what] = (heardOf[what] ?? 0) + 1;
        await both(`${name} ${seed}, ${n}, ${what}`, (world, one, isPort) => { const gave = act(world, one, isPort); return Array.isArray(gave) ? gave : null; });
        await both(`${name} ${seed}, ${n}, after ${what}`, (_, one) => [one.state(), film ? one.hush() : null]);
        const at = clock.now;
        if (film) same(`${name} ${seed}, ${n}, the hall`, H.hallAt(at), V.Cinema.HallAt(at));
        else same(`${name} ${seed}, ${n}, the lights`, C.level(STUDIO, at), V.Club.Level(STUDIO, at));
        if (film && n % 5 === 0) {
            const [js, cs] = [pen(), pen()];
            H.drawCanopy(js, "buildings.cinema", 0, 0, 16, at); V.Cinema.DrawCanopy(cs, "buildings.cinema", 0, 0, 16, at);
            same(`${name} ${seed}, ${n}, the canopy`, js.log.lines, cs.log.lines);
        }
    }
    for (const { world } of sides) world.timers.length = 0;
}

/** What chance seldom leads to, step by step: a player that stumbles until the page gives up, and one sent after the others. */
async function byHand(film) {
    const box = film ? "village-film" : "village-music", place = film ? HALL : STUDIO, name = (film ? "film" : "music") + " by hand";
    const { both, sides } = await pair(maker(film, { me: "@me", map: place }), {}, listen);
    const says = (data) => (world) => { const frame = world.id(box + "-player").kids[0]; world.tell(null, "message", { origin: YOUTUBE, source: frame?.contentWindow ?? {}, data: JSON.stringify(data) }, false); };
    const one = (k, id, more = {}) => ({ map: place, now: { k, id, title: "T" + k, by: "@me", seconds: 600, into: 0, ...more }, next: [] });
    const step = async (what, act) => { await both(`${name}, ${what}`, act); await both(`${name}, ${what}, the state`, (_, side) => [side.state()]); };
    await step("one plays", (_, side) => { side.tell(one(1, IDS[0])); side.turn(); });
    // Three new players for one video, then no more. Another of the list has three of its own, and so has the same once it played
    for (const [k, id] of [[1, IDS[0]], [2, IDS[0]], [3, IDS[1]]]) {
        await step(`track ${k}`, (_, side) => side.tell(one(k, id)));
        for (let n = 0; n < 6; n++) {
            await step(`${k} stumbles, ${n}`, says({ event: "onError", info: 5 }));
            for (const ms of [2999, 1]) { pass(ms); await step(`${k} stumbled, ${n}, ${ms} ms later`, () => {}); }
            await step(`${k} is there again, ${n}`, says({ event: "onReady" }));
            if (k === 3 && n === 1) await step("it plays at last", says({ info: { videoData: { video_id: id }, playerState: 1, currentTime: 6, duration: 600 } }));
        }
        pass(9001);
        await step(`${k}, and nothing more`, () => {});
    }
    await step("stopped", (_, side) => side.turn());
    // Further and further from the others, on both ends of what is let go
    await step("again", (_, side) => { side.tell(one(4, IDS[2])); side.turn(); });
    const began = clock.now;
    await step("it plays", says({ info: { videoData: { video_id: IDS[2] }, playerState: 1, currentTime: 0, duration: 600 } }));
    for (const away of [0, 1.499, 1.501, -1.499, -1.501, 1.6, -20, 300, 0.2]) for (const ms of [100, 7899, 101]) {
        pass(ms);
        await step(`${away} s away, ${ms} ms later`, says({ info: { currentTime: Math.max(0, (clock.now - began) / 1000 + away) } }));
    }
    // To its end, where there is nothing left to go to, then a live one, joined where it is
    for (const ms of [1000 * (597 - (clock.now - began) / 1000), 2500, 9000]) { pass(ms); await step(`near its end, ${ms}`, says({ info: { currentTime: 500 } })); }
    await step("a live one", (_, side) => side.tell(one(5, IDS[3], { seconds: 0, into: 90000 })));
    for (let n = 0; n < 4; n++) { pass(5000); await step(`the live one goes on, ${n}`, says({ info: { videoData: { video_id: n ? IDS[3] : IDS[2], isLive: true }, playerState: 1, currentTime: 7, duration: 0 } })); }
    for (const [ms, state] of [[100, 2], [100, 1], [100, 3], [9001, 3], [100, 0], [100, 5], [9001, null], [100, 1], [100, -1], [8999, null], [2, null]]) { pass(ms); await step(`state ${state}, ${ms}`, says({ info: { playerState: state } })); }
    for (const { world } of sides) world.timers.length = 0;
}
await byHand(false);
await byHand(true);

const WINDOWS = [{}, { width: 390, height: 844 }, { still: true }, { kept: null }, { kept: { "village.music.volume": "35.4", "village.film.volume": "250", "village.music.lights": "off" } }, { still: true, kept: { "village.music.volume": "loud", "village.film.volume": "-3", "village.music.lights": "on" } }, { kept: { "village.music.volume": "", "village.music.lights": "" } }];
const only = Number(process.env.SEED);
for (let seed = 1; seed <= 38; seed++) for (const film of [false, true]) {
    if (only && seed !== only) continue;
    await evening(film, seed * 7919, seed % 4 === 0 ? { tasks: seed % 8 === 0 } : { tasks: seed % 2 === 0, me: "@me", map: seed % 3 ? (film ? HALL : STUDIO) : "1" }, WINDOWS[seed % WINDOWS.length], 420);
}
if (!only) {
    check("everything was done", Object.keys(heardOf).length >= 38, JSON.stringify(heardOf));
    check("the player played, one sat", plays > 500 && sat > 200, `${plays} ${sat}`);
    for (const key in SEEN) check("seen: " + key, seen[key] >= SEEN[key], `${seen[key]} times`);
    if (process.env.SAY) console.log(JSON.stringify(seen));
}
quiet();
done("music, film: the panels and the player");
