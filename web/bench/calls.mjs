// calls.mjs DIR: what each scene asks of the canvases, a frame: which functions, on which canvas, with which blend.
import fs from "node:fs";
import path from "node:path";
import { browse, ROOT, serve } from "./browser.mjs";
import { SCENES } from "./scenes.mjs";
const FRAMES = Number(process.env.FRAMES ?? 400), clock = fs.readFileSync(path.join(ROOT, "bench/clock.js"), "utf8");
const COUNT = `(() => {
    const calls = globalThis.calls = { on: false, all: {}, made: 0 };
    const add = (name) => { calls.all[name] = (calls.all[name] ?? 0) + 1; };
    for (const Kind of [CanvasRenderingContext2D, OffscreenCanvasRenderingContext2D]) for (const [name, own] of Object.entries(Object.getOwnPropertyDescriptors(Kind.prototype))) {
        if (typeof own.value === "function") Kind.prototype[name] = function (...given) {
            if (calls.on) {
                const main = this.canvas.id === "village-canvas" ? "main" : "off", way = this.globalCompositeOperation === "source-over" ? "" : " " + this.globalCompositeOperation;
                const drawn = name === "drawImage" ? " <- " + (given[0].constructor.name === "HTMLImageElement" ? "image" : given[0].id === "village-canvas" ? "main" : "canvas " + (given[0].width * given[0].height > 250000 ? "large" : "small")) + (this.getTransform().b ? " turned" : "") + (this.imageSmoothingEnabled ? " smooth" : "") : "";
                add(main + "." + name + (["fill", "stroke", "fillRect", "drawImage", "fillText", "strokeText", "strokeRect"].includes(name) ? way : "") + drawn + (this.filter !== "none" ? " FILTER " + this.filter : "") + (this.shadowBlur ? " SHADOW" : ""));
            }
            return own.value.apply(this, given);
        };
    }
})();`;
const site = await serve(process.argv[2]), browser = await browse({ gpu: false }), out = {};
try {
    const page = await browser.page(clock + COUNT); await page.go(site.url); await page.until("!!globalThis.cosmosVillage?.engine");
    await new Promise((r) => setTimeout(r, 1500));
    for (const scene of SCENES) {
        out[scene.name] = await page.run(`(async () => {
            const engine = cosmosVillage.engine, each = ${scene.each};
            engine.setPresences([]); engine.zoomTo(0.65); bench.hold(1e6, ${scene.date});
            if (cosmosVillage.view.mapId !== "${scene.map}") { const there = engine.setMap("${scene.map}"); await bench.frames(90); await (there?.then ? there : Transpose.toPromise(there)); }
            engine.put(${scene.at}); await bench.frames(60); await new Promise((r) => setTimeout(r, 500)); await bench.frames(200);
            calls.all = {}; calls.on = true; await bench.frames(${FRAMES}, 1000 / 60, each); calls.on = false;
            for (const k of ["ArrowRight", "ArrowDown", "ArrowLeft", "ArrowUp"]) document.getElementById("village-canvas").dispatchEvent(new KeyboardEvent("keyup", { key: k, bubbles: true }));
            return calls.all;
        })()`);
        const all = Object.entries(out[scene.name]).map(([k, n]) => [k, n / FRAMES]).sort((a, b) => b[1] - a[1]);
        console.log("== " + scene.name + ": " + all.reduce((s, [, n]) => s + n, 0).toFixed(0) + " calls a frame\n   " + all.filter(([k]) => !/save|restore|translate|setTransform|getTransform|beginPath|closePath|scale$/.test(k)).map(([k, n]) => `${k} ${n < 10 ? n.toFixed(2) : n.toFixed(0)}`).join(" | "));
    }
} finally { await browser.close(); site.close(); }
