// Parcels.cs against parcels.js: whose they are, and every sign that is drawn
import { check, dice, done, port, same, sameDrawing, scene, site } from "../village.mjs";
const V = port(), S = await site("parcels.js"), bases = await site("bases.js");
const exact = (name, js, cs) => check(name, JSON.stringify(js) === JSON.stringify(cs), `js ${JSON.stringify(js)?.slice(0, 400)}\n     c# ${JSON.stringify(cs)?.slice(0, 400)}`);
const any = (list) => list[Math.floor(Math.random() * list.length)], int = (n) => Math.floor(Math.random() * n);
dice(9);
const one = scene(), two = scene();
bases.knowBases(one.buildCatalog); V.Bases.Know(two.buildCatalog);
const js = S.makeParcels(one), cs = new V.ParcelKeeper(two), commons = one.maps[0], commons2 = two.maps[0], plots = commons.plots;
const NAMES = ["Ana", "Valentin", "A name far too long for the parcel it is on, whatever its size", "ab cd ef gh ij kl mn op qr st uv wx yz ab cd ef gh", "👩‍🚀🚀🚀🚀🚀🚀🚀🚀🚀🚀🚀🚀🚀🚀🚀🚀🚀🚀🚀🚀🚀🚀🚀🚀🚀🚀🚀🚀", "日本語の名前", " ", "", null, "x"];
const USERS = ["@a:x", "@b:x", "@c:x", "@d:x"];
let signs = 0, over = 0;

function everything(name) {
    exact(name + ", plots", commons.plots, commons2.plots);
    exact(name + ", owners", [js.owners, js.mine], [cs.Owners, cs.Mine]);
    plots.forEach((plot, i) => exact(`${name}, plot ${plot.id}`, [js.state(plot), js.named(plot)], [cs.State(commons2.plots[i]), cs.Named(commons2.plots[i])]));
    for (const plot of [null, undefined, {}, { id: "none" }]) exact(name + ", no plot", js.state(plot), cs.State(plot));
}
function draw(name, map, map2, px, x, y, width, height, furnishing) {
    const lines = sameDrawing(name, (ctx) => S.drawParcels(ctx, map, px, x, y, width, height, furnishing), (ctx) => V.Parcels.DrawParcels(ctx, map2, px, x, y, width, height, furnishing));
    if (lines) signs++;
    for (let k = 0; k < 40; k++) {
        const plot = any(plots), at = k % 2 ? [plot.x + Math.random() * plot.width, plot.y + plot.height + Math.random() * 0.8] : [Math.random() * 220, Math.random() * 82], where = k === 5 ? "2" : "1", a = js.signAt(where, ...at);
        if (a) over++;
        exact(`${name}, sign at ${at}`, a, cs.SignAt(where, ...at));
    }
}
everything("before anything is told");
draw("before anything is told", commons, commons2, 32, 0, 0, 4000, 4000, true);
for (let n = 0; n < 1000; n++) {
    const owners = n % 40 === 0 ? any([null, undefined, 5, "abc", [], {}]) : Object.fromEntries([...plots.filter(() => Math.random() < 0.6).map((plot) => [plot.id, any([...USERS, ...USERS, "", 7, null])]), ["none", "@a:x"]]);
    const me = any(["@a:x", "@a:x", null, undefined, "", "@z:x"]);
    if (n % 2 === 0) { js.tell(owners, me); cs.Tell(owners, me); }
    const who = any([...USERS, undefined, null, "@z:x"]), called = any(NAMES);
    js.name(who, called); cs.Name(who, called);
    everything("told " + n);
    const px = any([8, 16, 20.8, 32, 33.6, 48, 62.4, 96, 128]);
    const plot = any(plots), x = any([0, plot.x * px - 300, plot.x * px - 0.37, plot.x * px - 100, Math.random() * 220 * px]), y = any([0, plot.y * px - 200, (plot.y + plot.height) * px - 390, (plot.y + plot.height + 1) * px]);
    draw(`drawn ${n} at ${px}`, commons, commons2, px, x, y, any([390, 1280, 5000]), any([800, 3000]), n % 3 === 0);
    for (let k = 0; k < 8; k++) {
        const item = k < 4 ? any(commons.decorations) : { ...any(commons.decorations), x: plot.x + int(plot.width * 4) / 4, y: plot.y + int(plot.height * 4) / 4 }, map = any(["1", "1", "2"]);
        exact(`kept ${n} ${item.id}`, js.kept(map, item), cs.Kept(map, item));
    }
}
check("signs were drawn, and pointed at", signs > 500 && over > 300, signs + " " + over);
for (const map of one.maps.slice(1).concat({})) draw("a map without parcels " + map.id, map, map, 32, 0, 0, 1280, 800, true);
// Every name on every size of parcel, at the edges of the window
for (const name of NAMES) for (const width of [0.5, 1, 2, 5, 5.3, 6, 9, 16]) for (const px of [16, 32, 41.6]) for (const x of [-1300, 3 * px - 1280, -400, 0, 3 * px, (3 + width) * px, (3 + width) * px + 1]) for (const y of [-900, 2 * px - 800, 0, 10 * px, 11 * px, 11 * px + 1]) {
    const map = { plots: [{ id: "p", x: 3, y: 2, width, height: 8, claimable: true, forSale: false, kept: true, ownerName: name }, { id: "q", x: 3, y: 20, width, height: 2, claimable: false, ownerName: "no" }] };
    sameDrawing(`name ${name} ${width} ${px}`, (ctx) => S.drawParcels(ctx, map, px, x, y, 1280, 800, true), (ctx) => V.Parcels.DrawParcels(ctx, map, px, x, y, 1280, 800, true));
}
// The edges of a sign, to the pixel of the artwork, and one parcel alone
for (const name of ["Ana", "Valentin"]) for (const px of [16, 48]) {
    const world = () => ({ maps: [{ id: "m", plots: [{ id: "p", x: 3, y: 2, width: 12, height: 8, claimable: true }] }] }), left = world(), right = world(), a = S.makeParcels(left), b = new V.ParcelKeeper(right);
    for (const [keeper, tell, call] of [[a, "tell", "name"], [b, "Tell", "Name"]]) { keeper[tell]({ p: "@a" }, "@b"); keeper[call]("@a", name); }
    exact("one parcel", [left, a.owners, a.kept("m", { x: 3, y: 2, width: 1, height: 1 }), a.kept("m", { x: 2, y: 2, width: 1, height: 1 })], [right, b.Owners, b.Kept("m", { x: 3, y: 2, width: 1, height: 1 }), b.Kept("m", { x: 2, y: 2, width: 1, height: 1 })]);
    sameDrawing("one parcel", (ctx) => S.drawParcels(ctx, left.maps[0], px, 0, 0, 1280, 800, false), (ctx) => V.Parcels.DrawParcels(ctx, right.maps[0], px, 0, 0, 1280, 800, false));
    const hits = new Set();
    for (let y = 9.875; y < 11; y += 1 / 32) for (let x = 7; x < 15.5; x += 1 / 32) { const hit = a.signAt("m", x, y); hits.add(hit); if (hit !== (b.SignAt("m", x, y) ?? null)) check(`edge ${x},${y}`, false); }
    check("on it and off it", hits.size === 2);
}
done("parcels");
