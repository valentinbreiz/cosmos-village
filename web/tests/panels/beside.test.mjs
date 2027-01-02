// What is beside the player (Around), and what one does with it as the game draws it (Boxes.cs), for a version met with a stick: the
// page has a pointer and boxes of its own, so what is right is said here.
//     BUNDLE=out.js node beside.test.mjs
import { borrow, check, done, pass, pen, port, same } from "../village.mjs";
globalThis.document.baseURI = "https://a.page/village/";
globalThis.Image = class { set src(_) {} };
const V = port();
const as = (type, one, names) => { for (const name of names) Object.defineProperty(one, `Village$${type}$${name}`, { get: () => (typeof one[name] === "function" ? one[name].bind(one) : one[name]) }); return one; };

// --- what the button is for ---

{
    const world = { animals: [], signs: {}, pieces: [], here: { map: "1", x: 10, y: 10, f: 0 }, way: null, free: true, tends: true, looks: 0, done: [] };
    borrow(V.Animals, { AnimalsOf: () => (world.looks++, world.animals) });
    borrow(V.Parcels, { Signed: () => Object.keys(world.signs), SignOf: (id) => world.signs[id] });
    const deed = (name) => new V.AroundDeed(name, () => world.done.push(name));
    const make = () => new V.Around(Object.assign(new V.AroundOptions(), {
        Button: "Y", Where: () => world.here, Way: () => world.way, Free: () => world.free, Pieces: () => world.pieces,
        Piece: (piece) => (piece.dull ? null : deed(piece.name)), Tends: () => world.tends, Animal: (sight) => deed(sight.name), Parcel: deed,
    }));
    // The middle of the player is at 10.5, 10.5
    const piece = (name, x, y, width = 1, height = 1, dull = false) => ({ name, x, y, width, height, dull }), animal = (name, x, y) => ({ name, Seen: { X: x - 0.5, Y: y - 0.5 } });
    const sees = (more) => { Object.assign(world, { animals: [], signs: {}, pieces: [], way: null, free: true, tends: true }, more); return make().Label; };

    same("nothing", sees({}), null);
    same("a piece at hand", sees({ pieces: [piece("Sit", 11.9, 10)] }), "Sit (Y)");
    same("   as far as that", [sees({ pieces: [piece("Sit", 12, 10)] }), sees({ pieces: [piece("Sit", 12.01, 10)] })], ["Sit (Y)", null]);
    same("   by its nearest side, and not by its middle", sees({ pieces: [piece("Sit", 2, 4, 7, 7)] }), "Sit (Y)");
    same("   one is on it", sees({ pieces: [piece("Sit", 10, 10)] }), "Sit (Y)");
    same("   across a corner it is further", sees({ pieces: [piece("Sit", 11.7, 11.7)] }), null);
    same("the nearest", sees({ pieces: [piece("Look", 11.8, 10), piece("Sit", 8.6, 10, 1)] }), "Sit (Y)");
    same("   of those there is something to do with", sees({ pieces: [piece("Sit", 11, 10, 1, 1, true), piece("Look", 11.9, 10)] }), "Look (Y)");
    const around = { right: [11.6, 10], left: [8.3, 10], down: [10, 11.6], up: [10, 8.3] };
    for (const [way, [x, y]] of Object.entries(around)) {
        const others = Object.entries(around).filter(([name]) => name !== way).map(([name, [left, top]]) => piece(name, left + Math.sign(10 - left) * 0.1, top + Math.sign(10 - top) * 0.1));
        same(`what is ${way} while one goes there`, sees({ way, pieces: [...others, piece(way, x, y)] }), `${way} (Y)`);
    }
    same("the sign of a parcel", sees({ signs: { a: { x: 11.5, y: 10, width: 1, height: 0.5 }, b: { x: 14, y: 10, width: 1, height: 0.5 } } }), "a (Y)");
    same("   before a piece that is further", sees({ signs: { a: { x: 11.5, y: 10, width: 1, height: 1 } }, pieces: [piece("Sit", 11.8, 10)] }), "a (Y)");

    same("an animal one may do something with, from further", [sees({ animals: [animal("Cat", 14.5, 10.5)] }), sees({ animals: [animal("Cat", 14.6, 10.5)] })], ["Cat (Y)", null]);
    same("   and one to look at alone, at hand", [sees({ tends: false, animals: [animal("Gull", 12, 10.5)] }), sees({ tends: false, animals: [animal("Gull", 12.1, 10.5)] })], ["Gull (Y)", null]);
    same("   after all the rest", sees({ tends: false, animals: [animal("Gull", 10.6, 10.5)], pieces: [piece("Sit", 11.9, 10)] }), "Sit (Y)");
    same("   the other by how near it is", [sees({ animals: [animal("Cat", 10.6, 10.5)], pieces: [piece("Sit", 11.9, 10)] }), sees({ animals: [animal("Cat", 13.5, 10.5)], pieces: [piece("Sit", 11.9, 10)] })], ["Cat (Y)", "Sit (Y)"]);

    // What one went to last counts once one stands
    const two = { pieces: [piece("left", 8.3, 10), piece("right", 11.6, 10)] };
    sees(two); const it = make(); world.way = "left"; same("one goes left", it.Label, "left (Y)");
    world.way = null; pass(1000); same("   and stops", it.Label, "left (Y)");
    world.way = "right"; pass(1000); same("   and turns", it.Label, "right (Y)");

    // It is asked for at every frame, and looked for now and then
    sees({ pieces: [piece("Sit", 11, 10)] }); const kept = make(); world.looks = 0;
    for (let n = 0; n < 12; n++) { kept.Label; pass(16); }
    same("looked for once in that while", world.looks, 1);
    pass(16); kept.Label; same("   and again after it", world.looks, 2);
    world.pieces = [piece("Look", 11, 10)];
    same("the button does what is there now", [kept.Do(), world.done.splice(0)], [true, ["Look"]]);
    same("   and it is looked for again at once", kept.Label, "Look (Y)");
    world.free = false;
    same("with the hands full there is nothing, at once", [kept.Label, kept.Do(), world.done.length], [null, false, 0]);
    world.free = true; world.pieces = []; same("nor where there is nothing", [kept.Do(), world.done.length], [false, 0]);
}

// --- the boxes ---

/** A screen that large, on which `Type` is drawn. */
function box(Type, wide, high) {
    const it = { open: null, ctx: pen() };
    const stage = as("IPanelStage", { Stick: new V.Stick(), Show(panel) { it.open = panel; panel.Fit(it.ctx, wide, high, false); }, Hide(panel) { if (it.open === panel) it.open = null; } }, ["Stick", "Show", "Hide"]);
    it.panel = new Type(stage, new V.Skin(() => {}));
    it.says = () => it.panel.State.map((part) => part.words).filter((words) => words);
    it.keys = () => it.panel._sheet.Parts.filter((part) => part instanceof V.ButtonPart && part.Key !== "close").map((part) => part.Key + (part.IsOff ? " off" : ""));
    it.fits = (what) => { const { panel } = it, sizes = panel._sizes, inside = panel.Height - sizes.Top - sizes.Bottom, across = panel.Width - 2 * sizes.Side; check(`${what}: all of it is seen, and the player beside it`, !panel.IsRolling && panel.Width <= wide * 0.52 && panel.Height <= high && panel._sheet.Parts.every((part) => part.X >= 0 && part.X + part.Width <= across && part.Y + part.Height <= inside), `${panel.Width} x ${panel.Height} of ${wide} x ${high}`); panel.DrawOn(it.ctx); };
    return it;
}

for (const [name, [wide, high]] of Object.entries({ "a 3DS": [396, 236], "a Vita": [476, 268], "a Switch": [636, 356] })) {
    {
        const it = box(V.PiecePanel, wide, high), did = [], handling = { Use: () => did.push("use"), Lift: async () => { did.push("move"); }, Remove: async () => { did.push("delete"); }, Close: () => did.push("closed") };
        const offer = (more) => Object.assign(new V.PieceOffer("1", {}, { name: "Park Bench" }, null), { Use: "Sit", IsMovable: true }, more);
        it.panel.Serve(handling);
        it.panel.Open(offer(), null); it.panel.Begin();
        same(`${name}, a piece: what it says`, it.says(), ["Park Bench", "Close", "Sit", "Move", "Delete"]);
        it.fits(`${name}, a piece`);
        same(`${name}, a piece: one begins on its use`, it.panel.WordsOn, "Sit");
        it.panel.Yes(); it.panel.Move(1, 0); it.panel.Yes(); it.panel.Move(1, 0); it.panel.Yes();
        same(`${name}, a piece: each does its own`, did.splice(0), ["use", "move", "delete"]);
        for (const [what, more, keys] of [["a seat that is taken", { CanUse: false }, ["use off", "move", "delete"]], ["one that is kept", { IsKept: true, Note: "That belongs to this place: it stays there." }, ["use", "move off", "delete off"]],
            ["while one waits", { IsAsking: true }, ["use off", "move off", "delete off"]], ["for a guest", { IsMovable: false }, ["use"]], ["nothing to do with it", { Use: null }, ["move", "delete"]]]) {
            it.panel.Draw(offer(more)); same(`${name}, a piece: ${what}`, it.keys(), keys); it.fits(`${name}, a piece: ${what}`);
            check(`${name}, a piece: ${what}, and why`, !more.Note || it.says().includes(more.Note));
        }
        it.panel.Close(); same(`${name}, a piece: closed, and the rules know`, [it.open, did], [null, ["closed"]]);
    }
    {
        const it = box(V.AnimalPanel, wide, high), did = [], deeds = { feed: { label: "Feed" }, pet: { label: "Pet" } };
        it.panel.Serve({ Do: (deed) => did.push(deed), Close: () => did.push("closed") });
        it.panel.Open(new V.AnimalOffer({}, { name: "Cat", deeds }, "Waiting for the rain to end. It would not say no to a fish.", ["feed", "pet"]), 0, 0, 0); it.panel.Begin();
        same(`${name}, an animal: what it says`, it.says(), ["Cat", "Close", "Waiting for the rain to end. It would not say no to a fish.", "Feed", "Pet"]);
        it.fits(`${name}, an animal`);
        it.panel.Yes(); it.panel.Move(1, 0); it.panel.Yes(); same(`${name}, an animal: each does its own`, did.splice(0), ["feed", "pet"]);
        it.panel.Open(new V.AnimalOffer({}, { name: "Gull", deeds }, "Asleep.", []), 0, 0, 0); it.panel.Begin();
        same(`${name}, an animal one looks at: it closes`, [it.keys(), it.panel.WordsOn], [[], "Close"]);
        it.panel.Yes(); same(`${name}, an animal: closed, and the rules know`, [it.open, did], [null, ["closed"]]);
    }
    {
        const it = box(V.ParcelPanel, wide, high), did = [], card = { Name: "Parcel 7", Hint: "Nobody has it. Claim it, and only you furnish it.", Talk: "", Inside: null, IsEmpty: false, Clear() { did.push("clear"); this.IsEmpty = true; } };
        for (const deed of ["ClaimParcel", "Enter", "RazeHouse", "FreeParcel", "KeepParcel"]) card[deed] = () => did.push(deed);
        const say = (parcel, more = {}) => { Object.assign(card, { Inside: null, Talk: "", IsEmpty: false }, more); card.Parcel = Object.assign(new V.ParcelOffer(), parcel); it.panel.Draw(); };
        const press = (key) => { const part = it.panel._sheet.Parts.find((one) => one.Key === key); part.Press(); };
        it.panel.Close(); same(`${name}, a parcel: there is nothing to close before`, did, []);
        it.panel.Serve(card);
        say({ CanClaim: true }); it.panel.Begin();
        same(`${name}, a parcel: what it says`, it.says(), ["Parcel 7", "Close", card.Hint, "Claim this parcel"]);
        same(`${name}, a parcel: one begins on claiming it`, it.panel.WordsOn, "Claim this parcel"); it.fits(`${name}, a parcel`);
        say({ CanClaim: true, IsAsking: true }); same(`${name}, a parcel: while one waits`, it.keys(), ["claim off"]);
        say({ CanClaim: true, Note: "You have one already." }); check(`${name}, a parcel: why not`, it.says().includes("You have one already."));
        const mine = { CanRaze: true, CanFree: true, RazeLabel: "Take it down", FreeLabel: "Give it back" }, house = { Inside: "house-7", Talk: "Alice's" };
        say(mine, house); it.panel.Begin(); it.fits(`${name}, a house of one's own`);
        same(`${name}, a house of one's own`, [it.keys(), it.panel.WordsOn], [["enter", "raze", "free"], "Go in"]);
        check(`${name}, a house: where one talks inside`, it.says().includes("Inside, one talks in Alice's."));
        for (const key of ["enter", "raze", "free"]) press(key);
        same(`${name}, a house: each does its own`, did.splice(0), ["Enter", "RazeHouse", "FreeParcel"]);
        for (const [sure, keys, label] of [[{ CanRaze: true, RazeLabel: "Yes, take it down" }, ["raze", "keep"], "Yes, take it down"], [{ CanFree: true, FreeLabel: "Yes, give it back" }, ["free", "keep"], "Yes, give it back"]]) {
            say(mine, house); it.panel.Begin();
            say({ ...sure, IsSure: true }, house);
            check(`${name}, ${label}: asked`, it.says().includes(label)); same(`${name}, ${label}: with a way out, and nothing else`, it.keys(), keys);
            same(`${name}, ${label}: to press twice is not to do it`, it.panel.WordsOn, "Cancel");
            it.panel.Yes(); same(`${name}, ${label}: kept`, did.splice(0), ["KeepParcel"]); it.fits(`${name}, ${label}`);
            say({ ...sure, IsSure: true }, house); it.panel.Move(0, -1); same(`${name}, ${label}: one may still go to it`, it.panel.WordsOn, label);
say({ ...sure, IsSure: true }, house); same(`${name}, ${label}: and what goes on around does not move one from it`, it.panel.WordsOn, label);
        }
        it.panel.Close(); same(`${name}, a parcel: closed, and nothing is chosen any more`, [it.open, did.splice(0)], [null, ["clear"]]);
        it.panel.Close(); same(`${name}, a parcel: once`, did, []);
    }
}
done("beside");
