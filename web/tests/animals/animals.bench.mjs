// How long the animals take at each frame, the JavaScript and its C#: `BUNDLE=out.js node animals.bench.mjs`
import { borrow, port, scene, site } from "../village.mjs";

const hr = () => Number(process.hrtime.bigint()) / 1e6;
const V = port(), A = V.Animals, J = await site("animals.js"), sky = await site("sky.js");
borrow(V.Sky, { Chance: sky.chance, WeatherOf: sky.weatherOf });
J.knowAnimals(scene().animals); await J.loadFauna(); J.showAnimals({});
A.KnowAnimals(scene().animals); A.LoadFauna(); A.ShowAnimals({});

const ctx = { drawn: 0, save() {}, restore() {}, beginPath() {}, ellipse() {}, arc() {}, fill() {}, fillRect() { this.drawn++; }, drawImage() { this.drawn++; } };
let when = Date.now(), page = 1000;
Date.now = () => when;
performance.now = () => page;
const START = when;

function frames(many, lay, draw) {
    when = START;
    const since = hr();
    for (let n = 0; n < many; n++) {
        when += 1016; page += 16;
        const all = [];
        lay(all, ctx, "1", 32, 0, 0, 160 * 32, 80 * 32);
        for (let i = 0; i < all.length; i++) draw(all[i]);
    }
    return hr() - since;
}
const js = () => frames(3000, J.layAnimals, (one) => one.draw()), cs = () => frames(3000, A.LayAnimals, (one) => one.Draw());
js(); cs();
const times = [[], []];
for (let n = 0; n < 7; n++) { times[0].push(js()); times[1].push(cs()); }
const [a, b] = times.map((some) => some.sort((x, y) => x - y)[3] / 3000);
console.log(`all the animals of the commons, laid and drawn: JavaScript ${a.toFixed(4)} ms a frame, C# ${b.toFixed(4)} ms, x${(b / a).toFixed(2)}`);
