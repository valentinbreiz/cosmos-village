// scenes.mjs [OUT]: tapes of the real game, the eight scenes of web/bench/scenes.mjs, drawn by the processor.
// For each: NAME.json without a letter of text (compared strictly) and NAME-text.json with it.
//   FRAMES=60 ONLY=storm
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { browse, ROOT, serve } from "../../../web/bench/browser.mjs";
import { SCENES } from "../../../web/bench/scenes.mjs";
const here = path.dirname(fileURLToPath(import.meta.url)), out = process.argv[2] ?? path.join(here, "../tapes/scenes");
const FRAMES = Number(process.env.FRAMES ?? 60), before = fs.readFileSync(path.join(ROOT, "bench/clock.js"), "utf8") + fs.readFileSync(path.join(here, "recorder.js"), "utf8");
fs.mkdirSync(out, { recursive: true });
const site = await serve(path.join(ROOT, "dist")), browser = await browse({ gpu: false, width: 1280, height: 720 });
let turn = 1; // The clock never goes back: a spring of the game would run away
// Running around, one is out of the castle by its door after some 100 frames
const lead = (scene) => scene.map === "7" ? 20 : 200;
const kept = (name, text) => { fs.writeFileSync(path.join(out, name + ".json"), text); console.log(`${name}: ${(text.length / 1e6).toFixed(1)} MB`); };
try {
    // From the first call the page makes: what the game prepares once goes through the tape too
    const first = await browser.page(before + "\ntape.begin({ mute: true });");
    await first.go(site.url); await first.until("!!globalThis.cosmosVillage?.engine"); await new Promise((r) => setTimeout(r, 1500));
    kept("from-the-load", await first.run(`(async () => { bench.hold(1e6, ${SCENES[1].date}); cosmosVillage.engine.zoomTo(0.65); await bench.frames(20); return tape.end(document.getElementById("village-canvas")); })()`));
    await first.close();
    const page = await browser.page(before);
    await page.go(site.url); await page.until("!!globalThis.cosmosVillage?.engine"); await new Promise((r) => setTimeout(r, 1500));
    for (const scene of SCENES.filter((one) => one.name.includes(process.env.ONLY ?? ""))) for (const mute of [true, false]) {
        kept(scene.name.replaceAll(/[^a-z0-9]+/g, "-") + (mute ? "" : "-text"), await page.run(`(async () => {
            const engine = cosmosVillage.engine, each = ${scene.each}, canvas = document.getElementById("village-canvas");
            engine.setPresences([]); engine.zoomTo(0.65); bench.hold(${++turn * 1e6}, ${scene.date});
            if (cosmosVillage.view.mapId !== "${scene.map}") { const there = engine.setMap("${scene.map}"); await bench.frames(90); await (there?.then ? there : Transpose.toPromise(there)); }
            engine.put(${scene.at}); await bench.frames(60); await new Promise((r) => setTimeout(r, 500)); await bench.frames(${lead(scene)}, 1000 / 60, each);
            tape.begin({ mute: ${mute} });
            let at = ${lead(scene)};
            await bench.frames(${FRAMES}, 1000 / 60, () => { tape.frame(); each(at++); });
            const all = await tape.end(canvas);
            for (const k of ["ArrowRight", "ArrowDown", "ArrowLeft", "ArrowUp"]) canvas.dispatchEvent(new KeyboardEvent("keyup", { key: k, bubbles: true }));
            return all;
        })()`));
    }
    if (page.errors.length) console.log("errors:", page.errors.slice(0, 4));
} finally { await browser.close(); site.close(); }
