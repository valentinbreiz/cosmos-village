import { Both, inner } from "./both.mjs";
const both = await Both.start();
await both.on("people", (own) => own.engine.setPresences(Array.from({ length: 30 }, (_, n) => ({ userId: "@" + n, name: "N", x: 20 + n % 5, y: 20 + n % 7 }))));
const s = both.js.state, e = both.cs.engine, map = s.scene.maps[0], Map1 = e.GetCurrentMap();
const time = (n, act) => { act(n); act(n); const at = process.hrtime.bigint(); act(n); return Number(process.hrtime.bigint() - at) / n; };
const pairs = {
  "one may stand": [(n) => { for (let i = 0; i < n; i++) inner.isWalkableTile(s, map, 20 + i % 40 / 4, 25); }, (n) => { for (let i = 0; i < n; i++) e.IsWalkableTile(Map1, 20 + i % 40 / 4, 25); }],
  "the camera": [(n) => { for (let i = 0; i < n; i++) inner.updateCamera(s); }, (n) => { for (let i = 0; i < n; i++) e.UpdateCamera(); }],
  "30 others": [(n) => { for (let i = 0; i < n; i++) inner.updateRemotes(s, 0.0001); }, (n) => { for (let i = 0; i < n; i++) e.UpdateRemotes(0.0001); }],
  "a definition": [(n) => { for (let i = 0; i < n; i++) inner.resolveDefinition(s, map, "grass.flat-grass"); }, (n) => { for (let i = 0; i < n; i++) e.ResolveDefinition(Map1, "grass.flat-grass"); }],
  "what blocks on map 1": [(n) => { for (let i = 0; i < n / 1000; i++) { s.collisionByMap.clear(); inner.getCollisionSet(s, map); } }, (n) => { for (let i = 0; i < n / 1000; i++) { e._collisionByMap.clear(); e.GetCollisionSet(Map1); } }],
};
for (const [name, [js, cs]] of Object.entries(pairs)) { const a = time(200000, js), b = time(200000, cs); console.log(name.padEnd(22), a.toFixed(1), "ns js,", b.toFixed(1), "ns c#, x" + (b / a).toFixed(2)); }
process.exit(0);
