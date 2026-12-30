// A village served on 127.0.0.1 and a browser of its own, without a window, driven over CDP.
import fs from "node:fs";
import http from "node:http";
import os from "node:os";
import path from "node:path";
import { spawn } from "node:child_process";
import { fileURLToPath } from "node:url";

export const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..");
const TYPES = { ".html": "text/html; charset=utf-8", ".js": "text/javascript; charset=utf-8", ".css": "text/css", ".json": "application/json", ".png": "image/png", ".woff2": "font/woff2", ".webmanifest": "application/manifest+json" };

/** Serves a built village at /village/. Whatever else is asked is 404, as on a site with no live server. */
// As village/Caddyfile has them on the site: the village, then its page to sign in
const HOME = "https://home.example";
export const POLICY = {
    world: `default-src 'none'; script-src 'self'; style-src 'self'; img-src 'self' blob: https://wasm4.org/carts/; font-src 'self'; media-src blob:; manifest-src 'self'; connect-src 'self' ${HOME}; frame-src https://www.youtube-nocookie.com https://wasm4.org; frame-ancestors 'none'; base-uri 'none'; form-action 'none'`,
    login: `default-src 'none'; script-src 'self'; worker-src blob:; style-src 'self' 'sha256-pg+oQARqMq4wCazyrsMt8HY89BJkXkEFkwNWxg2iPdg='; img-src 'self'; connect-src 'self' ${HOME}; frame-ancestors 'none'; base-uri 'none'; form-action 'none'`,
};
export function serve(dir, { policy = false } = {}) {
    const root = fs.realpathSync(dir), missed = new Set();
    const server = http.createServer((ask, answer) => {
        const name = decodeURIComponent(new URL(ask.url, "http://x").pathname);
        let file = name.startsWith("/village/") ? path.join(root, name.slice(9) || "index.html") : "";
        if (!file.startsWith(root + path.sep) || !fs.existsSync(file) || fs.statSync(file).isDirectory()) { missed.add(name); answer.writeHead(404).end(); return; }
        answer.writeHead(200, { "content-type": TYPES[path.extname(file)] ?? "application/octet-stream", "cache-control": "no-store", ...(policy ? { "content-security-policy": path.basename(file) === "login.html" ? POLICY.login : POLICY.world } : {}),
            // Alone in its process: its clock then counts by 5 microseconds, not by 100
            "cross-origin-opener-policy": "same-origin", "cross-origin-embedder-policy": "require-corp" });
        fs.createReadStream(file).pipe(answer);
    });
    return new Promise((ready) => server.listen(0, "127.0.0.1", () => ready({ url: `http://127.0.0.1:${server.address().port}/village/`, missed, close: () => server.close() })));
}

const CHROME = process.env.CHROME ?? path.join(os.homedir(), ".cache/ms-playwright/chromium-1208/chrome-linux64/chrome");
export async function browse({ width = 1280, height = 800, scale = 1, gpu = true } = {}) {
    const profile = fs.mkdtempSync(path.join(ROOT, "bench/tmp-"));
    const child = spawn(CHROME, ["--headless=new", "--remote-debugging-port=0", "--user-data-dir=" + profile, "--no-first-run", "--no-default-browser-check", "--mute-audio",
        "--disable-background-networking", "--disable-component-update", "--disable-sync", "--disable-extensions", "--js-flags=--expose-gc", "--enable-precise-memory-info", "--disable-frame-rate-limit", "--disable-gpu-vsync", `--window-size=${width},${height}`,
        "--host-resolver-rules=MAP * ~NOTFOUND , EXCLUDE 127.0.0.1", ...(gpu ? ["--enable-gpu", "--ignore-gpu-blocklist", "--use-angle=gl-egl"] : ["--disable-gpu"]), "about:blank"], { stdio: ["ignore", "ignore", "pipe"] });
    const address = await new Promise((found, lost) => {
        let said = "";
        child.stderr.on("data", (data) => { said += data; const at = /DevTools listening on (\S+)/.exec(said); if (at) found(at[1]); });
        child.on("exit", () => lost(new Error("the browser ended: " + said.slice(-800))));
    });
    const socket = new WebSocket(address), waiting = new Map(), heard = [];
    await new Promise((ok, no) => { socket.onopen = ok; socket.onerror = no; });
    let last = 0;
    socket.onmessage = ({ data }) => {
        const said = JSON.parse(data);
        if (said.id) { const { ok, no } = waiting.get(said.id); waiting.delete(said.id); said.error ? no(new Error(said.error.message)) : ok(said.result); } else heard.forEach((hear) => hear(said));
    };
    const call = (method, params = {}, sessionId) => new Promise((ok, no) => { waiting.set(++last, { ok, no }); socket.send(JSON.stringify({ id: last, method, params, sessionId })); });
    return {
        call,
        async page(before = "") {
            const { targetId } = await call("Target.createTarget", { url: "about:blank" }), { sessionId } = await call("Target.attachToTarget", { targetId, flatten: true });
            const send = (method, params) => call(method, params, sessionId), errors = [];
            heard.push((said) => {
                if (said.sessionId !== sessionId) return;
                if (said.method === "Runtime.exceptionThrown") errors.push(said.params.exceptionDetails.exception?.description ?? said.params.exceptionDetails.text);
                if (said.method === "Runtime.consoleAPICalled" && ["error", "warning"].includes(said.params.type)) errors.push(said.params.type + ": " + said.params.args.map((a) => a.value ?? a.description).join(" "));
            });
            await send("Page.enable"); await send("Runtime.enable");
            await send("Emulation.setDeviceMetricsOverride", { width, height, deviceScaleFactor: scale, mobile: false });
            if (before) await send("Page.addScriptToEvaluateOnNewDocument", { source: before });
            return {
                send, errors,
                go: (url) => send("Page.navigate", { url }),
                /** An expression, or the body of an async function given as text. */
                async run(expression) {
                    const { result, exceptionDetails } = await send("Runtime.evaluate", { expression, awaitPromise: true, returnByValue: true });
                    if (exceptionDetails) throw new Error(exceptionDetails.exception?.description ?? exceptionDetails.text);
                    return result.value;
                },
                async until(expression, ms = 30000) {
                    for (const end = Date.now() + ms; Date.now() < end; await new Promise((r) => setTimeout(r, 50))) if (await this.run(expression)) return;
                    throw new Error("waited for nothing: " + expression + "\n" + errors.join("\n"));
                },
                async picture(file) { const { data } = await send("Page.captureScreenshot", { format: "png" }); fs.writeFileSync(file, Buffer.from(data, "base64")); },
                close: () => call("Target.closeTarget", { targetId }),
            };
        },
        async close() {
            await call("Browser.close").catch(() => {});
            await new Promise((over) => { child.on("exit", over); setTimeout(() => { child.kill("SIGKILL"); over(); }, 4000); });
            fs.rmSync(profile, { recursive: true, force: true, maxRetries: 5, retryDelay: 200 });
        },
    };
}
