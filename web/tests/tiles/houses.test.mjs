// Houses.cs against houses.js: built, moved, taken down, on every parcel, in every look
import { check, dice, done, port, same, scene, site } from "../village.mjs";
const V = port(), S = await site("houses.js"), bases = await site("bases.js");
const exact = (name, js, cs) => {
    const a = JSON.stringify(js), b = JSON.stringify(cs);
    let i = 0;
    if (a !== b) while (a && b && a[i] === b[i]) i++;
    return check(name, a === b, `js ...${a?.slice(Math.max(0, i - 80), i + 160)}\n     c# ...${b?.slice(Math.max(0, i - 80), i + 160)}`);
};
const any = (list) => list[Math.floor(Math.random() * list.length)], int = (n) => Math.floor(Math.random() * n);
dice(5);
const one = scene(), two = scene(), js = S.makeHouses(one), cs = new V.HouseKeeper(two);
exact("the rooms", one.maps, two.maps);
exact("the looks", js.looks, cs.Looks);
const commons = one.maps[0], commons2 = two.maps[0], rooms = one.maps.slice(7).map((map) => map.id), plots = commons.plots, IDS = [...one.maps.map((map) => map.id), "nowhere", undefined];
check("a room for each parcel", rooms.length === Object.keys(one.houses.parcels).length && rooms.length > 10);

function everything(name) {
    exact(name + ", buildings", commons.buildings, commons2.buildings);
    for (let i = 7; i < one.maps.length; i++) exact(`${name}, room ${i}`, [one.maps[i].portals, one.maps[i].id, one.maps[i].parentBuildingId], [two.maps[i].portals, two.maps[i].id, two.maps[i].parentBuildingId]);
    exact(name + ", count", js.count, cs.Count);
    for (const id of IDS) exact(`${name}, map ${id}`, [js.plotOfRoom(id)?.id, js.open(id), js.outside(id)], [cs.PlotOfRoom(id)?.id, cs.Open(id), cs.Outside(id) ?? null]);
    for (const plot of [...plots, { id: "none" }]) exact(`${name}, plot ${plot.id}`, [js.on(plot.id), js.plotOf("house-" + plot.id)?.id], [cs.On(plot.id), cs.PlotOf("house-" + plot.id)?.id]);
    for (const id of [undefined, null, "6", "house-"]) exact(`${name}, building ${id}`, js.plotOf(id), cs.PlotOf(id));
}
everything("at first");
const LOOKS = one.houses.looks.map((look) => look.key);
const spot = (plot) => [plot.x + int(plot.width) - 2, plot.y + int(plot.height) - 2];
const ODD = [null, "x", 5, {}, [], ["nothing", 1, 1], [LOOKS[0]], [LOOKS[0], 1.5, 2], [LOOKS[0], "1", 2], [LOOKS[0], 3, null], [undefined, 1, 1]];
let sides = 0;
for (let n = 0; n < 500; n++) {
    const told = n % 25 === 0 ? any([null, undefined, {}, "abc", 7, []]) : Object.fromEntries([...plots.filter(() => Math.random() < 0.5).map((plot) => [plot.id, Math.random() < 0.08 ? any(ODD) : [any(LOOKS), ...spot(plot)]]), ["none", [LOOKS[0], 1, 1]]]);
    exact("changed " + n, js.tell(told), cs.Tell(told));
    if (n % 5 === 0) exact("the same again " + n, js.tell(told), cs.Tell(told));
    everything("told " + n);
    for (let k = 0; k < 30; k++) {
        const house = any(commons.buildings), x = house.x + int(40) / 4 - 1, y = house.y + int(28) / 4 - 1, map = k % 10 ? "1" : any(IDS), a = js.aside(map, x, y);
        if (a) sides++;
        exact(`aside ${n} ${x},${y}`, a, cs.Aside(map, x, y));
    }
}
check("some stood where a house does", sides > 500, String(sides));

// --- where one may go ---
const looks = [...one.houses.looks, one.buildCatalog[0], null, undefined], tall = new Set();
for (let n = 0; n < plots.length; n++) for (const stands of [false, true]) {
    const told = stands ? { [plots[n].id]: [LOOKS[0], plots[n].x, plots[n].y + 3] } : {};
    js.tell(told); cs.Tell(told);
    [plots, commons2.plots].forEach((list) => list.forEach((plot, i) => { plot.isOwnedByLocalMember = i === n; }));
    const plot = plots[n];
    for (const look of looks) for (let y = plot.y - 4; y < plot.y + plot.height + 4; y++) for (let x = plot.x - 4; x < plot.x + plot.width + 4; x += 1 + (n % 3)) {
        const people = Array.from({ length: int(3) }, () => { const px = x + int(30) / 4, py = y + int(24) / 4; return { tileX: px, tileY: py, TileX: px, TileY: py }; });
        const a = S.housePlace(commons, look, x, y), fits = S.houseFits(commons, look, x, y, people);
        tall.add(String(fits));
        exact(`place ${look?.key} ${x},${y}`, a, V.Houses.HousePlace(commons2, look, x, y));
        exact(`fits ${look?.key} ${x},${y}`, fits, V.Houses.HouseFits(commons2, look, x, y, people));
        exact("fits where it goes", S.houseFits(commons, look, a.x, a.y, people), V.Houses.HouseFits(commons2, look, a.x, a.y, people));
    }
}
check("each answer was given", tall.size === 3);
// Nobody's parcel, a map without any, a parcel the houses do not know
[plots, commons2.plots].forEach((list) => list.forEach((plot) => { plot.isOwnedByLocalMember = false; }));
const odd = { plots: [{ id: "p", x: 1, y: 1, width: 10, height: 12, claimable: true, isOwnedByLocalMember: true }] };
for (const [a, b] of [[commons, commons2], [{}, {}], [odd, odd], [null, null]]) for (let y = -2; y < 16; y++) for (let x = -2; x < 14; x++) {
    exact(`no parcel ${x},${y}`, S.housePlace(a, looks[0], x, y), V.Houses.HousePlace(b, looks[0], x, y));
    exact(`no parcel, fits ${x},${y}`, S.houseFits(a, looks[0], x, y, []), V.Houses.HouseFits(b, looks[0], x, y, []));
}
// Houses of other sizes, on parcels too small for them, with one building on the map
for (const [w, h, tall] of [[7, 5, 9], [3, 3, 3], [1, 1, 2], [12, 4, 9], [5, 16, 20]]) for (const [width, height, houseTop] of [[10, 12, 0], [7, 5, 4], [12, 16, undefined], [9, 9, -3]]) for (const plotId of ["p", "q", undefined, null]) {
    const look = { key: "made-up", house: { w, h, tall, solid: [[0, 0], [w - 1, h - 1]], doors: [[0, 0]], door: [0, 0], back: [0, 1], front: 1 } };
    const map = { plots: [{ id: "p", x: 3, y: 2, width, height, houseTop, claimable: true, isOwnedByLocalMember: true }], buildings: plotId === undefined ? undefined : [{ id: "b", plotId }] };
    for (let y = -2; y < 20; y++) for (let x = -2; x < 18; x++) {
        const at = S.housePlace(map, look, x, y);
        exact(`made up ${w}x${h} ${x},${y}`, at, V.Houses.HousePlace(map, look, x, y));
        exact(`made up, fits ${w}x${h} ${x},${y}`, [S.houseFits(map, look, x, y, []), S.houseFits(map, look, at.x, at.y, [])], [V.Houses.HouseFits(map, look, x, y, []), V.Houses.HouseFits(map, look, at.x, at.y, [])]);
    }
}
// One parcel, the first of its map
const small = () => { const { looks, inside } = scene().houses; return { houses: { looks, inside, parcels: { p: { inside: "hp", top: 1 } } }, maps: [{ id: "m", plots: [{ id: "p", x: 0, y: 0, width: 12, height: 14 }, { id: "q", x: 20, y: 0, width: 9, height: 9 }] }] }; }, first = small(), second = small();
const j1 = S.makeHouses(first), c1 = new V.HouseKeeper(second);
for (const told of [{ p: [LOOKS[0], 1, 6], q: [LOOKS[0], 1, 1] }, { p: [LOOKS[1] ?? LOOKS[0], 2, 6] }, {}]) {
    exact("one parcel, told", j1.tell(told), c1.Tell(told));
    exact("one parcel", [first, j1.aside("m", 3, 8), j1.count], [second, c1.Aside("m", 3, 8), c1.Count]);
}
// A scene without houses
const bare = [scene(), scene()];
bare.forEach((world) => { delete world.houses; });
const j = S.makeHouses(bare[0]), c = new V.HouseKeeper(bare[1]);
exact("no houses", [j.looks, j.tell({ 100714: ["x", 1, 1] }), j.count, j.open("1"), j.aside("1", 2, 2), bare[0].maps.length], [c.Looks, c.Tell({ 100714: ["x", 1, 1] }), c.Count, c.Open("1"), c.Aside("1", 2, 2), bare[1].maps.length]);
done("houses");
