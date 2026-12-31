// stay.js and Stay.cs, on a page that comes and goes from sight.
import { check, done, port, same, site } from "../village.mjs";
import { Both, chance, enter, Page } from "../fake-page.mjs";
enter(new Page("loading"));
const V = port(), S = await site("stay.js");

// The hum, byte for byte
const js = new Uint8Array(S.hum()), cs = new Uint8Array(V.Stay.Hum());
same("the length of the hum", js.length, cs.length);
let apart = 0;
for (let i = 0; i < js.length; i++) if (js[i] !== cs[i]) apart++;
check(`the hum: ${js.length} bytes`, apart === 0, apart + " bytes differ");
check("the hum is heard by a machine", js.some((byte) => byte > 100));
same("where the choice is kept", S.CHOICE_KEY, V.Stay.ChoiceKey);

/** What plays, for both: it writes down what is done to it, and may refuse to start. */
class FakeAudio {
    constructor(page, address) {
        Object.assign(this, { page, address, off: true, quiet: false, round: false });
        page.audio = this;
        page.audios++;
        page.say("audio " + address);
    }
    get paused() { return this.off; }
    set muted(on) { this.page.say("muted " + on); this.quiet = on; }
    get muted() { return this.quiet; }
    set loop(on) { this.page.say("loop " + on); this.round = on; }
    async play() {
        this.page.say("play");
        if (this.page.refuses) throw new Error("a touch first");
        this.off = false;
        this.onplaying?.({ type: "playing" });
    }
    pause() {
        this.page.say("pause");
        if (this.off) return;
        this.off = true;
        this.onpause?.({ type: "pause" });
    }
}
let current = null;
Object.defineProperty(globalThis, "Audio", { value: class { constructor(address) { return new FakeAudio(current.page, address); } } });
class Card { constructor(said) { this.said = said; current.page.say("card " + JSON.stringify(said)); } }

function sides(title, { kept = null, keeps = true, media = true, cards = true, shy = false, own = false, quiet = false }) {
    return Both.of(title, (name) => {
        const page = new Page(name), side = { page };
        page.keeps = keeps;
        if (kept !== null) page.kept.set("village.stay", kept);
        page.press = {};
        if (media) page.media = {
            set metadata(value) { page.say("metadata " + (value === null ? null : JSON.stringify(value.said))); },
            // A browser that does not know one of the buttons says so
            setActionHandler(what, then) { page.say(`button ${what} ${then === null ? null : typeof then}`); if (shy && what === "stop") throw new TypeError("no such button"); page.press[what] = then; },
        };
        side.enter = () => { current = side; if (cards) globalThis.MediaMetadata = Card; else delete globalThis.MediaMetadata; };
        side.enter();
        enter(page);
        const about = () => ({ title: "Cosmos village", artist: "Maker House", artwork: [{ src: "/branding/village-512.png", sizes: "512x512", type: "image/png" }] });
        const heard = (what) => () => page.say(what + " " + (side.stay ? JSON.stringify([side.stay.on, side.stay.awake]) : ""));
        if (name === "js") {
            const on = quiet ? undefined : { out: heard("out"), back: heard("back"), change: heard("change") };
            side.stay = S.makeStay({ about, on, ...(own ? { make: () => new FakeAudio(page, "own") } : {}) });
        } else {
            const options = new V.StayOptions();
            options.About = about;
            if (!quiet) Object.assign(options, { Out: heard("out"), Back: heard("back"), Change: heard("change") });
            if (own) options.Make = () => new FakeAudio(page, "own");
            side.stay = new V.Stay(options);
        }
        side.read = () => ({ on: side.stay.on, awake: side.stay.awake, sound: side.stay.sound && { off: side.stay.sound.off, quiet: side.stay.sound.quiet, round: side.stay.sound.round }, buttons: Object.entries(page.press).map(([what, then]) => what + !!then), kept: [...page.kept] });
        return side;
    });
}

const does = {
    begin: (side) => side.stay.begin(),
    end: (side) => side.stay.end(),
    "turn on": (side) => side.stay.turn(true),
    "turn off": (side) => side.stay.turn(false),
    touch: (side) => { side.page.fire(side.page.$("village-canvas"), "pointerup"); },
    click: (side) => side.page.click(side.page.$("village-stay")),
    key: (side) => { side.page.key("w"); },
    leave: (side) => side.page.see("hidden"),
    "come back": (side) => side.page.see("visible"),
    "press pause": (side) => side.page.press.pause?.({ action: "pause" }),
    "press stop": (side) => side.page.press.stop?.({ action: "stop" }),
    "press play": (side) => side.page.press.play?.({ action: "play" }),
    "another app plays": (side) => side.page.audio?.pause(),
    "refuse to play": (side) => { side.page.refuses = true; },
    "play again": (side) => { side.page.refuses = false; },
};
const run = async (both, title, names) => { for (const name of names) await both.do(`${title}, ${name}`, (side) => { side.enter(); return does[name](side); }); };

// The way it goes on a phone, then the same with whatever a browser may lack
const DAY = ["touch", "begin", "touch", "touch", "leave", "come back", "leave", "press pause", "press pause", "press play", "press stop", "come back", "turn off", "touch", "leave", "come back", "turn on", "leave",
    "another app plays", "come back", "refuse to play", "leave", "another app plays", "come back", "play again", "touch", "leave", "press pause", "end", "come back", "begin", "click", "end", "touch"];
const KINDS = [{}, { kept: "off" }, { kept: "something" }, { keeps: false }, { media: false }, { cards: false }, { shy: true }, { own: true }, { quiet: true }];
let audios = 0;
for (const kind of KINDS) {
    const both = await sides(JSON.stringify(kind), kind);
    await run(both, JSON.stringify(kind), DAY);
    audios += both.js.page.audios;
}
check("a sound was made", audios >= KINDS.length - 1, audios + " made");
// And in any order
const dice = chance(7), names = Object.keys(does);
for (let n = 0; n < 60; n++) {
    const kind = KINDS[n % KINDS.length], both = await sides(`chance ${n}`, kind);
    await run(both, `chance ${n}`, ["begin", "touch", ...Array.from({ length: 28 }, () => dice.of(names))]);
}
done("stay");
