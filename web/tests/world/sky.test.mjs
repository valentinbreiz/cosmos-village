import { check, clock, done, pass, port, same, site } from "../village.mjs";
import { exact, numbers } from "./world.mjs";
const V = port(), C = V.Sky, S = await site("sky.js");
const START = 1798650000000, any = numbers(7);
const fields = (s) => [s.hour, s.side, s.fall, s.rain, s.storm, s.push, s.wet, s.dark, s.flash, ...s.gusts, ...s.shade, ...s.light];
const Fields = (s) => [s.Hour, s.Side, s.Fall, s.Rain, s.Storm, s.Push, s.Wet, s.Dark, s.Flash, ...s.Gusts, ...s.Shade, ...s.Light];

same("constants", [S.DAY_MS, S.SPELL_MS, S.TURN_MS, S.FAIR, S.RAIN, S.STORM], [C.DayMs, C.SpellMs, C.TurnMs, C.Fair, C.Rain, C.Storm]);
for (let n = 0; n < 40000; n++) {
    const at = n < 20000 ? n - 5000 : any(-3e9, 3e9), salt = n % 101 - 3;
    exact(`chance ${at} ${salt}`, [S.chance(at, salt)], [C.Chance(at, salt)]);
}

// The weather of two years of spells, and where the wind goes
const first = Math.floor(START / S.SPELL_MS), kinds = [0, 0, 0], sides = new Set();
for (let n = first - 5000; n < first + 65000; n++) {
    const js = S.weatherOf(n);
    kinds[js]++;
    exact("weather " + n, [js], [C.WeatherOf(n)]);
}
for (let n = first - 2000; n < first + 8000; n++) {
    sides.add(S.sideOf(n));
    exact("side " + n, [S.sideOf(n)], [C.SideOf(n)]);
}
check("each weather and each side was seen", kinds.every((n) => n > 1000) && sides.size === 2, kinds.join());

for (let hour = 0; hour < 24; hour += 0.0025) exact("light " + hour, S.lightAt(hour), C.LightAt(hour));
for (const hour of [4.5, 6, 7.2, 8.6, 17.2, 18.6, 19.8, 20.8, 22, 23.999999]) exact("light at the edge " + hour, S.lightAt(hour), C.LightAt(hour));
const throws = (f) => { try { f(); return false; } catch { return true; } };
for (const hour of [24, -1]) same("no such hour " + hour, throws(() => S.lightAt(hour)), throws(() => C.LightAt(hour)));

let flashes = 0;
for (let n = 0; n < 60000; n++) {
    const ms = START + n * 37;
    if (S.flashAt(ms)) flashes++;
    exact("flash " + ms, [S.flashAt(ms)], [C.FlashAt(ms)]);
}
check("some flashed", flashes > 1000, String(flashes));

// Two months at no pattern, then each change of weather from close
let turning = 0, wet = 0;
for (let n = 0; n < 40000; n++) {
    const ms = Math.floor(START + any(0, 60 * 86400000)), js = S.skyAt(ms);
    if (js.wet > 0 && js.wet < 1) wet++;
    exact("sky " + ms, fields(js), Fields(C.At(ms)));
}
for (let n = first; n < first + 3000; n++) {
    if (S.weatherOf(n) === S.weatherOf(n - 1)) continue;
    for (const after of [-1, 0, 1, 20000, 37500, 74999, 75000, 75001, 200000]) {
        turning++;
        exact(`turning ${n} ${after}`, fields(S.skyAt(n * S.SPELL_MS + after)), Fields(C.At(n * S.SPELL_MS + after)));
    }
}
check("weathers turned, grounds dried", turning > 2000 && wet > 2000, turning + " " + wet);

// sky(): the same one for a tenth of a second, but for its flash; the server's clock; what a trial wants
const now = (name) => { exact(name, fields(S.sky()), Fields(C.Now())); };
let kept = null, keptJs = null, shared = 0;
for (let n = 0; n < 30000; n++) {
    now("now " + n);
    const js = S.sky(), cs = C.Now();
    same("the same one or a new one " + n, js === keptJs, cs === kept);
    if (cs === kept) shared++;
    kept = cs;
    keptJs = js;
    pass(n % 3 ? 16 : n % 500 ? 33 : 1234567);
}
check("it was shared", shared > 10000, String(shared));
for (const [server, page] of [[START + 1500], [START + 5000, START], [START - 90000, START], [START + 2000, START], [START + 2001, START], [NaN, START], [Infinity, START], [undefined, START], [null, START], ["12", START]]) {
    S.setClock(server, page);
    C.SetClock(server, page);
    for (let n = 0; n < 40; n++) { now(`clock ${server} ${page} ${n}`); pass(4321); }
}
S.setClock(clock.date);
C.SetClock(clock.date);
const trials = [null, { at: START + 5e7 }, { at: START + 5e7, flash: 0.5 }, {}, { hour: 0 }, { hour: 23.5, weather: 2 }, { weather: 0 }, { weather: 1, side: -1 }, { weather: 2, side: 1, hour: 12 }, { weather: 2, wet: 0.4 }, { wet: 0 }, { side: 0.5 }, { weather: 2, flash: 0 }, { hour: 1, flash: 1 }];
for (const trial of trials) {
    S.pretend(trial);
    C.Pretend(trial);
    for (let n = 0; n < 300; n++) { now(`trial ${JSON.stringify(trial)} ${n}`); pass(n % 2 ? 16 : 137); }
}
S.pretend(null);
C.Pretend(null);
now("after the trials");
done("sky");
