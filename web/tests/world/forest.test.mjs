import { check, done, port, same, sameDrawing, scene, site } from "../village.mjs";
import { exact, numbers, sprites } from "./world.mjs";
const V = port(), C = V.Woods, S = await site("forest.js"), any = numbers(13);
const one = scene(), two = scene();
const flat = (pieces) => pieces.map((p) => [p.id, p.kind, p.definitionKey, p.x, p.y, p.width, p.height, p.zIndex, p.rotation, p.color, p.textureUrl, p.blocksMovement, p.ownerMemberId, p.isOwnedByLocalMember].join()).join("|");

let repeated = 0;
for (let m = 0; m < one.maps.length; m++) {
    const js = one.maps[m], cs = two.maps[m], rounds = js.forest ? 3000 : 20;
    for (let n = 0; n < rounds; n++) {
        const left = any(-90, js.width + 60), top = any(-70, js.height + 50), wide = any(4, 90), high = any(4, 60);
        const a = S.standing(js, left, top, left + wide, top + high), b = C.Standing(cs, left, top, left + wide, top + high);
        if (a.some((p) => p.id === "forest" && (p.x < -10 || p.y < -10 || p.x >= 230 || p.y >= 92))) repeated++;
        check(`standing on ${js.name} ${left} ${top}`, a.length === b.length && flat(a) === flat(b), a.length + " " + b.length);
        if (n < 40) same(`standing, every key ${n}`, a, b);
    }
    same("the map's own list when there is no forest", S.standing(js, 0, 0, 9, 9) === js.decorations, C.Standing(cs, 0, 0, 9, 9) === cs.decorations);
    for (const px of [16, 20.8, 41.6, 128]) exact("floor size", [S.floorSize(js, px)], [C.FloorSize(cs, px)]);
}
check("the wood was repeated past the edge", repeated > 500, String(repeated));
same("no decorations", S.standing({ width: 3 }, 0, 0, 3, 3), C.Standing({ width: 3 }, 0, 0, 3, 3));

// Each tile and more, in whole boxes and in parts of a tile
const js = one.maps.find((map) => map.forest), cs = two.maps.find((map) => map.forest);
let thick = 0;
for (let y = -12; y < js.height + 12; y++) for (let x = -12; x < js.width + 12; x++) {
    const a = S.inThicket(js, x, y, 1, 1);
    if (a) thick++;
    same(`thicket ${x} ${y}`, a, C.InThicket(cs, x, y, 1, 1));
}
for (let n = 0; n < 8000; n++) {
    const x = Math.floor(any(-20, 960)) / 4, y = Math.floor(any(-20, 360)) / 4, w = any(0, 5), h = any(0, 5);
    same(`thicket by parts ${x} ${y} ${w} ${h}`, S.inThicket(js, x, y, w, h), C.InThicket(cs, x, y, w, h));
}
check("some of it is thicket", thick > 1000, String(thick));
same("no thicket in a room", S.inThicket(one.maps[1], 1, 1, 9, 9), C.InThicket(two.maps[1], 1, 1, 9, 9));

// The ground: while a picture is missing nothing is drawn, though each is asked for; then once and for all
const asked = (side, missing) => { const keys = []; const get = (key) => { keys.push(key); return key === missing ? null : sprites(V, key)?.[side] ?? null; }; return { keys, get }; };
for (const [name, missing] of [["one missing", "castle.dead.n"], ["the first missing", js.forest.floor.keys["0"]], ["whole", null], ["again", null], ["kept, whatever is missing", "castle.dead.n"]]) {
    for (const px of [16, 41.6]) {
        const a = asked("js", missing), b = asked("cs", missing);
        const lines = sameDrawing(`floor, ${name} at ${px}`, (ctx) => S.drawFloor(ctx, js, px, a.get), (ctx) => C.DrawFloor(ctx, cs, px, b.get));
        same(`floor, ${name}: what is asked for`, a.keys, b.keys);
        check(`floor, ${name}: drawn or not`, (lines > 0) === (name !== "one missing" && name !== "the first missing"), String(lines));
    }
}
sameDrawing("no floor in a room", (ctx) => S.drawFloor(ctx, one.maps[1], 16, () => null), (ctx) => C.DrawFloor(ctx, two.maps[1], 16, () => null));
done("forest");
