// What no test of a part ran, of the JavaScript of the site and of its C#: node tests/coverage.mjs animals|panels|things
import { spawnSync } from "node:child_process";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { BUNDLE, scratch, TESTS, WEB } from "./scratch.mjs";

const SITE = path.join(WEB, "reference/dist");
/** Of each part: its tests, the files of the site they are of, and the classes. */
const PARTS = {
    animals: [["animals", "meet"], /^(animals|meet|fauna-\w+)\.js$/, /^(Animal\w*|Animals\.\w+|Dab|Tended|Meeting\w*|(Butterfly|Cat|Crow|Fish|Frog|Gull|Pigeon|Spider|Worm)(\.\w+)?)$/],
    panels: [["palette", "sheet", "objects", "stay", "minimap"], /^(palette|objects|stay|minimap)\.js$/, /^(Aim|Builder|BuildArt|BuildBar|BuildPanel|BuildChoice|Handling|PieceBox|PieceOffer|Walker|Notice|FloatingBox|Stay|Minimap)(\.\w+)?$/],
    things: [["items", "acts", "bag", "body", "hand"], /^(items|acts|bag|body)\.js$/, /^((Items|Acts|Bag\w*|Body\w*)(\.\w+)?|ActPen|ActSaid|Pose|Rose|Heap|HeapSlide|Deed|Planted|HandBar|Pockets)$/],
};
const part = process.argv[2];
if (!PARTS[part]) { console.error("coverage.mjs " + Object.keys(PARTS).join("|")); process.exit(2); }
const [tests, theirs, ours] = PARTS[part], into = scratch("coverage", part);
fs.rmSync(into, { recursive: true, force: true });
for (const test of tests) {
    const done = spawnSync(process.execPath, [path.join(TESTS, part, test + ".test.mjs")], { env: { ...process.env, BUNDLE, NODE_V8_COVERAGE: into }, encoding: "utf8" });
    console.log(done.stdout.trim().split("\n").at(-1));
}

/** Of each letter of a file, whether some run went through it. */
const ran = new Map();
for (const file of fs.readdirSync(into)) {
    for (const { url, functions } of JSON.parse(fs.readFileSync(path.join(into, file), "utf8")).result) {
        const name = url.startsWith("file:") ? fileURLToPath(url) : url;
        if (name !== BUNDLE && !(path.dirname(name) === SITE && theirs.test(path.basename(name)))) continue;
        const text = fs.readFileSync(name, "utf8"), now = new Uint8Array(text.length).fill(1);
        // The larger pieces come first, and what is in them changes its own part
        for (const { ranges } of functions) for (const { startOffset, endOffset, count } of ranges) now.fill(count ? 1 : 0, startOffset, endOffset);
        const all = ran.get(name) ?? { text, some: new Uint8Array(text.length) };
        for (let n = 0; n < now.length; n++) all.some[n] |= now[n];
        ran.set(name, all);
    }
}

for (const [name, { text, some }] of ran) {
    const parts = name === BUNDLE ? [...text.matchAll(/^ {4}Transpose\.define\("[^"]+"/gm)].map((found, n, all) => [found.index, all[n + 1]?.index ?? text.length]).filter(([at]) => ours.test(/Village\.([\w.]+)/.exec(text.slice(at, at + 120))?.[1] ?? "")) : [[0, text.length]];
    let missed = 0, size = 0;
    for (const [start, end] of parts) {
        size += end - start;
        for (let n = start; n < end; n++) {
            if (some[n]) continue;
            const first = n;
            while (n < end && !some[n]) n++;
            const words = text.slice(first, n).replace(/\s+/g, " ").trim();
            if (!/\w/.test(words)) continue;
            missed += n - first;
            console.log(`  ${path.basename(name)}:${text.slice(0, first).split("\n").length}  ${words.slice(0, 150)}`);
        }
    }
    console.log(`${path.basename(name)}: ${size} letters, ${missed} never run`);
}
fs.rmSync(into, { recursive: true, force: true });
