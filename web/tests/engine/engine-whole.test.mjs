// The whole engine, both halves and all that it draws with, against
// engine/village.js: each call to a canvas. It needs a bundle of the whole
// port: WHOLE=1 BUNDLE=... node engine-whole.test.mjs
import { check, done, scene, site } from "../village.mjs";
import { Both, V, items, WHOLE } from "./both.mjs";
if (!WHOLE) { console.log("WHOLE=1 and a bundle of every part: nothing done"); process.exit(0); }
const animals = await site("animals.js"), said = scene();
V.Bases.Know(said.buildCatalog); items.knowThings(said.items); V.Items.Know(said.items); animals.knowAnimals(said.animals); V.Animals.KnowAnimals(said.animals);
const config = (own, said) => own.side === "js" ? said : said && Object.assign(new V.BuildConfig(), { Enabled: said.enabled, Tool: said.tool, Definition: said.definition, WallSet: said.wallSet, Moving: said.moving, SelectionKey: said.selectionKey });
const both = await Both.start({ ready: false, mobile: true });
await both.walk(3, 16, "nothing there yet");
await both.arrive(); await both.walk(2, 16, "without pictures"); await both.settleImages();
for (const map of said.maps) {
    await both.on("setMap " + map.id, (own) => own.engine.setMap(map.id));
    await both.settleImages();
    await both.walk(3, 16, "map " + map.id);
    await both.on("people", (own) => { const { x, y } = map.spawnTile; own.engine.setPresences([{ userId: "@a", name: "Ann", avatarUrl: "a.png", x: x + 1, y, facing: 1 }, { userId: "@b", name: "Bob", x: x - 1, y: y - 1, facing: 0 }]); own.engine.pushBubble("@a", "Hello there, this is a longer thing to say", "m" + map.id); own.engine.pushBubble("@guest:localhost", "me", null); });
    await both.settleImages();
    await both.key("w"); await both.walk(24, 16, "walking on " + map.id); await both.key("w", "keyup"); await both.walk(6, 16, "still on " + map.id);
    await both.on("zoom", (own) => own.engine.zoomIn()); await both.walk(12, 33, "zooming on " + map.id);
    for (const [x, y] of [[500, 300], [300, 200], [700, 420]]) { await both.pointer("pointerdown", 1, x, y); await both.pointer("pointerup", 1, x, y); await both.walk(1, 16, "clicked on " + map.id); }
    await both.pointer("pointerdown", 1, 400, 300); await both.pointer("pointermove", 1, 480, 320); await both.walk(4, 16, "a finger on " + map.id); await both.pointer("pointerup", 1, 480, 320);
    const piece = said.buildCatalog.find((one) => one.placementLayer === "Furniture"), rug = said.buildCatalog.find((one) => one.placementLayer === "Floor"), wallSet = said.buildWallSets[0], ground = said.paint.grounds[0];
    for (const tool of [{ enabled: true, tool: "Furnish", definition: piece, selectionKey: piece.key }, { enabled: true, tool: "Furnish", definition: rug, selectionKey: rug?.key }, { enabled: true, tool: "Move" }, { enabled: true, tool: "Erase" },
        { enabled: true, tool: "Paint", definition: { key: ground.tile, footprintWidth: 1, footprintHeight: 1 }, selectionKey: ground.key }, { enabled: true, tool: "Walls", wallSet, selectionKey: wallSet.key }, { enabled: true, tool: "Pan" }, null]) {
        await both.on("build " + tool?.tool, (own) => own.engine.setBuildMode(config(own, tool)));
        await both.pointer("pointermove", 5, 450, 310); await both.pointer("pointerdown", 5, 450, 310); await both.pointer("pointermove", 5, 560, 380); await both.walk(2, 16, `${tool?.tool} on ${map.id}`); await both.pointer("pointerup", 5, 560, 380);
        await both.walk(2, 400, `${tool?.tool} done on ${map.id}`);
    }
    await both.on("drawWhole " + map.id, (own) => own.engine.drawWhole(own.pen, map.id, 8));
}
console.log(both.drawn, "calls to the canvas,", both.pictures, "pictures");
check("much was drawn", both.drawn > 100000 && both.pictures > 20000, both.drawn + " " + both.pictures);
await both.done();
done("engine, whole");
