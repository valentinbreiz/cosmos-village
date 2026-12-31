// How long a picture of the lights takes in C# against the JavaScript, on canvases that do nothing. BUNDLE=... node tests/bench.mjs
import { clock, port, scene, site } from "../village.mjs";
const real = process.hrtime.bigint;
const none = () => {};
const pen = () => new Proxy({ createImageData: (width, height) => ({ width, height, data: new Uint8ClampedArray(width * height * 4) }) }, { get: (t, n) => (n in t ? t[n] : none), set: (t, n, v) => { t[n] = v; return true; } });
globalThis.OffscreenCanvas = function (width, height) { this.width = width; this.height = height; const ctx = pen(); this.getContext = () => ctx; };
const V = port(), C = await site("club.js"), H = await site("cinema.js");
const maps = scene().maps, studio = maps.find((map) => map.id === "5"), hall = maps.find((map) => map.id === "6"), ctx = pen();
studio.decorations.push(...[2, 4.25, 6, 8].map((x) => ({ x, y: 0.5, definitionKey: "music.speaker" })));
C.light("5", 0); V.Club.Light("5", 0, null);
H.openHall("6", {}); V.Cinema.OpenHall("6", null, null); H.dim(-1e6); V.Cinema.Dim(-1e6, null);
const js = [1, 2, 3, 4].map((n) => ({ userId: "@" + n, renderX: n * 2, renderY: 9 })), cs = js.map((one) => Object.assign(new V.Person(), { UserId: one.userId, RenderX: one.renderX, RenderY: one.renderY }));
clock.now = 1e5;
const time = (run) => { const from = real(); for (let i = 0; i < 400; i++) run(clock.now += 50); return Number(real() - from) / 4e8; };
const row = (name, a, b) => { let x = Infinity, y = Infinity; for (let i = 0; i < 6; i++) { x = Math.min(x, time(a)); y = Math.min(y, time(b)); } console.log(`${name}: js ${x.toFixed(4)} ms, c# ${y.toFixed(4)} ms, x${(y / x).toFixed(2)}`); };
row("club, the lights", (now) => C.drawClubLights(ctx, studio, 48, 0, 0, 1280, 800, js, now), (now) => V.Club.DrawLights(ctx, studio, 48, 0, 0, 1280, 800, cs, now));
row("club, the floor", (now) => C.drawClubFloor(ctx, studio, 48, 0, 0, now), (now) => V.Club.DrawFloor(ctx, studio, 48, 0, 0, now));
row("cinema, the hall", (now) => H.drawHall(ctx, hall, 48, 0, 0, 1280, 800, js, now), (now) => V.Cinema.DrawHall(ctx, hall, 48, 0, 0, 1280, 800, cs, now));
