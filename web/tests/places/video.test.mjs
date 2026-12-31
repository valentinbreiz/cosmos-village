// video.js and what music.js works out of an address and of what the player said, against Video.cs and Music.cs.
import { check, done, port, same, site } from "../village.mjs";
const V = port(), D = await site("video.js"), M = await site("music.js");

/** What it gives, or that it throws. */
const got = (run) => { try { return run() ?? null; } catch (error) { return "threw"; } };
const ID = "dQw4w9WgXcQ";

// Addresses of every host, path and time, good, bad and hostile
const HOSTS = ["youtu.be", "www.youtu.be", "youtube.com", "www.youtube.com", "m.youtube.com", "music.youtube.com", "youtube-nocookie.com", "www.youtube-nocookie.com", "YOUTUBE.com", "evil.youtube.com", "youtube.com.evil.example",
    "notyoutube.com", "youtube.com:8443", "user:pass@youtube.com", "youtube.com@evil.example", "www.m.youtube.com", "youtube.co", "[::1]", "xn--youtube-.com"];
const PATHS = [`/watch?v=${ID}`, `/${ID}`, `/shorts/${ID}`, `/live/${ID}`, `/embed/${ID}`, `/v/${ID}`, `/embed/videoseries`, `/embed/videoseries?v=${ID}`, "/watch", "/", "", `/watch/?v=${ID}`, `/x/${ID}`, `//${ID}`, `/shorts/${ID}/more`, `/watch?v=${ID}x`, "/watch?v=short",
    `/watch?v=${ID.slice(0, 10)}%22`, ...[1, 10, 12].flatMap((n) => [`/watch?v=${(ID + "x").slice(0, n)}`, `/shorts/${(ID + "x").slice(0, n)}`]), `/watch?v=${ID.slice(0, 10)}.`, "/shorts", `/shorts/${ID}#x`, `/constructor/${ID}`, `/watch?V=${ID}`, `/watch?v=&v=${ID}`, "/watch?v=a-_b-_c-_d-", `/${ID}\n`, `/watch?v=${ID}%0A`];
const TIMES = ["", "t=90", "t=90s", "t=1h2m3s", "t=2m", "t=1h", "t=h", "t=-5", "t=1.5", "t=123456", "t=99999", "t=100h", "t=", "start=30", "start=30&t=40", "t=x&start=12", "t=1h&t=2h", "t=3s2m", "t=0", "t=1m90", "t=%20", "t=٣"];
const FIRST = ["https://", "http://", "ftp://", "javascript:", "https:", "//", "HTTPS://", " https://", ""];
let videos = 0;
for (const host of HOSTS) for (const path of PATHS) for (const time of TIMES) for (const first of time ? ["https://"] : FIRST) {
    const href = first + host + path + (time ? (path.includes("?") ? "&" : "?") + time : "");
    const js = got(() => D.videoOf([{ href }])), cs = got(() => V.Video.VideoOf([href]));
    if (js && js !== "threw") { videos++; same("player of " + href, D.playerOf(js), V.Video.PlayerOf(cs)); }
    same("video of " + href, js, cs);
    for (const text of [href, `  ${href}\t`]) same("track of " + text, got(() => M.trackOf(text)), got(() => V.Music.TrackOf(text)));
}
check("many were videos", videos > 900, String(videos));
for (const text of [null, undefined, "", " ", 0, 42, "youtu.be/" + ID, "HTTP://youtu.be/" + ID, ID, "http://", "https://https://youtu.be/" + ID, {}, [], "\u00a0youtu.be/" + ID + "\ufeff", "<b>", "https://youtube.com/watch?v=" + ID + " and more"])
    same("track of " + String(text), got(() => M.trackOf(text)), got(() => V.Music.TrackOf(text)));
const LINES = [[], ["https://a.example"], ["https://a.example", "https://youtu.be/" + ID, "https://youtu.be/aaaaaaaaaaa"], ["https://youtube.com/watch?v=no", "https://youtube.com/shorts/aaaaaaaaaaa?t=5"], ["no address", "https://youtu.be/" + ID], ["https://youtu.be/" + ID, "no address"]];
for (const line of LINES) same("line " + line, got(() => D.videoOf(line.map((href) => ({ href })))), got(() => V.Video.VideoOf(line)));

// The picture of one: JPEG in base64, or anything
for (const picture of ["/9j/4AAQSkZJRg==", "", null, undefined, 5, {}, "not base64!", "aGVsbG8", "aGVs bG8=", "====", "é", ["aGVsbG8="], "AP+A"]) {
    const js = D.stillOf(picture), cs = V.Video.StillOf(picture);
    same("still " + picture, js && [js.type, js.size, [...new Uint8Array(await js.arrayBuffer())]], cs && [cs.type, cs.size, [...new Uint8Array(await cs.arrayBuffer())]]);
}

// The player of a track, and where it is sent
same("constants", [M.APART, M.AGAIN_MS], [V.Music.Apart, V.Music.AgainMs]);
for (const into of [0, 1, 999, 999.9, 1000, 1000.5, 1999, 2000, 61234.5, -5, 1e9]) for (const origin of ["https://a.example", "https://a.example:8443", "null", "https://é.example/?&#"]) same(`player ${into} ${origin}`, M.playerFor(ID, into, origin), V.Music.PlayerFor(ID, into, origin));
let sent = 0;
for (const state of [undefined, null, -1, 0, 1, 2, 3, 5]) for (const live of [undefined, false, true]) for (const time of [undefined, 0, 12.5, 100, NaN, Infinity]) for (const duration of [undefined, 0, 1, 60, 200.4, 3000])
    for (const [began, at, last, now] of [[0, 9000, 0, 10000], [0, 9999, 2001, 10000], [-90000, 9000, -Infinity, 10000], [-190500, 10000, 0, 10000], [-2.5e6, 5000, 1000, 10000], [20000, 9000, 0, 10000], [-2500, 10000, 0, 10000], [-1000, 10000, 0, 8000], [-1.5, 0, -1e9, 0]]) {
        const heard = Object.assign(new V.PlayerHeard(), { State: state ?? null, Live: live ?? false, At: at });
        if (time !== undefined) heard.Time = time;
        if (duration !== undefined) heard.Duration = duration;
        const js = M.catchUp({ state, live, time, duration, at }, began, last, now);
        sent += js !== null;
        same(`catch up ${[state, live, time, duration, began, at, last, now]}`, js, V.Music.CatchUp(heard, began, last, now));
    }
check("some were sent after the others", sent > 60, String(sent));

// Why a list was not changed: the words of both
same("not changed", M.NOT_CHANGED, Object.fromEntries(V.Music.NotChanged()));
done("video, music by itself");
