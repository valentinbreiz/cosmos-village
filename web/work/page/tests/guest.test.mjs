// A guest, in a browser: the original and the C# side by side.
//   node work/page/tests/guest.test.mjs            both with the same stand-ins for the bag and the body
//   JS=dir CS=dir node ...                         two villages as they are
import fs from "node:fs";
import path from "node:path";
import { begun, compare, done, MINE, pair, stands } from "./pair.mjs";

fs.mkdirSync(path.join(MINE, "shots"), { recursive: true });
const dirs = process.env.CS ? { js: process.env.JS, cs: process.env.CS } : stands();
const CHANGED = {
    maps: { 1: { put: [["m1", "commerce.market-stall", 30, 27]], gone: ["533", "535"] } }, taken: ["100714", "100716"], houses: { 100716: ["buildings.house-medium", 79, 13], 100720: ["buildings.house-medium.blue", 55, 32] },
    paint: { 1: { ground: { "dirt-path": [20, 26, 5, 20, 27, 5] }, walls: {} } }, lying: { 1: [["h1", "apple", 3, 27, 26], ["h2", "stick", 1, 24, 27]] }, soil: { 1: [["s1", "sunflower", 28, 28, 0]] },
    animals: { now: 1798624800, acts: {}, fed: {} },
};

for (const [name, plan] of [["alone", {}], ["furnished", { furniture: CHANGED, plays: { map: "5", now: null, next: [] } }]]) {
    const both = await pair(dirs, plan);
    try {
        await begun(both);
        await both.same(name + " started");
        await both.pictures("guest-" + name);
        for (const id of ["#village-zoom-in", "#village-zoom-out", "#village-zoom-out", "#village-zoom-reset"]) { await both.click(id); await both.same(name + " " + id, { frames: 20 }); }
        for (const key of ["ArrowRight", "ArrowDown", "ArrowLeft", "ArrowUp"]) { await both.key(key, { hold: 45 }); await both.same(name + " " + key); }
        await both.key("Enter"); await both.same(name + " Enter, with nowhere to write");
        // Everything there is to click, in a grid over the map
        for (let y = 90; y < 700; y += 55) for (let x = 60; x < 1240; x += 90) { await both.click([x, y]); await both.same(`${name} click ${x},${y}`, { frames: 1 }); }
        await both.click([640, 60]);
        for (const map of ["2", "5", "6", "7", "1"]) {
            await both.run(`void Promise.resolve(cosmosVillage.engine.setMap(${JSON.stringify(map)}))`);
            await both.step(90); await both.same(name + " on map " + map, { frames: 30 });
        }
        await both.click("#village-minimap"); await both.same(name + " large map");
        await both.key("Escape"); await both.same(name + " and small again");
        compare(name + " errors", { errors: both.errors()[0] }, { errors: both.errors()[1] });
        if (both.errors()[1].length) console.log("errors of the C# page:", both.errors()[1]);
    } finally { await both.close(); }
}
done("guest");
