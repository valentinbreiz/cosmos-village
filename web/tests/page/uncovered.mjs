// What of the page itself no test ran (tests with COVER=1 keep that in covered.json).
import fs from "node:fs";
import path from "node:path";
import { MINE } from "./pair.mjs";
import { BUNDLE } from "../scratch.mjs";
const all = JSON.parse(fs.readFileSync(path.join(MINE, "covered.json"), "utf8")), text = fs.readFileSync(BUNDLE, "utf8");
let bytes = 0, missed = 0;
for (const [name, one] of Object.entries(all.functions).sort(([, a], [, b]) => a.from - b.from)) {
    bytes += one.to - one.from;
    // A function within another is counted there as well: only the inner ones say it
    for (const [from, to] of one.holes) {
        const words = text.slice(from, to).replace(/\s+/g, " ").trim();
        if (words.length < 4 || (!process.env.ALL && /^(\\? null|\\?\\? ("[^"]*"|null))$/.test(words))) continue;
        missed += to - from;
        console.log((one.ran ? "part of " : "NEVER   ") + name.split(" ")[0] + " line " + text.slice(0, from).split("\n").length + ": " + words.slice(0, 150));
    }
}
console.log(Object.keys(all.functions).length, "functions,", Object.values(all.functions).filter((one) => !one.ran).length, "never ran");
