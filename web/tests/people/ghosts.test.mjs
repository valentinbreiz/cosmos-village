import { clock, dice, done, pass, port, same, sameDrawing, check, site, scene } from "../village.mjs";
import { exact, offscreen, picker, picture, SIZES, TEXTS } from "./people.mjs";
const V = port(), G = V.Ghosts, S = await site("ghosts.js");

same("what is told of them", [S.STAY_MS, S.FADE_MS, S.MOST, S.FACING_MS, S.RIGHT, S.UP, S.LEFT, S.DOWN, S.WIDE, S.HIGH, S.HEAD_X, S.HEAD_Y, S.HEM_FRAMES],
    [G.StayMs, G.FadeMs, G.Most, G.FacingMs, G.Right, G.Up, G.Left, G.Down, G.Wide, G.High, G.HeadX, G.HeadY, G.HemFrames]);

const FIELDS = ["born", "last", "until", "seen", "x", "y", "vx", "vy", "toX", "toY", "rest", "bend", "beat", "id", "map", "name", "picture"];
const CAPITAL = FIELDS.map((name) => name[0].toUpperCase() + name.slice(1));
const sameGhost = (name, js, cs) => exact(name, FIELDS.map((key) => js[key]), CAPITAL.map((key) => cs[key]));
const NOTE = ["id", "name", "picture", "map", "x", "y", "shown", "way"];
const sameList = (name, now) => {
    const a = S.list(now), b = G.List(now);
    // A page reads it: the very names of the JavaScript, not only the values
    return exact(name, a.flatMap((one) => NOTE.map((key) => one[key])), b.flatMap((one) => NOTE.map((key) => one[key])))
        && check(name + ", its keys", !b.length || Object.keys(b[0]).sort().join() === [...NOTE].sort().join());
};
const textures = (n) => { const image = picture(SIZES[n % SIZES.length], n); return { js: { loaded: true, failed: false, image }, cs: Object.assign(new V.Texture(), { Loaded: true, Failed: false, Image: image }) }; };
const blank = { js: { loaded: false, failed: false, image: picture([5, 5]) }, cs: Object.assign(new V.Texture(), { Image: picture([5, 5]) }) };

// --- who comes, who stays, who leaves ---

const pick = picker(5);
const IDS = [...Array.from({ length: 13 }, (_, n) => `@someone${n}:matrix.org`), "", "\u{1F47B}", "\ud83d", "@\u00e9l\u00e8ve:x"];
for (let n = 0; n < 6000; n++) {
    const id = pick.among(IDS), map = String(1 + Math.floor(pick.next() * 3)), what = pick.next();
    if (what < 0.45) { const name = pick.among([...TEXTS.slice(0, 5), null, undefined, "Ann"]); sameGhost(`haunt ${n}`, S.haunt(id, name, map), G.Haunt(id, name, map)); }
    else if (what < 0.6) { const address = pick.among(["", null, undefined, "/face.png", "blob:x"]); S.dress(id, address); G.Dress(id, address); }
    else if (what < 0.7) { S.leave(id); G.Leave(id); }
    else if (what < 0.705) { S.clear(); G.Clear(); }
    else if (what < 0.75) { const at = clock.now - 500; S.leave(id, at); G.Leave(id, at); }
    sameList(`list ${n}`, n % 2 ? undefined : clock.now + 700);
    same(`where ${n}`, S.ghostAt(id, map), G.GhostAt(id, map));
    pass(pick.among([1, 16, 300, 900, 1200, 4000, 100]));
    if (n % 700 === 699) pass(25000);
}
same("an id that is a number", S.haunt(12, 34, 56).id, G.Haunt(12, 34, 56).Id);
S.clear(); G.Clear();
same("none left", S.list(), G.List());

// By round times, so that the limits are met to the millisecond, and at another hour than the page's
let met = 0;
for (let n = 0; n < 12000; n++) {
    const id = "@r" + Math.floor(pick.next() * 11), what = pick.next(), at = clock.now + pick.among([0, 0, 0, 400, -400]);
    if (what < 0.5) sameGhost(`haunt at ${n}`, S.haunt(id, "one", "1", at), G.Haunt(id, "one", "1", at));
    else if (what < 0.75) { S.leave(id, at); G.Leave(id, at); }
    for (const now of [at, at + 400]) { sameList(`list at ${n}`, now); met += S.list(now).some((one) => one.shown === 0); }
    pass(pick.among([0, 0, 400, 400, 1200, n % 50 ? 0 : 18800]));
}
check("some were at the very end", met > 100, String(met));
S.clear(); G.Clear();

// --- where they may fly, which way they look ---

const MAPS = scene().maps;
const AREA = ["left", "right", "top", "bottom"];
for (const map of MAPS) for (const px of [8, 16, 20.8, 32, 47.3, 64, 128]) for (let n = 0; n < 40; n++) {
    const camera = [pick.between(-300, map.width * px), pick.between(-300, map.height * px)], size = pick.among([[1280, 800], [390, 844], [100, 90], [2560, 1440], [0, 0]]);
    const args = [map, px, ...camera, ...size, ...pick.among([[], [0], [240], [900]])];
    const a = S.sight(...args), b = G.Sight(...args);
    exact(`sight ${map.id} ${px} ${n}`, AREA.map((key) => a[key]), [b.Left, b.Right, b.Top, b.Bottom]);
}
let equal = 0;
for (let px = 20; px < 200; px += 5) for (let high = 160; high < 700; high++) {
    const a = S.sight(MAPS[0], px, 0, 0, 1280, high), b = G.Sight(MAPS[0], px, 0, 0, 1280, high);
    equal += Math.min(MAPS[0].height, high / px) - 1.6 === 150 / px;
    exact(`sight, a low window ${px} ${high}`, AREA.map((key) => a[key]), [b.Left, b.Right, b.Top, b.Bottom]);
}
check("a window just high enough", equal > 3, String(equal));
for (let n = 0; n < 2000; n++) {
    const vx = pick.among([0, 0.34, -0.34, pick.between(-3, 3)]), vy = pick.among([0, vx, -vx, 0.36, pick.between(-3, 3)]), last = pick.among([0, 1000, 5000]);
    same(`facing ${n}`, S.facing({ vx, vy, last }, 4000 + (n % 3) - 1), G.Facing({ Vx: vx, Vy: vy, Last: last }, 4000 + (n % 3) - 1));
}

// --- one that flies, picture by picture, with the same dice ---

const ways = new Set();
for (let run = 0; run < 24; run++) {
    const js = S.haunt("@" + run, "one", "1"), cs = G.Haunt("@" + run, "one", "1");
    let left = 5, top = 5, wide = 20, high = 12;
    for (let n = 0; n < 900; n++) {
        if (n % 97 === 0) { left += pick.between(-9, 9); top += pick.between(-5, 5); }
        if (n % 311 === 0) { wide = pick.among([20, 3, 0, 45]); high = pick.among([12, 0, 2, 30]); }
        if (n % 401 === 400) { const at = clock.now; S.haunt("@" + run, "", "1", at); G.Haunt("@" + run, "", "1", at); }
        const area = { left, right: left + wide, top, bottom: top + high }, seconds = pick.among([0, 0.004, 0.0166, 0.0166, 0.05]);
        const seed = clock.seed, own = n % 3 ? undefined : Math.random;
        S.fly(js, area, seconds, clock.now, own);
        const after = clock.seed;
        clock.seed = seed;
        G.Fly(cs, new G.Area(area.left, area.right, area.top, area.bottom), seconds, clock.now, own);
        sameGhost(`flight ${run} ${n}`, js, cs);
        check(`dice ${run} ${n}`, after === clock.seed);
        ways.add(S.facing(js, clock.now + 5000));
        pass(16.6);
    }
}
check("it flew every way", ways.size === 4, [...ways].join());
S.clear(); G.Clear();

// --- one drawing: each way, each frame, each size, a face or eyes ---

let drawn = 0;
for (const canvases of [false, true]) {
    if (canvases) offscreen.on();
    else offscreen.off();
    for (let n = 0; n < 5200; n++) {
        const px = pick.among([4, 8, 16, 20.8, 32, 41.6, 64, 100, 192]), ratio = pick.among([1, 1, 1.5, 2, 2.625, 0.75]);
        const x = pick.between(-50, 1300), y = pick.between(-50, 900), now = pick.among([0, 129, 130, 3899, 3900, pick.between(0, 200000)]);
        const how = { way: n % 4, trail: pick.among([-1, 1, 0, 0.5, -0.5, 0.49, pick.between(-1, 1)]), talking: n % 3 === 0, beat: Math.floor(pick.next() * 64) };
        if (n % 2) how.picture = picture(SIZES[n % SIZES.length], n % 26);
        drawn += sameDrawing(`ghost ${n}, ${px}px, way ${how.way}`, (ctx) => S.drawGhost(ctx, x, y, px / 16, ratio, how, now),
            (ctx) => G.DrawGhost(ctx, x, y, px / 16, ratio, how.picture, how.way, how.trail, how.talking, how.beat, now)) || 0;
    }
}
sameDrawing("a ghost of whom nothing is said", (ctx) => S.drawGhost(ctx, 10, 20, 2, 1), (ctx) => G.DrawGhost(ctx, 10, 20, 2, 1));
// Its eyes are shut until 130 ms: at the time none is given for, they still are
sameDrawing("at no time given", (ctx) => S.drawGhost(ctx, 10, 20, 2, 1, { beat: 129.5 / 97 }), (ctx) => G.DrawGhost(ctx, 10, 20, 2, 1, undefined, undefined, undefined, undefined, 129.5 / 97));
check("ghosts were drawn", drawn > 100000, String(drawn));
// Shown small once for each picture, whatever the times it is drawn
{
    const one = picture([77, 33]), counts = [];
    for (const draw of [(ctx) => S.drawGhost(ctx, 0, 0, 2, 1, { picture: one }), (ctx) => G.DrawGhost(ctx, 0, 0, 2, 1, one)]) {
        offscreen.made = 0;
        for (let n = 0; n < 5; n++) sameDrawing("again " + n, draw, draw);
        counts.push(offscreen.made);
    }
    same("made once", counts, [1, 1]);
}

// --- the members who have no heart left ---

for (let n = 0; n < 9000; n++) {
    const id = "@m" + (n % 7), what = pick.next();
    if (what < 0.12) { const is = pick.next() < 0.6, wait = pick.among([undefined, 0, 0, 700, 40]); S.become(id, is, wait); G.Become(id, is, wait); }
    else if (what < 0.13) { S.become(undefined, true); G.Become(undefined, true); }
    else if (what < 0.135) { const kept = ["@m1", undefined, "@m2", "@m3"]; S.onlyHaunted(kept); G.OnlyHaunted(kept); }
    same(`seen as one ${n}`, S.isGhost(id), G.IsGhost(id));
    same(`seen as one later ${n}`, S.isGhost(id, clock.now + 500), G.IsGhost(id, clock.now + 500));
    const px = pick.among([20.8, 32, 64]), x = 5 + (n % 7) + Math.sin(n / 40) * pick.among([2, 2, 2, 30]);
    const texture = n % 3 === 0 ? textures(n % 5) : n % 3 === 1 ? { js: null, cs: null } : blank, at = n % 5 ? undefined : clock.now;
    sameDrawing(`haunted ${n}`, (ctx) => S.drawHaunted(ctx, id, texture.js, x, x * px - 40.3, 200, px, at), (ctx) => G.DrawHaunted(ctx, id, texture.cs, x, x * px - 40.3, 200, px, at), pick.among([1, 2, 1.25, 0]));
    pass(pick.among([16.6, 16.6, 0, 33, 260]));
}

// Those limits to the bit: a quarter of a second, a tile at once, a slow pace, the left edge of the map, twice at the same time
const STEPS = [[125, 0.04375], [125, -0.04375], [125, 0.05], [125, 0.04], [250, 0.5], [249, 0.5], [250, 1], [200, 1], [200, -1], [200, 0.999], [0, 0.5], [0, 0], [16, 0.1], [300, 0.1]];
for (let n = 0; n < 4000; n++) {
    const id = "@s" + n, start = pick.among([0, 0.25, 0.5, 7]), now = pick.among([0, 5000]);
    let x = start, at = clock.now + now;
    S.become(id, true, 0, at - 100); G.Become(id, true, 0, at - 100);
    for (let k = 0; k < 4; k++) {
        const here = x, then = at;
        sameDrawing(`limits ${n} ${k}`, (ctx) => S.drawHaunted(ctx, id, null, here, 100, 100, 32, then), (ctx) => G.DrawHaunted(ctx, id, null, here, 100, 100, 32, then));
        const [ms, gone] = pick.among(STEPS);
        at += ms;
        x += gone;
    }
    if (n % 100 === 99) { S.onlyHaunted([]); G.OnlyHaunted([]); }
    same(`forgotten ${n}`, S.isGhost("@s" + (n - 1)), G.IsGhost("@s" + (n - 1)));
}

// Forgotten: everyone until now, the very first too, then the first, the last, all, none
S.onlyHaunted([]); G.OnlyHaunted([]);
for (const id of [undefined, ...Array.from({ length: 7 }, (_, n) => "@m" + n), ...Array.from({ length: 4000 }, (_, n) => "@s" + n)]) same(`nobody is left, ${id}`, S.isGhost(id), G.IsGhost(id));
for (const kept of [["b"], ["a", "c"], ["c", "x"], [], ["a", "b", "c"]]) {
    S.onlyHaunted([]); G.OnlyHaunted([]);
    for (const id of ["a", "b", "c"]) { S.become(id, true); G.Become(id, true); }
    S.onlyHaunted(kept); G.OnlyHaunted(kept);
    same(`left of a, b, c: ${kept}`, ["a", "b", "c"].map((id) => S.isGhost(id)), ["a", "b", "c"].map((id) => G.IsGhost(id)));
}

// --- the whole: the ghosts of each real map, as the engine asks for them ---

S.clear(); G.Clear();
sameDrawing("nobody", (ctx) => S.drawGhosts(ctx, null, MAPS[0], 32, 0, 0, 1280, 800, () => { throw new Error("asked for nothing"); }),
    (ctx) => G.DrawGhosts(ctx, null, MAPS[0], 32, 0, 0, 1280, 800, () => { throw new Error("asked for nothing"); }));
const seenWays = new Set(), TEXTURES = Array.from({ length: 13 }, (_, n) => textures(n));
let most = 0;
for (const map of MAPS) for (const [width, height, ratio] of [[1280, 800, 1], [390, 844, 3]]) {
    let px = pick.among([20.8, 32, 41.6]), cameraX = 0, cameraY = 0;
    for (let n = 0; n < 1100; n++) {
        if (n % 40 === 0) {
            const who = "@f" + Math.floor(pick.next() * 12), name = pick.among(["Ann", "", "Bob \u{1F47B}", "a very long name of somebody"]), where = pick.next() < 0.9 ? map.id : "2";
            S.haunt(who, name, where); G.Haunt(who, name, where);
            if (pick.next() < 0.6) { const address = String(Math.floor(pick.next() * 13)); S.dress(who, address); G.Dress(who, address); }
        }
        if (n % 151 === 150) { const who = "@f" + Math.floor(pick.next() * 12); S.leave(who); G.Leave(who); }
        if (n % 90 === 0) { cameraX = pick.between(-60, Math.max(0, map.width * px - width)); cameraY = pick.between(-60, Math.max(0, map.height * px - height)); }
        if (n % 260 === 259) px = pick.among([8, 20.8, 32, 41.6, 64]);
        cameraX += Math.sin(n / 30) * 3;
        const asked = [[], []], loaded = n % 200 > 60, taken = pick.among([() => 180, () => 0, null, () => 700]), at = n % 4 ? clock.now : undefined;
        const load = (side, key) => (address) => { asked[side].push(address); return loaded ? TEXTURES[address][key] : n % 2 ? blank[key] : null; };
        const seed = clock.seed;
        sameDrawing(`map ${map.id} ${width} ${n}`, (ctx) => { clock.seed = seed; S.drawGhosts(ctx, load(0, "js"), map, px, cameraX, cameraY, width, height, taken, at); return clock.seed; },
            (ctx) => { G.DrawGhosts(ctx, load(1, "cs"), map, px, cameraX, cameraY, width, height, taken, at); return clock.seed; }, ratio);
        same(`what is loaded ${map.id} ${n}`, asked[0], asked[1]);
        sameList(`where they all are ${map.id} ${width} ${n}`);
        const here = S.list();
        for (const one of here) { seenWays.add(one.way); if (n % 10 === 0) same("over whom " + one.id, S.ghostAt(one.id, map.id), G.GhostAt(one.id, map.id)); }
        most = Math.max(most, here.length);
        pass(n % 333 === 332 ? 9000 : pick.among([16.6, 16.7, 8.3, 33]));
    }
}
// By round times, at another hour than the page's, with dice of one's own, on a canvas that says no ratio
S.clear(); G.Clear();
for (let n = 0; n < 4000; n++) {
    const at = 1000000 + n * 100, seeds = [n + 1, n + 1], own = (side) => () => { seeds[side] = (seeds[side] * 16807) % 2147483647; return seeds[side] / 2147483647; };
    if (n % 37 === 0) { const who = "@g" + (n % 3); S.haunt(who, who, "1", at); G.Haunt(who, who, "1", at); }
    const seed = clock.seed;
    sameDrawing(`own dice ${n}`, (ctx) => S.drawGhosts(ctx, () => null, MAPS[0], 32, 0, 0, 1280, 800, () => 0, at, own(0)), (ctx) => G.DrawGhosts(ctx, () => null, MAPS[0], 32, 0, 0, 1280, 800, () => 0, at, own(1)), n % 2);
    check(`the page's dice are left alone ${n}`, clock.seed === seed && seeds[0] === seeds[1]);
    same(`where at ${n}`, S.ghostAt("@g1", "1", at), G.GhostAt("@g1", "1", at));
}
check("they were many, and went every way", most >= 8 && seenWays.size === 4, `${most} ${[...seenWays]}`);
done("ghosts");
