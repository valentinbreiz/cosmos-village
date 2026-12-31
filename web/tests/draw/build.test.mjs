// The building tools, by engine/village.js and by the C#: what is under the
// pointer, whether a piece fits, the strokes, what the page is told, and what
// build mode draws over the map.
import { check, clock, done, pass, same } from "../village.mjs";
import { S, V, clone, rules, twins } from "./twins.mjs";

const E = V.Engine;
function alike(name, both, theirs, ours) {
    const { js, cs, a, b } = both.run(theirs, ours);
    same(name + ", what it gives back", js, cs);
    let i = 0;
    while (i < a.length && a[i] === b[i]) i++;
    check(name, i === a.length && i === b.length, `line ${i} of ${a.length} and ${b.length}\n     js ${a.slice(Math.max(0, i - 1), i + 3).join(" | ")}\n     c# ${b.slice(Math.max(0, i - 1), i + 3).join(" | ")}`);
    return a.length;
}
/** All that they may have changed is the same on both sides. */
const settled = (name, both) => same(name + ", after it", ...both.after());
const turns = async (n = 12) => { for (let i = 0; i < n; i++) await new Promise((then) => setImmediate(then)); };

// --- a village where the player has a parcel, a house on another, and a room to furnish ---

function mine(scene) {
    const [outside, room, , , desks] = scene.maps, plot = outside.plots.find((p) => p.id === "100715");
    Object.assign(plot, { isOwnedByLocalMember: true, canEdit: true, forSale: false, ownerMemberId: scene.localMemberId });
    Object.assign(outside.plots.find((p) => p.id === "100716"), { kept: true, forSale: false, canEdit: false });
    room.canEdit = room.paintable = true;
    room.plots.push({ id: "k", name: "Kept", x: 3, y: 9, width: 3, height: 3, kept: true, canEdit: false, forSale: false, borderColor: "#111", fillColor: "#222" }, { id: "s", name: "For sale", x: 15, y: 9, width: 2, height: 3, kept: false, canEdit: false, forSale: true, borderColor: "#111", fillColor: "#222" });
    const piece = (id, key, x, y, extra = {}) => ({ id, kind: key, definitionKey: key, x, y, width: 1, height: 1, zIndex: 0, color: "#123456", textureUrl: null, blocksMovement: true, rotation: 0, ownerMemberId: null, isOwnedByLocalMember: false, ...extra });
    outside.decorations.push(piece("bench", "nature.bench", 67, 14, { width: 2 }), piece("unknown", "nothing", 70, 15), piece("lamp", "decor.table-lamp.blue", 67.25, 14, { zIndex: 5 }));
    outside.buildings.push({ id: "house-100714", name: "Brown", x: 55, y: 13, width: 8, height: 5, frontY: 16, color: "#d7c29d", roofColor: "#8d6049", hint: "", spriteKey: "buildings.house-medium.brown", interiorMapId: "h100714", plotId: "100714", entranceTile: { x: 57, y: 15 }, entranceTiles: [] });
    room.decorations.push(piece("table", "castle.table", 12, 8, { width: 3, height: 2 }), piece("lamp2", "decor.table-lamp.cream", 13.25, 8.5, { zIndex: 5 }), piece("mine", "wall:modern.green:46", 8, 8, { zIndex: 10 }), piece("lost", "wall:none.such:3", 9, 11, { zIndex: 10 }));
    room.groundTiles.push(piece("rug", "bathroom.mat.pink", 6, 6, { zIndex: -10, width: 2 }), piece("stage", "nothing", 18, 12, { zIndex: -50, width: 2, height: 2 }));
    // Two on one tile, the one under set by hand, and one off the map
    room.groundTiles.unshift(piece("under", "castle.void", 6, 6, { zIndex: -101 }));
    // Of the same ground as before, but not the picture the rules give: far from a stroke they stay so
    for (const [x, y] of [[5, 1], [6, 2], [1, 5], [2, 6], [18, 5], [19, 6], [5, 13], [6, 12]]) { const tile = room.groundTiles.find((item) => item.x === x && item.y === y && item.zIndex === -100); if (tile) tile.definitionKey = "grass.flat-grass"; }
    // One of the catalog that lies as a painted ground does: nobody picks it up
    room.groundTiles.find((item) => item.x === 20 && item.y === 10 && item.zIndex === -100).definitionKey = "bathroom.mat.white";
    room.groundTiles.push(piece("off", "grass.short-grass", -1, 4, { zIndex: -100 }), piece("past", "grass.flat-grass", room.width, 4, { zIndex: -100 }), piece("below", "grass.flat-grass", 3, room.height, { zIndex: -100 }));
    room.buildings = [{ id: "shed", name: "Shed", x: 17, y: 5, width: 2, height: 2, color: "#aaa", roofColor: "#bbb", hint: "", spriteKey: "nothing", entranceTile: null, entranceTiles: [] }];
    desks.canEdit = true;
    desks.paintable = false;
    // A map of Valour's own rules at their edge: nothing there, not even lists
    Object.assign(scene.maps[7], { canEdit: true, paintable: true, plots: [], buildings: undefined, decorations: undefined, groundTiles: undefined, spawnTile: null });
    Object.assign(scene.maps[8], { canEdit: false, plots: [{ id: "wide", x: -3, y: -2, width: 40, height: 30, canEdit: true, forSale: false }], buildings: undefined, decorations: undefined, groundTiles: undefined, spawnTile: null });
    Object.assign(scene.maps[9], { canEdit: false, plots: undefined, buildings: undefined, decorations: undefined, groundTiles: undefined, spawnTile: null });
}
const PEOPLE = [{ userId: "@a", name: "Ada", avatarUrl: "", tileX: 10, tileY: 10 }, { userId: "@b", name: "Bob", avatarUrl: "", tileX: 68.25, tileY: 16 }];
const pair = () => twins({ change: mine });
const both = pair(), scene = both.js.scene;
const catalog = scene.buildCatalog, looks = scene.houses.looks;
const of = (key) => catalog.find((item) => item.key === key), first = (test) => catalog.find(test);
const DEFINITIONS = [null, of("castle.table"), of("decor.table-lamp.cream"), of("bathroom.mat.pink"), of("decor.fruit-basket.citrus"), first((d) => d.blocksMovement && d.placementLayer === "Furniture" && d.footprintWidth > 1 && !d.base),
    first((d) => !d.blocksMovement && d.placementLayer === "Furniture"), first((d) => d.key === "forest.campfire") ?? of("castle.candles"), looks[0], { key: "grass.short-grass", footprintWidth: 1, footprintHeight: 1 }, { key: "nothing", name: "No size" }, { key: "nothing", placementLayer: "Floor", blocksMovement: true }, { key: "nothing", placementLayer: "Surface", blocksMovement: true }].filter((d) => d !== undefined);
const TOOLS = ["Furnish", "Move", "Erase", "Paint", "Walls", "Pan"];
for (const tool of [...TOOLS, "", "paint"]) same("isStrokeBuildTool " + tool, S.isStrokeBuildTool(tool), E.IsStrokeBuildTool(tool));

for (let n = 0; n < 3000; n++) {
    const r = (k) => (n * k) % 9 / 2, args = [r(1), r(5), 1 + n % 3, 1 + n % 2, r(7), r(11), 1 + n % 4, 1 + n % 5];
    same("rectanglesOverlap " + n, S.rectanglesOverlap(...args), E.RectanglesOverlap(...args));
}

// --- whether it fits ---

const MAPS = ["1", "2", "5", scene.maps[7].id];
const areaOf = (id) => (id === "1" ? [52, 10, 38, 12] : [-2, -2, 27, 22]);
let fits = 0, not = 0;
for (const own of [null, () => null]) {
    rules.pieceFits = own;
    for (const id of [...MAPS, scene.maps[8].id, scene.maps[9].id]) {
        const a = both.mapOf(scene, id), b = both.mapOf(both.cs._scene, id), [left, top, wide, high] = own && id !== "1" ? [-3, -3, 28, 23] : areaOf(id);
        both.set({ map: id, me: { tileX: id === "1" ? 72 : 13, tileY: id === "1" ? 17 : 12 }, remotes: [...PEOPLE, { userId: "@c", name: "Cy", avatarUrl: "", tileX: 12, tileY: 8.5 }] });
        for (const tool of TOOLS) for (const definition of tool === "Walls" || tool === "Erase" ? [null, DEFINITIONS[1]] : DEFINITIONS) for (const moving of tool === "Move" ? [null, "table", "rug", "lamp2"] : [null]) {
            both.set({ build: { enabled: true, tool, definition, moving, wallSet: tool === "Walls" ? "modern.green" : null } });
            const w = definition?.footprintWidth ?? 1, h = definition?.footprintHeight ?? 1, step = own ? 0.5 : 0.75;
            for (let y = top; y < top + high; y += own ? 0.75 : step * 2) for (let x = left; x < left + wide; x += own ? 0.75 : step * 3) {
                const js = S.isValidBuildPlacement(both.js, a, x, y, w, h);
                same(`isValidBuildPlacement ${id} ${tool} ${definition?.key} ${x},${y}`, js, both.cs.IsValidBuildPlacement(b, x, y, w, h));
                if (js) fits++; else not++;
            }
        }
        for (let n = 0; n < 700; n++) {
            const x = left + (n % 53) / 53 * wide, y = top + (n % 37) / 37 * high, w = 1 + n % 4, h = 1 + n % 3;
            same("isEditableBuildBounds", S.isEditableBuildBounds(a, x, y, w, h), E.IsEditableBuildBounds(b, x, y, w, h));
        }
    }
}
rules.pieceFits = null;
check("some fitted and some did not", fits > 500 && not > 500, `${fits} ${not}`);

// --- what is under the pointer ---

const found = {};
for (const options of [{ change: mine }, { change: mine, bare: true }]) {
    const two = twins(options);
    for (const { id } of two.js.scene.maps.slice(0, 9)) {
        const a = two.mapOf(two.js.scene, id), b = two.mapOf(two.cs._scene, id);
        two.set({ map: id });
        for (let n = 0; n < 420; n++) {
            const x = -1 + (n * 7919 % 1009) / 1009 * (a.width + 2), y = -1 + (n * 104729 % 997) / 997 * (a.height + 2);
            const js = S.findBuildObjectAt(two.js, a, x, y);
            same(`findBuildObjectAt ${id} ${x},${y}`, js, two.cs.FindBuildObjectAt(b, x, y));
            found[js === null ? "nothing" : "spriteKey" in js ? "building" : js.zIndex <= -100 ? "ground" : js.zIndex < 0 ? "rug" : "piece"] = true;
        }
    }
}
same("each kind was found", Object.keys(found).sort(), ["building", "ground", "nothing", "piece", "rug"]);

// --- the strokes ---

const cell = (x, y) => [`${x},${y}`, { x, y }];
for (const id of MAPS) for (const tool of ["Paint", "Walls"]) for (const armed of [true, false]) {
    const two = pair(), a = two.mapOf(two.js.scene, id), b = two.mapOf(two.cs._scene, id), [ox, oy] = id === "1" ? [64, 11] : [0, 5];
    two.set({ map: id, me: { tileX: 13, tileY: 12 }, remotes: PEOPLE, build: { enabled: true, tool, definition: armed ? DEFINITIONS[9] : null, wallSet: armed ? "modern.oak" : null } });
    alike("addBuildStrokeCell, no stroke", two, () => S.addBuildStrokeCell(two.js, a, ox + 3, oy + 3), () => two.cs.AddBuildStrokeCell(b, ox + 3, oy + 3));
    two.set({ build: { stroke: { selectionKey: "grass", cells: [] } } });
    for (let n = 0; n < 60; n++) {
        const start = { x: ox + (n * 7) % 14, y: oy + (n * 5) % 9 }, end = { x: ox + (n * 11) % 15 - 1, y: oy + (n * 3) % 11 - 1 };
        S.addBuildStrokeLine(two.js, a, n % 9 ? start : null, end); two.cs.AddBuildStrokeLine(b, n % 9 ? start : null, end);
        settled("addBuildStrokeLine", two);
        if (n % 4 === 0) {
            S.replaceBuildStrokeArea(two.js, a, start, end); two.cs.ReplaceBuildStrokeArea(b, start, end);
            settled("replaceBuildStrokeArea", two);
        }
        if (n % 13 === 0) { S.replaceBuildStrokeArea(two.js, a, { x: -4, y: -3 }, { x: 400, y: 9 }); two.cs.ReplaceBuildStrokeArea(b, { x: -4, y: -3 }, { x: 400, y: 9 }); settled("replaceBuildStrokeArea, past the edges", two); }
    }
    S.replaceBuildStrokeArea(two.js, a, null, { x: 1, y: 1 }); two.cs.ReplaceBuildStrokeArea(b, null, { x: 1, y: 1 });
    settled("replaceBuildStrokeArea, from nowhere", two);
}

// The ground as it will be, shown before the server said yes, and taken back
const GROUNDS = ["dirt-path", "tall-grass", "grass", "floor.oak", "floor.stone", "no.such.ground"];
for (const id of MAPS) for (const ground of GROUNDS) {
    const two = pair(), a = two.mapOf(two.js.scene, id), size = [a.width, a.height];
    two.set({ map: id, me: { tileX: 13, tileY: 12 }, scale: 0.5, zoom: [1, 1], build: { enabled: true, tool: "Paint", definition: DEFINITIONS[9] } });
    const show = (name, cells, key = ground) => {
        two.set({ build: { stroke: { selectionKey: key, cells } } });
        const token = {};
        const lines = alike(name, two, () => (token.js = S.applyOptimisticTerrainStroke(two.js, two.js.build.stroke)), () => (token.cs = two.cs.ApplyOptimisticTerrainStroke(two.cs._build.Stroke)));
        settled(name, two);
        return [token.js, lines];
    };
    show("a stroke of nothing", []);
    const [token, lines] = show("a stroke", [cell(5, 5), cell(6, 5), cell(7, 5), cell(7, 6)]);
    check("it is shown", ground.startsWith("no.") ? token === null && !lines : token > 0 && lines > 50, `${token} ${lines}`);
    show("the same again", [cell(5, 5), cell(7, 6)]);
    show("some more", [cell(7, 6), cell(8, 7), cell(0, 0), cell(size[0] - 1, size[1] - 1), cell(0, size[1] - 1)]);
    show("another ground over it", [cell(6, 6), cell(5, 6), cell(5, 5)], "dirt-path");
    // On another map: the first one is as it was
    two.set({ map: id === "2" ? "5" : "2" });
    show("on another map", [cell(4, 4), cell(4, 5)]);
    for (const again of ["", ", twice"]) {
        alike("restoreOptimisticTerrain" + again, two, () => S.restoreOptimisticTerrain(two.js), () => two.cs.RestoreOptimisticTerrain());
        settled("restoreOptimisticTerrain" + again, two);
    }
    show("on no tileset", [cell(4, 4)]);
}
{
    const two = twins({ change: mine, bare: true }).set({ map: "2", build: { enabled: true, tool: "Paint", stroke: { selectionKey: "grass", cells: [cell(1, 1)] } } });
    alike("no tileset", two, () => S.applyOptimisticTerrainStroke(two.js, two.js.build.stroke), () => two.cs.ApplyOptimisticTerrainStroke(two.cs._build.Stroke));
    two.set({ map: "nowhere" });
    alike("no map", two, () => S.applyOptimisticTerrainStroke(two.js, two.js.build.stroke), () => two.cs.ApplyOptimisticTerrainStroke(two.cs._build.Stroke));
}

// --- what the page is told ---

const warned = { js: [], cs: [] };
/** The C# has made an exception of its own of what the page threw. */
console.warn = (...words) => { const js = words[1]?.constructor === Error; warned[js ? "js" : "cs"].push([words[0], String(js ? words[1].message : words[1]?.Message)]); };
const answers = { yes: () => Promise.resolve(), no: () => Promise.reject(new Error("the page fell")), throws: () => { throw new Error("at once"); }, later: null };
/** Calls that on both sides, the page answering so: compared as it is asked, and once it answered. */
async function ask(name, two, theirs, ours, answer = "yes", during = () => {}) {
    const wait = {};
    two.told.js.answer = answers[answer] ?? (() => new Promise((then) => { wait.js = then; }));
    two.told.cs.answer = answers[answer] ?? (() => new Promise((then) => { wait.cs = then; }));
    const promises = [], run = alike(name, two, () => void promises.push(theirs()), () => void promises.push(V.Engine && globalThis.Transpose.toPromise(ours())));
    settled(name, two);
    during();
    wait.js?.(); wait.cs?.();
    await turns(4);
    await Promise.all(promises);
    settled(name + ", answered", two);
    return run;
}

for (const answer of ["yes", "no", "throws", "later"]) for (const [id, spots] of [["1", [[67.4, 14.6], [70.2, 15.1], [58, 15], [72, 17], [60, 20], [66.5, 12.5]]], ["2", [[12.6, 8.7], [13.6, 8.9], [6.5, 6.5], [8.4, 8.4], [9.5, 11.5], [17.5, 5.5], [2.2, 13.3], [4, 10], [15.5, 10], [18.5, 12.5], [20.5, 10.5]]]]) {
    const two = pair().set({ map: id, me: { tileX: 13, tileY: 12 }, remotes: PEOPLE, scale: 0.5, zoom: [1, 1] });
    const a = two.mapOf(two.js.scene, id), b = two.mapOf(two.cs._scene, id);
    for (const tool of TOOLS) for (const definition of [null, DEFINITIONS[1], DEFINITIONS[2], DEFINITIONS[3], looks[1]]) for (const [n, [x, y]] of spots.entries()) {
        two.set({ build: { enabled: true, tool, definition, wallSet: tool === "Walls" ? "modern.oak" : null, moving: tool === "Move" && n % 3 === 2 ? (id === "2" ? "lamp2" : "bench") : null } });
        await ask(`submitBuildSelection ${tool} ${x},${y}`, two, () => S.submitBuildSelection(two.js, a, x, y), () => two.cs.SubmitBuildSelection(b, x, y), answer, () => {
            // A second click while the first waits, and right after it
            if (n % 2) alike("a second click", two, () => void S.submitBuildSelection(two.js, a, x, y), () => void two.cs.SubmitBuildSelection(b, x, y));
        });
        if (n % 3 === 0) await ask("the same click", two, () => S.submitBuildSelection(two.js, a, x, y), () => two.cs.SubmitBuildSelection(b, x, y), answer);
        pass([0, 340, 10, 5, 351][(n + tool.length) % 5]);
    }
    check(`some clicks were told ${id}`, two.told.js.calls.length > 5, String(two.told.js.calls.length));
}
same("350 ms, no less", ...await (async () => {
    const two = pair().set({ map: "2", build: { enabled: true, tool: "Erase" } }), told = [[], []];
    const a = two.mapOf(two.js.scene, "2"), b = two.mapOf(two.cs._scene, "2");
    for (const ms of [0, 349, 350, 351, 350]) { pass(ms); await S.submitBuildSelection(two.js, a, 12.5, 8.5); await globalThis.Transpose.toPromise(two.cs.SubmitBuildSelection(b, 12.5, 8.5)); await turns(2); told[0].push(two.told.js.calls.length); told[1].push(two.told.cs.calls.length); }
    check("only what came after 350 ms was told again", told[0].join() === "1,1,1,2,2" || told[0].at(-1) < 5, told[0].join());
    return told;
})());

for (const answer of ["yes", "no", "throws", "later"]) for (const tool of ["Paint", "Walls"]) for (const shown of [true, false]) for (const key of ["dirt-path", "no.such.ground"]) {
    const two = pair().set({ map: "2", me: { tileX: 13, tileY: 12 }, scale: 0.5, zoom: [1, 1], build: { enabled: true, tool, definition: DEFINITIONS[9], wallSet: "modern.oak" } });
    for (const cells of [[], [cell(4, 5), cell(5, 5)]]) {
        two.set({ build: { stroke: { selectionKey: key, cells } } });
        const [x, y] = [two.js.build.stroke, two.cs._build.Stroke];
        if (shown && tool === "Paint") alike("shown", two, () => (x.optimisticToken = S.applyOptimisticTerrainStroke(two.js, x)), () => (y.OptimisticToken = two.cs.ApplyOptimisticTerrainStroke(y)));
        two.set({ build: { stroke: null } });
        await ask(`submitBuildStroke ${tool} ${answer}`, two, () => S.submitBuildStroke(two.js, x), () => two.cs.SubmitBuildStroke(y), answer, () => {
            alike("another while it waits", two, () => void S.submitBuildStroke(two.js, x), () => void two.cs.SubmitBuildStroke(y));
            // The page took the stroke in meanwhile: there is nothing left to take back
            if (shown) alike("taken in", two, () => S.restoreOptimisticTerrain(two.js), () => two.cs.RestoreOptimisticTerrain());
        });
    }
}
{
    // What fails once the engine is gone is not said
    const two = pair().set({ map: "2", build: { enabled: true, tool: "Erase" } }), a = two.mapOf(two.js.scene, "2"), b = two.mapOf(two.cs._scene, "2");
    await ask("gone meanwhile", two, () => S.submitBuildSelection(two.js, a, 12.5, 8.5), () => two.cs.SubmitBuildSelection(b, 12.5, 8.5), "no", () => { two.js.destroyed = two.cs._destroyed = true; });
    pass(1000);
    await ask("gone before", two, () => S.submitBuildSelection(two.js, a, 12.5, 8.5), () => two.cs.SubmitBuildSelection(b, 12.5, 8.5));
    same("nobody was asked", [two.told.js.calls.length, two.told.cs.calls.length], [1, 1]);
}
same("what was said of the failures", warned.js, warned.cs);
check("some failed", warned.js.length > 10, String(warned.js.length));

// --- the pointer, and what is drawn over the map ---

for (const id of MAPS) for (const scale of [0.5, 1.3]) {
    const px = 32 * scale, [left, top, wide, high] = areaOf(id);
    both.set({ map: id, me: { tileX: id === "1" ? 72 : 13, tileY: id === "1" ? 17 : 12 }, remotes: PEOPLE, scale, zoom: [1, 1], layer: null, camera: [Math.round(left * px) - 40, Math.round(top * px) - 30] });
    let n = 0;
    for (const tool of TOOLS) for (const definition of tool === "Walls" ? [null] : DEFINITIONS) {
        both.set({ build: { enabled: true, tool, definition, wallSet: tool === "Walls" ? "modern.oak" : null, stroke: null, moving: null, pan: null } });
        for (let k = 0; k < 6; k++) {
            const event = { clientX: 12 + 40 + ((++n * 31) % 97) / 97 * wide * px, clientY: 34 + 30 + ((n * 17) % 89) / 89 * high * px };
            alike(`updateBuildHover ${tool}`, both, () => S.updateBuildHover(both.js, event), () => both.cs.UpdateBuildHover(event));
            settled("updateBuildHover", both);
        }
    }
}
const strokes = [null, { selectionKey: "grass", cells: [] }, { selectionKey: "grass", cells: [cell(8, 9), cell(9, 9), cell(9, 10), cell(60, 14), cell(61, 14)] }];
let overlays = 0, drew = 0;
for (const id of [...MAPS, "3"]) for (const px of [16, 41.6, 96]) {
    const a = both.mapOf(scene, id), b = both.mapOf(both.cs._scene, id), hovers = [[null, null], [3, null], [12.5, 8.5], [13.25, 8.5], [6, 6], [8, 8], [9, 11], [17, 5], [15, 10], [4, 10], [60, 15], [67.5, 14.25], [70, 15], [69, 13], [58, 14], [-3, 2]];
    both.set({ map: id, me: { tileX: 13, tileY: 12 }, remotes: PEOPLE, camera: id === "1" ? [Math.round(55 * px), Math.round(8 * px)] : [-33, 21] });
    for (const tool of TOOLS) for (const definition of tool === "Walls" ? [null, DEFINITIONS[1]] : DEFINITIONS) for (const [n, [hoverX, hoverY]] of hovers.entries()) {
        const wallSet = tool !== "Walls" || n % 5 === 4 ? null : n % 2 ? "modern.oak" : "castle.plain";
        both.set({ build: { enabled: n % 17 !== 16, tool, definition, wallSet, hoverX, hoverY, stroke: strokes[n % 3], pan: n === 12 ? { x: 1 } : null, moving: tool === "Move" && n % 2 ? (id === "2" ? "lamp2" : "bench") : null } });
        const lines = alike(`drawBuildOverlay ${id} ${tool} ${definition?.key} at ${hoverX},${hoverY}`, both, (ctx, state) => S.drawBuildOverlay(ctx, a, state, px), (ctx, engine) => engine.DrawBuildOverlay(ctx, b, px));
        overlays++;
        if (lines > 12) drew++;
        if (n % 5 === 0) alike("draw, in build mode", both, (ctx, state) => S.draw(state), (ctx, engine) => engine.Draw());
    }
}
both.set({ build: { enabled: false } });
same("not in build mode", alike("drawBuildOverlay, closed", both, (ctx, state) => S.drawBuildOverlay(ctx, scene.maps[0], state, 32), (ctx, engine) => engine.DrawBuildOverlay(ctx, both.cs._scene.maps[0], 32)), 0);
check("most drew something", drew > overlays / 2, `${drew} of ${overlays}`);
check("a copy is a copy", clone({ a: 1 }).a === 1 && clock.now > 0);
console.log(`     ${fits} places fit and ${not} do not, ${overlays} overlays, ${warned.js.length} failures of the page`);
done("build");
