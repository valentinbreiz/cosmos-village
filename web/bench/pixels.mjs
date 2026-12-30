// pixels.mjs A_DIR B_DIR: plays every scene in both and compares the whole canvas every STEP frames.
// Drawn by the processor: a graphics card may give two windows of one page pixels a level apart.
//   FRAMES=800 STEP=20 ONLY=storm
import fs from "node:fs";
import path from "node:path";
import { browse, ROOT, serve } from "./browser.mjs";
import { SCENES } from "./scenes.mjs";
const FRAMES = Number(process.env.FRAMES ?? 800), STEP = Number(process.env.STEP ?? 20), clock = fs.readFileSync(path.join(ROOT, "bench/clock.js"), "utf8");
const sites = [await serve(process.argv[2]), await serve(process.argv[3])], browsers = [await browse({ gpu: false }), await browse({ gpu: false })];
let bad = 0, all = 0;
try {
    const pages = await Promise.all(sites.map(async (site, n) => { const page = await browsers[n].page(clock); await page.go(site.url); await page.until("!!globalThis.cosmosVillage?.engine"); return page; }));
    await new Promise((r) => setTimeout(r, 1500));
    for (const scene of SCENES.filter((s) => s.name.includes(process.env.ONLY ?? ""))) {
        const got = await Promise.all(pages.map((page) => page.run(`(async () => {
            const engine = cosmosVillage.engine, each = ${scene.each}, sums = [];
            engine.setPresences([]); engine.zoomTo(0.65); bench.hold(1e6, ${scene.date});
            if (cosmosVillage.view.mapId !== "${scene.map}") { const there = engine.setMap("${scene.map}"); await bench.frames(90); await (there?.then ? there : Transpose.toPromise(there)); }
            engine.put(${scene.at}); await bench.frames(60); await new Promise((r) => setTimeout(r, 500)); await bench.frames(200);
            bench.hold(2e6, ${scene.date}); engine.put(${scene.at});
            let at = 0;
            for (let n = 0; n < ${FRAMES}; n += ${STEP}) { await bench.frames(${STEP}, 1000 / 60, () => each(at++)); sums.push(await bench.sum()); }
            for (const k of ["ArrowRight", "ArrowDown", "ArrowLeft", "ArrowUp"]) document.getElementById("village-canvas").dispatchEvent(new KeyboardEvent("keyup", { key: k, bubbles: true }));
            return sums;
        })()`)));
        const off = got[0].map((sum, n) => (sum === got[1][n] ? -1 : (n + 1) * STEP)).filter((n) => n >= 0);
        all += got[0].length; bad += off.length;
        console.log(`${scene.name.padEnd(28)} ${got[0].length} pictures, ${new Set(got[0]).size} of them unlike the others, ${off.length} differ${off.length ? " at frames " + off.slice(0, 12).join(" ") : ""}`);
    }
    for (const page of pages) if (page.errors.length) console.log("errors:", page.errors.slice(0, 4));
} finally { await Promise.all(browsers.map((one) => one.close())); sites.forEach((site) => site.close()); }
console.log(`${all} pictures compared, ${bad} differ`);
process.exitCode = bad ? 1 : 0;
