// body.js against Things/Body.cs, each on a page of its own made of the site's
// index.html: the hearts and the drumsticks at every number of them, each level
// of each skill, the panel, what is told of a stomach that is empty and of a
// ghost; then all of it by lot.
//
//     BUNDLE=out.js node body.test.mjs            FEW=1: a part of it, for mutants.mjs
import { check, done, same } from "../village.mjs";
import { Both, enter, Page } from "../fake-page.mjs";
enter(new Page("loading"));
const { FEW, KEYS, know, Lot, meet, V, wanted, WORLD } = await import("./sides.mjs"), { site } = await import("../village.mjs");
const B = await site("body.js"), RULES = WORLD.body;
know();

const learn = (rules) => { B.knowBody(structuredClone(rules)); V.Body.Know(structuredClone(rules)); };
const skills = (one) => ({ level: one.level ?? one.Level, skills: (one.skills ?? one.Skills).map((skill) => (skill.key !== undefined ? [skill.key, skill.name, skill.thing, skill.level, skill.part, skill.says] : [skill.Key, skill.Name, skill.Thing, skill.Level, skill.Part, skill.Says])) });

/** The two pages. */
const sides = (title, { bare = false, none = false } = {}) => Both.of(title, (name) => {
    const page = new Page(name), side = { page, js: name === "js" };
    enter(page);
    const say = (what) => () => page.say(`on ${what} ` + JSON.stringify(side.body ? side.state() : null)), is = (what) => (on) => page.say(`on ${what} ${on}`);
    if (side.js) {
        side.do = side.body = none ? B.makeBody() : B.makeBody(bare ? {} : { on: { open: say("open"), change: say("change"), empty: is("empty"), ghost: is("ghost") } });
        side.state = () => side.body.state; side.opened = () => side.body.opened;
    } else {
        side.body = new V.BodyKeeper(Object.assign(new V.BodyEvents(), bare || none ? {} : { Open: say("open"), Change: say("change"), Empty: is("empty"), Ghost: is("ghost") }), new V.BodyPanel());
        side.state = () => side.body.State; side.opened = () => side.body.IsOpen;
        side.do = Object.fromEntries(["open", "close", "draw", "offer", "tell"].map((what) => [what, (...all) => side.body[what[0].toUpperCase() + what.slice(1)](...all)]));
    }
    side.read = () => ({ state: JSON.stringify(side.state()), opened: side.opened() });
    return side;
});
const step = async (both, name, act) => { await both.do(name, act); for (const line of both.last) meet(line.split(" {")[0]); };
const press = (side, what) => side.page.click(side.page.$("village-you-" + what)), key = (side, name, id = "village-canvas") => side.page.key(name, side.page.$(id));

/** All that is counted without a page, under those rules. */
function count(name) {
    for (let many = -2; many < 520; many += 1) same(`${name}, level of ${many}`, B.levelOf(many), V.Body.LevelOf(many));
    for (const many of [9.5, 10, NaN, Infinity, "12", null, undefined]) same(`${name}, level of ${many}`, B.levelOf(many), V.Body.LevelOf(many));
    for (const key of [...RULES.skills.map((skill) => skill.key), "none", "", null, undefined]) same(`${name}, ${key} is called`, B.skillName(key), V.Body.SkillName(key));
    for (let value = 0; value <= 130; value++) for (const full of [10, 100, 37]) same(`${name}, ${value} of ${full}`, B.rowOf(value, full), V.Body.RowOf(value, full));
    for (let hearts = 0; hearts <= 12; hearts++) for (let food = 0; food <= 110; food++) same(`${name}, ${food} and ${hearts}`, B.wordsOf({ food, hearts }), V.Body.WordsOf(food, hearts));
    for (let many = 0; many < 520; many += 1) for (const key of ["dig", "fish", "cook", "gather"]) same(`${name}, ${key} ${many} times`, skills(B.skillsOf({ [key]: many, dig: many >> 1 })), skills(V.Body.SkillsOf({ [key]: many, dig: many >> 1 })));
    for (const done of [undefined, null, {}, { dig: null }, { none: 4 }, { dig: "20", fish: 3.5 }]) same(`${name}, ${JSON.stringify(done)}`, skills(B.skillsOf(done)), skills(V.Body.SkillsOf(done)));
}
count("before the rules");
learn(undefined); learn(null); count("without rules");
const early = await sides("early");
for (const said of [{ food: 60, hearts: 7 }, { food: 100, hearts: 10 }, { food: 49, hearts: 2, done: { dig: 5 } }]) await step(early, "told before there are rules " + said.food, (side) => { side.do.tell(said); side.do.offer(true); side.do.open(); });
const OTHER = { full: 40, hearts: 6, mends: 10, steps: [0, 1, 3], skills: [{ key: "dig", name: "Digging", thing: "nothing", least: 0.4, more: 0.5, says: "{} of {} $& {}" }, { key: "fish", name: "Fishing", thing: "rod", least: -2, more: 1.5, says: "Nothing said" }] };
learn(OTHER); count("other rules");
learn(RULES); count("the rules");

// --- the page ---

const first = await sides("first");
for (const what of ["open", "close", "open"]) await step(first, "a guest presses " + what, (side) => press(side, what));
for (const said of [undefined, null, {}, { food: 5 }, { hearts: 5 }, { food: "5", hearts: 5 }, { food: 5.5, hearts: 5 }, { food: 5, hearts: NaN }, 7, "no", [], { food: 0, hearts: 0 }, { food: 100, hearts: 10, done: null }, { food: 60, hearts: 9, done: { dig: 12, other: 3 } }, null, { food: 0, hearts: 4, done: { fish: 1000 } }, { food: 0, hearts: 0, done: {} }, { food: 30, hearts: 2 }]) {
    await step(first, "told " + JSON.stringify(said), (side) => side.do.tell(structuredClone(said)));
    for (const [n, act] of [(side) => side.do.open(), (side) => side.do.offer(true), (side) => side.do.open(), (side) => side.do.draw(), (side) => side.do.open(), (side) => side.do.close(), (side) => side.do.close(), (side) => press(side, "open"), (side) => key(side, "a"), (side) => key(side, "escape"), (side) => key(side, "Escape", "village-chat-input"), (side) => key(side, "Escape"), (side) => key(side, "Escape"), (side) => press(side, "open"), (side) => press(side, "open"), (side) => press(side, "open"), (side) => press(side, "close"), (side) => press(side, "open"), (side) => side.do.offer(false), (side) => side.do.offer(true)].entries()) await step(first, `told ${JSON.stringify(said)}, ${n}`, act);
}
// Every number of hearts, and of food, closed and open
for (const rules of [RULES, OTHER]) {
    learn(rules);
    const all = await sides("numbers");
    await step(all, "ready", (side) => side.do.offer(true));
    for (let n = 0; n <= rules.full + 4; n += FEW < 1 ? 7 : 1) {
        const said = { food: n, hearts: n % (rules.hearts + 2), done: { dig: n, fish: n * 5, cook: n * 3, gather: 9 + n % 3 } };
        await step(all, `${n}, told`, (side) => side.do.tell(structuredClone(said)));
        await step(all, `${n}, opened`, (side) => side.do.open());
        if (n % 3 === 0) await step(all, `${n}, closed`, (side) => side.do.close());
    }
    // The pictures of the skills are those of the things they are for
    for (const thing of FEW < 1 ? [] : KEYS) { learn({ ...rules, skills: [{ ...rules.skills[0], thing }] }); await step(all, thing + " stands for a skill", (side) => side.do.draw()); }
}
learn(RULES);
await step(first, "a key somebody keeps", (side) => { side.do.tell({ food: 5, hearts: 5 }); side.do.offer(true); side.do.open(); const place = side.page.$("village-you-close"); place.addEventListener("keydown", (event) => event.stopPropagation()); side.page.key("Escape", place); });
for (const how of [{ bare: true }, { none: true }]) {
    const quiet = await sides("quiet", how);
    for (const [n, act] of [(side) => side.do.offer(true), (side) => side.do.tell({ food: 0, hearts: 0 }), (side) => press(side, "open"), (side) => side.do.tell({ food: 10, hearts: 10 }), (side) => side.do.tell(null)].entries()) await step(quiet, "nobody is told " + n, act);
}
for (let n = 0; n < Math.max(3, 30 * FEW); n++) {
    const lot = new Lot(500 + n), both = await sides("lot " + n);
    for (let k = 0; k < 60; k++) {
        const said = lot.is(0.1) ? null : { food: lot.of([0, 0, 1, 49, 50, 100, lot.below(101)]), hearts: lot.of([0, 0, 1, 10, lot.below(11)]), ...(lot.is(0.8) ? { done: { dig: lot.below(500), gather: lot.below(40), cook: lot.below(3) } } : {}) }, may = lot.is(0.8);
        const [name, act] = lot.of([["told", (side) => side.do.tell(structuredClone(said))], ["told", (side) => side.do.tell(structuredClone(said))], ["offered", (side) => side.do.offer(may)], ["open", (side) => press(side, "open")], ["open", (side) => side.do.open()], ["close", (side) => press(side, "close")], ["Escape", (side) => key(side, "Escape")], ["drawn", (side) => side.do.draw()]]);
        await step(both, `lot ${n} ${k}, ${name}`, act);
    }
}
wanted(10, "on open", "on change", "on empty true", "on empty false", "on ghost true", "on ghost false");
check("it is a page of the site", !!first.js.page.$("village-you"));
done("body");
