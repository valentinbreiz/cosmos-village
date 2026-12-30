// What the four tests never ran, from the coverage V8 writes:
//     NODE_V8_COVERAGE=cov/<test> BUNDLE=out.js node tests/<test>.test.mjs, then node tests/coverage.mjs
// For the JavaScript of the site and for the C# of the panels in the bundle.
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const here = path.resolve(path.dirname(fileURLToPath(import.meta.url)), ".."), never = new Map();
for (const test of fs.readdirSync(path.join(here, "cov"))) for (const file of fs.readdirSync(path.join(here, "cov", test))) {
    for (const { url, functions } of JSON.parse(fs.readFileSync(path.join(here, "cov", test, file), "utf8")).result) {
        const name = url.startsWith("file:") ? fileURLToPath(url) : url;
        if (!/(palette|objects|stay|minimap)\.js$|out\.js$/.test(name) || !fs.existsSync(name)) continue;
        const size = fs.readFileSync(name, "utf8").length, ran = new Uint8Array(size);
        // The inner ranges come after the outer ones, and win
        for (const { ranges } of functions) for (const { startOffset, endOffset, count } of ranges) ran.fill(count ? 1 : 0, startOffset, endOffset);
        const before = never.get(name) ?? new Uint8Array(size);
        for (let i = 0; i < size; i++) before[i] |= ran[i];
        never.set(name, before);
    }
}
for (const [name, ran] of never) {
    const text = fs.readFileSync(name, "utf8"), bundle = name.endsWith("out.js");
    // Of the bundle, only the classes of src/Page
    const parts = bundle ? [...text.matchAll(/Transpose\.define\("Village\.(Palette|Objects|Stay|Minimap)[^"]*", \{/g)].map((found) => [found.index, text.indexOf("\n    });\n", found.index)]) : [[0, text.length]];
    let all = 0, missed = 0;
    const lines = [];
    for (const [from, to] of parts) for (let i = from; i < to; i++) {
        all++;
        if (ran[i]) continue;
        let end = i;
        while (end < to && !ran[end]) end++;
        all += end - i - 1;
        const words = text.slice(i, end).replace(/\s+/g, " ").trim();
        if (/\w/.test(words)) { missed += end - i; lines.push(`  ${text.slice(0, i).split("\n").length}: ${words.slice(0, 160)}`); }
        i = end - 1;
    }
    console.log(`${path.basename(name)}: ${(100 - 100 * missed / all).toFixed(1)}% of ${all} characters ran`);
    for (const line of lines) console.log(line);
}
