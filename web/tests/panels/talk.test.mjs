// The room of the map as the game draws it (ChatPanel), for a version met with a stick: the page has its own, so what is right is
// said here. Its lines, what stays at its foot, the pictures that are kept, and what is written over the map.
//     BUNDLE=out.js node talk.test.mjs
import { borrow, check, done, pass, pen, port } from "../village.mjs";
globalThis.document.baseURI = "https://a.page/village/";
const photos = [], asked = [], gone = [];
globalThis.Image = class { constructor() { this.width = this.naturalWidth = 320; this.height = this.naturalHeight = 240; } set src(address) { this.from = address; if (address.startsWith("blob:")) photos.push(this); } };
globalThis.URL.revokeObjectURL = (address) => gone.push(address);
const V = port(), ME = "@ada:x", BOB = "@bob:x", settle = () => new Promise((then) => setTimeout(then));
borrow(V.Account, { SentPicture: async (session, mxc) => { asked.push(mxc); return mxc.endsWith("lost") ? null : "blob:" + mxc; } });

/** That object under the names the C# calls an interface by. */
const as = (type, one, names) => { for (const name of names) Object.defineProperty(one, `Village$${type}$${name}`, { get: () => (typeof one[name] === "function" ? one[name].bind(one) : one[name]) }); return one; };
/** What a task of the C# gives. */
const given = (task) => Promise.race([globalThis.Transpose.toPromise(task), new Promise((then) => setTimeout(then, 200, "nothing yet"))]);
/** The line one was asked to write, that many before it. */
const lineOf = (it, n) => it.asks[n] ?? { Then() {}, Words: "never asked" };
/** The panel of a room, on a screen that large. */
function talk(wide, high, { state = "open", voice = "on" } = {}) {
    const it = { shown: 0, asks: [], sent: [], turned: [], answer: { Ok: true } };
    const stage = as("IPanelStage", { Stick: new V.Stick(), Show(panel) { it.shown++; panel.Fit(it.ctx, wide, high, false); }, Hide() {} }, ["Stick", "Show", "Hide"]);
    it.ctx = pen();
    const tabs = new V.Tabs();
    it.panel = new V.ChatPanel(stage, new V.Skin(() => {}), as("IWriting", { Ask: (line) => it.asks.push(line) }, ["Ask"]), tabs);
    const company = { Member: { UserId: ME }, State: "live", Session: {}, Live: { Said() {}, Has: () => true, Speak() {} }, RoomOf: () => null };
    it.keeper = new V.ChatKeeper(Object.assign(new V.ChatOptions(), { Company: company, Where: () => "1", Place: () => "The hall", Engine: () => null }), it.panel);
    it.company = company;
    it.keeper.Room = Object.assign(new V.ChatRoom("!r:x", "The hall"), { State: state, Watch: { Send: async (text) => { it.sent.push(text); return it.answer; }, Join: async () => { it.sent.push("join"); return false; }, Stop() {} } });
    it.keeper.IsSaid = voice !== "none";
    it.keeper.Speech = voice === "none" ? null : { on: voice === "on", ready: voice !== "unready", turn: (on) => it.turned.push(on) };
    tabs.Add("bag", "Bag", () => true, () => {}); tabs.Add("chat", "Chat", () => true, () => it.panel.Open());
    let n = 0;
    it.say = (text, { who = BOB, fresh = true, picture = null, emote = false } = {}) => { const line = new V.RoomLine("$" + n++, who, text, 0, emote, [], picture); line.Name = who === ME ? "Ada" : "Bob"; line.Mine = who === ME; it.panel.Add(line, fresh); it.panel.Draw(); return line; };
    return Object.assign(it, { state: () => it.panel.State, at: (key) => it.panel.PlaceOf(key), one: (key) => it.panel.State.find((part) => part.key === key), draw: () => { it.ctx.log.lines.length = 0; it.panel.DrawOn(it.ctx); return it.ctx.log.lines; } });
}
const click = (it, key) => { const [x, y] = it.at(key); it.panel.Hover(x, y); it.panel.Down(x, y); it.panel.Up(x, y); };
const image = (mxc, words = "", film = false) => new V.SentImage("mxc://x/" + mxc, 640, 480, mxc + ".png", words, film, film);
const LONG = "A line that goes on for so long that it is on three rows of any panel there is, and says nothing of any use to anybody who reads it";

// --- every screen there is ---

for (const [name, [wide, high]] of Object.entries({ "a 3DS": [396, 236], "a Vita": [476, 268], "a Switch": [636, 356] })) {
    const it = talk(wide, high);
    it.panel.Open();
    check(`${name}: with nothing said`, it.one("say") && it.one("aloud")?.on && it.one("tab:chat")?.on && it.panel.Height === high);
    const foot = it.at("say")?.[1], low = () => it.state().filter((part) => part.key.startsWith("said:")).at(-1);
    check(`${name}: one writes at its foot`, foot > high - 45 && foot < high - 16, String(foot));
    for (let n = 0; n < 30; n++) {
        it.say(n % 3 ? `Line ${n}` : LONG, n % 4 ? {} : { picture: image("p" + n, "A picture") });
        check(`${name}: ${n + 1} lines, the last one is seen`, it.at(low().key)[1] < foot - 16 && it.at(low().key)[1] > 30, `${it.at(low().key)[1]}, ${foot}`);
        check(`${name}: and the foot stays`, it.at("say")?.[1] === foot && it.at("aloud")?.[1] === foot);
    }
    const [sx] = it.at("say"), [ax] = it.at("aloud");
    check(`${name}: the button beside it`, ax > sx && ax < it.panel.Width - 16);
    // Looking at what was said before, one stays there
    it.panel.Scroll(-200);
    const was = it.at("said:$20")[1];
    it.say("One more");
    check(`${name}: what one looks at stays as more is said`, it.at("said:$20")[1] === was, `${it.at("said:$20")[1]}, ${was}`);
    it.panel.Scroll(100000); it.say("And more");
    check(`${name}: at the end again, one follows`, it.at(low().key)[1] < foot - 16);
    // What rolled under the foot is not pressed through it, and the stick goes up one line at a time
    it.panel.Begin();
    check(`${name}: one begins on what one writes in`, it.panel.WordsOn === "Say something in The hall", it.panel.WordsOn);
    const keys = it.state().filter((part) => part.key.startsWith("said:")).map((part) => part.key).reverse(), went = [];
    for (let n = 0; n < keys.length; n++) { it.panel.Move(0, -1); went.push(it.panel._on); const y = it.at(it.panel._on)[1]; check(`${name}: ${it.panel._on} is brought in sight`, y > 30 && y < foot, String(y)); }
    check(`${name}: up, a line at a time`, went.join() === keys.join(), went.slice(0, 5).join());
    it.panel.Move(0, -1);
    check(`${name}: then what is over them`, /^(tab:|close)/.test(it.panel._on), it.panel._on);
    const back = [];
    for (let n = 0; n < 60 && it.panel._on !== "say" && it.panel._on !== "aloud"; n++) { it.panel.Move(0, 1); back.push(it.panel._on); }
    check(`${name}: and down, a line at a time, to the foot`, back.slice(0, -1).join() === [...keys].reverse().join() && /^(say|aloud)$/.test(back.at(-1)), back.join());
}

// --- what one does there ---

{
    const it = talk(396, 236);
    it.panel.Open(); it.panel.Begin(); it.panel.Yes();
    const line = lineOf(it, 0);
    check("one is asked for a line", it.asks.length === 1 && line.Title === "Say something in The hall" && line.Words === "" && line.Done === "Send" && line.Most === V.Rooms.LineLength);
    line.Then("Hel", false);
    check("left, it is kept", it.sent.length === 0 && it.one("say")?.words === "Say something in The hall" && it.panel._draft === "Hel");
    click(it, "say");
    check("and there the next time", lineOf(it, 1).Words === "Hel");
    lineOf(it, 1).Then("Hello", true); await settle();
    check("then it is sent, and the box is empty", it.sent.join() === "Hello" && it.panel._draft === "", it.sent.join());
    click(it, "say"); lineOf(it, 2).Then("  ", true); await settle();
    check("nothing is not sent", it.sent.length === 1);
    it.answer = { Ok: false, Why: "slow" };
    click(it, "say"); lineOf(it, 3).Then("Again", true); await settle();
    check("one that is not taken: why, and it is there to send", it.one("note")?.words === "Too fast: wait a moment." && it.panel._draft === "Again");
    check("   over what one writes in", it.at("note")?.[1] < it.at("say")?.[1]);
    let answer; it.answer = new Promise((then) => { answer = then; });
    click(it, "say"); lineOf(it, 4).Then("Third", true); it.panel._draft = "Fourth"; answer({ Ok: false, Why: "slow" }); await settle();
    check("another line begun meanwhile is not lost for it", it.panel._draft === "Fourth");
    click(it, "aloud");
    check("no more voices", it.turned.join() === "false");
    const shown = it.shown; click(it, "close"); it.say("Unseen");
    check("closed, it is drawn no more", it.shown <= shown + 2 && !it.panel._isOpen);
}
{
    check("no voice where the server has none", !talk(396, 236, { voice: "none" }).panel.State.length);
    let it = talk(396, 236, { voice: "none" }); it.panel.Open();
    check("   and no button for it", it.one("say") && !it.one("aloud"));
    it = talk(396, 236, { voice: "unready" }); it.panel.Open(); click(it, "aloud");
    check("a console without a sound says so", it.one("aloud")?.words === "No sound" && it.one("aloud")?.off && it.turned.length === 0);
    it = talk(396, 236, { state: "outside" }); it.panel.Open(); it.panel.Begin();
    check("one who is not in the room may ask", it.panel.WordsOn === "Join The hall to talk here" && !it.one("say") && !it.one("aloud"));
    it.panel.Yes(); await settle();
    check("   and is told", it.sent.join() === "join" && it.one("note")?.words === "The room did not let you in.");
    it = talk(396, 236, { state: "closed" }); it.panel.Open();
    check("one that cannot be read", it.one("note")?.words === "This room cannot be read from here." && !it.one("say") && !it.one("join"));
    it.keeper.Room = null; it.panel.Draw();
    check("none at all", it.one("note")?.words === "No room is linked to this place.");
}

// --- the pictures ---

{
    const it = talk(396, 236);
    asked.length = photos.length = 0;
    for (let n = 0; n < 12; n++) it.say(`[picture] p${n}.png`, { fresh: false, picture: image("p" + n) });
    check("none is asked for before it is seen", asked.length === 0);
    it.panel.Open(); it.draw(); await settle();
    check("   but those in sight", asked.length > 0 && asked.length <= 3 && asked.at(-1) === "mxc://x/p11", asked.join());
    it.draw(); await settle();
    check("   once", new Set(asked).size === asked.length);
    const [, before] = it.at("said:$5"), count = photos.length;
    for (const photo of photos) photo.onload(); await settle();
    check("a picture that comes moves nothing", it.at("said:$5")[1] === before && gone.length === count, `${gone.length} of ${count}`);
    check("   and is drawn small, whole and smooth", it.draw().some((line) => /^drawImage.*, 0, 0, 320, 240, [\d.]+, -?[\d.]+, 96, 72/.test(line)), it.ctx.log.lines.filter((line) => line.startsWith("drawImage")).at(-1));
    for (let n = 0; n < 40; n++) { it.panel.Scroll(-30); it.draw(); await settle(); for (const photo of photos.splice(0)) photo.onload(); await settle(); }
    const kept = it.panel._lines.filter((line) => line._photo);
    check("no more of them are kept than are of use", kept.length === V.ChatPanel.KeptPictures && it.panel._pictured.length === kept.length, String(kept.length));
    check("   those near what one looks at", kept[0] === it.panel._lines[0] && kept.length === kept.findLastIndex((line) => line) + 1 && kept.every((line) => it.panel._lines.indexOf(line) < 8), kept.map((line) => it.panel._lines.indexOf(line)).join());
    asked.length = 0; it.panel.Scroll(100000); it.draw(); await settle();
    check("   and the others are asked for again", asked.at(-1) === "mxc://x/p11");
    const lost = it.say("[picture] lost.png", { picture: image("lost") }), film = it.say("[video] film.mp4", { picture: image("film", "", true) });
    asked.length = 0;
    check("one that does not come has its words", await given(it.panel.PictureOf(lost)) === null && it.one("said:" + lost.Id)?.words === "Bob [picture] lost.png" && it.panel._lines.at(-2).IsLost);
    check("a film has them at once", await given(it.panel.PictureOf(film)) === null && asked.join() === "mxc://x/lost", asked.join());
    for (let n = 0; n < 9; n++) { it.say("[picture] lost.png", { picture: image("n" + n + "lost") }); it.draw(); await settle(); }
    check("   and those that did not come take no place", it.panel._pictured.length > 0 && it.panel._pictured.every((line) => line._photo), String(it.panel._pictured.length));
    const cat = it.say("a cat", { picture: image("cat", "a cat") }), came = given(it.panel.PictureOf(cat)); await settle(); photos.pop().onload();
    const shown = (await came).Image;
    check("above a head: the same picture, and how large it is", shown.naturalWidth === 320 && shown.naturalHeight === 240 && shown.picture.from === "blob:mxc://x/cat");
    it.panel.Empty();
    check("another room: nothing of this one", it.panel._lines.length === 0 && it.panel._pictured.length === 0 && it.panel._fresh.length === 0);
    for (let n = 0; n < 90; n++) it.say("Line " + n, { fresh: false });
    check("sixty lines are kept", it.state().filter((part) => part.key.startsWith("said:")).length === 60);
}

// --- over the map ---

{
    const it = talk(396, 236), over = () => { it.ctx.log.lines.length = 0; it.panel.DrawFresh(it.ctx, 400, 240, 36); return it.ctx.log.lines; }, texts = () => over().filter((line) => line.startsWith("fillText"));
    const boxes = () => over().filter((line) => line.startsWith("fillRect"));
    it.say("Of before", { fresh: false });
    check("what was there before is not written over the map", over().length === 0);
    it.say("Hello"); it.say("Mine", { who: ME });
    check("what was just said is", texts().some((line) => line.includes("Hello")) && texts().some((line) => line.includes("Mine")) && boxes().length === 2, texts().join(" | "));
    pass(11300); const pale = over().filter((line) => /globalAlpha/i.test(line)).join();
    check("   and fades", over().length > 0, pale);
    pass(800);
    check("   and is gone after twelve seconds", over().length === 0);
    for (let n = 0; n < 9; n++) it.say("Line " + n);
    check("five rows at the most, the last ones", boxes().length === 5 && texts().some((line) => line.includes("Line 8")) && !texts().some((line) => line.includes("Line 3")), String(boxes().length));
    it.say(LONG + " " + LONG + " " + LONG);
    check("the last one whole, however long", boxes().length === 1 && texts().length > 5);
    it.panel.Open(); it.say("Seen on the panel"); it.panel.Close();
    check("what one saw on the panel is not written again", over().length === 0);
}

// --- the words ---

{
    // By halves of letters, as a font does that has none for one: a pair is not to be parted
    const wide = (text) => 5.5 * text.length, ctx = { measureText: (text) => ({ width: wide(text) }) };
    for (const room of [40, 97, 200]) for (const text of ["https://a.example/" + "a".repeat(120), "so https://a.example/" + "b".repeat(80) + " is it", "😀".repeat(50), "a" + "😀".repeat(50), LONG]) {
        const lines = V.Skin.Wrap(ctx, text, room);
        check(`no line is wider than ${room}`, lines.every((line) => wide(line) <= room), lines.join("|"));
        check("and no letter is lost", lines.join("").replaceAll(" ", "") === text.replaceAll(" ", "") && !lines.some((line) => /^[\udc00-\udfff]|[\ud800-\udbff]$/.test(line)));
    }
}

done("talk");
