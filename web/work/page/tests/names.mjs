// Which names of globalThis.cosmosVillage a test finds in the C# as in the JavaScript, and which became another.
import path from "node:path";
import { begun, MINE, pair } from "./pair.mjs";
import fs from "node:fs";
const plan = JSON.parse(fs.readFileSync(path.join(MINE, "tests/plan.json"), "utf8"));
const both = await pair({ js: path.join(MINE, "../../reference/dist"), cs: path.join(MINE, "dist") }, plan, { session: "chat" });
try {
    await begun(both);
    const parts = ["engine", "live", "minimap", "ghosts", "items", "acts", "animals", "music", "film", "stay", "speech"];
    const [js] = await both.run(`Object.fromEntries(${JSON.stringify(parts)}.map((part) => [part, cosmosVillage[part] ? Object.getOwnPropertyNames(cosmosVillage[part]) : null]))`);
    const [, cs] = await both.run(`(() => { const js = ${JSON.stringify(js)}, said = {}; for (const [part, names] of Object.entries(js)) { const one = cosmosVillage[part]; if (!names || !one) { said[part] = names ? "MISSING" : one ? "only here" : "null in both"; continue; } const same = [], pascal = [], none = []; for (const name of names) { const big = name[0].toUpperCase() + name.slice(1); (name in one ? same : big in one ? pascal : none).push(name); } said[part] = { same: same.join(" "), pascal: pascal.join(" "), none: none.join(" ") }; } return said; })()`);
    console.log(JSON.stringify(cs, null, 1));
} finally { await both.close(); }
