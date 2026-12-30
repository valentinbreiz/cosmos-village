// What of the JavaScript and of its C# no test of ours ran: `BUNDLE=out.js node coverage.mjs`.
// The tests run again with NODE_V8_COVERAGE; a piece is listed when neither ran it.
import { spawnSync } from "node:child_process";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const here = path.dirname(fileURLToPath(import.meta.url)), into = path.join(here, "..", "coverage"), bundle = path.resolve(process.env.BUNDLE);
fs.rmSync(into, { recursive: true, force: true });
for (const test of ["animals", "meet"]) {
    const ran = spawnSync(process.execPath, [path.join(here, test + ".test.mjs")], { env: { ...process.env, BUNDLE: bundle, NODE_V8_COVERAGE: into }, encoding: "utf8" });
    console.log(ran.stdout.trim().split("\n").at(-1));
}

/** Of each letter of a file, whether some run went through it. */
const ran = new Map();
for (const file of fs.readdirSync(into)) {
    for (const { url, functions } of JSON.parse(fs.readFileSync(path.join(into, file), "utf8")).result) {
        const name = url.startsWith("file:") ? fileURLToPath(url) : url;
        if (name !== bundle && !/reference\/dist\/(animals|meet|fauna-\w+)\.js$/.test(name)) continue;
        const text = fs.readFileSync(name, "utf8"), now = new Uint8Array(text.length).fill(1);
        // The larger pieces come first, and what is in them changes its own part
        for (const { ranges } of functions) for (const { startOffset, endOffset, count } of ranges) now.fill(count ? 1 : 0, startOffset, endOffset);
        const all = ran.get(name) ?? { text, some: new Uint8Array(text.length) };
        for (let n = 0; n < now.length; n++) all.some[n] |= now[n];
        ran.set(name, all);
    }
}

const OURS = /Transpose\.define\("Village\.(Animal\w*|AnimalScript|AnimalPen|Animals\.\w+|Dab|Tended|Meeting\w*(\.\w+)?|(Butterfly|Cat|Crow|Fish|Frog|Gull|Pigeon|Spider|Worm)(\.\w+)?)"/;
for (const [name, { text, some }] of ran) {
    const parts = name === bundle ? [...text.matchAll(/^ {4}Transpose\.define\("[^"]+"/gm)].map((found, n, all) => [found.index, all[n + 1]?.index ?? text.length]).filter(([at]) => OURS.test(text.slice(at, at + 90))) : [[0, text.length]];
    let missed = 0, size = 0;
    for (const [start, end] of parts) {
        size += end - start;
        for (let n = start; n < end; n++) {
            if (some[n]) continue;
            const first = n;
            while (n < end && !some[n]) n++;
            missed += n - first;
            console.log(`  ${path.basename(name)}:${text.slice(0, first).split("\n").length}  ${text.slice(first, Math.min(n, first + 150)).replace(/\s+/g, " ")}`);
        }
    }
    console.log(`${path.basename(name)}: ${size} letters, ${missed} never run`);
}
fs.rmSync(into, { recursive: true, force: true });
