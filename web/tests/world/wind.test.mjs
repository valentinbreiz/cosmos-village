import { check, done, pass, port, same, sameDrawing, site } from "../village.mjs";
import { atlas, exact, made, numbers, sheet, sprites } from "./world.mjs";
const V = port(), C = V.Wind, S = await site("wind.js"), K = await site("sky.js"), any = numbers(11);
const setting = (what) => { K.pretend(what); V.Sky.Pretend(what); };
const same1 = (name, js, cs) => exact(name, [js], [cs]);
same1("the furthest", S.FURTHEST, C.Furthest);

const weathers = [null, { weather: 0 }, { weather: 1, side: -1 }, { weather: 2, side: 1 }, { weather: 2, side: -1 }, { weather: 2, side: 0.3 }];
let shoves = 0;
for (let n = 0; n < 40000; n++) {
    if (n % 1000 === 0) setting(weathers[n / 1000 % weathers.length]);
    const now = any(0, 1e7), x = any(-20, 240), y = any(-20, 100);
    same1("wind " + n, S.wind(now, x, y), C.Blow(now, x, y));
    if (S.shoved(now, x, y)) shoves++;
    same1("shoved " + n, S.shoved(now, x, y), C.Shoved(now, x, y));
    const ms = 1798650000000 + n * 91234;
    same1("wind of a sky " + n, S.wind(now, x, y, K.skyAt(ms)), C.Blow(now, x, y, V.Sky.At(ms)));
    pass(41);
}
check("some were shoved", shoves > 2000, String(shoves));

// Every plant of the tileset, from the hardest wind to the left to the hardest to the right
const plants = Object.keys(sheet.sway).filter((key) => sprites(V, key));
check("the plants have their pictures", plants.length > 100, String(plants.length));
const parts = (all) => all.map((one) => [one.From, one.To, one.Shift]);
const odd = [{ top: 0, rows: 10, reach: 9, least: 1, slide: 2 }, { top: 5, rows: 6, reach: 30 }, { top: 0, rows: 0, reach: 2 }, { top: 3, rows: 40, reach: 0 }, { top: 0, rows: 16, reach: 0, slide: 1.5 }, { top: 0, rows: 16, reach: 1, least: 0.5, slide: 0 }];
let shifted = 0;
for (const key of [...plants, ...odd]) {
    const sway = typeof key === "string" ? sheet.sway[key] : key, high = typeof key === "string" ? sprites(V, key).js.sh : 48;
    for (let lean = -5; lean <= 5; lean += 0.05) {
        const js = S.bands(sway, lean, high);
        shifted += js.length;
        exact(`bands ${JSON.stringify(sway)} ${lean}`, js.flat(), parts(C.Bands(sway, lean, high)).flat());
    }
}
check("they leaned", shifted > 50000, String(shifted));

const drawn = { yes: 0, no: 0 };
const draw = (name, key, lean, image, sway = sheet.sway[key]) => {
    const { js, cs } = sprites(V, key, image), x = any(-200, 1400), y = any(-200, 900), px = [16, 20.8, 41.6, 64][Math.floor(any(0, 4))], w = js.tilesWide * px, h = js.tilesHigh * px;
    let did;
    const before = made.length;
    let mine = 0;
    sameDrawing(name, (ctx) => { did = S.drawSwaying(ctx, js, x, y, w, h, sway, lean); mine = made.length - before; return did; }, (ctx) => C.DrawSwaying(ctx, cs, x, y, w, h, sway, lean));
    same(name + ", as many pictures made", mine, made.length - before - mine);
    drawn[did ? "yes" : "no"]++;
};
for (let n = 0; n < 9000; n++) draw("leaning " + n, plants[n % plants.length], any(-4.5, 4.5) * (n % 5 ? 1 : 0.05), atlas);
// More ways to lean than are kept, then another atlas and back
for (let n = 0; n < 4000; n++) draw("too many " + n, plants[n % plants.length], any(-4.5, 4.5), atlas, { top: 0, rows: 20 + n % 28, reach: 2 + n % 7, slide: n % 3 });
const other = { name: "another atlas", width: 100, height: 100 };
for (let n = 0; n < 600; n++) draw("another atlas " + n, plants[n % 9], any(-4.5, 4.5), n % 50 < 25 ? other : atlas);
check("some leaned, some stood still", drawn.yes > 9000 && drawn.no > 300, JSON.stringify(drawn));
done("wind");
