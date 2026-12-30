// policy.mjs DIR: the village under the policy the site sends (village/Caddyfile): what the browser refuses.
import { browse, serve } from "./browser.mjs";
const site = await serve(process.argv[2], { policy: true }), browser = await browse({ gpu: false });
try {
    const page = await browser.page(`globalThis.refused = []; document.addEventListener("securitypolicyviolation", (e) => refused.push(e.violatedDirective + " " + e.blockedURI + " " + e.sourceFile + ":" + e.lineNumber));`);
    await page.go(site.url);
    await page.until("!!globalThis.cosmosVillage?.engine");
    await new Promise((r) => setTimeout(r, 2500));
    console.log(process.argv[2], "| at", await page.run("JSON.stringify([cosmosVillage.view.mapId, cosmosVillage.view.x, cosmosVillage.view.y])"), "| refused:", await page.run("refused"), "| errors:", page.errors);
} finally { await browser.close(); site.close(); }
