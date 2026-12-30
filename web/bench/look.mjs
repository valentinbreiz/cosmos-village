// look.mjs DIR OUT.png: the village of DIR as a guest finds it, its errors, what it asked and did not get.
import fs from "node:fs";
import path from "node:path";
import { browse, ROOT, serve } from "./browser.mjs";
const site = await serve(process.argv[2]), browser = await browse();
try {
    const page = await browser.page(fs.readFileSync(path.join(ROOT, "bench/clock.js"), "utf8"));
    await page.go(site.url);
    await page.until("!!globalThis.cosmosVillage?.engine").catch((error) => console.log(String(error)));
    await new Promise((r) => setTimeout(r, 2500));
    console.log(JSON.stringify(await page.run(`(() => { const v = globalThis.cosmosVillage?.view, c = document.createElement("canvas").getContext("webgl"), i = c?.getExtension("WEBGL_debug_renderer_info"); return { map: v?.mapId, x: v?.x, y: v?.y, zoom: v?.zoom, gpu: i && c.getParameter(i.UNMASKED_RENDERER_WEBGL), canvas: [document.getElementById("village-canvas").width, document.getElementById("village-canvas").height] }; })()`)));
    await page.picture(process.argv[3]);
    console.log("errors:", page.errors, "\nnot there:", [...site.missed]);
} finally { await browser.close(); site.close(); }
