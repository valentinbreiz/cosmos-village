import { clock, done, pass, port, same, sameDrawing, check, site } from "./village.mjs";
const V = port(), S = await site("stride.js"), T = await site("seats.js");

// The ways: every set of keys, every last one
const KEYS = ["up", "down", "left", "right"];
for (let n = 0; n < 16; n++) for (const last of [...KEYS, null]) {
    const held = new Set(KEYS.filter((_, i) => n >> i & 1));
    same(`keys ${[...held]} last ${last}`, S.wayOfKeys(held, last), V.Stride.WayOfKeys(held, last));
}
for (let a = 0; a < 720; a++) {
    const dx = Math.cos(a / 100) * (a % 90), dy = Math.sin(a / 100) * (a % 90);
    same("finger " + a, [S.wayOfFinger(dx, dy), S.isFar(dx, dy)], [V.Stride.WayOfFinger(dx, dy), V.Stride.IsFar(dx, dy)]);
}
const WAYS = ["up", "down", "left", "right", "up-left", "up-right", "down-left", "down-right", "nowhere"];
let steps = 0;
for (let n = 0; n < 4000; n++) {
    const way = WAYS[n % 9], x = (n % 40) / 4, y = (n % 23) / 4, free = (a, b) => (Math.floor(a * 4) * 7 + Math.floor(b * 4) * 13 + n) % 5 > 1;
    const js = S.stepFrom(way, x, y, free);
    same(`step ${n}`, js, V.Stride.StepFrom(way, x, y, free));
    if (js) steps++, same(`how long ${n}`, S.stepMs(75, { x, y }, js, n % 2 === 0), V.Stride.StepMs(75, { x, y }, js, n % 2 === 0, null));
    if (n % 500 === 0) { S.hasten(3); V.Stride.Hasten(3, null); S.starve(n % 1000 === 0); V.Stride.Starve(n % 1000 === 0); }
    pass(7);
}
check("some steps were free", steps > 1000);

// The seats: each side has objects of its own kind, made from the same numbers
const place = (n) => ({ map: String(n % 3), x: n % 7, y: n % 5 + 0.25, front: n % 5 + 1, behind: n % 2 === 0 });
const placeOf = (p) => p && Object.assign(new V.SeatPlace(), { Map: p.map, X: p.x, Y: p.y, Front: p.front, Behind: p.behind });
for (let n = 0; n < 3000; n++) {
    const who = "@" + (n % 11), at = n % 4 === 3 ? null : place(n * 7), map = String(n % 3);
    if (n % 3 === 0) { T.seat(who, at); V.Seats.Seat(who, placeOf(at)); }
    same("seated " + n, T.seatedAt(who, map, 3, 4), V.Seats.SeatedAt(who, map, 3, 4));
    same("sits " + n, T.sits(who), V.Seats.Sits(who));
    sameDrawing("drawn " + n, (ctx) => {
        const all = [], did = T.drawSeated(all, who, map, 3, 4, n % 17 === 0, (x, y) => ctx.body(x, y), (x, y) => ctx.name(x, y));
        all.forEach((one) => { ctx.sort(one.sort); one.draw(); });
        return did;
    }, (ctx) => {
        const all = [], did = V.Seats.DrawSeated(all, who, map, 3, 4, n % 17 === 0, (x, y) => ctx.body(x, y), (x, y) => ctx.name(x, y));
        all.forEach((one) => { ctx.sort(one.Sort); one.Draw(); });
        return did;
    });
    if (n % 400 === 0) { const kept = ["@1", "@2"]; T.only(kept); V.Seats.Only(kept); }
    pass(23);
}
done("stride, seats");
