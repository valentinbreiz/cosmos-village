// Whether the tests can fail: one thing changed at a time in a copy of the bundle, and the test that must go red.
//   BUNDLE=out.js node mutants.mjs      prints those nobody noticed
import { spawn } from "node:child_process";
import fs from "node:fs";
import path from "node:path";
import vm from "node:vm";
import { fileURLToPath } from "node:url";
const here = path.dirname(fileURLToPath(import.meta.url)), bundle = path.resolve(process.env.BUNDLE), text = fs.readFileSync(bundle, "utf8");
const A = "account", R = "rooms", L = "live";
/** [test, words of the bundle, words in their place]: the first time they are there. */
const MUTANTS = [
    [A, 'NameLength: 32', 'NameLength: 33'], [A, 'answer = 10000', 'answer = 10001'], [A, 'wait = 10000', 'wait = 9999'], [A, 'PictureBytes: 1048576', 'PictureBytes: 1048575'], [A, 'OriginalMs: 60000', 'OriginalMs: 60001'],
    [A, 'OriginalBytes: 33554432', 'OriginalBytes: 33554431'], [A, 'MovingBytes: 10485760', 'MovingBytes: 10485759'], [A, 'wait = 300000', 'wait = 300001'], [A, 'wait = 30000;', 'wait = 30001;'], [A, 'Device: "Cosmos village"', 'Device: "Cosmos Village"'], [A, '{1,512}$', '{1,513}$'],
    [A, 'options.credentials = "omit"', 'options.credentials = "include"'], [A, 'options.referrerPolicy = "no-referrer"', 'options.referrerPolicy = "origin"'], [A, 'options.redirect = "error"', 'options.redirect = "follow"'], [A, '$o.redirect = "error"', '$o.redirect = "follow"'], [A, '$o.credentials = "omit"', '$o.credentials = "same-origin"'],
    [A, 'userId.length > 255', 'userId.length > 256'], [A, 'url.protocol !== "https:" && !(', 'url.protocol !== "wss:" && !('], [A, 'url.username !== "" || url.password !== "" || url.search', 'url.password !== "" || url.search'], [A, 'url.hash !== ""', 'false'], [A, '"[::1]"]', '"[::2]"]'],
    [A, '\\\\u202e\\\\u2060', '\\\\u202d\\\\u2060'], [A, 'response.status === 401 || response.status === 403', 'response.status === 401'], [A, '!(who.user_id === session.UserId)', 'false'], [A, 'Math.max(1, Math.ceil(', 'Math.max(0, Math.ceil('], [A, 'answer.Status === 200 || answer.Status === 401', 'answer.Status === 200'],
    [A, 'blob.size === 0 || ', ''], [A, 'status === 0 || status >= 500 ?', 'status >= 500 ?'], [A, 'signal.aborted ? "stopped"', 'signal.aborted ? "unreachable"'], [A, 'response.status === 413 ? "large"', 'response.status === 413 ? "slow"'], [A, 'blob.size > most) {\n                    return new', 'blob.size >= most) {\n                    return new'],
    [A, 'LabelLength: 60', 'LabelLength: 61'], [A, 'After: ".,;:!?\'*~|…"', 'After: ".,;:!?\'*~|"'], [A, '(?<![\\\\p{L}\\\\p{N}])', '(?<![\\\\p{L}])'], [A, 'closed <= seen.get(opens)', 'closed < seen.get(opens)'], [A, 'link.end > text.length ? 1 : 0', 'link.end > text.length ? 0 : 0'], [A, 'url.hostname === "" || url.username !== "" || url.password !== "" ? null', 'url.username !== "" ? null'], [A, 'Math.max(end, Transpose', 'Math.max(end + 3, Transpose'],
    [A, 'FileNameLength: 120', 'FileNameLength: 121'], [A, 'one.size > 0', 'one.size >= 0'], [A, '.toWellFormed()', ''], [A, 'files.length > 1', 'files.length > 2'], [A, 'EveryMs: 60000', 'EveryMs: 60001'], [A, 'name === this._last', 'name === this._mine'], [A, 'document.visibilityState !== "visible"', 'false'], [A, 'document.addEventListener("visibilitychange", Tr', 'document.addEventListener("visibilitychanged", Tr'],
    [A, 'seconds < 60 ?', 'seconds <= 60 ?'], [A, 'if (!submit.disabled)', 'if (true)'], [A, 'done.Why === "wrong" ?', 'done.Why === "wronged" ?'], [A, '.dispatchEvent(new Event("reset"))', '.id'], [A, '(await Transpose.toPromise(Village.Account.SignOut(done.Session)));', ''], [A, 'session != null && !(await', 'session == null && !(await'], [A, '(said.ok === true)', '(!!said.ok)'], [A, 'e.preventDefault();', ''],
    [R, 'LineLength: 400', 'LineLength: 401'], [R, 'BubbleLength: 120', 'BubbleLength: 119'], [R, 'SentLength: 2000', 'SentLength: 2001'], [R, 'History: "30"', 'History: "31"'], [R, 'News: "50"', 'News: "49"'], [R, 'AgainMs: 15000', 'AgainMs: 15001'], [R, 'Log: 200', 'Log: 201'], [R, 'this.Every = 4000', 'this.Every = 4001'], [R, 'this.Away = 12000', 'this.Away = 12001'],
    [R, 'side <= 100000', 'side < 100000'], [R, 'height == null ? null : width', 'width'], [R, '"fi.mau.gif"] === true', '"fi.mau.gif"] == true'], [R, '.rel_type === "m.replace"', '.rel_type === "m.thread"'], [R, 'Object.hasOwn(Village.Rooms.s_files, kind)', '(kind in Village.Rooms.s_files)'], [R, 'image.Words === "" && image.Film', 'image.Words === ""'], [R, '"^(?:> ?', '"(?:> ?'],
    [R, 'chunk).slice().reverse(), false', 'chunk).slice().reverse(), true'], [R, 'if (this._reading) {\n                this._poked = true;', 'if (this._reading) {'], [R, 'this.IsVisible() || !this.IsAwake() ?', 'this.IsVisible() ?'], [R, '&& !this._poked', ''], [R, 'answer.Status === 429 ? "slow"', 'answer.Status === 429 ? "refused"'], [R, 'answer.Status === 0 || answer.Status === 429 ||', 'answer.Status === 0 ||'], [R, '(!!(picture.Width)) && ', ''], [R, '"PUT", content', '"POST", content'], [R, '.trim().slice(0, Village.Rooms.SentLength)', '.slice(0, Village.Rooms.SentLength)'],
    [L, '[1000, 2000, 5000, 10000, 30000]', '[1000, 2000, 5000, 10000, 30001]'], [L, 'ProfilesAtOnce: 4', 'ProfilesAtOnce: 5'], [L, 'ProfilesKept: 400', 'ProfilesKept: 500'], [L, 'Step: 0.25', 'Step: 0.24'], [L, 'TrailLength: 48', 'TrailLength: 49'], [L, 'SoundWaitMs: 20000', 'SoundWaitMs: 20001'], [L, 'AnswerWaitMs: 30000', 'AnswerWaitMs: 30001'], [L, 'SpokenLength: 240', 'SpokenLength: 241'],
    [L, '0.75 + (Math.random() / 2)', '0.75 + (Math.random() / 2.01)'], [L, 'setTimeout(Transpose.fn.cacheBindMember(this, "Hand"), 100)', 'setTimeout(Transpose.fn.cacheBindMember(this, "Hand"), 101)'], [L, '|| (player.id === (', '|| (null === ('], [L, 'many * 1000', 'many * 999'], [L, '!(message.n === this._asks)', 'false'], [L, '!(ids[k] === this._info.you)', 'true'], [L, '(message.n === undefined) ?', '(message.n == null) ?'],
    [L, 'this.Sound(sounds[i], null);', ''], [L, 'this.Answered(questions[i], ', '((x) => x)('], [L, 'URL.revokeObjectURL(met.AvatarUrl);', ''], [L, 'this._socket === made', 'true'], [L, 'sound.byteLength > 4', 'sound.byteLength >= 4'], [L, 'getUint32(0)', 'getUint32(0, true)'], [L, 'if (this._info == null || on == null ||', 'if (on == null ||'],
    [L, '(!!(e.persisted)) &&', ''], [L, 'this._tries = 0;\n        let info', 'let info'], [L, 'this._resting = false;\n        this._tries = 0;', 'this._resting = false;'], [L, 'was.close();', ''], [L, 'picture != null && this._known.get(id) === met', 'picture != null'], [L, 'if (!this._people.has(id)) {', 'if (true) {'], [L, '$o.t = "hello"; $o.token = token; $o.map = this._last.map; $o.x', '$o.t = "hello"; $o.token = token; $o.map = this._last.map; $o.why = null; $o.x'], [L, '$o.token = token', '$o.token = this._session.AccessToken'],
    [L, '((message.got) ?? null)', 'message.got'], [L, 'globalThis.removeEventListener?.("pagehide", this._left)', 'globalThis.removeEventListener?.("pagehide", () => {})'], [L, 'this._last.map !== ((', 'null !== (('], [L, '$o.room = room;', '$o.room = room ?? undefined;'], [L, 'this.Tell("offline");\n                this.Again();', 'this.Again();'],
];
const dir = path.join(here, "..", "mutants");
fs.mkdirSync(dir, { recursive: true });
let next = 0, noticed = 0;
const missed = [], absent = [];
async function work() {
    while (next < MUTANTS.length) {
        const n = next++, [test, from, to] = MUTANTS[n], at = text.indexOf(from, text.indexOf('Transpose.define("Village.'));
        if (at < 0) { absent.push(from); continue; }
        const file = path.join(dir, n + ".js"), changed = text.slice(0, at) + to + text.slice(at + from.length);
        // One that does not even parse would be noticed by anything
        try { new vm.Script(changed); } catch (e) { absent.push(from + " (broken: " + e.message + ")"); continue; }
        fs.writeFileSync(file, changed);
        const code = await new Promise((done) => spawn(process.execPath, [path.join(here, test + ".test.mjs")], { env: { ...process.env, BUNDLE: file }, stdio: "ignore" }).on("exit", done));
        fs.unlinkSync(file);
        if (code === 0) missed.push(`${test}: ${from}  ->  ${to}`); else noticed++;
    }
}
await Promise.all(Array.from({ length: 8 }, work));
fs.rmSync(dir, { recursive: true });
console.log(`${noticed} of ${MUTANTS.length} noticed`);
for (const one of missed) console.log("NOT NOTICED  " + one);
for (const one of absent) console.log("NOT THERE    " + one);
