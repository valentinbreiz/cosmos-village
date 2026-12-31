import { clock, done, pass, port, same, sameDrawing, check, site, scene } from "../village.mjs";
import { even, picker, sayings, TEXTS } from "./people.mjs";
const V = port(), P = V.Voices, S = await site("voices.js");
const pick = picker(23), PX = [8, 16, 20.8, 32, 41.6, 64, 100], WINDOWS = [1280, 390, 320, 200, 60, 0, 2560];

same("what is told of them", [S.MOUTH, S.SIZE, S.WIDE, S.EDGE, S.UNDER], [P.Mouth, P.Size, P.Wide, P.Edge, P.Under]);

const everywhere = (name, speaker, text, last = true) => {
    const across = pick.among(WINDOWS), px = pick.among(PX), center = pick.among([pick.between(-200, across + 200), 0, across, 10, across - 10]);
    const bottom = pick.among([pick.between(-500, 900), 30, 90, -S.MOUTH * px, -px, 1 - px]), alpha = pick.among([1, 1, 0.3, -1, 4]);
    return sameDrawing(name, (ctx) => S.drawSaid(ctx, speaker, text, px, center, bottom, across, alpha, last), (ctx) => P.DrawSaid(ctx, speaker, text, px, center, bottom, across, alpha, last)) || 0;
};

// Every piece of the real maps that answers, and every line it may say
const { maps, buildCatalog } = scene(), heights = new Map(buildCatalog.map((item) => [item.key, item.height]));
const speaking = maps.flatMap((map) => (map.decorations ?? []).filter((piece) => sayings.pieces[piece.definitionKey]).map((piece) => ({ map: map.id, piece })));
check("some pieces speak", speaking.length > 3, String(speaking.length));
check("each kind that speaks is there", Object.keys(sayings.pieces).every((key) => speaking.some(({ piece }) => piece.definitionKey === key)));
let drawn = 0;
for (const { map, piece } of speaking) {
    const speaker = S.speakerOf(piece.id), high = heights.get(piece.definitionKey);
    same(`who says it ${piece.id}`, speaker, P.SpeakerOf(piece.id));
    drawn += everywhere(`before it speaks ${piece.id}`, speaker, "hello");
    S.speak(speaker, map, () => S.mouthOf(piece, high));
    P.Speak(speaker, map, () => P.MouthOf(piece, high));
    for (const other of maps) same(`where ${piece.id} on ${other.id}`, S.voiceAt(speaker, other.id), P.VoiceAt(speaker, other.id));
    // Moved meanwhile, as any piece may be
    const was = piece.x;
    piece.x += 3.25;
    same(`moved ${piece.id}`, S.voiceAt(speaker, map), P.VoiceAt(speaker, map));
    piece.x = was;
    for (const text of sayings.lines[sayings.pieces[piece.definitionKey]]) for (let n = 0; n < 14; n++) drawn += everywhere(`${piece.definitionKey}: ${text.slice(0, 20)} ${n}`, speaker, text, n % 7 !== 0);
    for (const text of TEXTS) for (let n = 0; n < 6; n++) drawn += everywhere(`${piece.definitionKey}, text ${TEXTS.indexOf(text)} ${n}`, speaker, text, n !== 0);
}
for (const piece of maps.flatMap((map) => map.decorations ?? [])) for (const high of [heights.get(piece.definitionKey) ?? 1, 3.4, 11]) same(`mouth ${piece.id} ${high}`, S.mouthOf(piece, high), P.MouthOf(piece, high));

// A piece that is gone, a number for a map, somebody who has no voice
S.speak("piece gone", 3, () => null); P.Speak("piece gone", 3, () => null);
same("gone", S.voiceAt("piece gone", "3"), P.VoiceAt("piece gone", "3"));
same("nobody", [S.voiceAt("@nobody", "1"), S.speakerOf(12)], [P.VoiceAt("@nobody", "1"), P.SpeakerOf(12)]);

// The members who read aloud: only their last line shows, and the last five are known
const LINES = [...TEXTS, ...Object.values(sayings.lines).flat()];
const said = { drawn: 0, nothing: 0, notRead: 0 };
for (let n = 0; n < 9000; n++) {
    const who = pick.among(["@a", "@b", 5, S.speakerOf(speaking[0].piece.id)]), text = pick.among(LINES.slice(n % 40, n % 40 + 9));
    if (n % 4 === 0) { S.recite(who, text); P.Recite(who, text); }
    const speaker = n % 9 === 8 ? "@silent" : who;
    const lines = sameDrawing(`reads ${n}`, (ctx) => S.drawSaid(ctx, speaker, text, 32, 300, 200, 1280, 1, n % 2 === 0), (ctx) => P.DrawSaid(ctx, speaker, text, 32, 300, 200, 1280, 1, n % 2 === 0));
    said[lines ? "drawn" : P.DrawSaid({}, speaker, text, 32, 300, 200, 1280, 1, n % 2 === 0) === null ? "notRead" : "nothing"]++;
    everywhere(`reads, anywhere ${n}`, speaker, text, n % 2 === 0);
    pass(10);
}
check("read, silent and not theirs", said.drawn > 500 && said.nothing > 500 && said.notRead > 500, JSON.stringify(said));
check("bubbles were drawn", drawn > 20000, String(drawn));
// Rows exactly as wide as the room there is: 250 pixels, or what a narrow window leaves
S.speak("piece even", "1", () => null); P.Speak("piece even", "1", () => null);
for (const across of [1280, 34.2 + 100, 34.2 + 120]) for (const wide of [10, 5, 25, 2]) for (let letters = 1; letters < 30; letters++) for (const text of ["ab ".repeat(letters), "abcd ".repeat(9) + "m".repeat(letters), "\u{1F47B} ".repeat(letters * 3)])
    sameDrawing(`as wide as the room ${across} ${wide} ${letters}`, (ctx) => S.drawSaid(even(ctx, wide), "piece even", text, 32, 60, 300, across, 1, true), (ctx) => P.DrawSaid(even(ctx, wide), "piece even", text, 32, 60, 300, across, 1, true));
done("voices");
