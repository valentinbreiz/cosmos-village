// Build mode with a stick (Engine.Aim.cs): the JavaScript has none, but what one points at with it does what the same
// place does under a mouse there. And the camera goes along, and looks around, no further than the map.
process.env.WHOLE = "1";
const { check, done, scene } = await import("../village.mjs"), { Both, V, clock, equal, exact, inner, items, pass, StateOf, stateOf } = await import("./both.mjs");
const world = scene(), map = world.maps[0];
V.Bases.Know(world.buildCatalog); items.knowThings(world.items); V.Items.Know(world.items);
const config = (own, said) => own.side === "js" ? said : Object.assign(new V.BuildConfig(), { Enabled: said.enabled, Tool: said.tool, Definition: said.definition, WallSet: said.wallSet, SelectionKey: said.selectionKey });
const { x: atX, y: atY } = map.spawnTile, arch = world.buildCatalog.find((one) => one.key.includes("arch-medium")), pieces = ["Furniture", "Floor", "Surface"].map((layer) => world.buildCatalog.find((one) => one.placementLayer === layer));
/** Something to pick: a piece that stands beside its place, two that stand in one another, one of them in front or not, and a rug. */
const mine = [[arch, -4, -2, 0], [pieces[0], 4, 2, 0], [pieces[0], 4.25, 2.5, 0], [pieces[0], -2, -3, 0], [pieces[0], -1.75, -3, 0], [pieces[1], 0, 3, -10]].map(([one, x, y, zIndex], n) => ({ id: "mine-" + n, definitionKey: one.key, x: atX + x, y: atY + y, width: one.footprintWidth, height: one.footprintHeight, zIndex }));
const both = await Both.start({ change: (scene) => { const map = scene.maps[0]; map.canEdit = map.paintable = true; for (const one of structuredClone(mine)) (one.zIndex < 0 ? map.groundTiles : map.decorations).push(one); } });
await both.walk(3);
const { js, cs } = both, told = (own) => own.log.filter(([, what]) => /^OnBuild/.test(what)).map(([, ...what]) => what);
const forget = () => { for (const own of both.sides) { own.log = []; own.pen.log.lines = []; } };
/** The mouse of the JavaScript, at a place in tiles. */
const mouse = (own, type, [x, y], shiftKey) => {
    const size = inner.tilePixelSize(own.state);
    own.fire("canvas", type, { type, target: null, preventDefault() {}, pointerId: 1, pointerType: "mouse", button: 0, shiftKey, clientX: own.box.left + x * size - own.state.renderCameraX, clientY: own.box.top + y * size - own.state.renderCameraY });
};
/** What it has in hand, and where: a mouse is on whole pixels, so that its last bit differs. */
const built = (own) => { const { hoverX, hoverY, moving, stroke, tool } = (own.side === "js" ? stateOf(own.state) : StateOf(own.engine)).build; return { hover: [hoverX, hoverY].map((at) => Math.round(at * 1e6) / 1e6), moving, tool, stroke }; };

const ground = world.paint.grounds[0], wallSet = world.buildWallSets[0];
const tools = [...[...pieces, arch].filter(Boolean).map((definition) => ({ enabled: true, tool: "Furnish", definition, selectionKey: definition.key })), { enabled: true, tool: "Move" }, { enabled: true, tool: "Erase" },
    { enabled: true, tool: "Paint", definition: { key: ground.tile, footprintWidth: 1, footprintHeight: 1 }, selectionKey: ground.key }, { enabled: true, tool: "Walls", wallSet, selectionKey: wallSet.key }];
const places = [[atX - 3, atY + 1], [atX + 2, atY - 1], ...map.decorations.filter((one) => Math.abs(one.x - atX) < 7 && Math.abs(one.y - atY) < 5), ...mine].map((one) => (one.id ? [Math.floor(one.x), Math.floor(one.y)] : one));
let calls = 0, taken = 0;
for (const tool of tools) for (const area of [false, true]) for (const [x, y] of [...places, [atX - 5, atY - 2]]) {
    const name = `${tool.tool} ${tool.selectionKey ?? ""} at ${x},${y}${area ? ", a rectangle" : ""}`, path = [[x + 0.5, y + 0.5], [x + 1.5, y + 0.5], [x + 1.5, y + 1.5]];
    await both.play((own) => own.engine.setBuildMode(config(own, tool)));
    // Two clicks at the same place are one when they come at once
    pass(600);
    forget();
    await both.play((own) => (own.side === "js" ? mouse(own, "pointermove", path[0], area) : own.engine.PointAt(...path[0])));
    equal(name + ": the same tile", built(js), built(cs));
    await both.play((own) => (own.side === "js" ? mouse(own, "pointerdown", path[0], area) : own.engine.PointDown(area)));
    equal(name + ": pressed", built(js), built(cs));
    if (tool.tool === "Paint" || tool.tool === "Walls") for (const at of path.slice(1)) {
        await both.play((own) => (own.side === "js" ? mouse(own, "pointermove", at, area) : own.engine.PointAt(...at)));
        equal(name + ": drawn along", built(js), built(cs));
    }
    const last = tool.tool === "Paint" || tool.tool === "Walls" ? path.at(-1) : path[0];
    await both.play((own) => (own.side === "js" ? mouse(own, "pointerup", last, area) : own.engine.PointUp()));
    equal(name + ": left", built(js), built(cs));
    equal(name + ": the page is asked the same", told(js), told(cs));
    calls += told(cs).length;
    if (built(cs).moving && ++taken) check(name + ": it is in hand", cs.engine.Carried?.id === built(cs).moving && !!cs.engine.MiddleHeld());
    await both.play((own) => own.engine.rollbackBuildPreview());
}
check("the page was asked, and pieces were taken", calls > 20 && taken > 1, calls + ", " + taken);

// --- the camera ---

const engine = cs.engine, on = (act) => both.play((own) => (own.side === "cs" ? act() : undefined)), offset = () => ({ ...engine._build.CameraOffset }), size = () => engine.TilePixelSize();
/** So many frames go by. */
const still = async (frames = 90) => { for (let n = 0; n < frames; n++) { pass(16); await on(() => { const now = [...cs.frames.values()]; cs.frames.clear(); for (const then of now) then(clock.now); }); } };
const sees = ([x, y]) => { const left = x * size() - engine._renderCameraX, top = y * size() - engine._renderCameraY; return Math.min(left, top, engine._viewportWidth - left, engine._viewportHeight - top) > 2.7 * size(); };
await on(() => engine.setBuildMode(config(cs, tools[0])));
for (const far of [[atX + 20.5, atY + 0.5], [atX - 14.5, atY + 15.5], [0.5, 0.5], [map.width - 0.5, map.height - 0.5], [atX + 0.5, atY + 1.5]]) {
    await on(() => engine.PointAt(...far));
    await still();
    check(`what one points at is seen, and three tiles around it: ${far}`, sees(far), exact([offset(), engine._renderCameraX, engine._renderCameraY]));
}
await on(() => engine.PointAt(atX + 0.5, atY + 0.5)); await still();
const before = offset();
await on(() => engine.PointAt(atX + 1.5, atY + 0.5)); await still();
check("it stays while one points well inside", exact(offset()) === exact(before), exact([before, offset()]));
await on(() => engine.LookFurther(2, 0)); await still(1);
check("it glides", offset().x > before.x && offset().x < before.x + 2, exact(offset()));
await still();
check("as far as one looks", Math.abs(offset().x - before.x - 2) < 1e-9 && offset().y === before.y, exact(offset()));
const [, player] = [...engine._localPlayerByMap][0];
for (const [across, down, x, y] of [[-900, -900, 0, 0], [900, 900, map.width - 1, map.height - 1]]) {
    await on(() => engine.LookFurther(across, down)); await still(160);
    check("no further than the map", Math.abs(player.TileX + offset().x - x) < 0.02 && Math.abs(player.TileY + offset().y - y) < 0.02, exact(offset()));
}
await on(() => engine.setBuildMode(null)); await still(2);
check("closed, one is seen again", exact(offset()) === '{"x":0,"y":0}' && engine._build.CameraGoal === null && engine._build.Aim === null);
for (const act of [() => engine.PointAt(3, 3), () => engine.PointDown(false), () => engine.PointUp(), () => engine.LookFurther(1, 1)]) await on(act);
check("and a stick does nothing more", !cs.failed && engine._build.Aim === null && engine._build.PointerId === null && exact(offset()) === '{"x":0,"y":0}');
await both.play((own) => own.engine.dispose());
done("engine, with a stick");
