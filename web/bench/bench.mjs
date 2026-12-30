// bench.mjs NAME=DIR [NAME=DIR]: plays the scenes in each version, in turns, and
// says how long a frame takes in JavaScript, and whether both draw the same pixels.
//   ROUNDS=3 FRAMES=600 SLOW=1 (4: a processor four times slower) ONLY=storm OUT=file.json
import fs from "node:fs";
import path from "node:path";
import { browse, ROOT, serve } from "./browser.mjs";
import { SCENES } from "./scenes.mjs";
const sides = process.argv.slice(2).map((one) => { const [name, dir] = one.split("="); return { name, dir }; });
const ROUNDS = Number(process.env.ROUNDS ?? 3), FRAMES = Number(process.env.FRAMES ?? 600), SLOW = Number(process.env.SLOW ?? 1);
const scenes = SCENES.filter((s) => s.name.includes(process.env.ONLY ?? "")), clock = fs.readFileSync(path.join(ROOT, "bench/clock.js"), "utf8"), all = {};
const part = (list, p) => [...list].sort((a, b) => a - b)[Math.min(list.length - 1, Math.floor(list.length * p))];
for (const side of sides) side.site = await serve(side.dir);
const browser = await browse({ width: Number(process.env.WIDE ?? 1280), height: Number(process.env.HIGH ?? 800) });
try {
    for (let round = 0; round < ROUNDS; round++) for (const side of round % 2 ? [...sides].reverse() : sides) {
        const page = await browser.page(clock), from = performance.now();
        await page.go(side.site.url);
        await page.until("!!globalThis.cosmosVillage?.engine");
        (all["start"] ??= {})[side.name] ??= []; all["start"][side.name].push({ start: performance.now() - from });
        await new Promise((r) => setTimeout(r, 1500));
        if (SLOW !== 1) await page.send("Emulation.setCPUThrottlingRate", { rate: SLOW });
        for (const scene of scenes) {
            const got = await page.run(`(async () => {
                const engine = cosmosVillage.engine, each = ${scene.each}, sums = [];
                engine.setPresences([]);
                engine.zoomTo(0.65);
                bench.hold(1e6, ${scene.date});
                if (cosmosVillage.view.mapId !== "${scene.map}") { const there = engine.setMap("${scene.map}"); await bench.frames(90); await (there?.then ? there : Transpose.toPromise(there)); }
                engine.put(${scene.at});
                // Its pictures come at their own pace
                await bench.frames(60); bench.real.frame(() => {}); await new Promise((r) => setTimeout(r, 400)); await bench.frames(200);
                bench.hold(2e6, ${scene.date}); engine.put(${scene.at});
                await bench.frames(${Math.min(200, FRAMES)}, 1000 / 60, each);
                gc();
                let grown = 0, was = performance.memory.usedJSHeapSize;
                const times = await bench.frames(${FRAMES}, 1000 / 60, (n) => { const now = performance.memory.usedJSHeapSize; if (now > was) grown += now - was; was = now; each(n); });
                sums.push(await bench.sum());
                for (const k of ["ArrowRight", "ArrowDown", "ArrowLeft", "ArrowUp"]) document.getElementById("village-canvas").dispatchEvent(new KeyboardEvent("keyup", { key: k, bubbles: true }));
                return { times, sum: sums.join(), grown: grown / ${FRAMES}, at: [cosmosVillage.view.mapId, cosmosVillage.view.x, cosmosVillage.view.y].join() };
            })()`);
            ((all[scene.name] ??= {})[side.name] ??= []).push(got);
            if (process.env.SHOTS && round === 0) await page.picture(path.join(process.env.SHOTS, `${scene.name.replace(/\W+/g, "-")}.${side.name}.png`));
        }
        if (page.errors.length) console.log(side.name, "errors:", page.errors.slice(0, 5));
        await page.close();
    }
} finally { await browser.close(); sides.forEach((side) => side.site.close()); }
console.log(`${FRAMES} frames x ${ROUNDS}, processor / ${SLOW}: ms of JavaScript a frame, median / 95% / 99% / most; KB allocated a frame`);
for (const { name } of scenes) {
    const line = sides.map((side) => { const runs = all[name][side.name], t = runs.flatMap((r) => r.times); side.median = part(t, .5); side.sums = runs.map((r) => r.sum + " " + r.at); return `${side.name} ${[.5, .95, .99, 1].map((p) => part(t, p).toFixed(3)).join(" / ")}; ${(part(runs.map((r) => r.grown), .5) / 1024).toFixed(0)} KB`; });
    // Of one round: the first of a browser may differ from the next ones, for every version alike
    const apart = sides[0].sums.map((_, round) => new Set(sides.map((side) => side.sums[round]))).filter((sums) => sums.size > 1);
    console.log(`${name.padEnd(28)} ${line.join("  |  ")}  |  x${(sides.at(-1).median / sides[0].median).toFixed(2)}  ${apart.length ? `PIXELS DIFFER in ${apart.length} rounds of ${ROUNDS}: ` + apart.map((sums) => [...sums].join(" ")).join(", ") : "same pixels"}`);
}
console.log("start (ms):", sides.map((side) => side.name + " " + all.start[side.name].map((r) => r.start.toFixed(0)).join(" ")).join("  |  "));
if (process.env.OUT) fs.writeFileSync(process.env.OUT, JSON.stringify(all));
