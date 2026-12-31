import { done, port, same, check, site } from "../village.mjs";
import { exact, picker } from "./people.mjs";

// --- one browser for both: its sound, its timers, its storage write down what is asked of them ---

let log = [], timers = new Map(), ears = [], count = 0, browser = null;
const say = (...words) => log.push(words.join(" "));
const real = { set: globalThis.setTimeout, clear: globalThis.clearTimeout, soon: globalThis.setImmediate };
/** Whatever hangs on a promise has run: a turn of the loop, not of the page's clock. */
const settle = () => new Promise((then) => real.soon(then));

class Sound {
    state = "suspended"; destination = "loudspeaker"; onstatechange = null;
    constructor() { say("context"); if (browser.noContext) throw new Error("no sound card"); browser.contexts.push(this); }
    createGain() { say("gain"); const to = { gain: { set value(v) { say("volume", v); } }, name: "gain", connect(where) { say("gain to", where); } }; return to; }
    resume() { say("resume"); if (browser.stubborn) return Promise.reject(new Error("not yet")); this.state = "running"; this.onstatechange?.(); return Promise.resolve(); }
    decodeAudioData(wav) { say("decode", wav.name); if (wav.bad) return Promise.reject(wav.bad === "nothing" ? undefined : new Error("not a wav")); if (wav.thrown) throw new TypeError("detached"); return new Promise((then) => { const ready = () => then({ name: wav.name, duration: wav.duration }); if (wav.slow) browser.decoding.push(ready); else ready(); }); }
    createBufferSource() {
        const id = ++count;
        say("source", id);
        const source = {
            id, onended: null, playing: false, set buffer(sound) { say("buffer", id, sound.name); }, connect(to) { say("connect", id, to?.name); },
            start() { say("start", id); if (browser.mute) throw new Error("cannot start"); source.playing = true; browser.sources.push(source); },
            stop() { say("stop", id); if (!source.playing) throw new Error("already ended"); source.playing = false; if (browser.prompt) source.onended?.(); },
        };
        return source;
    }
}

function open({ legacy = false, deaf = false, kept, locked = false, alone = false } = {}) {
    log = []; timers = new Map(); ears = []; count = 0;
    browser = { contexts: [], sources: [], decoding: [] };
    globalThis.AudioContext = undefined; globalThis.webkitAudioContext = undefined;
    if (!deaf) globalThis[legacy ? "webkitAudioContext" : "AudioContext"] = Sound;
    const store = new Map(kept === undefined ? [] : [["village.speech", kept]]), shut = () => { if (locked) throw new Error("storage is shut"); };
    Object.defineProperty(globalThis, "localStorage", { configurable: true, value: {
        getItem(key) { say("read", key); shut(); return store.get(key) ?? null; }, setItem(key, value) { say("keep", key, value); shut(); store.set(key, value); }, removeItem(key) { say("drop", key); shut(); store.delete(key); } } });
    if (alone) delete globalThis.addEventListener;
    else globalThis.addEventListener = (name, then, capture) => { say("listen", name, capture); ears.push({ name, then }); };
    globalThis.setTimeout = (then, ms) => { const id = timers.size + 1000; say("timer", ms); timers.set(id, then); return id; };
    globalThis.clearTimeout = (id) => { if (timers.delete(id)) say("timer off"); };
}
function shut() { globalThis.setTimeout = real.set; globalThis.clearTimeout = real.clear; }

const V = port(), S = await site("speech.js");
same("what is told of it", [S.TOGETHER, S.CHOICE_KEY], [V.Speech.Together, V.Speech.ChoiceKey]);

/** The answers a line may get, each made anew for each side. */
const ANSWERS = {
    sound: (n) => Promise.resolve({ name: "wav" + n, duration: 1 + (n % 5) / 4 }), none: () => Promise.resolve(null), nothing: () => null, missing: () => undefined,
    lost: () => Promise.reject(new Error("socket closed")), lostForNothing: () => Promise.reject(), noWav: (n) => Promise.resolve({ name: "bad" + n, bad: true }), oddWav: (n) => Promise.resolve({ name: "odd" + n, bad: "nothing" }),
    thrownWav: (n) => Promise.resolve({ name: "thrown" + n, thrown: true }), long: (n) => Promise.resolve({ name: "slow" + n, duration: 3, slow: true }),
    late: (n) => new Promise((then) => browser.late.push(() => then({ name: "late" + n, duration: 0.5 }))), breaks: () => { throw new Error("no server"); },
};

/** What a story leaves behind, played by one of the two. */
async function play(make, story, options) {
    open(options);
    browser.late = [];
    const out = [];
    let n = 0, next = "sound";
    const it = make((who, text) => { say("ask", who, text); return ANSWERS[next](++n); }, options?.quiet ? undefined : () => say("change", it?.on, it?.ready, it?.saying));
    const look = () => out.push([it.on, it.ready, it.saying, it.out?.name ?? null, { ...it.counts }]);
    look();
    for (const [what, arg] of story) {
        say("--", what, arg);
        try {
            if (what === "touch") for (const ear of ears.filter((one) => one.name === arg)) ear.then({ type: arg });
            else if (what === "say") { next = arg; it.say("@ann:x", "line " + n); }
            else if (what === "both") { next = "sound"; it.say("@ann:x", "one"); it.say("@bob:x", "two"); }
            else if (what === "turn") it.turn(arg);
            else if (what === "end") { const source = browser.sources[arg % (browser.sources.length || 1)]; if (source?.playing) { source.playing = false; source.onended(); } }
            else if (what === "endAgain") browser.sources[arg % (browser.sources.length || 1)]?.onended?.();
            else if (what === "timer") { const [id, then] = [...timers][arg % (timers.size || 1)] ?? []; if (then) { timers.delete(id); then(); } }
            else if (what === "late") browser.late.shift()?.();
            else if (what === "decoded") browser.decoding.shift()?.();
            else if (what === "state") { const context = browser.contexts[0]; if (context) { context.state = arg; context.onstatechange?.(); } }
            else if (what === "set") Object.assign(browser, arg);
            else if (what === "now") { look(); continue; }
        } catch (error) { say("thrown", error.message); }
        look();
        if (what !== "both") await settle();
        look();
    }
    await settle();
    look();
    shut();
    return { log: [...log], out };
}
const js = (ask, change) => S.makeSpeech(change ? { ask, on: { change } } : { ask }), cs = (ask, change) => new V.Speech(ask, change);
/** And what the page gives it: a Task of C#, where the JavaScript has a promise. */
const Task = globalThis.System.Threading.Tasks.Task;
const withTasks = (ask, change) => new V.Speech((who, text) => { const asked = ask(who, text); return asked ? Task.fromPromise(asked, 0) : asked; }, change);
async function both(name, story, options, port = cs) {
    const a = await play(js, story, options), b = await play(port, story, options);
    const at = a.log.findIndex((line, i) => line !== b.log[i]);
    check(name + ", what is asked of the browser", at < 0 && a.log.length === b.log.length, `at ${at}: js ${a.log.slice(Math.max(0, at - 3), at + 3).join(" | ")}\n     c# ${b.log.slice(Math.max(0, at - 3), at + 3).join(" | ")}`);
    exact(name + ", what it says of itself", [a.out.length, ...a.out.map((one) => JSON.stringify(one))], [b.out.length, ...b.out.map((one) => JSON.stringify(one))]);
    return a;
}

// --- told stories: each way a line may go ---

const awake = [["touch", "pointerdown"]];
let lines = 0;
for (const answer of Object.keys(ANSWERS)) for (const [options, port] of [[{}], [{ legacy: true }], [{ quiet: true }], [{}, withTasks]]) {
    const { out } = await both(`a line, ${answer}${port ? ", a Task" : ""}`, [["say", answer], ...awake, ["say", answer], ["late"], ["decoded"], ["end", 0], ["say", answer], ["late"], ["decoded"], ["timer", 0], ["endAgain", 0], ["now"]], options, port);
    lines += out.at(-1)[4].said;
}
check("some lines were said", lines > 10, String(lines));
await both("said over one another", [...awake, ["both"], ["both"], ["say", "sound"], ["end", 1], ["end", 0], ["timer", 0], ["timer", 0], ["turn", false], ["now"]]);
await both("turned off while it speaks", [...awake, ["both"], ["say", "sound"], ["turn", false], ["say", "sound"], ["turn", true], ["say", "sound"], ["end", 3]]);
await both("turned off, and its end told at once", [...awake, ["set", { prompt: true }], ["both"], ["say", "sound"], ["turn", false], ["endAgain", 0]]);
await both("turned off before the sound is there", [...awake, ["say", "late"], ["turn", false], ["late"], ["now"], ["turn", true], ["say", "long"], ["turn", false], ["decoded"], ["now"]]);
await both("a source that does not start", [...awake, ["set", { mute: true }], ["say", "sound"], ["timer", 0], ["now"]]);
await both("a browser that does not want to yet", [["set", { stubborn: true }], ["touch", "keydown"], ["say", "sound"], ["set", { stubborn: false }], ["touch", "pointerup"], ["say", "sound"], ["end", 0]]);
await both("no sound card", [["set", { noContext: true }], ["touch", "keydown"], ["set", { noContext: false }], ["touch", "keydown"], ["say", "sound"]]);
await both("no sound at all", [...awake, ["say", "sound"], ["turn", false], ["turn", true]], { deaf: true });
await both("no page", [...awake, ["say", "sound"], ["turn", false]], { alone: true });
for (const options of [{ kept: "off" }, { kept: "on" }, { kept: "" }, { locked: true }, { kept: "off", locked: true }]) await both("what was kept " + JSON.stringify(options), [...awake, ["say", "sound"], ["turn", true], ["say", "sound"], ["end", 0], ["turn", false], ["turn", false], ["turn", true]], options);
await both("asleep again", [...awake, ["state", "interrupted"], ["say", "sound"], ["touch", "keydown"], ["state", "suspended"], ["touch", "keydown"], ["say", "sound"], ["state", "closed"], ["say", "sound"]]);

// --- and stories told by the dice ---

const pick = picker(31), WHATS = [["touch", ["pointerdown", "pointerup", "keydown"]], ["say", Object.keys(ANSWERS)], ["say", ["sound", "long", "late"]], ["both", [0]], ["turn", [true, true, false]], ["end", [0, 1, 2, 3]], ["endAgain", [0, 1]], ["timer", [0, 1, 2]], ["late", [0]], ["decoded", [0]],
    ["state", ["running", "suspended", "running", "interrupted"]], ["set", [{ mute: true }, { mute: false }, { prompt: true }, { prompt: false }, { stubborn: true }, { stubborn: false }]], ["now", [0]]];
let said = 0;
for (let n = 0; n < 700; n++) {
    const story = [...(n % 5 ? awake : []), ...Array.from({ length: 24 }, () => { const [what, args] = pick.among(WHATS); return [what, pick.among(args)]; })];
    const { out } = await both(`story ${n}`, story, pick.among([{}, {}, { legacy: true }, { kept: "off" }, { locked: true }, { quiet: true }]));
    said += out.at(-1)[4].said;
}
check("lines were said in them", said > 500, String(said));
done("speech");
