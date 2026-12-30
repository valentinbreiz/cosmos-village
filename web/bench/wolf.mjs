// wolf.mjs NAME=DIR NAME=DIR: the scenes of bench.mjs in LibreWolf (Gecko), without a window, in a new
// profile that reaches nothing but this server. The page plays them by itself and sends its times back.
//   ROUNDS=3 FRAMES=600 ONLY=storm OUT=file.json
import fs from "node:fs";
import http from "node:http";
import path from "node:path";
import { spawn } from "node:child_process";
import { ROOT, serve } from "./browser.mjs";
import { SCENES } from "./scenes.mjs";
const sides = process.argv.slice(2).map((one) => { const [name, dir] = one.split("="); return { name, dir: path.resolve(dir) }; });
const ROUNDS = Number(process.env.ROUNDS ?? 3), FRAMES = Number(process.env.FRAMES ?? 600), scenes = SCENES.filter((s) => s.name.includes(process.env.ONLY ?? ""));
const work = fs.mkdtempSync(path.join(ROOT, "bench/wolf-")), all = {}, part = (list, p) => [...list].sort((a, b) => a - b)[Math.min(list.length - 1, Math.floor(list.length * p))];
const PLAY = (scenes) => `(async () => {
    const out = { agent: navigator.userAgent, scenes: {}, errors: [], came: bench.real.now(), hidden: document.hidden };
    addEventListener("error", (e) => out.errors.push(String(e.message))); addEventListener("unhandledrejection", (e) => out.errors.push(String(e.reason?.message ?? e.reason)));
    try {
        const begun = bench.real.now();
        while (!globalThis.cosmosVillage?.engine) { if (bench.real.now() - begun > 30000) throw new Error("no engine"); await new Promise((r) => setTimeout(r, 50)); }
        await new Promise((r) => setTimeout(r, 1500));
        const engine = cosmosVillage.engine, plays = [${scenes.map((s) => `{ name: ${JSON.stringify(s.name)}, date: ${s.date}, map: "${s.map}", at: [${s.at}], each: ${s.each} }`).join(",\n")}];
        for (const scene of plays) {
            engine.setPresences([]); engine.zoomTo(0.65); bench.hold(1e6, scene.date);
            if (cosmosVillage.view.mapId !== scene.map) { const there = engine.setMap(scene.map); await bench.frames(90); await (there?.then ? there : Transpose.toPromise(there)); }
            engine.put(...scene.at); await bench.frames(60); await new Promise((r) => setTimeout(r, 400)); await bench.frames(200);
            bench.hold(2e6, scene.date); engine.put(...scene.at);
            await bench.frames(200, 1000 / 60, scene.each);
            out.scenes[scene.name] = { times: await bench.frames(${FRAMES}, 1000 / 60, scene.each), sum: await bench.sum() };
            for (const k of ["ArrowRight", "ArrowDown", "ArrowLeft", "ArrowUp"]) document.getElementById("village-canvas").dispatchEvent(new KeyboardEvent("keyup", { key: k, bubbles: true }));
        }
    } catch (error) { out.errors.push("play: " + (error?.message ?? error)); }
    out.over = bench.real.now(); out.gpu = (() => { const c = document.createElement("canvas").getContext("webgl"); return c ? c.getParameter(c.RENDERER) : "none"; })();
    await fetch(RESULT, { method: "POST", mode: "no-cors", body: JSON.stringify(out) });
})();`;
let heard;
const ear = http.createServer((ask, answer) => { let body = ""; ask.on("data", (d) => body += d); ask.on("end", () => { answer.writeHead(204, { "access-control-allow-origin": "*", "cross-origin-resource-policy": "cross-origin" }).end(); if (body) heard(JSON.parse(body)); }); });
await new Promise((ready) => ear.listen(0, "127.0.0.1", ready));
for (const side of sides) {
    side.copy = path.join(work, side.name); fs.mkdirSync(side.copy);
    fs.cpSync(side.dir, side.copy, { recursive: true, dereference: true });
    fs.copyFileSync(path.join(ROOT, "bench/clock.js"), path.join(side.copy, "bench-clock.js"));
    fs.writeFileSync(path.join(side.copy, "bench-play.js"), `const RESULT = "http://127.0.0.1:${ear.address().port}/";\n` + PLAY(scenes));
    const page = path.join(side.copy, "index.html");
    fs.writeFileSync(page, fs.readFileSync(page, "utf8").replace("<head>", '<head><script src="bench-clock.js"></script>').replace("</body>", '<script defer src="bench-play.js"></script></body>'));
    side.site = await serve(side.copy);
}
const PREFS = { "privacy.resistFingerprinting": false, "privacy.fingerprintingProtection": false, "privacy.baselineFingerprintingProtection": false, "privacy.fingerprintingProtection.pbmode": false, "privacy.baselineFingerprintingProtection.pbmode": false, "privacy.reduceTimerPrecision": false, "layout.frame_rate": 0, "browser.shell.checkDefaultBrowser": false, "app.update.enabled": false,
    // Nothing goes out: a proxy that is not there, for all but this machine
    "network.proxy.type": 1, "network.proxy.socks": "127.0.0.1", "network.proxy.socks_port": 9, "network.proxy.http": "127.0.0.1", "network.proxy.http_port": 9, "network.proxy.ssl": "127.0.0.1", "network.proxy.ssl_port": 9, "network.proxy.no_proxies_on": "127.0.0.1", "browser.startup.homepage_override.mstone": "ignore", "datareporting.policy.dataSubmissionEnabled": false, "media.volume_scale": "0.0" };
try {
    for (let round = 0; round < ROUNDS; round++) for (const side of round % 2 ? [...sides].reverse() : sides) {
        const profile = path.join(work, `profile-${round}-${side.name}`);
        fs.mkdirSync(profile);
        const from = Date.now();
        fs.writeFileSync(path.join(profile, "user.js"), Object.entries(PREFS).map(([k, v]) => `user_pref(${JSON.stringify(k)}, ${JSON.stringify(v)});`).join("\n"));
        const child = spawn("flatpak", ["run", "--filesystem=" + work, "io.gitlab.librewolf-community", "--headless", "--no-remote", "--profile", profile, side.site.url], { stdio: "ignore", detached: true });
        const got = await Promise.race([new Promise((then) => { heard = then; }), new Promise((_, no) => setTimeout(() => no(new Error("nothing came back from " + side.name)), 240000).unref())]).finally(() => { try { process.kill(-child.pid, "SIGTERM"); } catch {} });
        await new Promise((r) => setTimeout(r, 1500));
        if (process.env.SAY) console.log(side.name, `round ${round}: the browser took ${((Date.now() - from - got.over) / 1000).toFixed(1)} s to come, the page ran ${(got.over / 1000).toFixed(1)} s, hidden ${got.hidden}`);
        if (got.errors.length) console.log(side.name, "errors:", got.errors.slice(0, 5));
        side.agent = got.agent + " | WebGL: " + got.gpu;
        for (const name in got.scenes) ((all[name] ??= {})[side.name] ??= []).push(got.scenes[name]);
    }
} finally { ear.close(); sides.forEach((side) => side.site.close()); fs.rmSync(work, { recursive: true, force: true, maxRetries: 10, retryDelay: 300 }); }
console.log(sides[0].agent + `\n${FRAMES} frames x ${ROUNDS}: ms of a frame, median / 95% / 99%`);
for (const { name } of scenes) {
    const line = sides.map((side) => { const t = all[name][side.name].flatMap((r) => r.times); side.median = part(t, .5); return `${side.name} ${[.5, .95, .99].map((p) => part(t, p).toFixed(3)).join(" / ")}`; });
    const off = all[name][sides[0].name].filter((r, n) => r.sum !== all[name][sides.at(-1).name][n].sum).length;
    console.log(`${name.padEnd(28)} ${line.join("  |  ")}  |  x${(sides.at(-1).median / sides[0].median).toFixed(2)}  ${off ? `PIXELS DIFFER in ${off} rounds` : "same pixels"}`);
}
if (process.env.OUT) fs.writeFileSync(process.env.OUT, JSON.stringify(all));
