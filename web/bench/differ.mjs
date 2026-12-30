// differ.mjs A_DIR B_DIR SCENE OUT_PREFIX: plays one scene in both and compares the canvas every STEP frames.
// Says the first frame that differs, where, and keeps a picture of that part of each.
import fs from "node:fs";
import path from "node:path";
import { browse, ROOT, serve } from "./browser.mjs";
import { SCENES } from "./scenes.mjs";
const [a, b, name, out] = process.argv.slice(2), scene = SCENES.find((s) => s.name.includes(name)), FRAMES = Number(process.env.FRAMES ?? 800), STEP = Number(process.env.STEP ?? 20);
const clock = fs.readFileSync(path.join(ROOT, "bench/clock.js"), "utf8"), browser = await browse(), sites = [await serve(a), await serve(b)], pages = [];
try {
    for (const site of sites) {
        const page = await browser.page(clock);
        await page.go(site.url);
        await page.until("!!globalThis.cosmosVillage?.engine");
        await new Promise((r) => setTimeout(r, 1500));
        await page.run(`(async () => {
            const engine = cosmosVillage.engine;
            engine.setPresences([]); engine.zoomTo(0.65);
            bench.hold(1e6, ${scene.date});
            if (cosmosVillage.view.mapId !== "${scene.map}") { const there = engine.setMap("${scene.map}"); await bench.frames(90); await (there?.then ? there : Transpose.toPromise(there)); }
            engine.put(${scene.at});
            await bench.frames(60); await new Promise((r) => setTimeout(r, 400)); await bench.frames(200);
            bench.hold(2e6, ${scene.date}); engine.put(${scene.at});
            window.each = ${scene.each}; window.at = 0;
        })()`);
        pages.push(page);
    }
    const shot = (page) => page.run(`(() => { const c = document.getElementById("village-canvas"), d = c.getContext("2d").getImageData(0, 0, c.width, c.height).data; let s = ""; for (let i = 0; i < d.length; i += 32768) s += String.fromCharCode.apply(null, d.subarray(i, i + 32768)); return btoa(s); })()`);
    let found = 0;
    for (let n = 0; n <= FRAMES && found < 3; n += STEP) {
        const [x, y] = await Promise.all(pages.map((page) => shot(page).then((s) => Buffer.from(s, "base64"))));
        if (!x.equals(y)) {
            let left = 1e9, top = 1e9, right = -1, low = -1, many = 0, most = 0;
            for (let i = 0; i < x.length; i += 4) { const far = Math.max(Math.abs(x[i] - y[i]), Math.abs(x[i + 1] - y[i + 1]), Math.abs(x[i + 2] - y[i + 2]), Math.abs(x[i + 3] - y[i + 3])); if (far) { const at = i / 4, px = at % 1280, py = Math.floor(at / 1280); many++; most = Math.max(most, far); left = Math.min(left, px); right = Math.max(right, px); top = Math.min(top, py); low = Math.max(low, py); } }
            const where = await pages[0].run(`JSON.stringify([cosmosVillage.view.x, cosmosVillage.view.y])`);
            console.log(`frame ${n}: ${many} pixels differ, by ${most} at most, in x ${left}-${right}, y ${top}-${low}; player at ${where}`);
            if (!found) for (let i = 0; i < 2; i++) fs.writeFileSync(`${out}.${i ? "b" : "a"}.png`, Buffer.from((await pages[i].run(`document.getElementById("village-canvas").toDataURL()`)).split(",")[1], "base64"));
            found++;
        }
        if (n < FRAMES) await Promise.all(pages.map((page) => page.run(`bench.frames(${STEP}, 1000 / 60, () => each(at++)).then(() => 0)`)));
    }
    if (!found) console.log("same pixels at each step");
} finally { await browser.close(); sites.forEach((site) => site.close()); }
