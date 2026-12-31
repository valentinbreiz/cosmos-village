// rules.mjs FILE: what the JavaScript of the site makes of names, tokens and addresses, good and bad, for `Desk rules FILE`.
import fs from "node:fs";
import * as account from "../../web/reference/dist/account.js";
import * as links from "../../web/reference/dist/links.js";
let state = 20261231;
const roll = () => { state ^= state << 13; state >>>= 0; state ^= state >>> 17; state ^= state << 5; state >>>= 0; return state / 4294967296; };
const pick = (list) => list[Math.floor(roll() * list.length)];
const out = [], add = (what, x, expected) => out.push([what, x, expected ?? null]);
const LETTERS = [..."aZ9é.-_~+/=:@ ", "\t", "\n", "\u00a0", "\u200b", "\u200d", "\u202e", "\u2028", "\u2066", "\ufeff", "\u0085", "\u0000", "\u007f", "😀", "字", "e\u0301", "  ", "\u3000", "%", "?", "#", "[", "]", "\"", "\\", "<"];
const words = (most) => Array.from({ length: Math.floor(roll() * most) }, () => pick(LETTERS)).join("");
const odd = [null, 1, true, [], {}, "", " ", "ada", "@ada", "@ada:gocosmos.org", " Ada ", "ADA", "@ada:gocosmos.org:8448", "@ada:elsewhere", "@:gocosmos.org", "ada:", ":gocosmos.org", "@@ada", "a@b"];
const kept = (x) => { const s = account.ownSession({ getItem: () => x }); return s && s.userId + " " + s.accessToken + " " + s.homeserver; };
for (const x of [...odd, ...Array.from({ length: 6000 }, () => words(44))]) {
    add("shownName", x, account.shownName(x, "@ada:x"));
    add("oneLine", x, account.oneLine(x, 20));
    // A text alone: what a console has is typed
    if (typeof x === "string") { add("accountNamed", x, account.accountNamed(x)); add("shownBy", x, account.shownName(null, x)); add("encoded", x, encodeURIComponent(x)); }
    add("json", { a: x, b: [x, 0.5, -3, 1e21, 1e-7], c: null }, JSON.stringify({ a: x, b: [x, 0.5, -3, 1e21, 1e-7], c: null }));
}
for (let i = 0; i < 3000; i++) { const x = pick(["", "@"]) + words(4) + pick(["", ":gocosmos.org", ":", ":gocosmos.org "]); add("accountNamed", x, account.accountNamed(x)); }
const servers = ["matrix.org", "a-b.c:8448", "a:123456", "a:", "[::1]", "[::1]:80", "[1.2.3.4]:123456", "[]", "[zz]", "a_b", "", "é"], ids = ["abc", "a_b-C9", "", "a/b", "a b", "a?b", "é"];
for (const s of servers) for (const id of ids) for (const start of ["mxc://", "MXC://", "mxc:/", "https://", ""]) for (const what of ["thumbnail", "original"]) add(what, start + s + "/" + id, account[what]("https://m.example", start + s + "/" + id));
for (const x of odd) add("thumbnail", x, account.thumbnail("https://m.example", x));
// The console takes fewer forms than a browser, never more: those it refuses are not here
for (const a of ["https://", "http://", "ftp://", "HTTPS://", "", "wss://"]) for (const b of ["matrix.example", "Matrix.Example", "localhost", "127.0.0.1", "a.example:8448", "a.example:443", "u:p@a.example", "u@a.example", ""]) for (const c of ["", "/", "/base", "/base///", "/?a", "/#a"]) {
    // A browser makes a server of "base" there
    if (!(b === "" && c.startsWith("/base"))) add("homeserver", a + b + c, account.homeserver(a + b + c));
}
for (const x of odd) if (typeof x !== "string") add("homeserver", x, account.homeserver(x));
for (const id of ["@ada:x", "@ada", "ada:x", "@a b:x", "@:x", "@ada:", 5, null, "@a:b:c"]) for (const token of ["syt_a", "a b", "", "é", null, 7, "~!"]) for (const h of ["https://m.example/", "http://m.example", "x", null]) {
    const text = JSON.stringify({ userId: id, accessToken: token, homeserverUrl: h });
    add("own", text, kept(text));
}
for (const x of ["", "{", "[]", "null", "\"x\"", "5"]) add("own", x, kept(x));
for (let i = 0; i < 400; i++) { const x = new Date(Math.floor(roll() * 4e9) * 1000).toUTCString(); add("date", x, Date.parse(x)); }
for (const x of ["", "Thu, 31 Dec 2026", "Thu, 00 Dec 2026 04:25:37 GMT", "Thu, 31 Foo 2026 04:25:37 GMT", "Thu, 31 Dec 2026 24:25:37 GMT"]) add("date", x, null);
// Where the addresses of a sentence are. In them only what a console takes too: it shows them, and leads nowhere
const PARTS = ["https://", "http://", "HTTPS://", "https:/", "https", "://", "a.example", "a.example/b", "?c=d", "/", "](", ")", "(", "]", "[", ".", ",", " ", "\n", "\u00a0", "<", ">", "\"", "`", "é", "😀", "字", "٣", "x", "7", "_", "-", "…", "*", "'"];
const ends = (x) => links.links(x).map((one) => one.at + "-" + one.end).join();
for (let i = 0; i < 8000; i++) {
    const x = Array.from({ length: 2 + Math.floor(roll() * 9) }, () => pick(PARTS)).join("");
    const plain = links.links(x).every((one) => /^[\x21-\x7e]*$/.test(x.slice(one.at, one.end)) && /^[a-z][a-z0-9.-]*$/i.test(x.slice(one.at, one.end).split(/[/?]/)[2]));
    // A server that ends by a number is one of numbers to a browser
    if (plain && !x.includes(".7")) add("links", x, ends(x));
}
fs.writeFileSync(process.argv[2], JSON.stringify(out));
console.log(out.length, "rules");
