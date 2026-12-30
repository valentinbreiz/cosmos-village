// Makes tests/film.txt, once: a film of a second, 48 x 32, as the bridge hands over a GIF of Discord's.
import fs from "node:fs";
import path from "node:path";
import { browse } from "../../../bench/browser.mjs";
import { MINE } from "./pair.mjs";
const browser = await browse();
try {
    const page = await browser.page();
    const film = await page.run(`(async () => {
        const canvas = document.createElement("canvas"), pen = canvas.getContext("2d"); canvas.width = 48; canvas.height = 32;
        const taken = [], recorder = new MediaRecorder(canvas.captureStream(20), { mimeType: "video/webm;codecs=vp8" });
        recorder.ondataavailable = ({ data }) => taken.push(data);
        const over = new Promise((then) => { recorder.onstop = then; });
        recorder.start();
        for (let n = 0; n < 20; n++) { pen.fillStyle = n % 2 ? "#d04030" : "#3050d0"; pen.fillRect(0, 0, 48, 32); await new Promise((then) => setTimeout(then, 50)); }
        recorder.stop(); await over;
        const bytes = new Uint8Array(await new Blob(taken).arrayBuffer());
        return btoa(String.fromCharCode(...bytes));
    })()`);
    fs.writeFileSync(path.join(MINE, "tests/film.txt"), film);
    console.log(film.length, "letters");
} finally { await browser.close(); }
