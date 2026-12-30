// profile.mjs DIR SCENE [TOP]: where the time of a frame goes, function by function, in microseconds a frame.
import fs from "node:fs";
import path from "node:path";
import { browse, ROOT, serve } from "./browser.mjs";
import { SCENES } from "./scenes.mjs";
const [dir, name, top = "25"] = process.argv.slice(2), scene = SCENES.find((s) => s.name.includes(name)), FRAMES = 2000;
const site = await serve(dir), browser = await browse();
try {
    const page = await browser.page(fs.readFileSync(path.join(ROOT, "bench/clock.js"), "utf8"));
    await page.go(site.url);
    await page.until("!!globalThis.cosmosVillage?.engine");
    await new Promise((r) => setTimeout(r, 1500));
    await page.run(`(async () => {
        const engine = cosmosVillage.engine;
        engine.setPresences([]); engine.zoomTo(0.65); bench.hold(1e6, ${scene.date});
        if (cosmosVillage.view.mapId !== "${scene.map}") { const there = engine.setMap("${scene.map}"); await bench.frames(90); await (there?.then ? there : Transpose.toPromise(there)); }
        engine.put(${scene.at}); await bench.frames(60); await new Promise((r) => setTimeout(r, 400)); await bench.frames(400, 1000 / 60, ${scene.each});
    })()`);
    await page.send("Profiler.enable");
    await page.send("Profiler.setSamplingInterval", { interval: 100 });
    await page.send("Profiler.start");
    const times = await page.run(`bench.frames(${FRAMES}, 1000 / 60, ${scene.each})`);
    const { profile } = await page.send("Profiler.stop");
    const by = new Map(profile.nodes.map((n) => [n.id, n])), self = new Map(), total = new Map(), parent = new Map();
    for (const n of profile.nodes) for (const c of n.children ?? []) parent.set(c, n.id);
    const label = (n) => `${n.callFrame.functionName || "(anonymous)"} ${n.callFrame.url.split("/").pop()}:${n.callFrame.lineNumber + 1}`;
    profile.samples.forEach((id, i) => {
        const us = profile.timeDeltas[i], seen = new Set();
        self.set(label(by.get(id)), (self.get(label(by.get(id))) ?? 0) + us);
        for (let at = id; at !== undefined; at = parent.get(at)) { const l = label(by.get(at)); if (!seen.has(l)) { seen.add(l); total.set(l, (total.get(l) ?? 0) + us); } }
    });
    const list = (map) => [...map].filter(([l]) => !/^\((root|program|idle)\)/.test(l)).sort((a, b) => b[1] - a[1]).slice(0, Number(top)).map(([l, us]) => `${(us / FRAMES).toFixed(1).padStart(7)}  ${l}`).join("\n");
    console.log(`${dir}, ${scene.name}: mean ${(1000 * times.reduce((a, b) => a + b, 0) / times.length).toFixed(0)} us a frame\n-- itself\n${list(self)}\n-- with what it calls\n${list(total)}`);
} finally { await browser.close(); site.close(); }
