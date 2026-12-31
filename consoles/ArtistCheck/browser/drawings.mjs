// drawings.mjs: small drawings, each a tape of its own, played in Chromium: ../tapes/drawings.json,
// and how wide it finds texts: ../tapes/widths.json. The drawings themselves are in list.js.
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { browse, ROOT, serve } from "../../../web/bench/browser.mjs";
const here = path.dirname(fileURLToPath(import.meta.url)), out = path.join(here, "../tapes");
const read = (name) => fs.readFileSync(path.join(here, name), "utf8");
fs.mkdirSync(out, { recursive: true });
const site = await serve(path.join(ROOT, "dist")), browser = await browse({ gpu: false, width: 800, height: 600 });
try {
    const page = await browser.page(read("recorder.js"));
    // A page of the site with nothing in it: its font can be asked for from there
    await page.go(site.url + "scene.json"); await page.until("document.readyState === 'complete'");
    await page.run(`(async () => { const face = new FontFace("Fusion Pixel", "url(/village/fusion-pixel.woff2)"); await face.load(); document.fonts.add(face); })()`);
    await page.run(read("list.js"));
    const names = await page.run("drawings.map((one) => one.name)"), all = [];
    for (let n = 0; n < names.length; n++) {
        const tape = JSON.parse(await page.run(`playDrawing(${n})`));
        all.push(tape);
    }
    fs.writeFileSync(path.join(out, "drawings.json"), JSON.stringify(all));
    const widths = await page.run("widths()");
    fs.writeFileSync(path.join(out, "widths.json"), widths);
    console.log(`${names.length} drawings, ${JSON.parse(widths).length} widths`);
    if (page.errors.length) console.log("errors:", page.errors.slice(0, 4));
} finally { await browser.close(); site.close(); }
